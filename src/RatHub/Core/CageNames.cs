using System.Collections.Generic;
using System.Linq;

namespace RatHub.Core;

/// <summary>Cage names on screen. Two cages of the same size get a number each, so the player can tell them apart.</summary>
public static class CageNames
{
    public static IReadOnlyList<string> Numbered(IReadOnlyList<string> names)
    {
        var totals = names.GroupBy(name => name).ToDictionary(group => group.Key, group => group.Count());
        var seen = new Dictionary<string, int>();
        var numbered = new List<string>(names.Count);

        foreach (var name in names)
        {
            if (totals[name] == 1)
            {
                numbered.Add(name);

                continue;
            }

            seen[name] = seen.TryGetValue(name, out var count) ? count + 1 : 1;
            numbered.Add(name + " " + seen[name]);
        }

        return numbered;
    }
}

/// <summary>What one press did, in the words the player sees.</summary>
public readonly record struct Outcome(bool IsDone, string Text);
