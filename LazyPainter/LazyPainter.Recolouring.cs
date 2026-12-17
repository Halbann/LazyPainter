using System.Collections;
using KSPShaderTools;
using UnityEngine;

namespace LazyPainter;

[Settings(category = "Colours")]
public partial class LazyPainter
{
    // Colour settings.

    public static readonly Setting<ModalColour[]> colourData = new (
    [
        new (XKCDColors.PaleGrey, 0.5f, 0, 1f),
        new (XKCDColors.GreyBlue, 0.5f, 0, 1f),
        new (XKCDColors.DarkGrey, 0.5f, 0, 1f)
    ]);

    public static readonly Setting<bool[]> selectionState = new ([true, false, false]);
    public static readonly Setting<int> editingColour = new (0, new IntRange(0, 2));

    public void EnableRecolouring(bool enable, bool apply = true)
    {
        //https://github.com/shadowmage45/TexturesUnlimited/blob/ff1a460262d3aae884fb54fb32e7864b4255531b/Plugin/SSTUTools/KSPShaderTools/GUI/CraftRecolorGUI.cs#L573
        //https://github.com/shadowmage45/TexturesUnlimited/blob/ff1a460262d3aae884fb54fb32e7864b4255531b/Plugin/SSTUTools/KSPShaderTools/Module/KSPTextureSwitch.cs#L124
        //https://github.com/shadowmage45/TexturesUnlimited/blob/ff1a460262d3aae884fb54fb32e7864b4255531b/Plugin/SSTUTools/KSPShaderTools/Util/Utils.cs#L802

        // if !enable, set all selected back to stock and return.

        if (!enable)
        {
            foreach (RecolourableSection section in selectedSections)
                section.Revert();

            return;
        }

        // set all selected to recolourable.

        foreach (RecolourableSection section in selectedSections)
        {
            if (apply || !section.RecolouringEnabled)
                section.Enable();
        }

        if (enable && apply)
            ApplyRecolouring();
    }

    public void ApplyRecolouring()
    {
        RecoloringData[] apply = new RecoloringData[colourData.value.Length];
        for (int i = 0; i < colourData.value.Length; i++)
        {
            int slot = selectionState.value[i] ? i : ((i == 2 && selectionState.value[1]) ? 1 : 0);
            apply[i] = (RecoloringData)colourData.value[slot];
        }

        foreach (RecolourableSection section in selectedSections)
            section?.module.setSectionColors(string.Empty, apply);
    }

    public void Eyedropper(RecolourableSection section)
    {

        IRecolorable switcher = section.module;
        if (switcher == null)
            return;

        RecoloringData[] colours = switcher.getSectionColors(string.Empty);

        for (int i = 0; i < colourData.value.Length; i++)
            colourData.value[i] = colours[i];

        selectionState.value = [
            true,
            !colours[0].IsEqual(colours[1]),
            !colours[1].IsEqual(colours[1]) && !colours[0].IsEqual(colours[2])
        ];

        StartCoroutine(FlashSection(section));
        imgui.Refresh();
        ApplyRecolouring();
    }

    public IEnumerator FlashSection(RecolourableSection section)
    {
        section.Highlighter.FlashingOn();

        yield return new WaitForSecondsRealtime(0.5f);

        section.Highlighter.FlashingOff();
    }

    public RecoloringDataPreset ExportColourPreset() =>
        (RecoloringDataPreset)colourData.value[editingColour];
}
