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
        SettingToggle(display255, "Display values from 0 to 255.");
        SettingToggle(buttonInFlight, "Show app button in flight (after next scene load).");
        SettingToggle(useStockSkin, "Use stock skin.");
        GUILayout.EndVertical();
    }

    private void SettingToggle(Setting<bool> setting, string text)
    {
        GUILayout.BeginHorizontal();
        setting.value = GUILayout.Toggle(setting, GUIContent.none, GUILayout.ExpandWidth(false));

        if (GUILayout.Button(text, toggleLabelStyle, GUILayout.MinHeight(GUI.skin.toggle.fixedHeight)))
            setting.value = !setting;

        GUILayout.EndHorizontal();
    }

    private void DebugSection()
    {
        GUILayout.Label("Selection Debug:");

        foreach (RecolourableSection section in lp.selection)
        {
            if (section == null)
                continue;

            GUILayout.Label($"{section.name} on {section.host.part.partInfo.title}", boxStyle);
        }
    }

    private bool WarningSection()
    {
        if (LazyPainter.noRecolourableTextureSetsDetected)
        {
            Warn("<b><color=red>Warning</color>: No recolourable texture sets loaded." +
                "\nYou should probably download the Stock set from Textures Unlimited Recolour Depot.</b>");
            DownloadButton("Textures Unlimited Recolour Depot", @"https://forum.kerbalspaceprogram.com/topic/174188-112x-textures-unlimited-recolour-depot/");
        }

        if (!TexturesUnlimited.loaded)
        {
            Warn("<b><color=red>Warning</color>: Textures Unlimited isn't loaded." +
                "\nHow are you even seeing this?</b>");
            DownloadButton("KSPModStewards/TexturesUnlimited", @"https://github.com/KSPModStewards/TexturesUnlimited/releases");
        }
        else if (!TexturesUnlimited.correctVersion)
        {
            Warn("<b><color=red>Warning</color>: Outdated version of Textures Unlimited." +
                "\nPlease download the latest version from KSPModStewards or via CKAN.</b>");
            DownloadButton("KSPModStewards/TexturesUnlimited", @"https://github.com/KSPModStewards/TexturesUnlimited/releases");
        }

        return LazyPainter.noRecolourableTextureSetsDetected || !TexturesUnlimited.loaded || !TexturesUnlimited.correctVersion;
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
