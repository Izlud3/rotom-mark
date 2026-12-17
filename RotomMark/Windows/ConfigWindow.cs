using System.Numerics;
using System.Reflection;
using Dalamud.Bindings.ImGui;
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

    private static readonly (string Label, JobRole Role)[] RoleGroups =
    [
        ("Tank", JobRole.Tank),
        ("Healer", JobRole.Healer),
        ("Melee", JobRole.Melee),
        ("Phys Ranged", JobRole.PhysRanged),
        ("Magic Ranged", JobRole.MagicRanged),
    ];

    private readonly Configuration _config;
    private readonly MarkerOverlay _overlay;
    private readonly ITextureProvider _textureProvider;
    private readonly ISharedImmediateTexture _logoTexture;
    private readonly string _versionLabel;

    private Tab _activeTab = Tab.General;

    public ConfigWindow(Configuration config, MarkerOverlay overlay, ITextureProvider textureProvider)
        : base("Rotom Mark###RotomMarkConfig")
    {
        _config = config;
        _overlay = overlay;
        _textureProvider = textureProvider;

        var assembly = Assembly.GetExecutingAssembly();
        _logoTexture = _textureProvider.GetFromManifestResource(assembly, "RotomMark.images.icon.png");

        var ver = assembly.GetName().Version;
        _versionLabel = ver != null ? $"v{ver.Major}.{ver.Minor}.{ver.Build}" : "v0.2.0";

        Size = new Vector2(620f, 455f);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(560f, 420f),
            MaximumSize = new Vector2(900f, 720f),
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
        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.16f, 0.16f, 0.20f, 1f));
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, Theme.WithAlpha(accent, 0.35f));
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, Theme.WithAlpha(accent, 0.55f));
        ImGui.PushStyleColor(ImGuiCol.Text, Theme.TextPrimary);

        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(12f, 12f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 10f);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 6f);
        ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding, 6f);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(8f, 8f));
    }

    public override void PostDraw()
    {
        ImGui.PopStyleVar(5);
        ImGui.PopStyleColor(13);
    }

    public override void Draw()
    {
        var accent = Theme.GetAccent(_config.AccentIndex);
        var changed = false;

        DrawSidebar(accent, ref changed);
        ImGui.SameLine(0f, 14f);
        DrawContent(accent, ref changed);

        if (changed)
            _config.Save();
    }

    private void DrawSidebar(Vector4 accent, ref bool changed)
    {
        ImGui.PushStyleColor(ImGuiCol.ChildBg, Theme.BgSidebar);
        ImGui.PushStyleColor(ImGuiCol.Border, Theme.Border);
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 8f);
        ImGui.PushStyleVar(ImGuiStyleVar.ChildBorderSize, 1f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(10f, 14f));

        if (ImGui.BeginChild("##Sidebar", new Vector2(168f, 0f), true, ImGuiWindowFlags.NoScrollbar))
        {
            var availX = ImGui.GetContentRegionAvail().X;

            // Rotom logo with soft radial glow
            const float logoSize = 68f;
            var logoPos = ImGui.GetCursorScreenPos();
            var logoOffsetX = (availX - logoSize) * 0.5f;
            var logoTopLeft = new Vector2(logoPos.X + logoOffsetX, logoPos.Y + 4f);
            var logoCenter = logoTopLeft + new Vector2(logoSize * 0.5f, logoSize * 0.5f);
            var draw = ImGui.GetWindowDrawList();

            for (var i = 4; i >= 1; i--)
            {
                var r = logoSize * (0.42f + i * 0.11f);
                var alpha = 0.045f * (5 - i);
                draw.AddCircleFilled(logoCenter, r, Theme.U32(Theme.WithAlpha(accent, alpha)), 32);
            }

            var wrap = _logoTexture.GetWrapOrDefault();
            if (wrap != null)
            {
                draw.AddImageRounded(
                    wrap.Handle,
                    logoTopLeft,
                    logoTopLeft + new Vector2(logoSize, logoSize),
                    Vector2.Zero,
                    Vector2.One,
                    0xFFFFFFFF,
                    12f);
            }

            ImGui.Dummy(new Vector2(availX, logoSize + 10f));

            // Title centered
            const string title = "Rotom Mark";
            var titleSize = ImGui.CalcTextSize(title);
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (availX - titleSize.X) * 0.5f);
            ImGui.TextUnformatted(title);

            // Version pill centered
            var badgeSize = ImGui.CalcTextSize(_versionLabel) + new Vector2(16f, 4f);
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (availX - badgeSize.X) * 0.5f);
            Theme.DrawPillBadge(_versionLabel, Theme.WithAlpha(accent, 0.22f), accent);

            ImGui.Dummy(new Vector2(0f, 6f));
            ImGui.Separator();
            ImGui.Dummy(new Vector2(0f, 4f));

            // Nav items
            if (Theme.SidebarButton("nav_general", "General", _activeTab == Tab.General, accent))
                _activeTab = Tab.General;

            if (Theme.SidebarButton("nav_enemies", $"Enemies  ({_config.EnemyJobs.Count})", _activeTab == Tab.Enemies, accent))
                _activeTab = Tab.Enemies;

            if (Theme.SidebarButton("nav_friendlies", $"Friendlies  ({_config.FriendlyJobs.Count})", _activeTab == Tab.Friendlies, accent))
                _activeTab = Tab.Friendlies;

            // Bottom accent dots
            const float dotRadius = 7f;
            const float dotSpacing = 20f;
            var totalDotsWidth = (Theme.Accents.Length - 1) * dotSpacing + dotRadius * 2f;
            var bottomY = ImGui.GetWindowHeight() - 32f;
            if (ImGui.GetCursorPosY() < bottomY)
                ImGui.SetCursorPosY(bottomY);

            var startX = ImGui.GetCursorScreenPos().X + (availX - totalDotsWidth) * 0.5f;
            var dotY = ImGui.GetCursorScreenPos().Y + dotRadius;

            for (var i = 0; i < Theme.Accents.Length; i++)
            {
                var center = new Vector2(startX + dotRadius + i * dotSpacing, dotY);
                var dotCol = Theme.Accents[i];

                ImGui.SetCursorScreenPos(center - new Vector2(dotRadius, dotRadius));
                ImGui.PushID(1000 + i);
                if (ImGui.InvisibleButton("##accent", new Vector2(dotRadius * 2f, dotRadius * 2f)))
                {
                    _config.AccentIndex = i;
                    changed = true;
                }
                var hovered = ImGui.IsItemHovered();
                ImGui.PopID();

                draw.AddCircleFilled(center, dotRadius, Theme.U32(dotCol), 20);
                if (i == _config.AccentIndex)
                {
                    draw.AddCircle(center, dotRadius + 2.5f, Theme.U32(Theme.TextPrimary), 20, 1.5f);
                }
                else if (hovered)
                {
                    draw.AddCircle(center, dotRadius + 2.0f, Theme.U32(Theme.WithAlpha(Theme.TextPrimary, 0.5f)), 20, 1.2f);
                }
            }
        }
        ImGui.EndChild();

        ImGui.PopStyleVar(3);
        ImGui.PopStyleColor(2);
    }

    private void DrawContent(Vector4 accent, ref bool changed)
    {
        if (ImGui.BeginChild("##Content", Vector2.Zero, false, ImGuiWindowFlags.None))
        {
            switch (_activeTab)
            {
                case Tab.General:
                    DrawGeneralTab(accent, ref changed);
                    break;
                case Tab.Enemies:
                    var showEnemies = _config.ShowOnEnemies;
                    DrawJobsTab(
                        "Enemies",
                        "Choose which jobs to highlight on enemy players in PvP.",
                        "Show markers on enemies",
                        ref showEnemies,
                        _config.EnemyJobs,
                        _config.FriendlyJobs,
                        "Copy from Friendlies",
                        accent,
                        ref changed);
                    _config.ShowOnEnemies = showEnemies;
                    break;
                case Tab.Friendlies:
                    var showFriendlies = _config.ShowOnFriendlies;
                    DrawJobsTab(
                        "Friendlies",
                        "Choose which jobs to highlight on allies and nearby friendly players.",
                        "Show markers on friendlies",
                        ref showFriendlies,
                        _config.FriendlyJobs,
                        _config.EnemyJobs,
                        "Copy from Enemies",
                        accent,
                        ref changed);
                    _config.ShowOnFriendlies = showFriendlies;
                    break;
            }
        }
        ImGui.EndChild();
    }

    private void DrawGeneralTab(Vector4 accent, ref bool changed)
    {
        DrawPageHeader("General", "Global display options, size, and ally/enemy indicator.", accent);

        Theme.BeginCard();
        {
            var enabled = _config.Enabled;
            if (Theme.ToggleSwitch("enabled", "Enable overhead markers", ref enabled, accent))
            {
                _config.Enabled = enabled;
                changed = true;
            }

            var teamGlow = _config.ShowTeamGlow;
            if (Theme.ToggleSwitch("team_glow", "Ally / enemy glow  (teal = ally, red = enemy)", ref teamGlow, accent))
            {
                _config.ShowTeamGlow = teamGlow;
                changed = true;
            }

            var hideDead = _config.HideDead;
            if (Theme.ToggleSwitch("hide_dead", "Hide dead players", ref hideDead, accent))
            {
                _config.HideDead = hideDead;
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

        ImGui.Dummy(new Vector2(0f, 4f));

        Theme.BeginCard();
        {
            var sliderWidth = ImGui.GetContentRegionAvail().X - 14f;
            ImGui.TextColored(Theme.TextMuted, "Icon Size");
            ImGui.SetNextItemWidth(sliderWidth);
            var iconSize = _config.IconSize;
            if (ImGui.SliderFloat("##icon_size", ref iconSize, 24f, 120f, "%.0f px"))
            {
                _config.IconSize = iconSize;
                changed = true;
            }

            ImGui.Dummy(new Vector2(0f, 2f));
            ImGui.TextColored(Theme.TextMuted, "Height Offset");
            ImGui.SetNextItemWidth(sliderWidth);
            var heightOffset = _config.HeightOffset;
            if (ImGui.SliderFloat("##height_offset", ref heightOffset, -0.5f, 1.5f, "%.2f yalms"))
            {
                _config.HeightOffset = heightOffset;
                changed = true;
            }
        }
        Theme.EndCard();

        ImGui.Dummy(new Vector2(0f, 4f));
        ImGui.TextColored(Theme.TextMuted, $"Visible markers: {_overlay.LastRenderedCount}");
    }

    private void DrawJobsTab(
        string title,
        string subtitle,
        string toggleLabel,
        ref bool sectionEnabled,
        HashSet<uint> targetJobs,
        HashSet<uint> otherJobs,
        string copyLabel,
        Vector4 accent,
        ref bool changed)
    {
        DrawPageHeader(title, subtitle, accent);

        Theme.BeginCard();
        {
            if (Theme.ToggleSwitch($"enable_{title}", toggleLabel, ref sectionEnabled, accent))
                changed = true;

            ImGui.Dummy(new Vector2(0f, 2f));

            if (ImGui.Button("Select All"))
            {
                foreach (var job in PvpJobs.All)
                    targetJobs.Add(job.Id);
                changed = true;
            }

            ImGui.SameLine();
            if (ImGui.Button("Clear"))
            {
                targetJobs.Clear();
                changed = true;
            }

            ImGui.SameLine();
            if (ImGui.Button(copyLabel))
            {
                targetJobs.Clear();
                foreach (var id in otherJobs)
                    targetJobs.Add(id);
                changed = true;
            }
        }
        Theme.EndCard();

        ImGui.Dummy(new Vector2(0f, 4f));

        Theme.BeginCard();
        {
            var iconBtnSize = new Vector2(32f, 32f);

            foreach (var (label, role) in RoleGroups)
            {
                ImGui.TextColored(Theme.TextMuted, label);
                var first = true;
                foreach (var job in PvpJobs.All)
                {
                    if (job.Role != role)
                        continue;

                    if (!first)
                        ImGui.SameLine();
                    first = false;

                    var isSelected = targetJobs.Contains(job.Id);
                    var wrap = _textureProvider.GetFromGameIcon(new GameIconLookup(job.IconId, hiRes: true)).GetWrapOrDefault();

                    var bg = isSelected
                        ? Theme.WithAlpha(accent, 0.45f)
                        : new Vector4(0.14f, 0.14f, 0.17f, 0.70f);
                    var tint = isSelected
                        ? Vector4.One
                        : new Vector4(0.42f, 0.42f, 0.46f, 0.65f);

                    ImGui.PushID($"{title}_{job.Id}");
                    ImGui.PushStyleColor(ImGuiCol.Button, bg);
                    bool clicked;
                    if (wrap != null)
                    {
                        clicked = ImGui.ImageButton(wrap.Handle, iconBtnSize, Vector2.Zero, Vector2.One, 3, Vector4.Zero, tint);
                    }
                    else
                    {
                        clicked = ImGui.Button(job.Abbr, iconBtnSize);
                    }
                    ImGui.PopStyleColor();
                    ImGui.PopID();

                    if (clicked)
                    {
                        if (isSelected)
                            targetJobs.Remove(job.Id);
                        else
                            targetJobs.Add(job.Id);
                        changed = true;
                    }

                    if (ImGui.IsItemHovered())
                        ImGui.SetTooltip(job.Abbr);
                }
            }
        }
        Theme.EndCard();
    }

    private static void DrawPageHeader(string title, string subtitle, Vector4 accent)
    {
        ImGui.TextUnformatted(title);
        ImGui.TextColored(Theme.TextMuted, subtitle);
        Theme.DrawGradientDivider(accent);
    }
}
