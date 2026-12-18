using UnityEngine;

namespace LazyPainter.UI;

public partial class IMGUI
{
    // Styles.
    private static GUIStyle boxStyle;
    private static GUIStyle nonWrappingLabelStyle;
    private static GUIStyle squareButtonStyle;
    private static GUIStyle buttonStyle;
    private static GUIStyle textBoxStyle;
    private static GUIStyle topButtonStyle;
    private static GUIStyle settingsButtonStyle;
    private static GUIStyle centeredLabelStyle;
    private static GUIStyle toggleLabelStyle;
    private static GUIStyle statusStyle;

    // Colour slot textures.
    private static Texture2D[] colourTextures;

    private const float colourSlotInset = 5f;
    private const float presetSwatchInset = 3f;
    private const float dividerSpacing = 10f;
    private const float dividerInset = 3f;
    private static readonly Color dividerColour = new (0.5f, 0.5f, 0.5f, 0.5f);

    private static GUIStyle hexBlockStyle;
    private static float hexBlockHeight;

    private void InitStyles()
    {
        boxStyle = GUI.skin.GetStyle("Box");

        if (colourTextures == null)
            CreateColourTextures();

        topButtonStyle = new GUIStyle(GUI.skin.GetStyle("Button"))
        {
            fontSize = 12,
            alignment = TextAnchor.MiddleCenter,
            clipping = TextClipping.Overflow,
            padding = new RectOffset(0, 0, 0, 0)
        };

        settingsButtonStyle = new GUIStyle(topButtonStyle)
        {
            contentOffset = useStockSkin ? new Vector2(1, 0) : Vector2.zero
        };

        nonWrappingLabelStyle = new GUIStyle(GUI.skin.button)
        {
            wordWrap = false,
            clipping = TextClipping.Overflow,
            fontSize = 12
        };

        squareButtonStyle = new GUIStyle(GUI.skin.box);

        buttonStyle = GUI.skin.button;

        textBoxStyle = new GUIStyle(GUI.skin.textField)
        {
            alignment = TextAnchor.MiddleCenter
        };

        centeredLabelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter
        };

        toggleLabelStyle = new GUIStyle(GUI.skin.label)
        {
            wordWrap = true,
            alignment = TextAnchor.MiddleLeft,
            stretchWidth = true
        };

        toggleLabelStyle.normal.textColor = GUI.skin.toggle.normal.textColor;
        toggleLabelStyle.hover.textColor = GUI.skin.toggle.hover.textColor;

        statusStyle = new GUIStyle(GUI.skin.label)
        {
            wordWrap = true,
            richText = true
        };

        InitHintStyles();
        SizeHexBlock();
    }

    private static void SizeHexBlock()
    {
        GUIStyle label = GUI.skin.label;
        GUIStyle slider = GUI.skin.horizontalSlider;

        float rowHeight = Mathf.Max(
            LayoutHeight(label, "Saturation", 70),
            LayoutHeight(slider, "mmmm", 0),
            LayoutHeight(textBoxStyle, "255", 0));

        int marginTop = Mathf.Min(label.margin.top, slider.margin.top, textBoxStyle.margin.top);
        int marginBottom = Mathf.Min(label.margin.bottom, slider.margin.bottom, textBoxStyle.margin.bottom);
        int rowGap = Mathf.Max(marginTop, marginBottom);

        hexBlockHeight = (rowHeight * 3) + (rowGap * 2) + marginBottom;
        hexBlockStyle = new GUIStyle { margin = new RectOffset(0, 0, marginTop, 0) };
    }

    private static float LayoutHeight(GUIStyle style, string text, float width)
    {
        GUIContent content = new (text);

        if (style.wordWrap && style.fixedHeight == 0 && width > 0)
            return style.CalcHeight(content, width);

        return Mathf.Ceil(style.CalcSize(content).y);
    }

    private void CreateColourTextures()
    {
        colourTextures =
        [
            new (1, 1, TextureFormat.RGBA32, false),
            new (1, 1, TextureFormat.RGBA32, false),
            new (1, 1, TextureFormat.RGBA32, false),
        ];

        UpdateColourBoxes();
    }

    #region Drawing

    private static Rect Inset(Rect rect, float amount) =>
        Inset(rect, amount, amount);

    private static Rect Inset(Rect rect, float x, float y) =>
        new (rect.x + x, rect.y + y, rect.width - (x * 2f), rect.height - (y * 2f));

    private static void DrawRect(Rect rect, Color colour)
    {
        Color old = GUI.color;
        GUI.color = colour;
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true);
        GUI.color = old;
    }

    #endregion

    public void Refresh()
    {
        UpdateColourBoxes();
    }

    private void UpdateColourBoxes()
    {
        for (int i = 0; i < colourTextures.Length; i++)
        {
            Color colour = Palette.colours.value[i].Colour;
            colour.a = Palette.slotEnabled.value[i] ? 1f : 0.15f;

            colourTextures[i].SetPixel(0, 0, colour);
            colourTextures[i].Apply();
        }
    }
}
