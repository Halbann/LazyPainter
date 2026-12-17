using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KSPShaderTools;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LazyPainter;

public partial class LazyPainter
{
    private float lastClickTime = 0;
    public readonly HashSet<RecolourableSection> deselectionQueue = [];

    public void SelectAll()
    {
        DeselectAll();

        foreach (RecolourablePart recolPart in allRecolourables.Values)
            selectedSections.UnionWith(recolPart.sections);

        lastMouseOverVesselTime = Time.realtimeSinceStartup;
        UpdateHighlighting();
    }

    public void DeselectAll() =>
        selectedSections.Clear();

    public void Select(RecolourableSection section) =>
        section.Selection(s => selectedSections.Add(s));

    public void EnqueueDeselect(RecolourableSection section) =>
        section.Selection(s => deselectionQueue.Add(s));

    public void DoDeselect()
    {
        selectedSections.ExceptWith(deselectionQueue);
        deselectionQueue.Clear();
    }

    private void FillSelect(Part root)
    {
        Stack<Part> stack = new ();
        stack.Push(root);

        while (stack.Count > 0)
        {
            Part part = stack.Pop();

            if (allRecolourables.TryGetValue(part, out RecolourablePart recolPart))
                foreach (RecolourableSection section in recolPart.sections)
                    Select(section);

            foreach (Part child in part.children)
                stack.Push(child);
        }
    }

    private struct ModifierState
    {
        public bool ctrl;
        public bool shift;
        public bool alt;

        public static ModifierState Current()
        {
            ModifierState state = new ()
            {
                ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl),
                shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)
            };

            return state;
        }

        public bool Equals(bool ctrl, bool shift, bool alt)
        {
            return this.ctrl == ctrl && this.shift == shift && this.alt == alt;
        }
    }

    private void ForEachMatchingSection(IEnumerable list, bool findStock, RecoloringData matchColour, Action<RecolourableSection> del)
    {
        foreach (RecolourableSection section in list)
        {
            bool isStock = !section.RecolouringEnabled;
            if (!findStock && isStock)
                continue;

            if (findStock && isStock || !findStock && section.module.getSectionColors(string.Empty)[0].IsEqual(matchColour))
                del(section);
        }
    }

    private void Selection()
    {
        // todo: throw this all out.

        if (Input.GetKeyDown(KeyCode.A) && Input.GetKey(KeyCode.LeftControl))
        {
            SelectAll();
            return;
        }

        if (!Input.GetMouseButtonUp(0) || imgui.MouseOverUI() || EventSystem.current.IsPointerOverGameObject())
            return;

        ModifierState modifiers = ModifierState.Current();
        Part hoveredPart = Mouse.HoveredPart;

        if (hoveredPart == null)
        {
            // Clicked empty space without holding shift, clear selection
            if (!modifiers.shift)
            {
                DeselectAll();
                UpdateHighlighting();
            }

            return;
        }

        if (modifiers.Equals(false, true, true))
        {
            FillSelect(hoveredPart);
            UpdateHighlighting();
            return;
        }

        if (!allRecolourables.TryGetValue(hoveredPart, out RecolourablePart hoveredRecolourablePart))
        {
            InstallHelper.Instance.WhyPartNotRecolourable(hoveredPart);
            StartCoroutine(CoFlashPartHighlightInOut(hoveredPart, Color.red, 1f / 3f, 1f / 3f, 3f));
            return;
        }

        hoveredRecolourablePart.GetSection(out RecolourableSection hoveredSection);
        if (hoveredSection == null)
            return;

        // Clicked an already selected part without holding anything down
        if (modifiers.Equals(false, false, false) && selectedSections.Count == 1 && selectedSections.Contains(hoveredSection))
        {
            foreach (RecolourableSection section in hoveredSection.host.sections)
                Select(section);

            UpdateHighlighting();
            return;
        }

        // Control alt click.
        if (modifiers.Equals(true, false, true))
        {
            bool findStock = !hoveredSection.RecolouringEnabled;
            RecoloringData matchColour = hoveredSection.module.getSectionColors(string.Empty)[0];

            // Control alt click on an already selected part, remove all parts with the same colour.
            if (selectedSections.Contains(hoveredSection))
            {
                ForEachMatchingSection(selectedSections, findStock, matchColour, EnqueueDeselect);
                DoDeselect();
            }
            // Control alt click on a new part, add all parts with the same colour.
            else
                ForEachMatchingSection(allSections, findStock, matchColour, Select);

            UpdateHighlighting();
            return;
        }

        // Alt click.
        if (modifiers.Equals(false, false, true))
        {
            Eyedropper(hoveredSection);
            return;
        }

        float previousClickTime = lastClickTime;
        lastClickTime = Time.realtimeSinceStartup;

        // Control click or control shift click.
        if (modifiers.Equals(true, false, false) || modifiers.Equals(true, true, false))
        {
            // control click on an already selected part, remove all parts with the same name
            if (selectedSections.Contains(hoveredSection))
            {
                foreach (RecolourableSection section in selectedSections)
                    if (section.code.Equals(hoveredSection.code, StringComparison.OrdinalIgnoreCase))
                        EnqueueDeselect(section);

                DoDeselect();
            }
            // control click on a new part, select all parts with the same name
            else
            {
                if (!modifiers.shift)
                    DeselectAll();

                foreach (RecolourableSection section in allSections)
                    if (section.code.Equals(hoveredSection.code, StringComparison.OrdinalIgnoreCase))
                        Select(section);
            }

            UpdateHighlighting();
            return;
        }

        // Shift click
        if (modifiers.Equals(false, true, false))
        {
            bool doubleClick = Time.realtimeSinceStartup - previousClickTime < 0.2f;

            // Shift click on an already selected part, remove it
            if (selectedSections.Contains(hoveredSection))
            {
                if (doubleClick && !hoveredSection.host.simple)
                {
                    // Select siblings.
                    foreach (RecolourableSection section in hoveredSection.host.sections)
                        Select(section);
                }
                else
                {
                    EnqueueDeselect(hoveredSection);
                    DoDeselect();
                }
            }
            // Shift click on a new part, add it to the selection
            else
            {
                if (doubleClick && !hoveredSection.host.simple)
                {
                    if (hoveredSection.host.sections.Count(s => !selectedSections.Contains(s)) == 1)
                    {
                        // Deselect siblings.
                        foreach (RecolourableSection section in hoveredSection.host.sections)
                            EnqueueDeselect(section);

                        DoDeselect();
                    }
                    else
                    {
                        // Select siblings.
                        foreach (RecolourableSection section in hoveredSection.host.sections)
                            Select(section);
                    }
                }
                else
                    Select(hoveredSection);
            }

            UpdateHighlighting();
            return;
        }

        // Clicked an unselected part without holding anything down, clear selection and select the part
        DeselectAll();
        Select(hoveredSection);
        UpdateHighlighting();
    }

    private void UpdateHighlighting()
    {
        foreach (RecolourableSection section in allSections)
        {
            bool enable = selectedSections.Contains(section);
            section.Highlight(enable);
            if (!enable) section.Glow(0f);
        }
    }
}
