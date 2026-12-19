using UnityEngine;

namespace LazyPainter.UI;

public partial class IMGUI
{
    private const float settingsWidth = 350f;
    private const float settingsGap = 4f;
    private const float settingsGroupSpacing = 8f;

    private static Rect settingsRect;
    private int settingsWindowID;
    private ClickBlocker settingsClickBlocker;

    private void DrawSettingsWindow()
    {
        if (!showSettings)
            return;

        settingsRect.position = SettingsPosition();
        settingsRect = GUILayout.Window(settingsWindowID, settingsRect, FillSettingsWindow, "Settings", GUILayout.Height(1), GUILayout.Width(settingsWidth), GUILayout.MaxWidth(settingsWidth));
        settingsClickBlocker.UpdateRect(settingsRect);
    }

    private Vector2 SettingsPosition()
    {
        float right = windowRect.xMax + settingsGap;
        float x = right + settingsWidth <= Screen.width ? right : windowRect.x - settingsGap - settingsWidth;

        return new Vector2(x, windowRect.y);
    }

    private void FillSettingsWindow(int windowID)
    {
        if (IconButton(TitleBarButtonRect(settingsRect.width, 1), closeContent))
            SetSettingsOpen(false);

        GUILayout.BeginVertical(boxStyle);
        SettingToggle(useStockSkin, "Use stock skin");
        SettingToggle(display255, "Show values from 0 to 255");
        GUILayout.Space(settingsGroupSpacing);

        SettingToggle(showHints, "Show hotkey hints");
        GUIEnabled.Push(showHints);
        SettingToggle(centreHints, "Centre hotkey hints");
        GUIEnabled.Pop();
        GUILayout.Space(settingsGroupSpacing);

        if (SettingToggle(buttonInFlight, "Toolbar button in flight"))
            ApplyFlightButton();

        GUILayout.Space(settingsGroupSpacing);
        SettingToggle(InstallHelper.fetchRegistry, "Let the registry update from Github");

        GUILayout.EndVertical();
    }

    private bool SettingToggle(Setting<bool> setting, string text)
    {
        bool previous = setting;
        GUILayout.BeginHorizontal();
        setting.value = GUILayout.Toggle(setting, GUIContent.none, GUILayout.ExpandWidth(false));

        if (GUILayout.Button(text, toggleLabelStyle, GUILayout.MinHeight(GUI.skin.toggle.fixedHeight)))
            setting.value = !setting;

        GUILayout.EndHorizontal();

        return setting != previous;
    }

    private void ApplyFlightButton()
    {
        if (!HighLogic.LoadedSceneIsFlight)
            return;

        if (buttonInFlight)
            AddToolbarButton();
        else
            RemoveToolbarButton();
    }

    private void SetSettingsOpen(bool open)
    {
        showSettings = open;
        settingsClickBlocker.Blocking = open && enabled;
    }

    private bool MouseOverSettings() =>
        showSettings && settingsRect.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y));
}
