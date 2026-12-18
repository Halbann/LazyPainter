using UnityEngine;
using UnityEngine.EventSystems;

namespace LazyPainter;

public partial class LazyPainter
{
    private const float doubleClickTime = 0.2f;
    private float lastClickTime = 0;

    public Hover hover;

    private void HandleInput()
    {
        hover = FindHover();

        if (Input.GetKeyDown(KeyCode.A) && Input.GetKey(KeyCode.LeftControl))
        {
            selection.SelectAll();
            lastMouseOverSelectionTime = Time.realtimeSinceStartup;
            return;
        }

        if (!Input.GetMouseButtonUp(0) || hover.overUI)
            return;

        Perform(Resolve(Modifiers.Current, IsDoubleClick()));
    }

    private Hover FindHover()
    {
        if (imgui.MouseOverUI() || EventSystem.current.IsPointerOverGameObject())
            return new Hover(true, null, null, null);

        Part part = Mouse.HoveredPart;
        RecolourableSection section = null;

        if (part != null && allRecolourables.TryGetValue(part, out RecolourablePart recolourable))
            recolourable.GetSection(out section);
        else
            recolourable = null;

        return new Hover(false, part, recolourable, section);
    }

    private bool IsDoubleClick()
    {
        if (hover.section == null)
            return false;

        float now = Time.realtimeSinceStartup;
        bool doubleClick = now - lastClickTime < doubleClickTime;
        lastClickTime = now;

        return doubleClick;
    }

    public ClickAction Resolve(Mod mods, bool doubleClick = false) =>
        Resolve(mods, hover, doubleClick);

    public ClickAction Resolve(Mod mods, Hover target, bool doubleClick = false)
    {
        if (target.overUI)
            return ClickAction.None;

        if (target.part == null)
            return mods.HasFlag(Mod.Shift) || selection.Count == 0 ? ClickAction.None : ClickAction.Clear;

        if (mods == (Mod.Shift | Mod.Alt))
            return ClickAction.AddBranch;

        if (target.recolourable == null)
            return ClickAction.ExplainUnpaintable;

        if (target.section == null)
            return ClickAction.None;

        return ResolveSection(target.section, mods, doubleClick);
    }

    private ClickAction ResolveSection(RecolourableSection section, Mod mods, bool doubleClick)
    {
        bool selected = selection.Contains(section);

        return mods switch
        {
            Mod.None when selected && selection.Count == 1 && !section.host.simple => ClickAction.SelectPart,
            Mod.Shift when doubleClick && !section.host.simple => ClickAction.TogglePart,
            Mod.Shift => selected ? ClickAction.RemoveSection : ClickAction.AddSection,
            Mod.Ctrl => selected ? ClickAction.RemoveIdentical : ClickAction.SelectIdentical,
            Mod.Ctrl | Mod.Shift => selected ? ClickAction.RemoveIdentical : ClickAction.AddIdentical,
            Mod.Ctrl | Mod.Alt => selected ? ClickAction.RemoveSameColour : ClickAction.SelectSameColour,
            Mod.Ctrl | Mod.Alt | Mod.Shift => selected ? ClickAction.RemoveSameColour : ClickAction.AddSameColour,
            Mod.Alt => ClickAction.CopyColours,
            _ => ClickAction.SelectSection
        };
    }

    private void Perform(ClickAction action)
    {
        RecolourableSection section = hover.section;

        switch (action)
        {
            case ClickAction.Clear: selection.Clear(); break;
            case ClickAction.SelectSection: selection.SelectOnly(section); break;
            case ClickAction.SelectPart: selection.AddPart(section.host); break;
            case ClickAction.AddSection or ClickAction.RemoveSection: selection.Toggle(section); break;
            case ClickAction.TogglePart: selection.TogglePart(section); break;
            case ClickAction.SelectIdentical: selection.SelectMatchingName(section, additive: false); break;
            case ClickAction.AddIdentical: selection.SelectMatchingName(section, additive: true); break;
            case ClickAction.RemoveIdentical: selection.RemoveMatchingName(section); break;
            case ClickAction.SelectSameColour: selection.SelectMatchingColour(section, additive: false); break;
            case ClickAction.AddSameColour: selection.SelectMatchingColour(section, additive: true); break;
            case ClickAction.RemoveSameColour: selection.RemoveMatchingColour(section); break;
            case ClickAction.AddBranch: selection.AddBranch(hover.part); break;
            case ClickAction.CopyColours: Eyedropper(section); break;
            case ClickAction.ExplainUnpaintable: ExplainUnpaintable(hover.part); break;
        }
    }

    private void ExplainUnpaintable(Part part)
    {
        InstallHelper.Instance.WhyPartNotRecolourable(part);
        StartCoroutine(CoFlashPartHighlightInOut(part, Color.red, 1f / 3f, 1f / 3f, 3f));
    }
}
