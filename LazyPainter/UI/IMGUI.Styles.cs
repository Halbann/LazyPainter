using UnityEngine;

namespace LazyPainter.UI;

public partial class IMGUI
{
    // Styles.
    private static GUIStyle boxStyle;
    private static GUIStyle questionStyle;
    private static GUIStyle nonWrappingLabelStyle;
    private static GUIStyle squareButtonStyle;
    private static GUIStyle buttonStyle;
    private static GUIStyle textBoxStyle;
    private static GUIStyle topButtonStyle;
    private static GUIStyle centeredLabelStyle;

    // Colour slot textures.
    private static Texture2D[] colourTextures;

    private void InitStyles()
    {
        boxStyle = GUI.skin.GetStyle("Box");

        colourTextures =
        [
            new (1, 1, TextureFormat.RGBA32, false),
            new (1, 1, TextureFormat.RGBA32, false),
            new (1, 1, TextureFormat.RGBA32, false),
        ];

        UpdateColourBoxes();

        topButtonStyle = new GUIStyle(GUI.skin.GetStyle("Button"))
        {
            fontSize = 12,
            alignment = TextAnchor.MiddleCenter,
            clipping = TextClipping.Overflow
        };

        questionStyle = new GUIStyle(topButtonStyle)
        {
            contentOffset = new Vector2(1, 0)
        };

        nonWrappingLabelStyle = new GUIStyle(GUI.skin.button)
        {
            wordWrap = false,
            clipping = TextClipping.Overflow,
            fontSize = 12
        };

        squareButtonStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 200,
            alignment = TextAnchor.MiddleCenter
        };

        buttonStyle = GUI.skin.button;

        textBoxStyle = new GUIStyle(GUI.skin.textField)
        {
            alignment = TextAnchor.MiddleCenter
        };

        centeredLabelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter
        };
    }

    public void Refresh()
    {
        UpdateColourBoxes();
    }

    private void UpdateColourBoxes()
    {
        for (int i = 0; i < colourTextures.Length; i++)
        {
            Color colour = LazyPainter.colourData.value[i].Colour;
            colour.a = LazyPainter.selectionState.value[i] ? 1f : 0.15f;

            colourTextures[i].SetPixel(0, 0, colour);
            colourTextures[i].Apply();
        }
    }
}
