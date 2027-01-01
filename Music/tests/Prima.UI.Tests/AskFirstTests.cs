using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Prima.UI.Components;

namespace Prima.UI.Tests;

/// <summary>
/// The key that asks before it acts, the same wherever Prima asks first (AskFirst). The owner's rule, 31 December 2026: a control
/// stays put under the finger, and a second tap in the same place must never do something else. Measured on 1 January 2027, in
/// eight of the twelve places where Prima had such a key the key that does it came where the finger already was, at one size of
/// the tablet's screen or another. What a test here can hold is the shape that keeps it out of there: one place for the asking key and the key that takes
/// the question back, and the key that does it outside that place. Each page's own tests tap its key twice (SecondTap); where
/// the keys land on the screens is measured in the browser, by Music/tools/checks/asks.mjs.
/// </summary>
public class AskFirstTests
{
    [Fact]
    public async Task TheKeyStandsAloneUntilItIsAsked()
    {
        await using var context = new BunitContext();
        var row = context.Render<Row>();

        var key = Assert.Single(row.FindAll("button"));
        Assert.Equal("Remove this routine…", key.TextContent);
        Assert.False(key.HasAttribute("disabled"));
        Assert.False(key.HasAttribute("aria-hidden"));
        Assert.Equal("routine-remove", key.GetAttribute("data-action"));
        Assert.Empty(row.FindAll(".asking"));
    }

