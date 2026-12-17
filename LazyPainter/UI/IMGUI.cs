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
    public bool showHelp = false;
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

        GameEvents.onEditorScreenChange.Add(OnEditorScreenChange);
        GameEvents.onEditorRestart.Add(OnEditorRestart);
        GameEvents.onEditorScreenChange.Add(OnEditorScreenChange);
        GameEvents.OnGameSettingsApplied.Add(OnGameSettingsApplied);

        Version version = Assembly.GetExecutingAssembly().GetName().Version;
        windowTitle = $"Lazy Painter v{version.Major}.{version.Minor}.{version.Build}";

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

        InputLockManager.RemoveControlLock("LazyPainterScrollLock");

        if (appLauncherButton)
            ApplicationLauncher.Instance.RemoveModApplication(appLauncherButton);

        Destroy(clickBlocker);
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

        windowRect = GUILayout.Window(windowID, windowRect, FillWindow, windowTitle, GUILayout.Height(1), GUILayout.Width(windowWidth), GUILayout.MaxWidth(windowWidth));
        windowPosition.value = windowRect.position;
        clickBlocker.UpdateRect(windowRect);
    }

    public bool MouseOverUI() =>
        windowRect.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y));

    private void FillWindow(int windowID)
    {
        // Scroll lock when hovering over the window.

        bool lockedScroll = false;
        if (windowRect.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y)))
        {
            lockedScroll = true;
            scrollLock = true;
            InputLockManager.SetControlLock(ControlTypes.CAMERACONTROLS, "LazyPainterScrollLock");
        }

        // Close button.
        if (GUI.Button(new Rect(windowRect.width - 18, 2, 16, 16), "x", topButtonStyle))
            Close();

        // Style initialisation.
        if (boxStyle == null)
            InitStyles();

        // Settings button.
        if (GUI.Button(new Rect(windowRect.width - (18 * 2), 2, 16, 16), "s", topButtonStyle))
        {
            showSettings = !showSettings;
            showHelp = false;
        }

        // Help button.
        if (GUI.Button(new Rect(windowRect.width - (18 * 3), 2, 16, 16), "i", questionStyle))
        {
            showHelp = !showHelp;
            showSettings = false;
        }

        // Main section or loading screen.
        if (lp.Ready)
        {
            bool noWarnings = true;

            if (LazyPainter.noRecolourableTextureSetsDetected)
            {
                noWarnings = false;
                Warn("<b><color=red>Warning</color>: No recolourable texture sets loaded." +
                $"\nYou should probably download the Stock set from Textures Unlimited Recolour Depot.</b>");
                DownloadButton("Textures Unlimited Recolour Depot", @"https://forum.kerbalspaceprogram.com/topic/174188-112x-textures-unlimited-recolour-depot/");
            }

            if (!TexturesUnlimited.loaded)
            {
                noWarnings = false;
                Warn("<b><color=red>Warning</color>: Textures Unlimited isn't loaded." +
                $"\nHow are you even seeing this?</b>");
                DownloadButton("KSPModStewards/TexturesUnlimited", @"https://github.com/KSPModStewards/TexturesUnlimited/releases");
            }
            else if (!TexturesUnlimited.correctVersion)
            {
                noWarnings = false;
                Warn("<b><color=red>Warning</color>: Outdated version of Textures Unlimited." +
                $"\nPlease download the latest version from KSPModStewards or via CKAN.</b>");
                DownloadButton("KSPModStewards/TexturesUnlimited", @"https://github.com/KSPModStewards/TexturesUnlimited/releases");
            }

            if (noWarnings)
                MainSection();
        }
        else
            LoadingScreen();

        // Help section.
        if (showHelp)
            HelpSection();

        // Settings.
        if (showSettings)
            SettingsSection();

        // Debug section.
        //if (GUILayout.Button(showDebug ? "Show Debug" : "Hide Debug"))
        //    showDebug = !showDebug;

        if (showDebug && lp.selectedSections.Count > 0)
            DebugSection();

        // End window and release scroll lock.
        GUI.DragWindow(new Rect(0, 0, 10000, 500));

        if (!lockedScroll && scrollLock)
        {
            InputLockManager.RemoveControlLock("LazyPainterScrollLock");
        }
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
