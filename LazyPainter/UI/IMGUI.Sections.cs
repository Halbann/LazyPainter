using UnityEngine;

namespace LazyPainter.UI;

public partial class IMGUI
{
    public static float centeredLabelHeightConstant = 46;

    private void HelpSection()
    {
        GUILayout.BeginHorizontal(boxStyle);
        GUILayout.BeginHorizontal(boxStyle);
        GUILayout.Label("<b>Click on sections</b> of parts to select them. Some parts have many sections, and some parts have one section or none at all." +
            "\n\n<b>Double click</b> to select <b>all sections</b> on a part at once. " +
            "\n\n<b>Shift click</b> to <b>add</b> more sections to the selection. " +
            "\n\n<b>Control click</b> a section to select <b>all identical sections</b>. " +
            "\n\n<b>Control + alt click</b> a section to select all sections that share the <b>same primary colour</b>. " +
            "\n\nPress <b>control + A</b> to <b>select all</b> sections. " +
            "\n\nClick in empty space to <b>clear</b> the selection. " +
            "\n\n<b>Alt click</b> a part to <b>copy its colours</b> to the palette. " +
            "\n\nClick <b>'Paint'</b> to <b>activate recolouring</b> for the selected sections. " +
            "\n\nClick <b>'Paint'</b> again to cycle between <b>paint masks</b> for the selected sections. " +
            "\n\n<b>Right click</b> a <b>colour slot</b> to enable/disable it.");
        GUILayout.EndHorizontal();
        GUILayout.EndHorizontal();
    }

    private void SettingsSection()
    {
        GUILayout.BeginVertical(boxStyle);
        display255.value = GUILayout.Toggle(display255, "Display values from 0 to 255.");
        buttonInFlight.value = GUILayout.Toggle(buttonInFlight, "Show app button in flight (after next scene load).");
        GUILayout.EndVertical();
    }

    private void DebugSection()
    {
        GUILayout.Label("Selection Debug:");

        foreach (RecolourableSection section in lp.selectedSections)
        {
            if (section == null)
                continue;

            GUILayout.Label($"{section.name} on {section.host.part.partInfo.title}", boxStyle);
        }
    }

    private void Warn(string warningString)
    {
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        GUILayout.Label(warningString, boxStyle);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
    }

    private void DownloadButton(string name, string url)
    {
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        if (GUILayout.Button($"Visit {name}"))
            Application.OpenURL(url);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
    }

    private void LoadingScreen()
    {
        GUILayout.BeginVertical(boxStyle);

        CenteredLabel($"Loading... {Mathf.RoundToInt(lp.setupProgress * 100)}%");
        if (lp.currentSetupPart != null)
            CenteredLabel($"{lp.currentSetupPart.partInfo.title}");

        GUILayout.EndVertical();
    }

    private void CenteredLabel(string text, float height = 0)
    {
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (height == 0)
            GUILayout.Label(text, centeredLabelStyle);
        else
            GUILayout.Label(text, centeredLabelStyle, GUILayout.Height(height));

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
    }
}
