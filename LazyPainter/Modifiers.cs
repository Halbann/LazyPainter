using System;
using UnityEngine;

namespace LazyPainter;

[Flags]
public enum Mod
{
    None = 0,
    Ctrl = 1 << 0,
    Shift = 1 << 1,
    Alt = 1 << 2
}

public static class Modifiers
{
    public static Mod Current =>
        Held(Mod.Ctrl, KeyCode.LeftControl, KeyCode.RightControl)
        | Held(Mod.Shift, KeyCode.LeftShift, KeyCode.RightShift)
        | Held(Mod.Alt, KeyCode.LeftAlt, KeyCode.RightAlt);

    private static Mod Held(Mod mod, KeyCode left, KeyCode right) =>
        Input.GetKey(left) || Input.GetKey(right) ? mod : Mod.None;
}
