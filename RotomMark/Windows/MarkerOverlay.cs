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
using RotomMark.UI;

namespace RotomMark.Windows;

public sealed class MarkerOverlay : Window
{
    private const uint HostileCheckActionId = 7; // Standard Attack (CanTargetHostile only)
    private const float FallbackHeight = 1.8f;
    private const float IconOpacity = 0.95f;

    private static readonly Vector3 AllyGlowColor = new(0.18f, 0.85f, 0.72f);  // Teal-cyan for allies
    private static readonly Vector3 EnemyGlowColor = new(0.96f, 0.24f, 0.34f); // Crimson-red for PvP enemies

    private readonly Configuration _config;
    private readonly IClientState _clientState;
    private readonly ICondition _condition;
    private readonly IGameGui _gameGui;
    private readonly IObjectTable _objectTable;
    private readonly IPluginLog _log;
    private readonly ITextureProvider _textureProvider;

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
        var hasAnyJobs = _config.EnemyJobs.Count > 0 || _config.FriendlyJobs.Count > 0;
        if (!_config.Enabled || !_clientState.IsLoggedIn || !hasAnyJobs)
        {
            LastRenderedCount = 0;
            return false;
        }

        if (_condition[ConditionFlag.OccupiedInCutSceneEvent] || _condition[ConditionFlag.WatchingCutscene])
        {
            LastRenderedCount = 0;
            return false;
        }

        if (_config.OnlyInDuty && !_condition[ConditionFlag.BoundByDuty] && !_condition[ConditionFlag.BoundByDuty56])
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

        if (territoryId != _lastTerritoryId || inPvP != _lastInPvP)
        {
            _lastTerritoryId = territoryId;
            _lastInPvP = inPvP;
            _log.Debug(
                "Zone state changed: Territory={TerritoryId}, IsPvP={IsPvP}, IsPvPExcludingDen={IsPvPExcludingDen}",
                territoryId,
                _clientState.IsPvP,
                inPvP);
        }

        var rendered = 0;

        foreach (var obj in _objectTable)
        {
            if (obj is not IPlayerCharacter pc || pc.EntityId == 0)
                continue;

            var isLocal = pc.EntityId == localEntityId;
            if (isLocal && !_config.ShowOnSelf)
                continue;

            if (pc.IsDead)
                continue;

            var classJobId = pc.ClassJob.RowId;
            if (!PvpJobs.TryGet(classJobId, out var jobInfo))
                continue;

            var isEnemy = !isLocal && inPvP && IsHostileTarget(pc);

            if (isLocal)
            {
                if (!_config.FriendlyJobs.Contains(classJobId) && !_config.EnemyJobs.Contains(classJobId))
                    continue;
            }
            else if (isEnemy)
            {
                if (!_config.ShowOnEnemies || !_config.EnemyJobs.Contains(classJobId))
                    continue;
            }
            else
            {
                if (!_config.ShowOnFriendlies || !_config.FriendlyJobs.Contains(classJobId))
                    continue;
            }

            var height = GetCharacterHeight(pc) + _config.HeightOffset;
            var worldPos = pc.Position + new Vector3(0f, height, 0f);
            if (!_gameGui.WorldToScreen(worldPos, out var screenPos))
                continue;

            var wrap = _textureProvider.GetFromGameIcon(new GameIconLookup(jobInfo.IconId, hiRes: true)).GetWrapOrDefault();
            if (wrap == null)
                continue;

            var center = new Vector2(screenPos.X, screenPos.Y - half);
            var topLeft = new Vector2(center.X - half, center.Y - half);
            var bottomRight = new Vector2(center.X + half, center.Y + half);

            if (_config.ShowTeamGlow)
            {
                var glowColor = isEnemy ? EnemyGlowColor : AllyGlowColor;
                Theme.DrawRoundedIconGlow(drawList, topLeft, bottomRight, glowColor, IconOpacity);
            }

            drawList.AddImage(wrap.Handle, topLeft, bottomRight, Vector2.Zero, Vector2.One, tint);
            rendered++;
        }

        LastRenderedCount = rendered;
    }

    private static unsafe float GetCharacterHeight(IPlayerCharacter pc)
    {
        var ptr = (GameObject*)pc.Address;
        if (ptr == null)
            return FallbackHeight;

        var h = ptr->GetHeight();
        return h > 0.1f ? h : FallbackHeight;
    }

    private static unsafe bool IsHostileTarget(IPlayerCharacter pc)
    {
        var ptr = (GameObject*)pc.Address;
        if (ptr == null)
            return false;

        return ActionManager.CanUseActionOnTarget(HostileCheckActionId, ptr);
    }
}
