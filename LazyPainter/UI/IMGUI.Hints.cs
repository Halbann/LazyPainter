using UnityEngine;

namespace LazyPainter.UI;

public partial class IMGUI
{
    public static readonly Setting<bool> showHints = true;
    public static readonly Setting<bool> centreHints = true;

    private const float clickHintOpacity = 0.85f;
    private const float keyHintOpacity = 0.65f;
    private const float hintBarMargin = 12f;
    private const float hintBoxGap = 8f;
    private const float hintCapGap = 2f;
    private const float hintLabelGap = 6f;
    private const float hintSeparatorMargin = 10f;
    private const float hintSeparatorWidth = 1f;
    private const int maxHintItems = 24;
    private const float hintSettleSeconds = 0.2f;

    private static readonly Color separatorColour = new (1f, 1f, 1f, 0.25f);

    private static readonly GUIContent[] actionHints =
    [
        new (""),
        new ("Clear selection"),
        new ("Select"),
        new ("Select whole part"),
        new ("Add"),
        new ("Remove"),
        new ("Toggle whole part"),
        new ("Select identical"),
        new ("Add identical"),
        new ("Remove identical"),
        new ("Select same colour"),
        new ("Add same colour"),
        new ("Remove same colour"),
        new ("Add part and children"),
        new ("Copy colours"),
        new ("Why can't I paint this?"),
    ];

    private static readonly Mod[] hintModifiers = [Mod.Ctrl, Mod.Shift, Mod.Alt];
    private static readonly GUIContent[] modifierCaps = [new ("Ctrl"), new ("Shift"), new ("Alt")];
    private static readonly GUIContent clickCap = new ("LMB");
    private static readonly GUIContent doubleClickCap = new ("2x LMB");
    private static readonly GUIContent selectAllCap = new ("A");
    private static readonly GUIContent selectAllHint = new ("Select all");

    private struct HintItem
    {
        public GUIContent content;
        public GUIStyle style;
        public float x;
        public float width;
        public bool separator;
    }

    private readonly HintItem[] hintItems = new HintItem[maxHintItems];
    private int hintItemCount;
    private int hintKey = -1;
    private Hover hintHover;
    private Hover pendingHover;
    private float pendingHoverTime;
    private float hintWidth;
    private int keyItemStart;
    private float clickBoxWidth;
    private float keyBoxStart;
    private bool newHintBox;

    #region Drawing

    private void HintBar()
    {
        if (!showHints || !lp.Ready)
            return;

        if (Event.current.type == EventType.Layout)
            UpdateHints();

        if (Event.current.type != EventType.Repaint || lp.hover.overUI || hintItemCount == 0)
            return;

        RectOffset padding = hintBarStyle.padding;
        float width = hintWidth + padding.horizontal;
        float height = hintHeight + padding.vertical;
        float left = centreHints ? (Screen.width - width) / 2f : hintBarMargin;
        Rect bar = new (left, Screen.height - height - hintBarMargin, width, height);

        Color previousColour = GUI.color;
        Color previousBackground = GUI.backgroundColor;
        GUI.backgroundColor = HintBarTint;

        if (keyItemStart > 0)
            HintBox(new Rect(left, bar.y, clickBoxWidth + padding.horizontal, height), clickHintOpacity);

        if (hintItemCount > keyItemStart)
            HintBox(new Rect(left + keyBoxStart, bar.y, hintWidth - keyBoxStart + padding.horizontal, height), keyHintOpacity);

        GUI.backgroundColor = previousBackground;
        DrawHintItems(bar, padding);
        GUI.color = previousColour;
    }

    private static void HintBox(Rect rect, float opacity)
    {
        SetHintOpacity(opacity);
        GUI.Box(rect, GUIContent.none, hintBarStyle);
    }

    private void DrawHintItems(Rect bar, RectOffset padding)
    {
        float x = bar.x + padding.left;
        float y = bar.y + padding.top;
        SetHintOpacity(clickHintOpacity);

        for (int i = 0; i < hintItemCount; i++)
        {
            if (i == keyItemStart)
                SetHintOpacity(keyHintOpacity);

            ref HintItem item = ref hintItems[i];

            if (item.separator)
                HintSeparator(x + item.x, bar);
            else
                GUI.Label(new Rect(x + item.x, y, item.width, hintHeight), item.content, item.style);
        }
    }

    private static void SetHintOpacity(float opacity) =>
        GUI.color = new Color(1f, 1f, 1f, opacity);

