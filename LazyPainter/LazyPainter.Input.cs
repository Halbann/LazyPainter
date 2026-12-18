using UnityEngine;
using UnityEngine.EventSystems;

namespace LazyPainter;

public partial class LazyPainter
{
    private const float doubleClickTime = 0.2f;
    private float lastClickTime = 0;

    private void HandleInput()
    {
        if (Input.GetKeyDown(KeyCode.A) && Input.GetKey(KeyCode.LeftControl))
        {
            selection.SelectAll();
            lastMouseOverSelectionTime = Time.realtimeSinceStartup;
            return;
        }

        if (!Input.GetMouseButtonUp(0) || imgui.MouseOverUI() || EventSystem.current.IsPointerOverGameObject())
            return;

        Part part = Mouse.HoveredPart;

        if (part != null)
            ClickPart(part);
        else if (!Modifiers.Current.HasFlag(Mod.Shift))
            selection.Clear();
    }

    private void ClickPart(Part part)
    {
        if (Modifiers.Current == (Mod.Shift | Mod.Alt))
        {
            selection.AddBranch(part);
            return;
        }

        if (!allRecolourables.TryGetValue(part, out RecolourablePart recolourable))
        {
            InstallHelper.Instance.WhyPartNotRecolourable(part);
            StartCoroutine(CoFlashPartHighlightInOut(part, Color.red, 1f / 3f, 1f / 3f, 3f));
            return;
        }

        recolourable.GetSection(out RecolourableSection section);

        if (section != null)
            ClickSection(section);
    }

    private void ClickSection(RecolourableSection section)
    {
        float now = Time.realtimeSinceStartup;
        bool doubleClick = now - lastClickTime < doubleClickTime;
        lastClickTime = now;

        switch (Modifiers.Current)
        {
            case Mod.None when selection.Count == 1 && selection.Contains(section):
                selection.AddPart(section.host);
                break;
            case Mod.Shift when doubleClick && !section.host.simple:
                selection.TogglePart(section);
                break;
            case Mod.Shift:
                selection.Toggle(section);
                break;
            case Mod.Ctrl:
                selection.ToggleMatchingName(section);
                break;
            case Mod.Ctrl | Mod.Shift:
                selection.ToggleMatchingName(section, additive: true);
                break;
            case Mod.Ctrl | Mod.Alt:
                selection.ToggleMatchingColour(section);
                break;
            case Mod.Ctrl | Mod.Alt | Mod.Shift:
                selection.ToggleMatchingColour(section, additive: true);
                break;
            case Mod.Alt:
                Eyedropper(section);
                break;
            default:
                selection.SelectOnly(section);
                break;
        }
    }
}
