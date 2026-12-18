using UnityEngine;

namespace LazyPainter.UI;

public partial class IMGUI
{
    private const string primaryColourSlotTooltip = "<b>Left click</b>: edit colour.";
    private const string colourSlotTooltip = primaryColourSlotTooltip + "  <b>Right click</b>: toggle.";
    private const string paintTooltip = "<b>Paint</b>: enable recolouring for selection.";
    private const string cycleMasksTooltip = "<b>Paint</b>: cycle paint mask for selection.";
    private const string clearTooltip = "<b>Clear</b>: remove paint from selection.";
    private const string nothingSelectedTooltip = "Nothing selected. Left click to select.";
    private const float tooltipLingerSeconds = 0.5f;

    private static readonly GUIContent paintContent = new ("Paint", paintTooltip);
    private static readonly GUIContent cycleMasksContent = new ("Paint", cycleMasksTooltip);
    private static readonly GUIContent clearContent = new ("Clear", clearTooltip);
    private static readonly GUIContent closeContent = new ("x", "Close.");
    private static readonly GUIContent settingsContent = new ("s", "Settings.");
    private static readonly GUIContent helpContent = new ("i", "Help.");

    private static readonly GUIContent[] colourSlotContents =
    [
        new ("", primaryColourSlotTooltip),
        new ("", colourSlotTooltip),
        new ("", colourSlotTooltip),
    ];

    private string statusText = "";
    private string lastTooltip = "";
    private float lastTooltipTime = -1f;

    private int paintedCount;
    private bool paintedCountDirty = true;
    private int summaryPainted = -1;
    private int summaryTotal = -1;
    private string summary = "";

    private void StatusBar()
    {
        if (Event.current.type == EventType.Layout)
            statusText = StatusText();

        GUILayout.BeginVertical(boxStyle);
        GUILayout.Label(statusText, statusStyle);
        GUILayout.EndVertical();

        if (Event.current.type == EventType.Repaint)
            CaptureTooltip();
    }

    private void CaptureTooltip()
    {
        if (string.IsNullOrEmpty(GUI.tooltip))
            return;

        lastTooltip = GUI.tooltip;
        lastTooltipTime = Time.realtimeSinceStartup;
    }

    private string StatusText()
    {
        if (Time.realtimeSinceStartup - lastTooltipTime < tooltipLingerSeconds)
            return lastTooltip;

        return SelectionSummary();
    }

    private string SelectionSummary()
    {
        int total = lp.selection.Count;

        if (total == 0)
            return nothingSelectedTooltip;

        if (paintedCount != summaryPainted || total != summaryTotal)
        {
            summaryPainted = paintedCount;
            summaryTotal = total;
            summary = $"{paintedCount} painted, {total - paintedCount} unpainted.";
        }

        return summary;
    }

    private void MarkPaintedCountDirty() =>
        paintedCountDirty = true;

    private void CountPainted()
    {
        if (!paintedCountDirty || Event.current.type != EventType.Layout)
            return;

        paintedCountDirty = false;
        paintedCount = 0;

        foreach (RecolourableSection section in lp.selection)
            if (section.RecolouringEnabled)
                paintedCount++;
    }
}
