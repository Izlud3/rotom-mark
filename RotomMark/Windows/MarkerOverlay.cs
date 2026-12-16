using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using RotomMark.Services;

namespace RotomMark.Windows;

public sealed class MarkerOverlay : Window
{
    private const uint HostileCheckActionId = 7; // Standard Attack (CanTargetHostile only)
    private const float OverheadHeight = 2.4f;
    private const float IconOpacity = 0.95f;

    private readonly Configuration _config;
    private readonly IClientState _clientState;
    private readonly ICondition _condition;
    private readonly IGameGui _gameGui;
    private readonly IObjectTable _objectTable;
    private readonly IPluginLog _log;
    private readonly ITextureProvider _textureProvider;

    private DateTime _lastDebugLogUtc = DateTime.MinValue;
    private uint _lastTerritoryId;
    private bool _lastInPvP;

    public int LastRenderedCount { get; private set; }

    public MarkerOverlay(
        Configuration config,
        IClientState clientState,
        ICondition condition,
        IGameGui gameGui,
        IObjectTable objectTable,
        IPluginLog log,
        ITextureProvider textureProvider)
        : base(
            "RotomMark Overlay###RotomMarkOverlay",
            ImGuiWindowFlags.NoTitleBar |
            ImGuiWindowFlags.NoScrollbar |
            ImGuiWindowFlags.NoBackground |
            ImGuiWindowFlags.NoInputs |
            ImGuiWindowFlags.NoSavedSettings |
            ImGuiWindowFlags.NoFocusOnAppearing |
            ImGuiWindowFlags.NoBringToFrontOnFocus,
            forceMainWindow: true)
    {
        _config = config;
        _clientState = clientState;
        _condition = condition;
        _gameGui = gameGui;
        _objectTable = objectTable;
        _log = log;
        _textureProvider = textureProvider;

        IsOpen = true;
        RespectCloseHotkey = false;
    }

    public override bool DrawConditions()
    {
        if (!_config.Enabled || !_clientState.IsLoggedIn || _config.EnabledJobs.Count == 0)
        {
            LastRenderedCount = 0;
            return false;
        }

        if (_condition[ConditionFlag.OccupiedInCutSceneEvent] || _condition[ConditionFlag.WatchingCutscene])
        {
            LastRenderedCount = 0;
            return false;
        }

        return true;
    }

    public override void PreDraw()
    {
        var viewport = ImGui.GetMainViewport();
        Position = viewport.Pos;
        Size = viewport.Size;
        PositionCondition = ImGuiCond.Always;
        SizeCondition = ImGuiCond.Always;
    }

    public override void Draw()
    {
        var drawList = ImGui.GetWindowDrawList();
        var tint = ImGui.ColorConvertFloat4ToU32(new Vector4(1f, 1f, 1f, IconOpacity));
        var size = _config.IconSize;
        var half = size * 0.5f;

        var localEntityId = _objectTable.LocalPlayer?.EntityId ?? 0;
        var inPvP = _clientState.IsPvPExcludingDen;
        var territoryId = _clientState.TerritoryType;

        if (_config.DebugLog && (territoryId != _lastTerritoryId || inPvP != _lastInPvP))
        {
            _lastTerritoryId = territoryId;
            _lastInPvP = inPvP;
            _log.Information(
                "[Debug] Zone state changed: Territory={TerritoryId}, IsPvP={IsPvP}, IsPvPExcludingDen={IsPvPExcludingDen}",
                territoryId,
                _clientState.IsPvP,
                inPvP);
        }

        var rendered = 0;
        var matchedEnemies = 0;
        var matchedFriendlies = 0;
        var skippedOffscreen = 0;

        foreach (var obj in _objectTable)
        {
            if (obj is not IPlayerCharacter pc || pc.EntityId == 0)
                continue;

            var isLocal = pc.EntityId == localEntityId;
            if (isLocal && !_config.ShowOnSelf)
                continue;

            if (_config.HideDead && pc.IsDead)
                continue;

            var classJobId = pc.ClassJob.RowId;
            if (!_config.EnabledJobs.Contains(classJobId))
                continue;

            if (!PvpJobs.TryGet(classJobId, out var jobInfo))
                continue;

            if (!isLocal)
            {
                var isEnemy = inPvP && IsHostileTarget(pc);
                if (isEnemy)
                {
                    matchedEnemies++;
                    if (!_config.ShowOnEnemies)
                        continue;
                }
                else
                {
                    matchedFriendlies++;
                    if (!_config.ShowOnFriendlies)
                        continue;
                }
            }

            var worldPos = pc.Position + new Vector3(0f, OverheadHeight, 0f);
            if (!_gameGui.WorldToScreen(worldPos, out var screenPos))
            {
                skippedOffscreen++;
                continue;
            }

            var wrap = _textureProvider.GetFromGameIcon(new GameIconLookup(jobInfo.IconId, hiRes: true)).GetWrapOrDefault();
            if (wrap == null)
                continue;

            var center = new Vector2(screenPos.X, screenPos.Y - half);
            var topLeft = new Vector2(center.X - half, center.Y - half);
            var bottomRight = new Vector2(center.X + half, center.Y + half);

            drawList.AddImage(wrap.Handle, topLeft, bottomRight, Vector2.Zero, Vector2.One, tint);
            rendered++;
        }

        LastRenderedCount = rendered;

        if (_config.DebugLog && (DateTime.UtcNow - _lastDebugLogUtc).TotalSeconds >= 5)
        {
            _lastDebugLogUtc = DateTime.UtcNow;
            _log.Information(
                "[Debug] Territory={TerritoryId} PvP={InPvP} | Rendered={Rendered} (Enemies={Enemies}, Friendlies={Friendlies}, Offscreen={Offscreen})",
                territoryId,
                inPvP,
                rendered,
                matchedEnemies,
                matchedFriendlies,
                skippedOffscreen);
        }
    }

    private static unsafe bool IsHostileTarget(IPlayerCharacter pc)
    {
        var ptr = (GameObject*)pc.Address;
        if (ptr == null)
            return false;

        return ActionManager.CanUseActionOnTarget(HostileCheckActionId, ptr);
    }
}
