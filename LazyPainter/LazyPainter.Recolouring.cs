using System.Collections;
using KSPShaderTools;
using UnityEngine;

namespace LazyPainter;

public partial class LazyPainter
{
    public void EnableRecolouring(bool enable, bool apply = true)
    {
        //https://github.com/shadowmage45/TexturesUnlimited/blob/ff1a460262d3aae884fb54fb32e7864b4255531b/Plugin/SSTUTools/KSPShaderTools/GUI/CraftRecolorGUI.cs#L573
        //https://github.com/shadowmage45/TexturesUnlimited/blob/ff1a460262d3aae884fb54fb32e7864b4255531b/Plugin/SSTUTools/KSPShaderTools/Module/KSPTextureSwitch.cs#L124
        //https://github.com/shadowmage45/TexturesUnlimited/blob/ff1a460262d3aae884fb54fb32e7864b4255531b/Plugin/SSTUTools/KSPShaderTools/Util/Utils.cs#L802

        // if !enable, set all selected back to stock and return.

        if (!enable)
        {
            using (QuietLogs.Begin())
            {
                foreach (RecolourableSection section in selection)
                    section.Revert();
            }

            RecolouringChanged?.Invoke();
            return;
        }

        // set all selected to recolourable.

        using (QuietLogs.Begin())
        {
            foreach (RecolourableSection section in selection)
            {
                if (apply || !section.RecolouringEnabled)
                    section.Enable();
            }

            if (enable && apply)
                ApplyRecolouring();
        }

        RecolouringChanged?.Invoke();
    }

    public void ApplyRecolouring()
    {
        RecoloringData[] paint = Palette.ToPaint();

        using (QuietLogs.Begin())
        {
            foreach (RecolourableSection section in selection)
                section?.module.setSectionColors(string.Empty, paint);
        }
    }

    public void Eyedropper(RecolourableSection section)
    {
        IRecolorable switcher = section.module;
        if (switcher == null)
            return;

        Palette.CopyFrom(switcher.getSectionColors(string.Empty));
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
}
