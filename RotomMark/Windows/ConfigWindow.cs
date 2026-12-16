using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using RotomMark.Services;

namespace RotomMark.Windows;

public sealed class ConfigWindow : Window
{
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

    public ConfigWindow(Configuration config, MarkerOverlay overlay, ITextureProvider textureProvider)
        : base("Rotom Mark###RotomMarkConfig", ImGuiWindowFlags.AlwaysAutoResize)
    {
        _config = config;
        _overlay = overlay;
        _textureProvider = textureProvider;
    }

    public override void Draw()
    {
        var changed = false;

        var enabled = _config.Enabled;
        if (ImGui.Checkbox("Enable", ref enabled))
        {
            _config.Enabled = enabled;
            changed = true;
        }

        ImGui.SameLine();
        var hideDead = _config.HideDead;
        if (ImGui.Checkbox("Hide dead", ref hideDead))
        {
            _config.HideDead = hideDead;
            changed = true;
        }

        var showOnEnemies = _config.ShowOnEnemies;
        if (ImGui.Checkbox("Show on enemies", ref showOnEnemies))
        {
            _config.ShowOnEnemies = showOnEnemies;
            changed = true;
        }

        ImGui.SameLine();
        var showOnFriendlies = _config.ShowOnFriendlies;
        if (ImGui.Checkbox("Show on friendlies", ref showOnFriendlies))
        {
            _config.ShowOnFriendlies = showOnFriendlies;
            changed = true;
        }

        var showOnSelf = _config.ShowOnSelf;
        if (ImGui.Checkbox("Show on self", ref showOnSelf))
        {
            _config.ShowOnSelf = showOnSelf;
            changed = true;
        }

        ImGui.SetNextItemWidth(200f);
        var iconSize = _config.IconSize;
        if (ImGui.SliderFloat("Icon size", ref iconSize, 24f, 120f, "%.0f px"))
        {
            _config.IconSize = iconSize;
            changed = true;
        }

        ImGui.SetNextItemWidth(200f);
        var heightOffset = _config.HeightOffset;
        if (ImGui.SliderFloat("Height offset", ref heightOffset, -0.5f, 1.5f, "%.2f"))
        {
            _config.HeightOffset = heightOffset;
            changed = true;
        }

        ImGui.Separator();
        ImGui.TextUnformatted($"Jobs to mark ({_config.EnabledJobs.Count})");
        ImGui.SameLine();
        if (ImGui.SmallButton("All"))
        {
            foreach (var job in PvpJobs.All)
                _config.EnabledJobs.Add(job.Id);
            changed = true;
        }

        ImGui.SameLine();
        if (ImGui.SmallButton("None"))
        {
            _config.EnabledJobs.Clear();
            changed = true;
        }

        var iconBtnSize = new Vector2(30, 30);
        foreach (var (label, role) in RoleGroups)
        {
            ImGui.TextDisabled(label);
            var first = true;
            foreach (var job in PvpJobs.All)
            {
                if (job.Role != role)
                    continue;

                if (!first)
                    ImGui.SameLine();
                first = false;

                var isSelected = _config.EnabledJobs.Contains(job.Id);
                var wrap = _textureProvider.GetFromGameIcon(new GameIconLookup(job.IconId, hiRes: true)).GetWrapOrDefault();

                var bg = isSelected
                    ? new Vector4(0.25f, 0.50f, 0.85f, 0.65f)
                    : new Vector4(0.15f, 0.15f, 0.15f, 0.35f);
                var tint = isSelected
                    ? Vector4.One
                    : new Vector4(0.45f, 0.45f, 0.45f, 0.65f);

                ImGui.PushID((int)job.Id);
                ImGui.PushStyleColor(ImGuiCol.Button, bg);
                bool clicked;
                if (wrap != null)
                {
                    clicked = ImGui.ImageButton(wrap.Handle, iconBtnSize, Vector2.Zero, Vector2.One, 2, Vector4.Zero, tint);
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
                        _config.EnabledJobs.Remove(job.Id);
                    else
                        _config.EnabledJobs.Add(job.Id);
                    changed = true;
                }

                if (ImGui.IsItemHovered())
                    ImGui.SetTooltip(job.Abbr);
            }
        }

        if (changed)
            _config.Save();

        ImGui.Separator();
        ImGui.TextDisabled($"Visible markers: {_overlay.LastRenderedCount}");
    }
}
