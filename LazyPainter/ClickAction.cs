namespace LazyPainter;

public enum ClickAction
{
    None,
    Clear,
    SelectSection,
    SelectPart,
    AddSection,
    RemoveSection,
    TogglePart,
    SelectIdentical,
    AddIdentical,
    RemoveIdentical,
    SelectSameColour,
    AddSameColour,
    RemoveSameColour,
    AddBranch,
    CopyColours,
    ExplainUnpaintable
}

public readonly struct Hover
{
    public readonly bool overUI;
    public readonly Part part;
    public readonly RecolourablePart recolourable;
    public readonly RecolourableSection section;

    public Hover(bool overUI, Part part, RecolourablePart recolourable, RecolourableSection section)
    {
        this.overUI = overUI;
        this.part = part;
        this.recolourable = recolourable;
        this.section = section;
    }
}
