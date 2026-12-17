using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace RotomMark.UI;

public static class Theme
{
    public static readonly Vector4 BgWindow = new(0.075f, 0.075f, 0.090f, 0.98f);
    public static readonly Vector4 BgSidebar = new(0.055f, 0.055f, 0.068f, 1.00f);
    public static readonly Vector4 BgCard = new(0.105f, 0.105f, 0.125f, 1.00f);
    public static readonly Vector4 BgInput = new(0.135f, 0.135f, 0.160f, 1.00f);
    public static readonly Vector4 Border = new(0.185f, 0.185f, 0.220f, 1.00f);
    public static readonly Vector4 TextPrimary = new(0.94f, 0.94f, 0.96f, 1.00f);
    public static readonly Vector4 TextMuted = new(0.60f, 0.62f, 0.68f, 1.00f);

    // 6 accent presets matching Artisan's sidebar palette (default: Rotom coral-orange)
    public static readonly Vector4[] Accents =
    [
        new(0.91f, 0.37f, 0.29f, 1.00f), // Coral / Rotom Orange
        new(0.24f, 0.63f, 0.96f, 1.00f), // Sky Blue
        new(0.22f, 0.78f, 0.50f, 1.00f), // Emerald
        new(0.60f, 0.45f, 0.95f, 1.00f), // Violet
        new(0.95f, 0.74f, 0.22f, 1.00f), // Amber
        new(0.94f, 0.35f, 0.64f, 1.00f), // Pink
    ];

    public static Vector4 GetAccent(int index) =>
        Accents[Math.Clamp(index, 0, Accents.Length - 1)];

    public static Vector4 WithAlpha(Vector4 col, float alpha) =>
        new(col.X, col.Y, col.Z, alpha);

    public static uint U32(Vector4 col) =>
        ImGui.ColorConvertFloat4ToU32(col);

    public static void DrawGradientDivider(Vector4 accent)
    {
        var draw = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var end = new Vector2(start.X + width, start.Y + 1.5f);

        var colLeft = U32(WithAlpha(accent, 0.85f));
        var colRight = U32(WithAlpha(accent, 0.05f));
        draw.AddRectFilledMultiColor(start, end, colLeft, colRight, colRight, colLeft);
        ImGui.Dummy(new Vector2(width, 8f));
    }

    public static void DrawPillBadge(string text, Vector4 bgColor, Vector4 textColor)
    {
        var draw = ImGui.GetWindowDrawList();
        var textSize = ImGui.CalcTextSize(text);
        var pad = new Vector2(8f, 2f);
        var size = textSize + pad * 2f;
        var pos = ImGui.GetCursorScreenPos();

        draw.AddRectFilled(pos, pos + size, U32(bgColor), size.Y * 0.5f);
        draw.AddText(pos + pad, U32(textColor), text);
        ImGui.Dummy(size);
    }

    public static bool ToggleSwitch(string id, string label, ref bool value, Vector4 accent)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        const float height = 20f;
        const float width = 36f;
        var radius = height * 0.5f;

        ImGui.PushID(id);
        var clicked = ImGui.InvisibleButton("##toggle", new Vector2(width, height));
        if (clicked)
            value = !value;
        var hovered = ImGui.IsItemHovered();
        ImGui.PopID();

        var trackColor = value
            ? (hovered ? accent * new Vector4(1.08f, 1.08f, 1.08f, 1f) : accent)
            : (hovered ? new Vector4(0.28f, 0.28f, 0.33f, 1f) : new Vector4(0.22f, 0.22f, 0.26f, 1f));

        draw.AddRectFilled(pos, pos + new Vector2(width, height), U32(trackColor), radius);

        var knobX = value ? pos.X + width - radius : pos.X + radius;
        var knobCenter = new Vector2(knobX, pos.Y + radius);
        draw.AddCircleFilled(knobCenter, radius - 2.5f, U32(new Vector4(0.97f, 0.97f, 0.99f, 1f)), 20);

        ImGui.SameLine(0f, 10f);
        var textY = ImGui.GetCursorPosY() + (height - ImGui.GetTextLineHeight()) * 0.5f;
        ImGui.SetCursorPosY(textY);
        ImGui.TextUnformatted(label);

