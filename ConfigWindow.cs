using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;

namespace IAmAway;

public sealed class ConfigWindow : Window
{
    private static readonly Vector4 Orange = Rgb(0xFF8A1F);
    private static readonly Vector4 Bright = Rgb(0xFFA64D);
    private static readonly Vector4 Deep = Rgb(0xB85A0A);
    private static readonly Vector4 Back = Rgb(0x1C1612);
    private static readonly Vector4 Field = Rgb(0x32261D);
    private static readonly Vector4 Hover = Rgb(0x49331F);
    private static readonly Vector4 Cream = Rgb(0xFFF1E3);
    private static readonly Vector4 Muted = Rgb(0xB59C86);

    private static readonly (ImGuiCol, Vector4)[] Colors =
    {
        (ImGuiCol.WindowBg, Back), (ImGuiCol.TitleBg, Field), (ImGuiCol.TitleBgActive, Deep),
        (ImGuiCol.TitleBgCollapsed, Field), (ImGuiCol.Border, Deep), (ImGuiCol.Separator, Hover),
        (ImGuiCol.Text, Cream), (ImGuiCol.FrameBg, Field), (ImGuiCol.FrameBgHovered, Hover),
        (ImGuiCol.FrameBgActive, Hover), (ImGuiCol.Button, Hover), (ImGuiCol.ButtonHovered, Deep),
        (ImGuiCol.ButtonActive, Orange), (ImGuiCol.CheckMark, Orange), (ImGuiCol.SliderGrab, Orange),
        (ImGuiCol.SliderGrabActive, Bright), (ImGuiCol.ResizeGrip, Deep),
        (ImGuiCol.ResizeGripHovered, Orange), (ImGuiCol.ResizeGripActive, Bright),
    };

    private readonly Plugin plugin;

    public ConfigWindow(Plugin plugin) : base("I Am Away###IAmAwayConfig")
    {
        this.plugin = plugin;
        Size = new Vector2(500, 500);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(440, 360),
            MaximumSize = new Vector2(900, 1000),
        };
    }

    private static Vector4 Rgb(uint c) =>
        new((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, 1f);

    private static float S(float v) => v * ImGuiHelpers.GlobalScale;

    public override void PreDraw()
    {
        foreach (var (slot, color) in Colors)
            ImGui.PushStyleColor(slot, color);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, S(10));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, S(7));
        ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding, S(7));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(S(16), S(14)));
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(S(9), S(5)));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(S(9), S(9)));
    }

    public override void PostDraw()
    {
        ImGui.PopStyleVar(6);
        ImGui.PopStyleColor(Colors.Length);
    }

    public override void Draw()
    {
        var c = plugin.Config;
        DrawBanner(c.Enabled);

        if (Toggle("Auto-reply", c.Enabled))
            plugin.SetEnabled(!c.Enabled);
        if (Toggle("Only while I'm Away from Keyboard", c.OnlyWhenAfk))
        {
            c.OnlyWhenAfk = !c.OnlyWhenAfk;
            plugin.Save();
        }
        if (Toggle("Pick a random message", c.RandomMessage))
        {
            c.RandomMessage = !c.RandomMessage;
            plugin.Save();
        }

        Heading("Wait before replying to the same person");
        var cooldown = c.CooldownMinutes;
        ImGui.SetNextItemWidth(-1);
        if (ImGui.SliderInt("##cooldown", ref cooldown, 1, 120, "%d min"))
        {
            c.CooldownMinutes = Math.Clamp(cooldown, 1, 1440);
            plugin.Save();
        }

        Heading("Messages");
        ImGui.TextColored(Muted, c.RandomMessage
            ? "One of these is picked at random."
            : "The selected message is sent.");

        for (var i = 0; i < c.Messages.Count; i++)
        {
            ImGui.PushID(i);
            if (ImGui.RadioButton("##pick", c.SelectedMessage == i))
            {
                c.SelectedMessage = i;
                plugin.Save();
            }

            ImGui.SameLine();
            var text = c.Messages[i];
            ImGui.SetNextItemWidth(-S(72));
            if (ImGui.InputText("##text", ref text, 400))
            {
                c.Messages[i] = text;
                plugin.Save();
            }

            ImGui.SameLine();
            var delete = ImGui.Button("Delete", new Vector2(-1, 0));
            ImGui.PopID();

            if (delete && c.Messages.Count > 1)
            {
                c.Messages.RemoveAt(i);
                if (c.SelectedMessage > i || c.SelectedMessage >= c.Messages.Count)
                    c.SelectedMessage--;
                plugin.Save();
                break;
            }
        }

        ImGui.PushStyleColor(ImGuiCol.Button, Orange);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, Bright);
        ImGui.PushStyleColor(ImGuiCol.Text, Back);
        if (ImGui.Button("Add message", new Vector2(-1, S(32))))
        {
            c.Messages.Add(string.Empty);
            plugin.Save();
        }
        ImGui.PopStyleColor(3);
    }

    private static void DrawBanner(bool on)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var size = new Vector2(ImGui.GetContentRegionAvail().X, S(62));
        var ink = ImGui.GetColorU32(on ? Back : Cream);

        draw.AddRectFilled(pos, pos + size, ImGui.GetColorU32(on ? Orange : Field), S(10));
        draw.AddCircleFilled(pos + new Vector2(S(24), size.Y / 2), S(7), ink);
        draw.AddText(pos + new Vector2(S(46), S(13)), ink, on ? "You're marked as away" : "Auto-reply is off");
        draw.AddText(pos + new Vector2(S(46), S(34)), ink,
            on ? "Incoming tells can get your message." : "Tells won't be answered.");
        ImGui.Dummy(size);
    }

    private static void Heading(string title)
    {
        ImGui.Spacing();
        ImGui.TextColored(Orange, title);
        ImGui.Separator();
    }

    private static bool Toggle(string label, bool on)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var height = ImGui.GetFrameHeight();
        var width = height * 1.8f;
        var radius = height / 2;

        var clicked = ImGui.InvisibleButton(label, new Vector2(width, height));
        var track = on ? (ImGui.IsItemHovered() ? Bright : Orange) : Hover;
        draw.AddRectFilled(pos, pos + new Vector2(width, height), ImGui.GetColorU32(track), radius);
        draw.AddCircleFilled(pos + new Vector2(on ? width - radius : radius, radius),
            radius - S(3), ImGui.GetColorU32(Cream));

        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        ImGui.Text(label);
        return clicked;
    }
}
