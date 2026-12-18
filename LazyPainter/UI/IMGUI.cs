using KSP.UI;
using KSP.UI.Screens;
using System;
using System.Reflection;
using UnityEngine;

namespace LazyPainter.UI;

[Settings(category = "UI")]
public partial class IMGUI : MonoBehaviour
{
    public static string windowTitle;

    private bool init = false;
    public LazyPainter lp;
    private ClickBlocker clickBlocker;
    private ApplicationLauncherButton appLauncherButton;

    // Window.
    public static readonly Setting<Vector2> windowPosition = new Vector2(Screen.width * 0.04f, Screen.height * 0.1f);
    private static Rect windowRect;
    private int windowID;
    public static int windowWidth = 340;

    // Scroll.
    private static bool scrollLock = false;

    // Show/hide.
    public static readonly Setting<bool> showPresetColours = false;
    public bool showDebug = false;
    public bool showSettings = false;

    // Serialised settings.
    public static readonly Setting<bool> display255 = true;
    public static readonly Setting<bool> buttonInFlight = true;

    public static IMGUI Create(LazyPainter lazyPainter)
    {
        IMGUI gui = lazyPainter.gameObject.AddComponent<IMGUI>();
        gui.lp = lazyPainter;
        gui.Init();
        gui.enabled = false;

        return gui;
    }

    private void Init()
    {
        AddToolbarButton();

        if (clickBlocker == null)
            clickBlocker = ClickBlocker.Create(UIMasterController.Instance.mainCanvas, nameof(LazyPainter));

        if (settingsClickBlocker == null)
            settingsClickBlocker = ClickBlocker.Create(UIMasterController.Instance.mainCanvas, nameof(LazyPainter) + "Settings");

        GameEvents.onEditorScreenChange.Add(OnEditorScreenChange);
        GameEvents.onEditorRestart.Add(OnEditorRestart);
        GameEvents.onEditorScreenChange.Add(OnEditorScreenChange);
        GameEvents.OnGameSettingsApplied.Add(OnGameSettingsApplied);
        lp.selection.Changed += MarkPaintedCountDirty;
        lp.RecolouringChanged += MarkPaintedCountDirty;

        Version version = Assembly.GetExecutingAssembly().GetName().Version;
        windowTitle = $"Lazy Painter v{version.Major}.{version.Minor}.{version.Build}";
        closeContent = new GUIContent(GameDatabase.Instance.GetTexture("LazyPainter/Textures/close", false), "Close.");
        settingsContent = new GUIContent(GameDatabase.Instance.GetTexture("LazyPainter/Textures/settings", false), "Settings.");

        init = true;
    }

    protected void Update()
    {
        if (GameSettings.PAUSE.GetKeyUp())
            Close();
    }

    protected void OnGUI()
    {
        if (windowID == 0)
            windowID = GUIUtility.GetControlID(FocusType.Passive);

        if (settingsWindowID == 0)
            settingsWindowID = GUIUtility.GetControlID(FocusType.Passive);

        if (UIMasterController.Instance.IsUIShowing)
            DrawGUI();
    }

    protected void OnEnable()
    {
        if (!init)
            return;

        if (appLauncherButton && appLauncherButton.toggleButton.CurrentState == UIRadioButton.State.False)
            appLauncherButton.SetTrue(false);

        clickBlocker.Blocking = true;
        settingsClickBlocker.Blocking = showSettings;
        OnUIChanged(true);

        lp.Setup();
    }

    protected void OnDisable()
    {
        if (!init)
            return;

        if (appLauncherButton && appLauncherButton.toggleButton.CurrentState == UIRadioButton.State.True)
            appLauncherButton.SetFalse(false);

        clickBlocker.Blocking = false;
        settingsClickBlocker.Blocking = false;
        InputLockManager.RemoveControlLock("LazyPainterScrollLock");
        OnUIChanged(false);

        lp.Cleanup();
        GlobalSettings.Save();
    }

    protected void OnDestroy()
    {
        GameEvents.onEditorScreenChange.Remove(OnEditorScreenChange);
        GameEvents.onEditorRestart.Remove(OnEditorRestart);
        GameEvents.onEditorScreenChange.Remove(OnEditorScreenChange);
        GameEvents.OnGameSettingsApplied.Remove(OnGameSettingsApplied);
        lp.selection.Changed -= MarkPaintedCountDirty;
        lp.RecolouringChanged -= MarkPaintedCountDirty;

        InputLockManager.RemoveControlLock("LazyPainterScrollLock");

        if (appLauncherButton)
            ApplicationLauncher.Instance.RemoveModApplication(appLauncherButton);

        Destroy(clickBlocker);
        Destroy(settingsClickBlocker);
    }

    public void Open() =>
        enabled = true;

    public void Close() =>
        enabled = false;

