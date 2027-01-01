using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Prima.Core.Music;
using Prima.Core.Routines;
using Prima.UI.Components;
using Prima.UI.Pages;
using Prima.UI.Practice;

namespace Prima.UI.Tests;

/// <summary>
/// The practice settings: what opens over the music from the play bar's first key. Its sections are listed down the left, each
/// with a line saying how it's set, and the one chosen is open beside them (the owner's pick of three ways drawn on the real
/// screen, 31 December 2026: "B"), named in plain words ("can we get rid of this weird language? like 'when I slip' and 'the
/// other hand'? ... just concise language"). And the two numbers a finger sets, the tempo and a goal's runs: − and + either side
/// of a field that asks for the number pad, every key where it was after a tap ("you open it, you click up, and then if you tap
/// in the same spot, it clicks original ... it needs to be consistent so that I can open and change it").
/// </summary>
public class PracticePanelTests
{
    private static Task Tap<T>(IRenderedComponent<T> view, string selector) where T : IComponent => view.InvokeAsync(() => view.Find(selector).ClickAsync(new MouseEventArgs()));

    private static string[] Names<T>(IRenderedComponent<T> view) where T : IComponent => [.. view.FindAll(".panel-list .panel-tab > b").Select(name => name.TextContent.Trim())];

    private static string Line<T>(IRenderedComponent<T> view, string section) where T : IComponent => view.Find($".panel-tab[data-section={section}] > span").TextContent.Trim();

    // The section in sight. The rest are laid out too (the longest gives the panel its height), out of sight and out of reach.
    private static string[] Open<T>(IRenderedComponent<T> view) where T : IComponent => [.. view.FindAll(".panel-section[data-open]").Select(section => section.GetAttribute("data-section")!)];

    // By name: they lie one over another, in no order that shows.
    private static string[] OutOfReach<T>(IRenderedComponent<T> view) where T : IComponent => [.. view.FindAll(".panel-section[inert]").Select(section => section.GetAttribute("data-section")!).Order()];

    private static async Task<IRenderedComponent<ExercisePractice>> FiveFingers(ComponentHost host)
    {
        var view = host.Context.Render<ExercisePractice>(p => p.Add(c => c.Id, "five"));
        view.WaitForAssertion(() => Assert.NotNull(view.FindComponent<PlayAlong>().Instance.Music));
        view.WaitForElement(".play-bar [data-action=more]");
        await Tap(view, "[data-action=more]");
        view.WaitForElement(".play-more .panel-list");
        return view;
    }

