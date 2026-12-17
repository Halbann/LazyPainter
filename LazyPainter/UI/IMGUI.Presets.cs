using KSPShaderTools;
using System.Collections.Generic;
using UnityEngine;

namespace LazyPainter.UI;

public partial class IMGUI
{
    public static float presetTextFieldWidthConstant = 52;
    public static float hexStringWidth = 70;

    // Scroll.
    private Vector2 presetColorScrollPos;

    // Preset browser.
    public static readonly Setting<string> groupName = "FULL";
    private string presetSaveString = "";
    private int deleteIndex;
    private bool deleteForm = false;
    private string deleteTitle;

    private void StepPresetGroup(int step)
    {
        List<RecoloringDataPresetGroup> groups = PresetColor.getGroupList();
        int index = groups.FindIndex(g => g.name == groupName) + step;
        groupName.value = groups[(index + groups.Count) % groups.Count].name;
    }

    private void DrawPresetSection(ref bool update, ref ModalColour editingColour)
    {
        // Group selection.

        GUILayout.BeginHorizontal();

        if (GUILayout.Button("<", GUILayout.Width(20)))
            StepPresetGroup(-1);

        GUILayout.Box(groupName, GUILayout.Width(100));

        if (GUILayout.Button(">", GUILayout.Width(20)))
            StepPresetGroup(1);

        // Saving.

        if (groupName == "Custom")
        {
            float width = windowWidth - 190 - presetTextFieldWidthConstant;
            presetSaveString = GUILayout.TextField(presetSaveString, GUILayout.MaxWidth(width));
        }
        else
        {
            GUI.enabled = false;
            GUILayout.TextField("");
        }

        if (GUILayout.Button("Save", GUILayout.Width(50)))
            Presets.SaveColour(presetSaveString, lp.ExportColourPreset());

        GUI.enabled = true;
        GUILayout.EndHorizontal();

        // Preset colours.

        GUILayout.BeginVertical(boxStyle);

        presetColorScrollPos = GUILayout.BeginScrollView(presetColorScrollPos, false, true, GUILayout.Height(200f));
        Color old = GUI.color;
        Color guiColor;
        List<RecoloringDataPreset> presetColors = PresetColor.getColorList(groupName);

        GUILayout.BeginHorizontal();

        int len = presetColors.Count;
        for (int i = 0; i < len; i++)
        {
            if (i > 0 && i % 2 == 0)
            {
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
            }

            if (GUILayout.Button(Truncate(presetColors[i].title, 18), nonWrappingLabelStyle, GUILayout.Width(112)))
            {
                if (Input.GetMouseButtonUp(1) && groupName == "Custom")
                {
                    deleteForm = true;
                    deleteIndex = i;
                    deleteTitle = presetColors[i].title;
                }
                //else if (Input.GetKey(KeyCode.LeftAlt) && groupName == "Custom")
                //{
                //}
                else
                {
                    lp.EnableRecolouring(true, false);

                    if (groupName == "Custom")
                        presetSaveString = presetColors[i].title;

                    editingColour = presetColors[i].getRecoloringData();
                    update = true;
                }
            }

            guiColor = presetColors[i].color;
            guiColor.a = 1f;
            GUI.color = guiColor;
            GUILayout.Box("■", squareButtonStyle, GUILayout.Width(20), GUILayout.Height(20));
            GUI.color = old;
        }

        GUILayout.EndHorizontal();
        GUILayout.EndScrollView();
        GUI.color = old;
        GUILayout.EndVertical();

        if (deleteForm)
        {
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            GUILayout.Label($"Delete the preset '{deleteTitle}'?");
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Yes"))
            {
                Presets.DeletePreset(deleteIndex);
                deleteForm = false;
            }
            if (GUILayout.Button("No"))
            {
                deleteForm = false;
            }
            GUILayout.EndHorizontal();
        }
    }

    public static string Truncate(string text, int max)
    {
        return text.Length <= max ? text : text.Substring(0, max - 3).Trim() + "...";
    }
}
