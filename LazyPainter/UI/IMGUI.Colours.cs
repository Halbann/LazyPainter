using KSPShaderTools;
using System;
using System.Collections.Generic;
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
        // Selection count.

        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        int partsCount = lp.selectedSections.Count;
        switch (partsCount)
        {
            case 0:
                GUILayout.Label("Nothing selected.", boxStyle);
                break;
            case 1:
                GUILayout.Label("1 section selected.", boxStyle);
                break;
            default:
                GUILayout.Label(partsCount + " sections selected.", boxStyle);
                break;
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        // Stock/Paint button section.

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Stock"))
            lp.EnableRecolouring(false);

        if (GUILayout.Button("Paint"))
            lp.EnableRecolouring(true);

        GUILayout.EndHorizontal();

        // Colour slots.

        GUILayout.BeginVertical(boxStyle);

        int oldEditingColour = LazyPainter.editingColour;
        string[] disabledStrings = ["", "", ""];
        LazyPainter.editingColour.value = GUILayout.SelectionGrid(LazyPainter.editingColour, disabledStrings, 3, GUILayout.Height(50));

        if (GUI.changed && LazyPainter.editingColour != 0)
        {
            if (Input.GetMouseButtonUp(1))
            {
                LazyPainter.selectionState.value[LazyPainter.editingColour] = !LazyPainter.selectionState.value[LazyPainter.editingColour];
                LazyPainter.editingColour.value = LazyPainter.editingColour == oldEditingColour ? 0 : oldEditingColour;
            }
            else if (!LazyPainter.selectionState.value[LazyPainter.editingColour])
            {
                LazyPainter.selectionState.value[LazyPainter.editingColour] = true;
            }

            UpdateColourBoxes();
            lp.ApplyRecolouring();
        }

        int colourHeight = 39;
        int horizontalOffset = 20;
        int verticalOffset = 82; // 79 54

        for (int i = 0; i < 3; i++)
        {
            Rect rect = new (horizontalOffset + (i * (colourSlotSpacing + colourSlotWidth)), verticalOffset, colourSlotWidth, colourHeight);
            GUI.DrawTexture(rect, colourTextures[i], ScaleMode.StretchToFill, true);
        }

        // Colour slider section.

        bool update = false;

        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        colourMode.value = (ColourMode)GUILayout.SelectionGrid((int)colourMode.value, colourModes, colourModes.Length);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        ModalColour editingColour = LazyPainter.colourData.value[LazyPainter.editingColour];
        float scalar = display255 ? 255 : 1;

        GUILayout.Space(10);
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

        // Material slider section.

        GUI.color = Color.grey;
        GUILayout.Label("-------------");
        GUI.color = Color.white;

        SliderSetting("Specular", ref editingColour.specular, 0, 1f, ref update, scalar);
        SliderSetting("Metallic", ref editingColour.metallic, 0, 1f, ref update, scalar);
        SliderSetting("Detail", ref editingColour.detail, 0, 5f, ref update, display255 ? 100 : 1);

        GUI.color = Color.grey;
        GUILayout.Label("-------------");
        GUI.color = Color.white;

        // Colour preset section.

        showPresetColours.value = GUILayout.Toggle(showPresetColours, "Colour Presets", buttonStyle);
        if (showPresetColours)
            DrawPresetSection(ref update, ref editingColour);

        LazyPainter.colourData.value[LazyPainter.editingColour] = editingColour;

        if (update)
        {
            UpdateColourBoxes();
            lp.ApplyRecolouring();
        }

        GUILayout.EndVertical();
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

    private void HexInput(ref ModalColour editingColour, ref bool update)
    {
        string hex = editingColour.Hex;
        string oldHex = hex;

        // Find match.

        if (hex != hexLookupLast)
        {
            hexLookupMatched = false;

            if (!string.IsNullOrWhiteSpace(hex) && !editingColour.hexValid && hex[0] != '#')
            {
                int matchCount = 0;
                RecoloringDataPreset lookupMatch = default;
                foreach (var match in PresetColor.getColorList())
                {
                    if (match.title.IndexOf(hex, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        if (++matchCount > 1) break;
                        lookupMatch = match;
                    }
                }

                hexLookupLast = hex;

                if (matchCount == 1)
                {
                    hexLookupMatch = lookupMatch;
                    hexLookupMatched = true;
                }
            }
        }

        // Display info.

        bool applyMatch = false;
        if (hexLookupMatched)
        {
            CenteredLabel($"<color=#cccccc>Press enter for <b>{hexLookupMatch.title}</b>.</color>", centeredLabelHeightConstant);

            if (Event.current.Equals(Event.KeyboardEvent("return")))
            {
                lp.EnableRecolouring(true, false);

                hex = "#" + ColorUtility.ToHtmlStringRGB(hexLookupMatch.color);
                editingColour = hexLookupMatch.getRecoloringData();
                update = true;
                applyMatch = true;
            }
        }
        else
        {
            CenteredLabel($"<color=#b3b3b3>Enter a valid hex code or begin typing\nthe name of a colour preset.</color>", centeredLabelHeightConstant);
        }

        // Display text field.

        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (!editingColour.hexValid)
            GUI.color = Color.red;

        Color oldGUIColour = GUI.color;

        hex = GUILayout.TextField(hex, textBoxStyle, GUILayout.MinWidth(70));
        GUI.color = oldGUIColour;

        if (applyMatch) 
            try
            {
                TextEditor editor = (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl);
                editor.selectIndex = hex.Length;
                editor.cursorIndex = hex.Length;
            }
            catch { }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        // Update hex.

        if (!update)
        {
            editingColour.Hex = hex;

            if (hex != oldHex && editingColour.hexValid)
                update = true;
        }
    }
}
