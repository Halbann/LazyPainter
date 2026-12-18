using KSP.UI.TooltipTypes;
using UnityEngine;
using UnityEngine.UI;

namespace LazyPainter.UI;

public partial class IMGUI
{
    private static readonly Color heldKeyColour = new (1f, 0.82f, 0.3f, 1f);
    private static readonly Color stockHeldKeyColour = new (0.45f, 0.85f, 1f, 1f);
    private static readonly Color stockHintTextColour = new (0.992f, 0.851f, 0.004f, 1f);
    private static readonly Color stockTooltipTint = new (1f, 1f, 1f, 0.784f);

    private static Texture2D stockTooltipTexture;
    private static Vector4 stockTooltipBorder;

    private static GUIStyle hintBarStyle;
    private static GUIStyle hintCapStyle;
    private static GUIStyle hintCapHeldStyle;
    private static GUIStyle hintLabelStyle;
    private static float hintHeight;

    private static Color HintBarTint =>
        stockTooltipTexture != null ? stockTooltipTint : Color.white;

    private void InitHintStyles()
    {
        hintBarStyle = HintBarStyle();
        hintCapStyle = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, wordWrap = false, padding = new RectOffset(6, 6, 2, 2), margin = new RectOffset() };
        hintCapStyle.normal.textColor = Color.white;
        hintCapStyle.hover = hintCapStyle.active = hintCapStyle.focused = hintCapStyle.normal;
        hintCapHeldStyle = new GUIStyle(hintCapStyle);
        hintCapHeldStyle.normal.textColor = useStockSkin ? stockHeldKeyColour : heldKeyColour;
        hintLabelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, wordWrap = false, padding = new RectOffset(), margin = new RectOffset() };

        if (useStockSkin)
        {
            hintLabelStyle.normal.textColor = stockHintTextColour;
            hintLabelStyle.fontStyle = FontStyle.Bold;
        }

        hintHeight = Mathf.Max(hintCapStyle.CalcSize(clickCap).y, hintLabelStyle.CalcSize(clickCap).y);
        hintKey = -1;
    }

    private static GUIStyle HintBarStyle()
    {
        GUIStyle style = new (GUI.skin.box) { padding = new RectOffset(8, 8, 5, 5) };

        if (!FindStockTooltip())
            return style;

        style.normal.background = stockTooltipTexture;
        style.border = new RectOffset((int)stockTooltipBorder.x, (int)stockTooltipBorder.z, (int)stockTooltipBorder.w, (int)stockTooltipBorder.y);
        style.hover = style.active = style.focused = style.normal;

        return style;
    }

    private static bool FindStockTooltip()
    {
        if (stockTooltipTexture != null)
            return true;

        foreach (Tooltip_Text tooltip in Resources.FindObjectsOfTypeAll<Tooltip_Text>())
        {
            Image image = tooltip.GetComponent<Image>();

            if (image == null || image.sprite == null)
                continue;

            stockTooltipTexture = image.sprite.texture;
            stockTooltipBorder = image.sprite.border;

            return true;
        }

        return false;
    }
}