    private static void HintSeparator(float x, Rect bar)
    {
        Color previous = GUI.color;
        GUI.color = previous * separatorColour;
        GUI.DrawTexture(new Rect(x, bar.y + 4f, hintSeparatorWidth, bar.height - 8f), Texture2D.whiteTexture);
        GUI.color = previous;
    }

    #endregion

    #region Content

    private void UpdateHints()
    {
        SettleHintHover();

        Mod mods = Modifiers.Current;
        ClickAction click = lp.Resolve(mods, hintHover);
        ClickAction doubleClick = lp.Resolve(mods, hintHover, doubleClick: true);
        int key = HintKey(mods, click, doubleClick);

        if (key == hintKey)
            return;

        hintKey = key;
        hintItemCount = 0;
        hintWidth = 0f;
        newHintBox = false;

        AddHeldKeys(mods, click);
        AddExtraGestures(mods, click, doubleClick);
        StartKeyBox();
        AddModifierHints(mods, click);

        if (hintItemCount == keyItemStart)
            hintWidth = clickBoxWidth;
    }

    private void SettleHintHover()
    {
        Hover live = lp.hover;
        float now = Time.realtimeSinceStartup;

        if (live.overUI != pendingHover.overUI || live.part != pendingHover.part || live.section != pendingHover.section)
        {
            pendingHover = live;
            pendingHoverTime = now;
        }

        if (hintHover.part == null || now - pendingHoverTime >= hintSettleSeconds)
            hintHover = pendingHover;
    }

    private int HintKey(Mod mods, ClickAction click, ClickAction doubleClick)
    {
        int key = (int)mods | (int)click << 3 | (int)doubleClick << 8;

        for (int i = 0; i < hintModifiers.Length; i++)
            key |= (int)lp.Resolve(mods | hintModifiers[i], hintHover) << (13 + i * 5);

        return key;
    }

    private void AddHeldKeys(Mod mods, ClickAction click)
    {
        for (int i = 0; i < hintModifiers.Length; i++)
            if (mods.HasFlag(hintModifiers[i]))
                AddCap(modifierCaps[i], hintCapHeldStyle);

        if (click == ClickAction.None)
            return;

        AddCap(clickCap, hintCapStyle);
        AddLabel(actionHints[(int)click]);
    }

    private void AddExtraGestures(Mod mods, ClickAction click, ClickAction doubleClick)
    {
        if (doubleClick != click && doubleClick != ClickAction.None)
            AddPair(doubleClickCap, actionHints[(int)doubleClick]);

        if (mods == Mod.Ctrl)
            AddPair(selectAllCap, selectAllHint);
    }

    private void AddModifierHints(Mod mods, ClickAction click)
    {
        for (int i = 0; i < hintModifiers.Length; i++)
        {
            Mod mod = hintModifiers[i];

            if (mods.HasFlag(mod))
                continue;

            ClickAction action = lp.Resolve(mods | mod, hintHover);

            if (action != click && action != ClickAction.None)
                AddPair(modifierCaps[i], actionHints[(int)action]);
        }
    }

    #endregion

    #region Items

    private void StartKeyBox()
    {
        keyItemStart = hintItemCount;
        clickBoxWidth = hintWidth;
        keyBoxStart = hintItemCount == 0 ? 0f : hintWidth + hintBarStyle.padding.right + hintBoxGap + hintBarStyle.padding.left;
        hintWidth = keyBoxStart;
        newHintBox = true;
    }

    private void AddPair(GUIContent cap, GUIContent label)
    {
        AddSeparator();
        AddCap(cap, hintCapStyle);
        AddLabel(label);
    }

    private void AddCap(GUIContent content, GUIStyle style) =>
        AddItem(content, style, hintCapGap, separator: false);

    private void AddLabel(GUIContent content) =>
        AddItem(content, hintLabelStyle, hintLabelGap, separator: false);

    private void AddSeparator()
    {
        if (hintItemCount > 0 && !newHintBox)
            AddItem(GUIContent.none, null, hintSeparatorMargin, separator: true);
    }

    private void AddItem(GUIContent content, GUIStyle style, float gapBefore, bool separator)
    {
        if (hintItemCount == maxHintItems)
            return;

        bool afterSeparator = hintItemCount > 0 && hintItems[hintItemCount - 1].separator;
        float x = hintItemCount == 0 || newHintBox ? hintWidth : hintWidth + (afterSeparator ? hintSeparatorMargin : gapBefore);
        float width = separator ? hintSeparatorWidth : style.CalcSize(content).x;
        newHintBox = false;

        hintItems[hintItemCount++] = new HintItem { content = content, style = style, x = x, width = width, separator = separator };
        hintWidth = x + width;
    }

    #endregion
}
