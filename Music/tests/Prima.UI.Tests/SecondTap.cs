using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Prima.UI.Tests;

/// <summary>
/// A key that asks before it acts, tapped twice in one place, as a finger that hasn't moved would: the first tap asks, the second
/// takes the question back, and nothing is done. On a page this also holds the page to the shared key (AskFirst): a confirmation
/// written out by hand again has no such place, and fails here. Where the keys land on each screen is measured in the browser, by
/// Music/tools/checks/asks.mjs.
/// </summary>
internal static class SecondTap
{
    /// <summary>Taps the asking key, then the one key that can be pressed in its place, and leaves the question taken back.</summary>
    /// <param name="key">Finds the asking key, each time it's needed: what's drawn changes with each tap.</param>
    /// <param name="does">What the key that does it says.</param>
    public static async Task TakesTheQuestionBack<T>(IRenderedComponent<T> view, Func<IElement> key, string does) where T : IComponent
    {
        var asks = key().TextContent;
        await view.InvokeAsync(() => key().ClickAsync(new MouseEventArgs()));

        // Asked: the key keeps its room in its place, hidden and off, and the one key to press there takes the question back.
        var place = key().ParentElement!;
        Assert.True(place.ClassList.Contains("ask-place"), $"“{asks}” isn't the shared asking key");
        Assert.True(key().HasAttribute("disabled"), $"“{asks}” can still be pressed once it's asked");
        var back = Assert.Single(place.QuerySelectorAll("button:not([disabled])"));
        Assert.True(back.ClassList.Contains("ask-no"), $"“{back.TextContent}” is in the place of “{asks}”");
        // The key that does it is beside the place, never in it, and isn't the piano's to press.
        var yes = Assert.Single(place.ParentElement!.QuerySelectorAll(".ask-yes"));
        Assert.Null(yes.Closest(".ask-place"));
        Assert.Equal(does, yes.TextContent);
        Assert.Equal("off", yes.GetAttribute("data-piano"));

        await view.InvokeAsync(() => back.ClickAsync(new MouseEventArgs()));

        Assert.False(key().HasAttribute("disabled"), $"“{asks}” is still off once the question is taken back");
        Assert.Empty(key().ParentElement!.ParentElement!.QuerySelectorAll(".ask-yes"));
    }
}