        return clicked;
    }

    private static readonly Stack<Vector2> CardStarts = new();

    public static void BeginCard()
    {
        var draw = ImGui.GetWindowDrawList();
        draw.ChannelsSplit(2);
        draw.ChannelsSetCurrent(1);

        var start = ImGui.GetCursorScreenPos();
        CardStarts.Push(start);

        ImGui.BeginGroup();
        ImGui.Dummy(new Vector2(0f, 10f));
        ImGui.Indent(14f);
    }

    public static void EndCard()
    {
        ImGui.Unindent(14f);
        ImGui.Dummy(new Vector2(0f, 10f));
        ImGui.EndGroup();

        var start = CardStarts.Pop();
        var availWidth = ImGui.GetContentRegionAvail().X;
        var endY = ImGui.GetItemRectMax().Y;
        var rectMin = start;
        var rectMax = new Vector2(start.X + availWidth, endY);

        var draw = ImGui.GetWindowDrawList();
        draw.ChannelsSetCurrent(0);
        draw.AddRectFilled(rectMin, rectMax, U32(BgCard), 8f);
        draw.AddRect(rectMin, rectMax, U32(Border), 8f, ImDrawFlags.None, 1f);
        draw.ChannelsMerge();
    }

    public static bool IconButton(string id, FontAwesomeIcon icon, string tooltip, Vector2 size, Vector4 accent, bool primary = false)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();

        ImGui.PushID(id);
        var clicked = ImGui.InvisibleButton("##iconbtn", size);
        var hovered = ImGui.IsItemHovered();
        var active = ImGui.IsItemActive();
        ImGui.PopID();

        Vector4 fill;
        Vector4 border;
        Vector4 iconCol;

        if (primary)
        {
            var alpha = active ? 0.34f : hovered ? 0.26f : 0.17f;
            fill = WithAlpha(accent, alpha);
            border = WithAlpha(accent, hovered ? 0.90f : 0.65f);
            iconCol = new Vector4(
                MathF.Min(1f, accent.X + 0.10f),
                MathF.Min(1f, accent.Y + 0.10f),
                MathF.Min(1f, accent.Z + 0.10f),
                1f);
        }
        else
        {
            fill = active
                ? new Vector4(0.22f, 0.22f, 0.26f, 1f)
                : hovered
                    ? new Vector4(0.18f, 0.18f, 0.22f, 1f)
                    : new Vector4(0.14f, 0.14f, 0.17f, 1f);
            border = hovered
                ? new Vector4(0.34f, 0.34f, 0.40f, 1f)
                : new Vector4(0.24f, 0.24f, 0.29f, 1f);
            iconCol = TextPrimary;
        }

        draw.AddRectFilled(pos, pos + size, U32(fill), 7f);
        draw.AddRect(pos, pos + size, U32(border), 7f, ImDrawFlags.None, 1f);

        var glyph = icon.ToIconString();
        ImGui.PushFont(UiBuilder.IconFont);
        var textSize = ImGui.CalcTextSize(glyph);
        var textPos = new Vector2(
            pos.X + (size.X - textSize.X) * 0.5f,
            pos.Y + (size.Y - textSize.Y) * 0.5f);
        draw.AddText(textPos, U32(iconCol), glyph);
        ImGui.PopFont();

        if (hovered && !string.IsNullOrEmpty(tooltip))
            ImGui.SetTooltip(tooltip);

        return clicked;
    }

    public static bool ActionButton(string id, string label, Vector2 size, Vector4 accent, bool primary = false)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();

        ImGui.PushID(id);
        var clicked = ImGui.InvisibleButton("##btn", size);
        var hovered = ImGui.IsItemHovered();
        var active = ImGui.IsItemActive();
        ImGui.PopID();

        Vector4 fill;
        Vector4 border;
        Vector4 textCol;

        if (primary)
        {
            var alpha = active ? 0.34f : hovered ? 0.26f : 0.17f;
            fill = WithAlpha(accent, alpha);
            border = WithAlpha(accent, hovered ? 0.90f : 0.65f);
            textCol = new Vector4(
                MathF.Min(1f, accent.X + 0.10f),
                MathF.Min(1f, accent.Y + 0.10f),
                MathF.Min(1f, accent.Z + 0.10f),
                1f);
        }
        else
        {
            fill = active
                ? new Vector4(0.22f, 0.22f, 0.26f, 1f)
                : hovered
                    ? new Vector4(0.18f, 0.18f, 0.22f, 1f)
                    : new Vector4(0.14f, 0.14f, 0.17f, 1f);
            border = hovered
                ? new Vector4(0.34f, 0.34f, 0.40f, 1f)
                : new Vector4(0.24f, 0.24f, 0.29f, 1f);
            textCol = TextPrimary;
        }

        draw.AddRectFilled(pos, pos + size, U32(fill), 7f);
        draw.AddRect(pos, pos + size, U32(border), 7f, ImDrawFlags.None, 1f);

        var textSize = ImGui.CalcTextSize(label);
        var textPos = new Vector2(
            pos.X + (size.X - textSize.X) * 0.5f,
            pos.Y + (size.Y - textSize.Y) * 0.5f);
        draw.AddText(textPos, U32(textCol), label);

        return clicked;
    }

    public static bool TopNavButton(string id, FontAwesomeIcon icon, string? badge, string tooltip, bool selected, Vector4 accent)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        const float height = 28f;
        const float padX = 9f;

        var glyph = icon.ToIconString();
        ImGui.PushFont(UiBuilder.IconFont);
        var iconSize = ImGui.CalcTextSize(glyph);
        ImGui.PopFont();

        var badgeSize = string.IsNullOrEmpty(badge) ? Vector2.Zero : ImGui.CalcTextSize(badge);
        var gap = string.IsNullOrEmpty(badge) ? 0f : 5f;
        var width = padX * 2f + iconSize.X + gap + badgeSize.X;
        var size = new Vector2(width, height);

        ImGui.PushID(id);
        var clicked = ImGui.InvisibleButton("##topnav", size);
        var hovered = ImGui.IsItemHovered();
        ImGui.PopID();

        if (selected)
        {
            draw.AddRectFilled(pos, pos + size, U32(WithAlpha(accent, 0.22f)), 7f);
            draw.AddRect(pos, pos + size, U32(WithAlpha(accent, 0.70f)), 7f, ImDrawFlags.None, 1f);
        }
        else if (hovered)
        {
            draw.AddRectFilled(pos, pos + size, U32(new Vector4(1f, 1f, 1f, 0.08f)), 7f);
        }

        var fg = selected ? TextPrimary : TextMuted;
        var iconPos = new Vector2(pos.X + padX, pos.Y + (height - iconSize.Y) * 0.5f);
        ImGui.PushFont(UiBuilder.IconFont);
        draw.AddText(iconPos, U32(selected ? accent : fg), glyph);
        ImGui.PopFont();

        if (!string.IsNullOrEmpty(badge))
        {
            var badgePos = new Vector2(iconPos.X + iconSize.X + gap, pos.Y + (height - badgeSize.Y) * 0.5f);
            draw.AddText(badgePos, U32(fg), badge);
        }

        if (hovered && !string.IsNullOrEmpty(tooltip))
            ImGui.SetTooltip(tooltip);

        return clicked;
    }

    public static bool SidebarButton(string id, string label, bool selected, Vector4 accent)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        const float height = 34f;
        var size = new Vector2(width, height);

        ImGui.PushID(id);
        var clicked = ImGui.InvisibleButton("##nav", size);
        var hovered = ImGui.IsItemHovered();
        ImGui.PopID();

        if (selected)
        {
            draw.AddRectFilled(pos, pos + size, U32(WithAlpha(accent, 0.22f)), 6f);
            draw.AddRectFilled(
                new Vector2(pos.X, pos.Y + 5f),
                new Vector2(pos.X + 3.5f, pos.Y + height - 5f),
                U32(accent),
                2f);
        }
        else if (hovered)
        {
            draw.AddRectFilled(pos, pos + size, U32(new Vector4(1f, 1f, 1f, 0.06f)), 6f);
        }

        var textColor = selected ? TextPrimary : TextMuted;
        var textPos = new Vector2(pos.X + 14f, pos.Y + (height - ImGui.GetTextLineHeight()) * 0.5f);
        draw.AddText(textPos, U32(textColor), label);

        return clicked;
    }

    /// <summary>
    /// Draws a soft rounded-square glow/shadow behind a job icon (matching FFXIV's rounded-square job icon shape).
    /// </summary>
    public static void DrawRoundedIconGlow(
        ImDrawListPtr drawList,
        Vector2 topLeft,
        Vector2 bottomRight,
        Vector3 color,
        float opacity)
    {
        var iconSize = bottomRight.X - topLeft.X;
        var baseRounding = iconSize * 0.20f;

        // Soft layered outer shadow/glow
        for (var i = 3; i >= 1; i--)
        {
            var pad = i * 3.2f;
            var alpha = (0.14f + (4 - i) * 0.09f) * opacity;
            var col = U32(new Vector4(color.X, color.Y, color.Z, alpha));
            drawList.AddRectFilled(
                topLeft - new Vector2(pad, pad),
                bottomRight + new Vector2(pad, pad),
                col,
                baseRounding + pad * 0.65f);
        }

        // Crisp subtle rim right around the icon edge
        var rimCol = U32(new Vector4(color.X, color.Y, color.Z, 0.85f * opacity));
        drawList.AddRect(
            topLeft - new Vector2(1.5f, 1.5f),
            bottomRight + new Vector2(1.5f, 1.5f),
            rimCol,
            baseRounding + 1.5f,
            ImDrawFlags.None,
            2.0f);
    }
}