    [Fact]
    public async Task An_exercises_settings_are_listed_by_name_each_saying_how_its_set_and_open_on_its_own()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true));
        var view = await FiveFingers(host);

        view.WaitForAssertion(() => Assert.Equal(["Exercise", "Mistakes", "Play along", "Metronome", "Display", "Feedback"], Names(view)));
        Assert.Equal("Practice settings", view.Find(".play-more").GetAttribute("aria-label"));
        Assert.Equal("Practice settings", view.Find("[data-action=more]").GetAttribute("aria-label"));
        Assert.Equal("C major · Basic · Repeat off", Line(view, "own"));
        Assert.Equal("Off", Line(view, "mistakes"));
        Assert.Equal("Off", Line(view, "play-along"));
        Assert.Equal("Tablet · Wood · 80%", Line(view, "metronome"));
        Assert.Equal("Scroll · cursor on · marks on", Line(view, "display"));
        Assert.Equal("Standard", Line(view, "feedback"));

        // It opens on the exercise's own, the first; every other is laid out, out of reach. Done is outside them all.
        Assert.Equal(["own"], Open(view));
        Assert.Equal(["display", "feedback", "metronome", "mistakes", "play-along"], OutOfReach(view));
        Assert.Equal(["own"], [.. view.FindAll(".panel-tab[aria-selected=true]").Select(tab => tab.GetAttribute("data-section")!)]);
        Assert.Single(view.FindAll(".play-more .panel-pane > .change-panel-end .change-done"));
        Assert.Empty(view.FindAll(".panel-section .change-done"));
    }

    [Fact]
    public async Task Choosing_a_section_opens_it_in_the_others_place_and_the_list_stays_as_it_was()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true));
        var view = await FiveFingers(host);
        var listed = Names(view);

        await Tap(view, ".panel-tab[data-section=mistakes]");

        view.WaitForAssertion(() => Assert.Equal(["mistakes"], Open(view)));
        Assert.Equal(["display", "feedback", "metronome", "own", "play-along"], OutOfReach(view));
        Assert.Equal(["mistakes"], [.. view.FindAll(".panel-tab[aria-selected=true]").Select(tab => tab.GetAttribute("data-section")!)]);
        Assert.Equal(listed, Names(view));

        // What a mistake does, in plain words; the list's line follows what's chosen, and the section stays open.
        Assert.Equal(["Off", "Back a bar", "Fix the bar", "Start over"], [.. view.FindAll(".panel-section[data-section=mistakes] [data-slip]").Select(way => way.TextContent.Trim())]);
        await Tap(view, "[data-slip=lock]");
        view.WaitForAssertion(() => Assert.Equal("Fix the bar · 7 in a row", Line(view, "mistakes")));
        Assert.Equal(["Times in a row", "Count timing mistakes"], [.. view.FindAll(".panel-section[data-section=mistakes] .control-label").Select(label => label.TextContent.Trim())]);
        await Tap(view, "[data-clean='3']");
        view.WaitForAssertion(() => Assert.Equal("Fix the bar · 3 in a row", Line(view, "mistakes")));
        await Tap(view, ".panel-section[data-section=mistakes] [role=switch]");
        view.WaitForAssertion(() => Assert.Equal("Fix the bar · 3 in a row · timing counts", Line(view, "mistakes")));
        Assert.Equal(["mistakes"], Open(view));
        Assert.Equal(listed, Names(view));

        // Shut and opened again, it's on the screen's own again.
        await Tap(view, ".play-more .change-done");
        view.WaitForAssertion(() => Assert.Empty(view.FindAll(".play-more")));
        await Tap(view, "[data-action=more]");
        view.WaitForAssertion(() => Assert.Equal(["own"], Open(view)));
    }

    [Fact]
    public async Task Repeating_with_no_goal_is_called_forever()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true));
        var view = await FiveFingers(host);

        Assert.Equal(["Off", "Forever", "Set a goal"], [.. view.FindAll(".play-more [data-repeat]").Select(way => way.TextContent.Trim())]);
        await Tap(view, ".play-more [data-repeat=continuous]");
        view.WaitForAssertion(() => Assert.Equal("C major · Basic · Repeat forever", Line(view, "own")));
        Assert.Equal("Forever", RepeatChoice.Description(new ExerciseRepeat(RepeatGoal.Continuous), routine: false));

        // A goal's runs: a number stepped or typed, said in the list.
        await Tap(view, ".play-more [data-repeat=goal]");
        view.WaitForAssertion(() => Assert.Equal("C major · Basic · Repeat ×2", Line(view, "own")));
        await Tap(view, ".play-more .repeat-options [data-step=up]");
        view.WaitForAssertion(() => Assert.Equal("C major · Basic · Repeat ×3", Line(view, "own")));
        Assert.Equal("3", view.Find(".play-more [data-repeat-count]").GetAttribute("value"));
    }

    [Fact]
    public async Task A_pieces_settings_start_with_its_key()
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true));
        var piece = await host.AddPiece();
        await host.Store.StartSessionAsync(piece.Id, "custom", DateTimeOffset.Now);
        var view = host.Context.Render<Piece>(p => p.Add(c => c.Id, piece.Id));
        view.WaitForElement(".pause-keys .mu-primary");
        await Tap(view, ".pause-keys .mu-primary");
        view.WaitForElement(".play-bar [data-action=more]");
        await Tap(view, "[data-action=more]");
        view.WaitForElement(".play-more .panel-list");

        // The test piece is for one staff, so it has no other hand for the piano to play.
        view.WaitForAssertion(() => Assert.Equal(["Key", "Mistakes", "Metronome", "Display", "Feedback"], Names(view)));
        Assert.Equal("C major", Line(view, "key"));
        Assert.Equal(["key"], Open(view));
    }

    [Fact]
    public async Task Sections_are_listed_by_their_place_wherever_theyre_written_and_the_first_is_the_one_open()
    {
        await using var host = new ComponentHost();
        var view = host.Context.Render<ChangePanel>(p => p
            .AddChildContent<PanelSection>(s => s.Add(c => c.Id, "metronome").Add(c => c.Name, "Metronome").Add(c => c.Now, "Tablet").Add(c => c.Order, 30))
            .AddChildContent<PanelSection>(s => s.Add(c => c.Id, "own").Add(c => c.Name, "Exercise").Add(c => c.Order, 0)));

        view.WaitForAssertion(() => Assert.Equal(["Exercise", "Metronome"], Names(view)));
        Assert.Equal(["own"], Open(view));
        Assert.Equal(["metronome"], OutOfReach(view));
        // Each is a tab's panel, named in the list and not again over its rows.
        Assert.All(view.FindAll(".panel-section"), section => Assert.Equal("tabpanel", section.GetAttribute("role")));
        Assert.Empty(view.FindAll(".panel-head"));
        // A section with nothing to say of how it's set has its name alone.
        Assert.Empty(view.FindAll(".panel-tab[data-section=own] > span"));
        Assert.Equal("Tablet", Line(view, "metronome"));

        await Tap(view, ".panel-tab[data-section=metronome]");
        Assert.Equal(["metronome"], Open(view));
        Assert.Equal(["own"], OutOfReach(view));
    }

    [Fact]
    public async Task One_section_alone_has_no_list()
    {
        await using var host = new ComponentHost();
        var view = host.Context.Render<ChangePanel>(p => p
            .AddChildContent<PanelSection>(s => s.Add(c => c.Id, "own").Add(c => c.Name, "Drill").AddChildContent("<p>Step</p>")));

        Assert.Empty(view.FindAll(".panel-list"));
        Assert.DoesNotContain("panel-listed", view.Find(".change-panel").ClassList);
        Assert.Equal(["own"], Open(view));
        Assert.Empty(OutOfReach(view));
        Assert.Equal("group", view.Find(".panel-section").GetAttribute("role"));
        // With no list to be named in, it carries its name itself.
        Assert.Equal("Drill", view.Find(".panel-section > .panel-head").TextContent.Trim());
        Assert.NotNull(view.Find(".change-done"));
    }

    // The tempo's panel: every key is there as it opens, in one order, the music's own tempo off while the tempo is it. A key
    // that arrived with the first change pushed the others aside, so a second tap in the same place landed on another key.
    [Fact]
    public async Task The_tempos_keys_are_the_same_before_and_after_the_tempo_changes()
    {
        await using var host = new ComponentHost();
        var score = new Score(new Prima.Core.Music.Key(0), new Meter(4, 4), [new Bar(1, [new Voice(1, [new Notes("n1", 0, Ticks.Quarter * 4, [new Tone("t1", new Spelled(Step.C, 0, 4))])])])]);
        var sheet = host.Context.Render<Sheet>(p => p.Add(c => c.Mei, MeiWriter.Write(score)));
        double? asked = null;
        var view = host.Context.Render<PlayAlong>(p => p.Add(c => c.Name, "tempo-test").Add(c => c.Music, new PlayMusic(score, score.Expected()))
            .Add(c => c.SheetOf, () => sheet.Instance).Add(c => c.Tempo, 100).Add(c => c.OriginalTempo, 100).Add(c => c.TempoChanged, bpm => asked = bpm));
        string[] Keys() => [.. view.FindAll(".tempo-pop button, .tempo-pop input").Select(key => key.GetAttribute("aria-label") ?? key.TextContent.Trim())];

        await Tap(view, ".play-tempo-figure");
        var opened = Keys();
        Assert.Equal(["Slower", "Tempo, to type", "Faster", "Back to the music's own tempo, 100", "Done"], opened);
        Assert.Equal("Original 100", view.Find(".tempo-pop .play-tempo-original").TextContent.Trim());
        Assert.True(view.Find(".tempo-pop .play-tempo-original").HasAttribute("disabled"));

        // Faster is a metronome's next mark; with the tempo changed, the same keys in the same order, the music's own now a key.
        await Tap(view, ".tempo-pop [data-step=up]");
        Assert.Equal(104, asked);
        view.Render(p => p.Add(c => c.Tempo, 104));
        Assert.Equal(opened, Keys());
        Assert.False(view.Find(".tempo-pop .play-tempo-original").HasAttribute("disabled"));
        Assert.Equal("104", view.Find(".tempo-pop .tempo-entry").GetAttribute("value"));

        await Tap(view, ".tempo-pop .play-tempo-original");
        Assert.Equal(100, asked);
        view.Render(p => p.Add(c => c.Tempo, 100));
        Assert.Equal(opened, Keys());

        // Done shuts it.
        await Tap(view, ".tempo-pop .tempo-done");
        Assert.Empty(view.FindAll(".tempo-pop"));
    }

    // A number stepped or typed: the field asks the tablet for its number pad, whose own key sets what's typed, and what's kept
    // is held to the range.
    [Fact]
    public async Task A_numbers_field_asks_for_the_number_pad_and_keeps_whats_typed_within_its_range()
    {
        await using var host = new ComponentHost();
        int? kept = null;
        var view = host.Context.Render<StepField>(p => p.Add(c => c.Value, 100).Add(c => c.Min, 20).Add(c => c.Max, 240).Add(c => c.Label, "Tempo, to type")
            .Add(c => c.LessLabel, "Slower").Add(c => c.MoreLabel, "Faster").Add(c => c.Up, bpm => bpm + 4).Add(c => c.Down, bpm => bpm - 4).Add(c => c.ValueChanged, value => kept = value));

        var field = view.Find("input");
        Assert.Equal(("text", "numeric", "[0-9]*", "go"), (field.GetAttribute("type"), field.GetAttribute("inputmode"), field.GetAttribute("pattern"), field.GetAttribute("enterkeyhint")));
        Assert.Equal("100", field.GetAttribute("value"));
        // − and + either side of it, in that order, neither the piano's go key's to press.
        Assert.Equal(["Slower", "Tempo, to type", "Faster"], [.. view.FindAll("button, input").Select(key => key.GetAttribute("aria-label")!)]);
        Assert.All(view.FindAll("button, input"), key => Assert.Equal("off", key.GetAttribute("data-piano")));

        await view.Find("input").ChangeAsync(new ChangeEventArgs { Value = "132" });
        Assert.Equal(132, kept);
        await view.Find("input").ChangeAsync(new ChangeEventArgs { Value = "900" });
        Assert.Equal(240, kept);
        await view.Find("input").ChangeAsync(new ChangeEventArgs { Value = "3" });
        Assert.Equal(20, kept);

        // Nothing typed, or no number: nothing changes, and the field shows the figure it had.
        kept = null;
        await view.Find("input").ChangeAsync(new ChangeEventArgs { Value = "" });
        await view.Find("input").ChangeAsync(new ChangeEventArgs { Value = "fast" });
        Assert.Null(kept);
        Assert.Equal("100", view.Find("input").GetAttribute("value"));

        // The keys step by the screen's own step, and stop at the range's ends.
        await Tap(view, "[data-step=up]");
        Assert.Equal(104, kept);
        await Tap(view, "[data-step=down]");
        Assert.Equal(96, kept);
        view.Render(p => p.Add(c => c.Value, 240));
        Assert.True(view.Find("[data-step=up]").HasAttribute("disabled"));
        Assert.False(view.Find("[data-step=down]").HasAttribute("disabled"));
        view.Render(p => p.Add(c => c.Value, 20));
        Assert.True(view.Find("[data-step=down]").HasAttribute("disabled"));
    }
}
