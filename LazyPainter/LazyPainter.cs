using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Debug = UnityEngine.Debug;
using KSPShaderTools;
using LazyPainter.UI;

namespace LazyPainter;

[KSPAddon(KSPAddon.Startup.FlightAndEditor, false)]
public partial class LazyPainter : MonoBehaviour
{
    #region Fields

    // Parts.
    public bool Ready { get; private set; }

    public IMGUI imgui;
    private bool openOnStart = false;
    private float lastMouseOverSelectionTime = 0;
    private float glow = 0;
    public float fadeGlowDuration = 0.15f;
    public float fadeGlowAfterSeconds = 0.7f; // How long 

    public static bool noRecolourableTextureSetsDetected = false;

    public Dictionary<Part, RecolourablePart> allRecolourables = [];
    public readonly Selection selection = new ();
    public event Action RecolouringChanged;

    #endregion

    #region Main

    protected void Start()
    {
        if (HighLogic.LoadedScene != GameScenes.FLIGHT && HighLogic.LoadedScene != GameScenes.EDITOR)
        {
            Destroy(this);
            return;
        }

        GlobalSettings.Load();
        selection.Changed += UpdateHighlighting;
        imgui = IMGUI.Create(this);

        if (!PresetColor.getGroupList().Exists(x => x.name == "Custom"))
            Presets.AddCustomGroup();

        if (!PresetColor.getGroupList().Exists(x => x.name == IMGUI.groupName))
            IMGUI.groupName.Revert();

        noRecolourableTextureSetsDetected = (TexturesUnlimitedLoader.loadedTextureSets?.Count ?? 0) < 1
            || !TexturesUnlimitedLoader.loadedTextureSets.Any(s => s.Value.supportsRecoloring);

        TexturesUnlimited.Check();

        if (openOnStart)
            StartCoroutine(OpenNextFrame());
    }

    protected void Update()
    {
        if (!Ready)
            return;

        if (HighLogic.LoadedSceneIsFlight && !LazyPainterSaveSettings.AllowFlightPainting)
            return;

        HandleInput();
        GlowSelection(!imgui.MouseOverUI() && MouseOverSelection());
    }

    private bool MouseOverSelection()
    {
        Part part = Mouse.HoveredPart;

        if (part == null || !allRecolourables.TryGetValue(part, out RecolourablePart recolourable))
            return false;

        return recolourable.GetSection(out RecolourableSection section) && selection.Contains(section);
    }

    private void GlowSelection(bool mouseOver)
    {
        if (mouseOver)
            lastMouseOverSelectionTime = Time.realtimeSinceStartup;

        bool lit = Time.realtimeSinceStartup - lastMouseOverSelectionTime < fadeGlowAfterSeconds;
        glow = Mathf.MoveTowards(glow, lit ? 1f : 0f, Time.unscaledDeltaTime / fadeGlowDuration);

        foreach (RecolourableSection section in selection)
            section.Glow(glow);
    }

    private void UpdateHighlighting()
    {
        foreach (RecolourableSection section in selection.All)
        {
            bool enable = selection.Contains(section);
            section.Highlight(enable);

            if (!enable)
                section.Glow(0f);
        }
    }

    protected void OnDestroy()
    {
        InputLockManager.RemoveControlLock("LazyPainterLock");
        InputLockManager.RemoveControlLock("LazyPainterFlightLock");
    }

    #endregion

    #region Hot Reload

    private static void OnHotLoad()
    {
        if (!HighLogic.LoadedSceneIsFlight && !HighLogic.LoadedSceneIsEditor)
            return;

        LazyPainter lazyPainter = new GameObject(nameof(LazyPainter)).AddComponent<LazyPainter>();
        lazyPainter.openOnStart = InputLockManager.GetControlLock("LazyPainterLock") != ControlTypes.None;
    }

    private void OnBeforeHotReload()
    {
        RecolourablePart[] recolourables = [.. allRecolourables.Values];
        DestroyImmediate(imgui);

        foreach (RecolourablePart recolourable in recolourables)
            DestroyImmediate(recolourable);

        DestroyImmediate(gameObject);
    }

    private IEnumerator OpenNextFrame()
    {
        yield return null;
        imgui.Open();
    }

    #endregion

    #region Functions

    public void PrintDebug()
    {
        // Group all sections by code and print counts for each code.
        selection.All.GroupBy(s => s.code).OrderBy(g => g.Count()).ToList().ForEach(g => Debug.Log($"{g.Key}: {g.Count()}"));
    }

    private IEnumerator CoFlashPartHighlightInOut(Part part, Color color, float duration, float fadeDuration, float freqHz)
    {
        float t = 0f;
        float start = Time.realtimeSinceStartup;
        var h = part.highlighter;
        h.ConstantOnImmediate();
        MaterialPropertyBlock mpb = part.mpb;

        while (t < fadeDuration * 2 + duration)
        {
            t = Time.realtimeSinceStartup - start;

            float a = FadeInOut(t, fadeDuration, duration);
            a *= 0.5f - Mathf.Cos(t * Mathf.PI * 2f * freqHz) * 0.5f;
            color.a = a;

            h.constantColor = color;
            mpb.SetColor(PropertyIDs._RimColor, color);
            foreach (var r in part.highlightRenderer) r.SetPropertyBlock(mpb);

            yield return null;
        }

        h.ConstantOffImmediate();
    }

    private float FadeInOut(float t, float fadeDuration, float duration)
    {
        if (t < 0f) return 0f;
        // Fade in.
        //if (t < fadeDuration) return t / fadeDuration;
        // Hold.
        if (t < fadeDuration + duration) return 1f;
        // Fade out.
        if (t < fadeDuration * 2f + duration) return 1f - (t - fadeDuration - duration) / fadeDuration;

        return 0f;
    }

    #endregion
}
