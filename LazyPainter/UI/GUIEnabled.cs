using System.Collections.Generic;
using UnityEngine;

namespace LazyPainter.UI;

public static class GUIEnabled
{
    private static readonly Stack<bool> states = new();

    public static void Push(bool enabled)
    {
        states.Push(GUI.enabled);
        GUI.enabled = GUI.enabled && enabled;
    }

    public static void Pop() =>
        GUI.enabled = states.Pop();
}
