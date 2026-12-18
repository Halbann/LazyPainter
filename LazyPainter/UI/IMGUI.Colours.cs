using KSPShaderTools;
using System;
using UnityEngine;

namespace LazyPainter.UI;

public partial class IMGUI
{
    // HSV or RGB.
    public enum ColourMode
    {
        HSV = 0,
        RGB = 1,
        Hex = 2,
    }

    public static readonly Setting<ColourMode> colourMode = ColourMode.HSV;
    private readonly string[] colourModes = ["HSV", "RGB", "Hex"];

    // Hex field preset lookup.
    private string hexLookupLast = default;
    private RecoloringDataPreset hexLookupMatch = default;
    private bool hexLookupMatched = false;

    private void MainSection()
    {
        CountPainted();
        GUIEnabled.Push(lp.selection.Count > 0);
        PaintButtons();

        GUIEnabled.Push(paintedCount > 0);
        GUILayout.BeginVertical(boxStyle);
        ColourSlots();

        bool update = false;
        ModalColour editingColour = Palette.EditingColour;

        ColourModes();
        ColourSliders(ref editingColour, ref update);
        Divider();
        MaterialSliders(ref editingColour, ref update);
        GUILayout.EndVertical();
        GUIEnabled.Pop();

        showPresetColours.value = GUILayout.Toggle(showPresetColours, "Colour Presets", buttonStyle);
        if (showPresetColours)
            PresetSection(ref update, ref editingColour);

        Palette.EditingColour = editingColour;

        if (update)
        {
            UpdateColourBoxes();
            lp.ApplyRecolouring();
        }

        GUIEnabled.Pop();
    }

    private void PaintButtons()
    {
        GUILayout.BeginHorizontal();

        bool allPainted = lp.selection.Count > 0 && paintedCount == lp.selection.Count;

        if (GUILayout.Button(allPainted ? cycleMasksContent : paintContent))
            lp.EnableRecolouring(true);

        GUIEnabled.Push(paintedCount > 0);

        if (GUILayout.Button(clearContent))
            lp.EnableRecolouring(false);

        GUIEnabled.Pop();

        GUILayout.EndHorizontal();
    }

    private void ColourSlots()
    {
        int oldSlot = Palette.editingSlot;
        ChangeCheck.Begin();
        Palette.editingSlot.value = GUILayout.SelectionGrid(Palette.editingSlot, colourSlotContents, Palette.SlotCount, GUILayout.Height(50));
        bool clicked = ChangeCheck.End();
        Rect grid = GUILayoutUtility.GetLastRect();

        if (clicked && Palette.editingSlot != 0)
            ClickColourSlot(oldSlot);

        if (Event.current.type == EventType.Repaint)
            DrawColourSlots(grid);
    }

    private void DrawColourSlots(Rect grid)
    {
        GUIStyle style = GUI.skin.button;
        float spacing = Mathf.Max(style.margin.left, style.margin.right);
        float width = (grid.width - (spacing * (Palette.SlotCount - 1))) / Palette.SlotCount;

        for (int i = 0; i < Palette.SlotCount; i++)
        {
            Rect cell = new (grid.x + (i * (width + spacing)), grid.y, width, grid.height);
            GUI.DrawTexture(Inset(cell, colourSlotInset), colourTextures[i], ScaleMode.StretchToFill, true);
        }
    }

    private void ClickColourSlot(int oldSlot)
    {
        bool[] enabled = Palette.slotEnabled.value;
        int slot = Palette.editingSlot;

        if (Input.GetMouseButtonUp(1))
        {
            enabled[slot] = !enabled[slot];
            Palette.editingSlot.value = slot == oldSlot ? 0 : oldSlot;
        }
        else
            enabled[slot] = true;

        UpdateColourBoxes();
        lp.ApplyRecolouring();
    }

    private void ColourModes()
    {
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        colourMode.value = (ColourMode)GUILayout.SelectionGrid((int)colourMode.value, colourModes, colourModes.Length);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(10);
    }

    private void ColourSliders(ref ModalColour editingColour, ref bool update)
    {
        float scalar = display255 ? 255 : 1;

        switch (colourMode.value)
        {
            case ColourMode.HSV:
                HSV hsv = editingColour.HSV;
                SliderSetting("Hue", ref hsv.hue, 0, 1f, ref update, scalar);
                SliderSetting("Saturation", ref hsv.saturation, 0, 1f, ref update, scalar);
                SliderSetting("Value", ref hsv.value, 0, 1f, ref update, scalar);
                if (update) editingColour.HSV = hsv;
                break;
            case ColourMode.RGB:
                Color colour = editingColour.Colour;
                SliderSetting("Red", ref colour.r, 0, 1f, ref update, scalar);
                SliderSetting("Green", ref colour.g, 0, 1f, ref update, scalar);
                SliderSetting("Blue", ref colour.b, 0, 1f, ref update, scalar);
                if (update) editingColour.Colour = colour;
                break;
            case ColourMode.Hex:
                GUILayout.BeginVertical(hexBlockStyle, GUILayout.Height(hexBlockHeight));
                GUILayout.FlexibleSpace();
                HexInput(ref editingColour, ref update);
                GUILayout.FlexibleSpace();
                GUILayout.EndVertical();
                break;
        }
    }

