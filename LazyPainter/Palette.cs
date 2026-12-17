using KSPShaderTools;

namespace LazyPainter;

[Settings(category = "Colours")]
public static class Palette
{
    public const int SlotCount = 3;

    public static readonly Setting<ModalColour[]> colours = new (
    [
        new (XKCDColors.PaleGrey, 0.5f, 0, 1f),
        new (XKCDColors.GreyBlue, 0.5f, 0, 1f),
        new (XKCDColors.DarkGrey, 0.5f, 0, 1f)
    ]);

    public static readonly Setting<bool[]> slotEnabled = new ([true, false, false]);
    public static readonly Setting<int> editingSlot = new (0, new IntRange(0, SlotCount - 1));

    public static ModalColour EditingColour
    {
        get => colours.value[editingSlot];
        set => colours.value[editingSlot] = value;
    }

    public static RecoloringData[] ToPaint()
    {
        RecoloringData[] paint = new RecoloringData[SlotCount];

        for (int i = 0; i < SlotCount; i++)
            paint[i] = (RecoloringData)colours.value[SourceSlot(i)];

        return paint;
    }

    private static int SourceSlot(int slot)
    {
        if (slotEnabled.value[slot])
            return slot;

        return slot == 2 && slotEnabled.value[1] ? 1 : 0;
    }

    public static void CopyFrom(RecoloringData[] paint)
    {
        for (int i = 0; i < SlotCount; i++)
            colours.value[i] = paint[i];

        slotEnabled.value = [
            true,
            !paint[0].IsEqual(paint[1]),
            !paint[1].IsEqual(paint[1]) && !paint[0].IsEqual(paint[2])
        ];
    }
}
