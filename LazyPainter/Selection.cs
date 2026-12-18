using KSPShaderTools;
using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyPainter;

public class Selection
{
    private readonly HashSet<RecolourableSection> selected = [];
    private readonly List<RecolourableSection> all = [];
    private Dictionary<Part, RecolourablePart> parts = [];

    public event Action Changed;

    public int Count => selected.Count;
    public IReadOnlyList<RecolourableSection> All => all;

    public bool Contains(RecolourableSection section) =>
        selected.Contains(section);

    public HashSet<RecolourableSection>.Enumerator GetEnumerator() =>
        selected.GetEnumerator();

    #region Lifecycle

    public void Load(Dictionary<Part, RecolourablePart> parts)
    {
        Unload();
        this.parts = parts;

        foreach (RecolourablePart part in parts.Values)
            all.AddRange(part.sections);
    }

    public void Unload()
    {
        selected.Clear();
        all.Clear();
    }

    #endregion

    #region Operations

    public void Clear()
    {
        selected.Clear();
        Changed?.Invoke();
    }

    public void SelectAll()
    {
        selected.UnionWith(all);
        Changed?.Invoke();
    }

    public void SelectOnly(RecolourableSection section)
    {
        selected.Clear();
        Add(section);
        Changed?.Invoke();
    }

    public void Toggle(RecolourableSection section)
    {
        if (selected.Contains(section))
            Remove(section);
        else
            Add(section);

        Changed?.Invoke();
    }

    public void AddPart(RecolourablePart part)
    {
        Add(part.sections);
        Changed?.Invoke();
    }

    public void TogglePart(RecolourableSection section)
    {
        RecolourableSection[] siblings = section.host.sections;
        bool wasWholePart = !selected.Contains(section) && siblings.Count(s => !selected.Contains(s)) == 1;

        if (wasWholePart)
            Remove(siblings);
        else
            Add(siblings);

        Changed?.Invoke();
    }

    public void AddBranch(Part root)
    {
        Stack<Part> stack = new ();
        stack.Push(root);

        while (stack.Count > 0)
        {
            Part part = stack.Pop();

            if (parts.TryGetValue(part, out RecolourablePart recolourable))
                Add(recolourable.sections);

            foreach (Part child in part.children)
                stack.Push(child);
        }

        Changed?.Invoke();
    }

    public void SelectMatchingName(RecolourableSection section, bool additive) =>
        SelectMatching(MatchingName(section), additive);

    public void RemoveMatchingName(RecolourableSection section) =>
        RemoveMatching(MatchingName(section));

    public void SelectMatchingColour(RecolourableSection section, bool additive) =>
        SelectMatching(MatchingColour(section), additive);

    public void RemoveMatchingColour(RecolourableSection section) =>
        RemoveMatching(MatchingColour(section));

    private void SelectMatching(Predicate<RecolourableSection> match, bool additive)
    {
        if (!additive)
            selected.Clear();

        Add(all.FindAll(match));
        Changed?.Invoke();
    }

    private void RemoveMatching(Predicate<RecolourableSection> match)
    {
        Remove(all.FindAll(s => selected.Contains(s) && match(s)));
        Changed?.Invoke();
    }

    private static Predicate<RecolourableSection> MatchingName(RecolourableSection section) =>
        s => s.code.Equals(section.code, StringComparison.OrdinalIgnoreCase);

    private static Predicate<RecolourableSection> MatchingColour(RecolourableSection section)
    {
        bool painted = section.RecolouringEnabled;
        RecoloringData colour = PrimaryColour(section);

        return s => s.RecolouringEnabled == painted && (!painted || PrimaryColour(s).IsEqual(colour));
    }

    private static RecoloringData PrimaryColour(RecolourableSection section) =>
        section.module.getSectionColors(string.Empty)[0];

    #endregion

    #region Primitives

    private void Add(RecolourableSection section) =>
        section.ForEachLinked(s => selected.Add(s));

    private void Add(IEnumerable<RecolourableSection> sections)
    {
        foreach (RecolourableSection section in sections)
            Add(section);
    }

    private void Remove(RecolourableSection section) =>
        section.ForEachLinked(s => selected.Remove(s));

    private void Remove(IEnumerable<RecolourableSection> sections)
    {
        foreach (RecolourableSection section in sections)
            Remove(section);
    }

    #endregion
}
