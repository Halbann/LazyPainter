using System.Collections.Generic;
using UnityEngine;

namespace LazyPainter.UI;

public static class ChangeCheck
{
    private static readonly Stack<bool> outer = new();

    public static void Begin()
    {
        outer.Push(GUI.changed);
        GUI.changed = false;
    }

    public static bool End()
    {
        bool changed = GUI.changed;
        GUI.changed = outer.Pop() || changed;

        return changed;
    }
}
