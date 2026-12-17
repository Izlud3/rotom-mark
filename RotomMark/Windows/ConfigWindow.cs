using System.Numerics;
using System.Reflection;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using RotomMark.Services;
using RotomMark.UI;

namespace RotomMark.Windows;

public sealed class ConfigWindow : Window
{
    private enum Tab
    {
        General,
        Enemies,
        Friendlies,
    }

    private static readonly JobRole[][] JobRows =
    [
        [JobRole.Tank, JobRole.Healer],
        [JobRole.Melee],
        [JobRole.PhysRanged, JobRole.MagicRanged],
    ];

    private readonly Configuration _config;
    private readonly MarkerOverlay _overlay;
    private readonly ITextureProvider _textureProvider;
    private readonly ISharedImmediateTexture _logoTexture;
    private readonly string _versionLabel;

    private Tab _activeTab = Tab.General;

    public ConfigWindow(Configuration config, MarkerOverlay overlay, ITextureProvider textureProvider)
        : base("Rotom Mark###RotomMarkConfig", ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        _config = config;
        _overlay = overlay;
        _textureProvider = textureProvider;

        var assembly = Assembly.GetExecutingAssembly();
        _logoTexture = _textureProvider.GetFromManifestResource(assembly, "RotomMark.images.icon.png");

        var ver = assembly.GetName().Version;
        _versionLabel = ver != null ? $"v{ver.Major}.{ver.Minor}.{ver.Build}" : "v0.2.0";

        Size = new Vector2(384f, 388f);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(384f, 388f),
            MaximumSize = new Vector2(640f, 520f),
        };
    }

    public override void PreDraw()
    {
        var accent = Theme.GetAccent(_config.AccentIndex);

        ImGui.PushStyleColor(ImGuiCol.WindowBg, Theme.BgWindow);
        ImGui.PushStyleColor(ImGuiCol.TitleBg, Theme.BgSidebar);
        ImGui.PushStyleColor(ImGuiCol.TitleBgActive, Theme.BgSidebar);
        ImGui.PushStyleColor(ImGuiCol.Border, Theme.Border);
        ImGui.PushStyleColor(ImGuiCol.FrameBg, Theme.BgInput);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, new Vector4(0.18f, 0.18f, 0.22f, 1f));
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, new Vector4(0.22f, 0.22f, 0.26f, 1f));
        ImGui.PushStyleColor(ImGuiCol.SliderGrab, accent);
        ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, accent);
        ImGui.PushStyleColor(ImGuiCol.Text, Theme.TextPrimary);

        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(10f, 8f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 10f);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 6f);
        ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding, 6f);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(6f, 6f));
    }

    public override void PostDraw()
    {
        ImGui.PopStyleVar(5);
        ImGui.PopStyleColor(10);
    }

    public override void Draw()
    {
        var accent = Theme.GetAccent(_config.AccentIndex);
        var changed = false;

        DrawTopBar(accent);

        switch (_activeTab)
        {
            case Tab.General:
                DrawGeneralTab(accent, ref changed);
                break;
            case Tab.Enemies:
                var showEnemies = _config.ShowOnEnemies;
                DrawJobsTab("Enemies", "Show on enemies", ref showEnemies, _config.EnemyJobs, accent, ref changed);
                _config.ShowOnEnemies = showEnemies;
                break;
            case Tab.Friendlies:
                var showFriendlies = _config.ShowOnFriendlies;
                DrawJobsTab("Friendlies", "Show on friendlies", ref showFriendlies, _config.FriendlyJobs, accent, ref changed);
                _config.ShowOnFriendlies = showFriendlies;
                break;
        }

        if (changed)
            _config.Save();
    }

    private void DrawTopBar(Vector4 accent)
    {
        var draw = ImGui.GetWindowDrawList();
        const float logoSize = 26f;
        var rowStart = ImGui.GetCursorScreenPos();
        var availX = ImGui.GetContentRegionAvail().X;

        var wrap = _logoTexture.GetWrapOrDefault();
        if (wrap != null)
        {
            var center = rowStart + new Vector2(logoSize * 0.5f, logoSize * 0.5f + 1f);
            draw.AddCircleFilled(center, logoSize * 0.65f, Theme.U32(Theme.WithAlpha(accent, 0.16f)), 20);
            draw.AddImageRounded(
                wrap.Handle,
                rowStart + new Vector2(0f, 1f),
                rowStart + new Vector2(logoSize, logoSize + 1f),
                Vector2.Zero,
                Vector2.One,
                0xFFFFFFFF,
                6f);
        }

        ImGui.Dummy(new Vector2(logoSize, 28f));
        ImGui.SameLine(0f, 8f);

        if (Theme.TopNavButton("nav_general", FontAwesomeIcon.Cog, null, "General", _activeTab == Tab.General, accent))
            _activeTab = Tab.General;

        ImGui.SameLine(0f, 5f);
        if (Theme.TopNavButton("nav_enemies", FontAwesomeIcon.Crosshairs, $"Enemies {_config.EnemyJobs.Count}", "Enemy jobs (PvP)", _activeTab == Tab.Enemies, accent))
            _activeTab = Tab.Enemies;

        ImGui.SameLine(0f, 5f);
        if (Theme.TopNavButton("nav_friendlies", FontAwesomeIcon.ShieldAlt, $"Friendlies {_config.FriendlyJobs.Count}", "Friendly jobs", _activeTab == Tab.Friendlies, accent))
            _activeTab = Tab.Friendlies;

        // Version label right-aligned
        var verSize = ImGui.CalcTextSize(_versionLabel);
        var verPos = new Vector2(rowStart.X + availX - verSize.X, rowStart.Y + (28f - verSize.Y) * 0.5f);
        draw.AddText(verPos, Theme.U32(Theme.WithAlpha(accent, 0.85f)), _versionLabel);

        Theme.DrawGradientDivider(accent);
    }

    private void DrawGeneralTab(Vector4 accent, ref bool changed)
    {
        Theme.BeginCard();
        {
            var enabled = _config.Enabled;
            if (Theme.ToggleSwitch("enabled", "Enable markers", ref enabled, accent))
            {
                _config.Enabled = enabled;
                changed = true;
            }

            var onlyInDuty = _config.OnlyInDuty;
            if (Theme.ToggleSwitch("only_duty", "Only in duty", ref onlyInDuty, accent))
            {
                _config.OnlyInDuty = onlyInDuty;
                changed = true;
            }

            var teamGlow = _config.ShowTeamGlow;
            if (Theme.ToggleSwitch("team_glow", "Team glow (teal ally / red enemy)", ref teamGlow, accent))
            {
                _config.ShowTeamGlow = teamGlow;
                changed = true;
            }

            var showOnSelf = _config.ShowOnSelf;
            if (Theme.ToggleSwitch("show_self", "Show on self", ref showOnSelf, accent))
            {
                _config.ShowOnSelf = showOnSelf;
                changed = true;
            }
        }
        Theme.EndCard();

        ImGui.Dummy(new Vector2(0f, 2f));

        Theme.BeginCard();
        {
            const float gap = 10f;
            var totalW = ImGui.GetContentRegionAvail().X - 14f;
            var halfW = (totalW - gap) * 0.5f;
            var startX = ImGui.GetCursorPosX();
            var labelY = ImGui.GetCursorPosY();

            ImGui.TextColored(Theme.TextMuted, "Size");
            ImGui.SetCursorPos(new Vector2(startX + halfW + gap, labelY));
            ImGui.TextColored(Theme.TextMuted, "Height");

            ImGui.SetNextItemWidth(halfW);
            var iconSize = _config.IconSize;
            if (ImGui.SliderFloat("##icon_size", ref iconSize, 24f, 120f, "%.0f px"))
            {
                _config.IconSize = iconSize;
                changed = true;
            }

            ImGui.SameLine(0f, gap);
            ImGui.SetNextItemWidth(halfW);
            var heightOffset = _config.HeightOffset;
            if (ImGui.SliderFloat("##height_offset", ref heightOffset, -0.5f, 1.5f, "%.2f"))
            {
                _config.HeightOffset = heightOffset;
                changed = true;
            }

            ImGui.Dummy(new Vector2(0f, 2f));
            DrawAccentAndStatusRow(totalW, ref changed);
        }
        Theme.EndCard();
    }

    private void DrawAccentAndStatusRow(float totalWidth, ref bool changed)
    {
        var draw = ImGui.GetWindowDrawList();
        const float dotRadius = 7f;
        const float dotSpacing = 20f;
        var origin = ImGui.GetCursorScreenPos();

        for (var i = 0; i < Theme.Accents.Length; i++)
        {
            var center = new Vector2(origin.X + dotRadius + i * dotSpacing, origin.Y + dotRadius + 2f);
            ImGui.SetCursorScreenPos(center - new Vector2(dotRadius, dotRadius));
            ImGui.PushID(1000 + i);
            if (ImGui.InvisibleButton("##accent", new Vector2(dotRadius * 2f, dotRadius * 2f)))
            {
                _config.AccentIndex = i;
                changed = true;
            }
            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();

            draw.AddCircleFilled(center, dotRadius, Theme.U32(Theme.Accents[i]), 20);
            if (i == _config.AccentIndex)
                draw.AddCircle(center, dotRadius + 2.2f, Theme.U32(Theme.TextPrimary), 20, 1.5f);
            else if (hovered)
                draw.AddCircle(center, dotRadius + 1.8f, Theme.U32(Theme.WithAlpha(Theme.TextPrimary, 0.5f)), 20, 1.2f);
        }

        var status = $"Visible: {_overlay.LastRenderedCount}";
        var statusSize = ImGui.CalcTextSize(status);
        var statusPos = new Vector2(origin.X + totalWidth - statusSize.X, origin.Y + (dotRadius * 2f + 4f - statusSize.Y) * 0.5f);
        draw.AddText(statusPos, Theme.U32(Theme.TextMuted), status);

        ImGui.SetCursorScreenPos(new Vector2(origin.X, origin.Y + dotRadius * 2f + 4f));
    }

    private void DrawJobsTab(
        string id,
        string toggleLabel,
        ref bool sectionEnabled,
        HashSet<uint> targetJobs,
        Vector4 accent,
        ref bool changed)
    {
        Theme.BeginCard();
        {
            var rowStartY = ImGui.GetCursorPosY();
            var rightEdge = ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - 14f;
            var btnSize = new Vector2(28f, 26f);
            const float gap = 6f;

            ImGui.SetCursorPosY(rowStartY + 3f);
            if (Theme.ToggleSwitch($"enable_{id}", toggleLabel, ref sectionEnabled, accent))
                changed = true;

            ImGui.SameLine();
            ImGui.SetCursorPos(new Vector2(rightEdge - btnSize.X * 2f - gap, rowStartY));
            if (Theme.IconButton($"all_{id}", FontAwesomeIcon.CheckDouble, "Select All", btnSize, accent, primary: true))
            {
                foreach (var job in PvpJobs.All)
                    targetJobs.Add(job.Id);
                changed = true;
            }

            ImGui.SameLine(0f, gap);
            ImGui.SetCursorPosY(rowStartY);
            if (Theme.IconButton($"clear_{id}", FontAwesomeIcon.TrashAlt, "Clear", btnSize, accent, primary: false))
            {
                targetJobs.Clear();
                changed = true;
            }
        }
        Theme.EndCard();

        ImGui.Dummy(new Vector2(0f, 2f));

        Theme.BeginCard();
        {
            var draw = ImGui.GetWindowDrawList();
            const float tileSize = 34f;
            const float iconPad = 3.5f;
            const float tileGap = 5f;

            for (var r = 0; r < JobRows.Length; r++)
            {
                if (r > 0)
                    ImGui.Dummy(new Vector2(0f, 3f));

                var rowRoles = JobRows[r];
                var rowStartX = ImGui.GetCursorPosX();
                var labelY = ImGui.GetCursorPosY();

                // Draw aligned role labels above each group in this row
                var groupOffsetX = 0f;
                for (var g = 0; g < rowRoles.Length; g++)
                {
                    if (g > 0)
                        groupOffsetX += 14f;

                    ImGui.SetCursorPos(new Vector2(rowStartX + groupOffsetX, labelY));
                    ImGui.TextColored(Theme.TextMuted, GetRoleLabel(rowRoles[g]));

                    var count = PvpJobs.All.Count(j => j.Role == rowRoles[g]);
                    groupOffsetX += count * tileSize + Math.Max(0, count - 1) * tileGap;
                }

                ImGui.SetCursorPos(new Vector2(rowStartX, labelY + ImGui.GetTextLineHeight() + 3f));
                var firstInRow = true;

                for (var g = 0; g < rowRoles.Length; g++)
                {
                    if (g > 0)
                    {
                        // Subtle vertical divider between role groups on the same row
                        ImGui.SameLine(0f, 7f);
                        var divPos = ImGui.GetCursorScreenPos();
                        draw.AddLine(
                            new Vector2(divPos.X, divPos.Y + 4f),
                            new Vector2(divPos.X, divPos.Y + tileSize - 4f),
                            Theme.U32(Theme.Border),
                            1.5f);
                        ImGui.Dummy(new Vector2(2f, tileSize));
                        firstInRow = false;
                    }

                    var role = rowRoles[g];
                    foreach (var job in PvpJobs.All)
                    {
                        if (job.Role != role)
                            continue;

                        if (!firstInRow)
                            ImGui.SameLine(0f, tileGap);
                        firstInRow = false;

                        var isSelected = targetJobs.Contains(job.Id);
                        var wrap = _textureProvider.GetFromGameIcon(new GameIconLookup(job.IconId, hiRes: true)).GetWrapOrDefault();
                        var tilePos = ImGui.GetCursorScreenPos();
                        var tileEnd = tilePos + new Vector2(tileSize, tileSize);

                        ImGui.PushID($"{id}_{job.Id}");
                        var clicked = ImGui.InvisibleButton("##job", new Vector2(tileSize, tileSize));
                        var hovered = ImGui.IsItemHovered();
                        ImGui.PopID();

                        var bg = isSelected
                            ? Theme.WithAlpha(accent, hovered ? 0.36f : 0.24f)
                            : hovered
                                ? new Vector4(0.20f, 0.20f, 0.25f, 1f)
                                : new Vector4(0.13f, 0.13f, 0.16f, 1f);
                        var border = isSelected
                            ? Theme.WithAlpha(accent, 0.85f)
                            : hovered
                                ? new Vector4(0.35f, 0.35f, 0.42f, 1f)
                                : new Vector4(0.22f, 0.22f, 0.27f, 1f);
                        var tint = isSelected
                            ? 0xFFFFFFFF
                            : Theme.U32(new Vector4(0.45f, 0.45f, 0.50f, hovered ? 0.85f : 0.60f));

                        draw.AddRectFilled(tilePos, tileEnd, Theme.U32(bg), 7f);
                        draw.AddRect(tilePos, tileEnd, Theme.U32(border), 7f, ImDrawFlags.None, 1f);

                        if (wrap != null)
                        {
                            draw.AddImage(
                                wrap.Handle,
                                tilePos + new Vector2(iconPad, iconPad),
                                tileEnd - new Vector2(iconPad, iconPad),
                                Vector2.Zero,
                                Vector2.One,
                                tint);
                        }

                        if (clicked)
                        {
                            if (isSelected)
                                targetJobs.Remove(job.Id);
                            else
                                targetJobs.Add(job.Id);
                            changed = true;
                        }

                        if (hovered)
                            ImGui.SetTooltip(job.Abbr);
                    }
                }
            }
        }
        Theme.EndCard();
    }

    private static string GetRoleLabel(JobRole role) => role switch
    {
        JobRole.Tank => "Tank",
        JobRole.Healer => "Healer",
        JobRole.Melee => "Melee",
        JobRole.PhysRanged => "Phys Ranged",
        JobRole.MagicRanged => "Magic Ranged",
        _ => string.Empty,
    };
}