    // The key that does it comes after the place, or before it where the key sits at the end of its row.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AskedItsPlaceHoldsTheKeyThatTakesItBackAndTheKeyThatDoesItIsBesideIt(bool before)
    {
        await using var context = new BunitContext();
        var row = context.Render<Row>(p => p.Add(r => r.Before, before));

        await Tap(row, Pressable(row));

        // The place: the asking key, still there to keep its room but hidden and off, and the one key to press, Cancel.
        var place = Assert.Single(row.FindAll(".ask-first.asking > .ask-place"));
        Assert.Equal(["Remove this routine…", "Cancel"], place.Children.Select(k => k.TextContent));
        Assert.True(place.Children[0].HasAttribute("disabled"));
        Assert.Equal("true", place.Children[0].GetAttribute("aria-hidden"));
        Assert.Equal("Cancel", Pressable(row).TextContent);

        // The key that does it: a key of the row on one side of the place, never in it; neither answer is the piano's to press.
        Assert.Equal(before ? ["Remove", "the place"] : ["the place", "Remove"], Row.Of(row.Find(".ask-first")));
        var does = row.Find(".ask-first > .ask-yes");
        Assert.True(does.ClassList.Contains("mu-primary"));
        Assert.Equal("routine-remove-confirm", does.GetAttribute("data-action"));
        Assert.All(row.FindAll(".ask-yes, .ask-no"), k => Assert.Equal("off", k.GetAttribute("data-piano")));
        Assert.Equal(0, row.Instance.Done);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ASecondTapInTheSamePlaceTakesTheQuestionBackAndDoesNothing(bool before)
    {
        await using var context = new BunitContext();
        var row = context.Render<Row>(p => p.Add(r => r.Before, before));

        // Two taps on whatever can be pressed in the key's place, as a finger that doesn't move would.
        for (var tap = 0; tap < 2; tap++) await Tap(row, Pressable(row));

        Assert.False(row.Instance.Asking);
        Assert.Equal(0, row.Instance.Done);
        var key = Assert.Single(row.FindAll("button"));
        Assert.Equal("Remove this routine…", key.TextContent);
        Assert.False(key.HasAttribute("disabled"));

        // However many more: the place only ever asks and takes back.
        for (var tap = 0; tap < 5; tap++) await Tap(row, Pressable(row));
        Assert.True(row.Instance.Asking);
        Assert.Equal(0, row.Instance.Done);

        // The key beside it does it, once.
        await Tap(row, row.Find(".ask-yes"));
        Assert.Equal(1, row.Instance.Done);
    }

    // Settings › Your data's row of three: the others keep their places, off, while one asks, and the key that does it (with
    // another that does it differently, where there is one) is marked to go to the row's end.
    [Fact]
    public async Task InARowOfSeveralTheKeyThatDoesItGoesToTheRowsEndAndAKeyThatIsOffCannotAsk()
    {
        await using var context = new BunitContext();
        var row = context.Render<Row>(p => p.Add(r => r.Last, true).Add(r => r.Second, true));
        await Tap(row, Pressable(row));

        Assert.True(row.Find(".ask-first").ClassList.Contains("ask-last"));
        Assert.Equal(["the place", "Remove", "Remove without a backup"], Row.Of(row.Find(".ask-first")));

        var off = context.Render<Row>(p => p.Add(r => r.Off, true));
        var key = Assert.Single(off.FindAll("button"));
        Assert.True(key.HasAttribute("disabled"));
        Assert.False(key.HasAttribute("aria-hidden"));
    }

    [Fact]
    public async Task WhileItIsBeingDoneNeitherAnswerCanBePressedAndAQuietKeyIsNotThePrimaryOne()
    {
        await using var context = new BunitContext();
        var row = context.Render<Row>(p => p.Add(r => r.Quiet, true));
        await Tap(row, Pressable(row));
        Assert.False(row.Find(".ask-yes").ClassList.Contains("mu-primary"));

        row.Render(p => p.Add(r => r.Busy, true));

        Assert.All(row.FindAll("button"), k => Assert.True(k.HasAttribute("disabled")));
    }

    // A bar with no room to spare (Convert PDF's): the keys beside the asking key make way for the key that does it. They're keys
    // of the row until it's asked; once it is they stay where they are, hidden, with the key that does it over their room, so
    // the row is as it was up to the place. (Dropped instead, a bar too full for its screen closed up and slid its next key
    // under the finger: measured at 1280 × 800 on 1 January 2027.)
    [Fact]
    public async Task KeysThatMakeWayStayWhereTheyAreHiddenWithTheKeyThatDoesItOverTheirRoom()
    {
        await using var context = new BunitContext();
        var row = context.Render<Row>(p => p.Add(r => r.Before, true).Add(r => r.Room, true));
        Assert.Equal(["Check PDF bars", "Listen", "Remove this routine…"], row.FindAll("button").Select(k => k.TextContent));
        Assert.Equal(["the room", "the place"], Row.Of(row.Find(".ask-first")));
        Assert.False(row.Find(".ask-made-way").HasAttribute("aria-hidden"));

        await Tap(row, Pressable(row));

        Assert.Equal(["the room", "the place"], Row.Of(row.Find(".ask-first.asking")));
        var room = row.Find(".ask-first.asking > .ask-room");
        Assert.Equal("true", room.Children[0].GetAttribute("aria-hidden"));
        Assert.Equal(["Check PDF bars", "Listen"], room.Children[0].Children.Select(k => k.TextContent));
        Assert.Equal("Remove", Assert.Single(room.Children, k => k.ClassList.Contains("ask-yes")).TextContent);
        Assert.Empty(row.FindAll(".ask-place .ask-yes"));

        // Taken back, they're keys of the row again.
        await Tap(row, Pressable(row));
        Assert.Equal(["Check PDF bars", "Listen", "Remove this routine…"], row.FindAll("button").Select(k => k.TextContent));
        Assert.False(row.Find(".ask-made-way").HasAttribute("aria-hidden"));
    }

    // The one key that can be pressed in the place: the asking key, or once it's asked the key that takes the question back.
    private static IElement Pressable(IRenderedComponent<Row> row) => Assert.Single(row.FindAll(".ask-place button:not([disabled])"));

    private static Task Tap(IRenderedComponent<Row> row, IElement key) => row.InvokeAsync(() => key.ClickAsync(new MouseEventArgs()));

    /// <summary>A row with one such key, which holds whether it's asked the way a page does.</summary>
    private sealed class Row : ComponentBase
    {
        [Parameter] public bool Before { get; set; }
        [Parameter] public bool Last { get; set; }
        [Parameter] public bool Quiet { get; set; }
        [Parameter] public bool Off { get; set; }
        [Parameter] public bool Busy { get; set; }
        /// <summary>With another key that does it, beside the first.</summary>
        [Parameter] public bool Second { get; set; }
        /// <summary>With two keys beside the asking key that make way for the key that does it.</summary>
        [Parameter] public bool Room { get; set; }

        public bool Asking { get; private set; }
        public int Done { get; private set; }

        /// <summary>What the key draws, in order: its keys by what they say, its place, and the room of the keys that make way.</summary>
        public static string[] Of(IElement key) =>
            [.. key.Children.Select(c => c.ClassList.Contains("ask-place") ? "the place" : c.ClassList.Contains("ask-room") ? "the room" : c.TextContent)];

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<AskFirst>(0);
            builder.AddComponentParameter(1, nameof(AskFirst.Label), "Remove this routine…");
            builder.AddComponentParameter(2, nameof(AskFirst.Yes), "Remove");
            builder.AddComponentParameter(3, nameof(AskFirst.Asking), Asking);
            builder.AddComponentParameter(4, nameof(AskFirst.AskingChanged), EventCallback.Factory.Create<bool>(this, on => Asking = on));
            builder.AddComponentParameter(5, nameof(AskFirst.OnYes), EventCallback.Factory.Create(this, () => Done++));
            builder.AddComponentParameter(6, nameof(AskFirst.Before), Before);
            builder.AddComponentParameter(7, nameof(AskFirst.Last), Last);
            builder.AddComponentParameter(8, nameof(AskFirst.Quiet), Quiet);
            builder.AddComponentParameter(9, nameof(AskFirst.Disabled), Off);
            builder.AddComponentParameter(10, nameof(AskFirst.Busy), Busy);
            builder.AddComponentParameter(11, nameof(AskFirst.YesAction), "routine-remove-confirm");
            builder.AddComponentParameter(12, "data-action", "routine-remove");
            if (Second)
            {
                builder.AddComponentParameter(13, nameof(AskFirst.ChildContent), (RenderFragment)(child =>
                {
                    child.OpenElement(0, "button");
                    child.AddAttribute(1, "class", "mu-btn");
                    child.AddContent(2, "Remove without a backup");
                    child.CloseElement();
                }));
            }
            if (Room)
            {
                builder.AddComponentParameter(14, nameof(AskFirst.MakeWay), (RenderFragment)(keys =>
                {
                    foreach (var (at, says) in new[] { (0, "Check PDF bars"), (3, "Listen") })
                    {
                        keys.OpenElement(at, "button");
                        keys.AddAttribute(at + 1, "class", "mu-btn");
                        keys.AddContent(at + 2, says);
                        keys.CloseElement();
                    }
                }));
            }
            builder.CloseComponent();
        }
    }
}
