using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Prima.UI.Layout;

/// <summary>
/// The rail's Routines key, lit on every routine screen: the list (routines) and a routine's page (routines/…), and the routine
/// followed, asking for one, a request and an activity of one (routine, routine/…), an exercise or a drill opened from a routine
/// among them (its address carries the routine's run: exercises/…?execution=…).
/// </summary>
public sealed class RoutinesNavLink : NavLink
{
    [Inject] private NavigationManager Nav { get; set; } = default!;

    protected override bool ShouldMatch(string uriAbsolute)
    {
        if (base.ShouldMatch(uriAbsolute)) return true;

        var path = Nav.ToBaseRelativePath(uriAbsolute).Split('?', '#')[0];
        return path == "routine" || path.StartsWith("routine/", StringComparison.Ordinal) || FromARoutine(Nav, uriAbsolute);
    }

    /// <summary>Whether the address is an exercise's or a drill's opened from a routine: it carries the routine's run.</summary>
    internal static bool FromARoutine(NavigationManager nav, string uriAbsolute)
    {
        var relative = nav.ToBaseRelativePath(uriAbsolute).Split('#')[0];
        var query = relative.IndexOf('?') is >= 0 and var at ? relative[(at + 1)..] : "";
        return (relative.StartsWith("exercises/", StringComparison.Ordinal) || relative.StartsWith("drills/", StringComparison.Ordinal))
            && query.Split('&').Any(p => p.StartsWith("execution=", StringComparison.Ordinal) && p.Length > "execution=".Length);
    }
}

/// <summary>
/// The rail's Settings key, lit on Settings and on the tools it holds in its Tools tab: the glossary, the metronome, the
/// keyboard check and the timing (tools/…).
/// </summary>
public sealed class SettingsNavLink : NavLink
{
    [Inject] private NavigationManager Nav { get; set; } = default!;

    protected override bool ShouldMatch(string uriAbsolute)
    {
        if (base.ShouldMatch(uriAbsolute)) return true;

        var path = Nav.ToBaseRelativePath(uriAbsolute).Split('?', '#')[0];
        return path is "tools" or "glossary" || path.StartsWith("tools/", StringComparison.Ordinal);
    }
}

/// <summary>
/// A rail key for a kind of practice (Exercises), lit on its screens but for one opened from a routine, which lights the
/// Routines key instead: one key is lit at a time.
/// </summary>
public sealed class PracticeNavLink : NavLink
{
    [Inject] private NavigationManager Nav { get; set; } = default!;

    /// <summary>Another place it's lit under too: the Exercises' key is lit on a drill's page, the drills being among them.</summary>
    [Parameter] public string? AlsoUnder { get; set; }

    /// <summary>Whether it's lit on an exercise's piece too (library/exercise-…): the Exercises' key is.</summary>
    [Parameter] public bool ExercisePieces { get; set; }

    protected override bool ShouldMatch(string uriAbsolute) =>
        (base.ShouldMatch(uriAbsolute) || Nav.ToBaseRelativePath(uriAbsolute).Split('?', '#')[0] is var path
            && (AlsoUnder is { } under && (path == under || path.StartsWith(under + "/", StringComparison.Ordinal))
                || ExercisePieces && path.StartsWith("library/", StringComparison.Ordinal) && Prima.Core.Generation.ExercisePieces.Is(path["library/".Length..])))
        && !RoutinesNavLink.FromARoutine(Nav, uriAbsolute);
}
