using KSPShaderTools;
using System.Collections.Generic;
using UnityEngine;

namespace LazyPainter.UI;

public partial class IMGUI
{
    public static float hexStringWidth = 70;

    // Scroll.
    private Vector2 presetColorScrollPos;

    // Preset browser.
    public static readonly Setting<string> groupName = "FULL";
    private string presetSaveString = "";
    private int deleteIndex;
    private bool deleteForm = false;
    private string deleteTitle;

    private void PresetSection(ref bool update, ref ModalColour editingColour)
    {
        GUILayout.BeginHorizontal();
        PresetGroupControl();
        SavePresetControl();
        GUILayout.EndHorizontal();

        PresetList(ref update, ref editingColour);

        if (deleteForm)
            DeletePresetForm();
    }

    private void PresetGroupControl()
    {
        if (GUILayout.Button("<", GUILayout.Width(20)))
            StepPresetGroup(-1);

        GUILayout.Box(groupName, GUILayout.Width(100));

        if (GUILayout.Button(">", GUILayout.Width(20)))
            StepPresetGroup(1);
    }

    private void StepPresetGroup(int step)
    {
        List<RecoloringDataPresetGroup> groups = PresetColor.getGroupList();
        int index = groups.FindIndex(g => g.name == groupName) + step;
        groupName.value = groups[(index + groups.Count) % groups.Count].name;
    }

    private void SavePresetControl()
    {
        if (groupName == "Custom")
        {
            presetSaveString = GUILayout.TextField(presetSaveString, GUILayout.MinWidth(0));
        }
        else
        {
            GUI.enabled = false;
            GUILayout.TextField("", GUILayout.MinWidth(0));
        }

        if (GUILayout.Button("Save", GUILayout.Width(50)))
            Presets.SaveColour(presetSaveString, (RecoloringDataPreset)Palette.EditingColour);

        GUI.enabled = true;
    }

    private void PresetList(ref bool update, ref ModalColour editingColour)
    {
        List<RecoloringDataPreset> presetColors = PresetColor.getColorList(groupName);

        GUILayout.BeginVertical(boxStyle);
        presetColorScrollPos = GUILayout.BeginScrollView(presetColorScrollPos, false, true, GUIStyle.none, GUI.skin.verticalScrollbar, GUILayout.Height(200f));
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
                ClickPreset(presetColors[i], i, ref update, ref editingColour);

            PresetSwatch(presetColors[i].color);
        }

        GUILayout.EndHorizontal();
        GUILayout.EndScrollView();
        GUILayout.EndVertical();
    }

    private void ClickPreset(RecoloringDataPreset preset, int index, ref bool update, ref ModalColour editingColour)
    {
        if (Input.GetMouseButtonUp(1) && groupName == "Custom")
        {
            deleteForm = true;
            deleteIndex = index;
            deleteTitle = preset.title;
            return;
        }

        lp.EnableRecolouring(true, false);

        if (groupName == "Custom")
            presetSaveString = preset.title;

        editingColour = preset.getRecoloringData();
        update = true;
    }

    private void PresetSwatch(Color colour)
    {
        GUILayout.Box(GUIContent.none, squareButtonStyle, GUILayout.Width(20), GUILayout.Height(20));
        Rect box = GUILayoutUtility.GetLastRect();

        if (Event.current.type == EventType.Repaint)
        {
            colour.a = 1f;
            DrawRect(Inset(box, presetSwatchInset), colour);
        }
    }

    private void DeletePresetForm()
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
            deleteForm = false;

        GUILayout.EndHorizontal();
    }

    public static string Truncate(string text, int max)
    {
        return text.Length <= max ? text : text.Substring(0, max - 3).Trim() + "...";
    }
}