    private void MaterialSliders(ref ModalColour editingColour, ref bool update)
    {
        float scalar = display255 ? 255 : 1;
        SliderSetting("Specular", ref editingColour.specular, 0, 1f, ref update, scalar);
        SliderSetting("Metallic", ref editingColour.metallic, 0, 1f, ref update, scalar);
        SliderSetting("Detail", ref editingColour.detail, 0, 5f, ref update, display255 ? 100 : 1);
    }

    private void Divider()
    {
        GUILayout.Space(dividerSpacing);
        Rect line = GUILayoutUtility.GetRect(1, 1, GUILayout.ExpandWidth(true));

        if (Event.current.type == EventType.Repaint)
            DrawRect(Inset(line, dividerInset, 0), dividerColour);

        GUILayout.Space(dividerSpacing);
    }

    private void SliderSetting(string name, ref float setting, float min, float max, ref bool update, float scalar = 1)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Space(3);
        GUILayout.Label(name, GUILayout.Width(70));

        // Slider
        update |= EditSlider(ref setting, min, max);

        // Box
        update |= EditNumberBox(ref setting, scalar);

        GUILayout.Space(3);
        GUILayout.EndHorizontal();
    }

    private static bool EditSlider(ref float value, float min, float max)
    {
        ChangeCheck.Begin();
        float slid = GUILayout.HorizontalSlider(value, min, max);

        if (!ChangeCheck.End())
            return false;

        value = (float)Math.Round(slid, 3);

        return true;
    }

    private static bool EditNumberBox(ref float value, float scalar)
    {
        ChangeCheck.Begin();
        string text = GUILayout.TextField((value * scalar).ToString(scalar > 1 ? "N0" : "N2"), textBoxStyle, GUILayout.Width(windowWidth / 8));

        if (!ChangeCheck.End())
            return false;

        if (float.TryParse(text, out float result))
            value = (float)Math.Round(result / scalar, 3);
        else if (text == "")
            value = 0;

        return true;
    }

    #region Hex

    private void HexInput(ref ModalColour editingColour, ref bool update)
    {
        string oldHex = editingColour.Hex;

        if (oldHex != hexLookupLast)
            FindHexMatch(oldHex, editingColour.hexValid);

        bool applyMatch = HexInfo();
        if (applyMatch)
        {
            lp.EnableRecolouring(true, false);
            editingColour = hexLookupMatch.getRecoloringData();
            update = true;
        }

        string hex = applyMatch ? "#" + ColorUtility.ToHtmlStringRGB(hexLookupMatch.color) : oldHex;
        hex = HexField(hex, editingColour.hexValid, moveCursorToEnd: applyMatch);

        if (!update)
        {
            editingColour.Hex = hex;

            if (hex != oldHex && editingColour.hexValid)
                update = true;
        }
    }

    private void FindHexMatch(string hex, bool hexValid)
    {
        hexLookupMatched = false;

        if (string.IsNullOrWhiteSpace(hex) || hexValid || hex[0] == '#')
            return;

        hexLookupLast = hex;
        int matchCount = 0;

        foreach (RecoloringDataPreset preset in PresetColor.getColorList())
        {
            if (preset.title.IndexOf(hex, StringComparison.OrdinalIgnoreCase) != 0)
                continue;

            if (++matchCount > 1)
                return;

            hexLookupMatch = preset;
        }

        hexLookupMatched = matchCount == 1;
    }

    private bool HexInfo()
    {
        if (!hexLookupMatched)
        {
            CenteredLabel($"<color=#b3b3b3>Enter a valid hex code or begin typing\nthe name of a colour preset.</color>", centeredLabelHeightConstant);
            return false;
        }

        CenteredLabel($"<color=#cccccc>Press enter for <b>{hexLookupMatch.title}</b>.</color>", centeredLabelHeightConstant);

        return Event.current.Equals(Event.KeyboardEvent("return"));
    }

    private string HexField(string hex, bool hexValid, bool moveCursorToEnd)
    {
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        Color previousColour = GUI.color;

        if (!hexValid)
            GUI.color = Color.red;

        hex = GUILayout.TextField(hex, textBoxStyle, GUILayout.MinWidth(70));
        GUI.color = previousColour;

        if (moveCursorToEnd)
            try
            {
                TextEditor editor = (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl);
                editor.selectIndex = hex.Length;
                editor.cursorIndex = hex.Length;
            }
            catch { }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        return hex;
    }

    #endregion
}
