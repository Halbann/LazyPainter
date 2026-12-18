using UnityEngine;

namespace LazyPainter.UI;

public partial class IMGUI
{
    public static readonly Setting<bool> useStockSkin = true;

    private static GUISkin unitySkin;
    private static GUISkin stockSkin;
    private static GUISkin stylesSkin;

    private static GUISkin StockSkin => stockSkin ??= CreateStockSkin();

    private GUISkin BeginSkin()
    {
        GUISkin previous = GUI.skin;
        unitySkin ??= previous;

        GUI.skin = useStockSkin ? StockSkin : unitySkin;

        if (GUI.skin != stylesSkin)
        {
            InitStyles();
            stylesSkin = GUI.skin;
        }

        return previous;
    }

    private static GUISkin CreateStockSkin()
    {
        GUISkin skin = Instantiate(HighLogic.Skin);
        skin.name = "LazyPainterStockSkin";

        skin.box.padding = new RectOffset(6, 6, 6, 6);
        skin.box.margin = new RectOffset(4, 4, 4, 4);

        skin.textField.alignment = TextAnchor.MiddleLeft;

        skin.scrollView.padding = new RectOffset(0, 0, 0, 0);
        skin.scrollView.margin = new RectOffset(0, 0, 0, 0);
        skin.scrollView.normal.background = null;

        return skin;
    }
}
