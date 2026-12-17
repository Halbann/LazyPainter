using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace LazyPainter;

// Loads and saves every ISetting field on classes marked [Settings].
// Load happens automatically at Startup.Instantly Awake.
[KSPAddon(KSPAddon.Startup.Instantly, true)]
internal class GlobalSettings : MonoBehaviour
{
    private const int settingsVersion = 1;

    private static string ConfigPath =>
        Path.Combine(KSPUtil.ApplicationRootPath, "GameData", "LazyPainter", "PluginData", "settings.cfg");

    // Category name to setting name to setting.
    private static readonly Dictionary<string, Dictionary<string, ISetting>> categories = [];

    protected void Awake() => Load();

    #region Reflection

    private static void FindSettings()
    {
        if (categories.Count > 0)
            return;

        foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
        {
            Settings attribute = type.GetCustomAttribute<Settings>(false);
            if (attribute == null)
                continue;

            if (!categories.TryGetValue(attribute.category, out Dictionary<string, ISetting> settings))
                categories[attribute.category] = settings = [];

            foreach (FieldInfo field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (typeof(ISetting).IsAssignableFrom(field.FieldType))
                    settings.Add(field.Name, (ISetting)field.GetValue(null));
            }
        }
    }

    #endregion

    #region Save and Load

    internal static void Save()
    {
        FindSettings();

        ConfigNode root = new ();
        root.AddValue("version", settingsVersion);

        foreach (KeyValuePair<string, Dictionary<string, ISetting>> category in categories)
        {
            ConfigNode node = root.AddNode(category.Key);

            foreach (KeyValuePair<string, ISetting> setting in category.Value)
                node.AddValue(setting.Key, Format(setting.Value.BoxedValue));
        }

        Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
        root.Save(ConfigPath);
    }

    internal static void Load()
    {
        FindSettings();

        if (!File.Exists(ConfigPath))
            return;

        ConfigNode root = ConfigNode.Load(ConfigPath);

        foreach (KeyValuePair<string, Dictionary<string, ISetting>> category in categories)
        {
            ConfigNode node = root?.GetNode(category.Key);
            if (node == null)
                continue;

            foreach (KeyValuePair<string, ISetting> setting in category.Value)
            {
                string text = node.GetValue(setting.Key);

                if (text != null && TryParse(setting.Key, setting.Value.ValueType, text, out object plain))
                    setting.Value.BoxedValue = plain;
            }
        }
    }

    #endregion

    #region Values

    private static string Format(object plain) => plain switch
    {
        float f => f.ToString("R", CultureInfo.InvariantCulture),
        Vector2 v => FormatFloats(v.x, v.y),
        ModalColour c => FormatFloats(c.Colour.r, c.Colour.g, c.Colour.b, c.Colour.a, c.specular, c.metallic, c.detail),
        Array array => string.Join("; ", array.Cast<object>().Select(Format)),
        _ => Convert.ToString(plain, CultureInfo.InvariantCulture),
    };

    private static bool TryParse(string name, Type type, string text, out object value)
    {
        try
        {
            value = Parse(type, text);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[LazyPainter]: Couldn't read the setting {name}, using the default: {e.Message}");
            value = null;
            return false;
        }
    }

    private static object Parse(Type type, string text)
    {
        if (type.IsEnum)
            return Enum.Parse(type, text);

        if (type.IsArray)
            return ParseArray(type.GetElementType(), text);

        if (type == typeof(Vector2))
        {
            float[] v = ParseFloats(text, 2);
            return new Vector2(v[0], v[1]);
        }

        if (type == typeof(ModalColour))
        {
            float[] v = ParseFloats(text, 7);
            return new ModalColour(new Color(v[0], v[1], v[2], v[3]), v[4], v[5], v[6]);
        }

        return Convert.ChangeType(text, type, CultureInfo.InvariantCulture);
    }

    private static Array ParseArray(Type elementType, string text)
    {
        string[] parts = text.Split(';');
        Array array = Array.CreateInstance(elementType, parts.Length);

        for (int i = 0; i < parts.Length; i++)
            array.SetValue(Parse(elementType, parts[i].Trim()), i);

        return array;
    }

    private static string FormatFloats(params float[] values) =>
        string.Join(", ", values.Select(f => Format(f)));

    private static float[] ParseFloats(string text, int count)
    {
        string[] parts = text.Split(',');
        if (parts.Length != count)
            throw new FormatException($"Expected {count} numbers but found {parts.Length}.");

        return Array.ConvertAll(parts, p => float.Parse(p, CultureInfo.InvariantCulture));
    }

    #endregion
}
