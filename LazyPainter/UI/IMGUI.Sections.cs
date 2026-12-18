using UnityEngine;

namespace LazyPainter.UI;

public partial class IMGUI
{
    public static float centeredLabelHeightConstant = 46;

    private void SettingsSection()
    {
        GUILayout.BeginVertical(boxStyle);
        SettingToggle(display255, "Display values from 0 to 255.");
        SettingToggle(buttonInFlight, "Show flight app button (after scene load).");
        SettingToggle(useStockSkin, "Use stock skin.");
        SettingToggle(showHints, "Show hotkey hints.");
        SettingToggle(centreHints, "Centre hotkey hints.");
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