    private void OnEditorScreenChange(EditorScreen data) =>
        appLauncherButton?.gameObject.SetActive(data == EditorScreen.Parts);

    private void OnEditorRestart() =>
        Close();

    private void OnUIChanged(bool enabled)
    {
        if (HighLogic.LoadedSceneIsEditor && EditorLogic.fetch.editorScreen == EditorScreen.Parts)
        {
            EditorLogic.fetch.UpdateUI();
            string stateType = enabled ? "Out" : "In";

            EditorToolsUI toolsUI = EditorLogic.fetch.toolsUI;
            if (toolsUI != null && toolsUI.gameObject.activeInHierarchy)
                toolsUI.panelTransition?.Transition(stateType);

            EditorPartList.Instance.GetComponent<UIPanelTransition>()?.Transition(stateType);
            EditorPanels.Instance.searchField.Transition(stateType);
        }
    }

    public void DrawGUI()
    {
        // Keep window inside screen space.
        windowRect.position = new Vector2(
            Mathf.Clamp(windowPosition.value.x, 0, Screen.width - windowRect.width),
            Mathf.Clamp(windowPosition.value.y, 0, Screen.height - windowRect.height)
        );

        GUISkin previousSkin = BeginSkin();
        windowRect = GUILayout.Window(windowID, windowRect, FillWindow, windowTitle, GUILayout.Height(1), GUILayout.Width(windowWidth), GUILayout.MaxWidth(windowWidth));
        DrawSettingsWindow();
        HintBar();
        GUI.skin = previousSkin;

        windowPosition.value = windowRect.position;
        clickBlocker.UpdateRect(windowRect);
    }

    public bool MouseOverUI() =>
        windowRect.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y)) || MouseOverSettings();

    private void FillWindow(int windowID)
    {
        LockScroll(MouseOverUI());
        TitleBarButtons();

        if (!lp.Ready)
            LoadingScreen();
        else if (!WarningSection())
            MainSection();

        // Debug section.
        //if (GUILayout.Button(showDebug ? "Show Debug" : "Hide Debug"))
        //    showDebug = !showDebug;

        if (showDebug && lp.selection.Count > 0)
            DebugSection();

        if (lp.Ready)
            StatusBar();

        GUI.DragWindow(new Rect(0, 0, 10000, 500));
    }

    private void LockScroll(bool locked)
    {
        if (locked)
            InputLockManager.SetControlLock(ControlTypes.CAMERACONTROLS, "LazyPainterScrollLock");
        else if (scrollLock)
            InputLockManager.RemoveControlLock("LazyPainterScrollLock");

        scrollLock = locked;
    }

    private static bool IconButton(Rect rect, GUIContent content)
    {
        Color previous = GUI.contentColor;
        bool hovered = rect.Contains(Event.current.mousePosition);
        GUI.contentColor = hovered ? iconButtonStyle.hover.textColor : iconButtonStyle.normal.textColor;
        bool clicked = GUI.Button(rect, content, iconButtonStyle);
        GUI.contentColor = previous;

        return clicked;
    }

    private static Rect TitleBarButtonRect(float width, int index)
    {
        GUIStyle window = GUI.skin.window;
        float y = Mathf.Max(2, window.padding.top + window.contentOffset.y);

        return new Rect(width - (18 * index), y, 16, 16);
    }

    private void TitleBarButtons()
    {
        if (IconButton(TitleBarButtonRect(windowRect.width, 1), closeContent))
            Close();

        if (IconButton(TitleBarButtonRect(windowRect.width, 2), settingsContent))
            SetSettingsOpen(!showSettings);
    }

    public void AddToolbarButton()
    {
        if (HighLogic.LoadedSceneIsFlight && (!buttonInFlight || !LazyPainterSaveSettings.AllowFlightPainting))
            return;

        if (appLauncherButton != null)
            return;

        ApplicationLauncher.AppScenes scenes = ApplicationLauncher.AppScenes.SPH | ApplicationLauncher.AppScenes.VAB | ApplicationLauncher.AppScenes.FLIGHT;
        Texture buttonTexture = GameDatabase.Instance.GetTexture("LazyPainter/Textures/icon", false);
        appLauncherButton = ApplicationLauncher.Instance.AddModApplication(Open, Close, null, null, null, null, scenes, buttonTexture);
    }

    public void RemoveToolbarButton()
    {
        if (appLauncherButton == null)
            return;

        ApplicationLauncher.Instance.RemoveModApplication(appLauncherButton);
        appLauncherButton = null;
    }

    private void OnGameSettingsApplied()
    {
        if (HighLogic.LoadedSceneIsFlight && !LazyPainterSaveSettings.AllowFlightPainting)
        {
            Close();
            RemoveToolbarButton();
        }
        else
            AddToolbarButton();
    }
}
