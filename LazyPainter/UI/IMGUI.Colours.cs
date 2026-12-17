using KSPShaderTools;
using System;
using UnityEngine;

namespace LazyPainter.UI;

public partial class IMGUI
{
    // Shouldn't have these magic numbers, but can't be bothered. Will do Unity UI version later.
    // Most of these have to exist because of using GUI.DrawTexture
    public static float colourSlotWidth = 89;
    public static float colourSlotSpacing = 16;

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
        SelectionCount();
        PaintButtons();

        GUILayout.BeginVertical(boxStyle);
        ColourSlots();

        bool update = false;
        ModalColour editingColour = LazyPainter.colourData.value[LazyPainter.editingColour];

        ColourModes();
        ColourSliders(ref editingColour, ref update);
        Divider();
        MaterialSliders(ref editingColour, ref update);
        Divider();

        showPresetColours.value = GUILayout.Toggle(showPresetColours, "Colour Presets", buttonStyle);
        if (showPresetColours)
            PresetSection(ref update, ref editingColour);

        LazyPainter.colourData.value[LazyPainter.editingColour] = editingColour;

        if (update)
        {
            UpdateColourBoxes();
            lp.ApplyRecolouring();
        }

        GUILayout.EndVertical();
    }

    private void SelectionCount()
    {
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        string text = lp.selection.Count switch
        {
            0 => "Nothing selected.",
            1 => "1 section selected.",
            int count => $"{count} sections selected."
        };

        GUILayout.Label(text, boxStyle);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
    }

    private void PaintButtons()
    {
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("Stock"))
            lp.EnableRecolouring(false);

        if (GUILayout.Button("Paint"))
            lp.EnableRecolouring(true);

        GUILayout.EndHorizontal();
    }

    private void ColourSlots()
    {
        int oldEditingColour = LazyPainter.editingColour;
        string[] disabledStrings = ["", "", ""];
        LazyPainter.editingColour.value = GUILayout.SelectionGrid(LazyPainter.editingColour, disabledStrings, 3, GUILayout.Height(50));

        if (GUI.changed && LazyPainter.editingColour != 0)
            ClickColourSlot(oldEditingColour);

        int colourHeight = 39;
        int horizontalOffset = 20;
        int verticalOffset = 82; // 79 54

        for (int i = 0; i < 3; i++)
        {
            Rect rect = new (horizontalOffset + (i * (colourSlotSpacing + colourSlotWidth)), verticalOffset, colourSlotWidth, colourHeight);
            GUI.DrawTexture(rect, colourTextures[i], ScaleMode.StretchToFill, true);
        }
    }

    private void ClickColourSlot(int oldEditingColour)
    {
        bool[] enabled = LazyPainter.selectionState.value;
        int slot = LazyPainter.editingColour;

        if (Input.GetMouseButtonUp(1))
        {
            enabled[slot] = !enabled[slot];
            LazyPainter.editingColour.value = slot == oldEditingColour ? 0 : oldEditingColour;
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
                HexInput(ref editingColour, ref update);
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
        GUI.color = Color.grey;
        GUILayout.Label("-------------");
        GUI.color = Color.white;
    }

    private void SliderSetting(string name, ref float setting, float min, float max, ref bool update, float scalar = 1)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Space(3);
        GUILayout.Label(name, GUILayout.Width(70));

        float old = setting;

        // Slider
        setting = (float)Math.Round(GUILayout.HorizontalSlider(setting, min, max), 3);

        // Box
        string text = GUILayout.TextField((setting * scalar).ToString(scalar > 1 ? "N0" : "N2"), textBoxStyle, GUILayout.Width(windowWidth / 8));
        if (float.TryParse(text, out float result))
            setting = (float)Math.Round(result / scalar, 3);
        else if (text == "")
            setting = 0;

        update = update || (old != setting);

        GUILayout.Space(3);
        GUILayout.EndHorizontal();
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

        if (!hexValid)
            GUI.color = Color.red;

        hex = GUILayout.TextField(hex, textBoxStyle, GUILayout.MinWidth(70));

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
