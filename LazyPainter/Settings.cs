using System;
using System.Collections.Generic;

namespace LazyPainter;

public interface ISetting
{
    object BoxedValue { get; set; }
    Type ValueType { get; }
    bool IsDefault { get; }
    void Revert();
}

public interface IConstraint<T>
{
    T Apply(T value);
}

public class Setting<T> : ISetting
{
    public T value;
    public readonly T defaultValue;
    private readonly IConstraint<T> constraint;

    public Setting(T value, IConstraint<T> constraint = null)
    {
        this.constraint = constraint;
        this.value = defaultValue = Constrain(value);
    }

    public object BoxedValue
    {
        get => value;
        set => Set((T)value);
    }

    public Type ValueType => typeof(T);

    public bool IsDefault => EqualityComparer<T>.Default.Equals(value, defaultValue);

    public void Revert() => value = defaultValue;

    public void Set(T value) => this.value = Constrain(value);

    private T Constrain(T value) => constraint != null ? constraint.Apply(value) : value;

    public static implicit operator T(Setting<T> setting) => setting.value;

    public static implicit operator Setting<T>(T value) => new (value);
}

public sealed class IntRange(int min, int max) : IConstraint<int>
{
    public int Apply(int input) => Math.Min(Math.Max(input, min), max);
}

[AttributeUsage(AttributeTargets.Class)]
public class Settings : Attribute
{
    public string category = "Misc";
}
