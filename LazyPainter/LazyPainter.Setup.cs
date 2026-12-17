using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Highlighting;
using UnityEngine;

namespace LazyPainter;

public partial class LazyPainter
{
    public float setupProgress = 0;
    public static bool yieldOnLoad = true;
    public Part currentSetupPart;
    private Coroutine setupRoutine;

    private float previousTimescale = 1f;
    private Vector3 previousRbVelocity;
    private float userHighlighterLimit;
    private bool userInflightHighlight;

    private List<Part> PartsList => HighLogic.LoadedSceneIsEditor ? EditorLogic.fetch.ship.parts : FlightGlobals.ActiveVessel.Parts;
    private int allRecolourablesCapacity;

    public static ControlTypes controlLock =
        ControlTypes.EDITOR_PAD_PICK_PLACE
        | ControlTypes.EDITOR_GIZMO_TOOLS
        | ControlTypes.EDITOR_PAD_PICK_COPY
        | ControlTypes.EDITOR_ICON_HOVER
        | ControlTypes.EDITOR_ICON_PICK
        | ControlTypes.EDITOR_TAB_SWITCH
        | ControlTypes.EDITOR_MODE_SWITCH
        | ControlTypes.EDITOR_ROOT_REFLOW
        | ControlTypes.EDITOR_SYM_SNAP_UI
        | ControlTypes.EDITOR_UNDO_REDO;

    public void Setup()
    {
        if (Ready)
            return;

        userHighlighterLimit = Highlighter.HighlighterLimit;
        Highlighter.HighlighterLimit = 1f;
        userInflightHighlight = GameSettings.INFLIGHT_HIGHLIGHT;
        GameSettings.INFLIGHT_HIGHLIGHT = true;
        foreach (Part part in PartsList)
            part.SetHighlightType(Part.HighlightType.Disabled);

        if (HighLogic.LoadedSceneIsFlight)
        {
            previousTimescale = Time.timeScale;
            Time.timeScale = 0f;
            GameEvents.onGamePause.Fire();
            KinematicRigidbodies(true);
        }

        LockUI(true);

        if (setupRoutine == default)
            setupRoutine = StartCoroutine(SetupRoutine());
    }

    private IEnumerator SetupRoutine()
    {
        IEnumerator compilePartsEnumerator = Loading.FrameUnlockedCoroutine(PrepareParts());
        while (compilePartsEnumerator.MoveNext())
            yield return null;

        setupRoutine = default;
        Ready = true;
    }

    private IEnumerator PrepareParts()
    {
        int count = 0;
        int total = PartsList.Count;
        int capacity = PartsList.Count;

        // Pre-allocate dictionary if it's too small.
        if (allRecolourablesCapacity < capacity)
        {
            allRecolourables = new Dictionary<Part, RecolourablePart>(capacity);
            allRecolourablesCapacity = capacity;
        }

        foreach (Part part in PartsList)
        {
            currentSetupPart = part;
            RecolourablePart recolour = RecolourablePart.Create(part);

            if (recolour != null)
                allRecolourables.Add(part, recolour);

            count++;
            setupProgress = (float)count / total;

            if (yieldOnLoad)
                yield return null;
        }

        allSections = new HashSet<RecolourableSection>(allRecolourables.Values.Sum(p => p.sections.Length));
        foreach (RecolourablePart recolour in allRecolourables.Values)
            foreach (RecolourableSection section in recolour.sections)
                allSections.Add(section);
    }

    public void Cleanup()
    {
        bool settingUp = setupRoutine != default;
        if ((!Ready && !settingUp) || PartsList == null)
            return;

        Highlighter.HighlighterLimit = userHighlighterLimit;
        GameSettings.INFLIGHT_HIGHLIGHT = userInflightHighlight;

        foreach (Part part in PartsList)
            part.SetHighlightDefault();

        if (setupRoutine != default)
            StopCoroutine(setupRoutine);

        setupRoutine = default;
        Ready = false;
        setupProgress = 0;

        //foreach (RecolourablePart recolour in allRecolourableParts)
        foreach (RecolourablePart recolour in allRecolourables.Values)
            Destroy(recolour);

        allRecolourables.Clear();
        allSections.Clear();
        selectedSections.Clear();

        LockUI(false);

        if (HighLogic.LoadedSceneIsFlight)
        {
            KinematicRigidbodies(false);
            Time.timeScale = previousTimescale;
            GameEvents.onGameUnpause.Fire();
            GameEvents.onVesselWasModified.Fire(FlightGlobals.ActiveVessel);
        }
    }

    private void LockUI(bool locked)
    {
        // Lock controls.

        if (locked)
            InputLockManager.SetControlLock(controlLock, "LazyPainterLock");
        else
            InputLockManager.RemoveControlLock("LazyPainterLock");

        if (HighLogic.LoadedSceneIsFlight)
        {
            // Hide the flight UI.

            if (locked)
                InputLockManager.SetControlLock(ControlTypes.PAUSE | ControlTypes.STAGING | ControlTypes.VESSEL_SWITCHING | ControlTypes.MAP_TOGGLE, "LazyPainterFlightLock");
            else
                InputLockManager.RemoveControlLock("LazyPainterFlightLock");

            UIPartActionController.Instance.Show(!locked);

            foreach (GameObject element in ActionGroupsFlightController.Instance.flightUI)
                element.SetActive(!locked);

            if (PartItemTransfer.Instance)
                PartItemTransfer.Instance.Dismiss(PartItemTransfer.DismissAction.Cancelled, null);

            if (CrewHatchController.fetch)
                CrewHatchController.fetch.ShowHatchTooltip(!locked);
        }
    }

    private void KinematicRigidbodies(bool enable)
    {
        //foreach (Part part in PartsList)
        //    if (part.rb)
        //    {
        //        part.rb.isKinematic = enable;
        //        if (!enable)
        //            part.rb.velocity = previousRbVelocity;
        //    }

        previousRbVelocity = FlightGlobals.ActiveVessel.rb_velocity;
    }
}
