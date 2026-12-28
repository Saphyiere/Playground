using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Prima.Core.Generation;
using Prima.Core.Scoring;
using Prima.UI.Components;
using Prima.UI.Pages;
using Prima.UI.Practice;
using Prima.UI.Routines;

namespace Prima.UI.Tests;

public class PlaybackPieceTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Only_the_copy_scores_hearing_and_the_revealed_piece_can_be_practiced_separately(bool inRoutine)
    {
        await using var host = new ComponentHost(keyboard: new TestPiano(plugged: true, takesNotes: true), clock: new SetClock());
        var registry = host.Context.Services.GetRequiredService<SessionRegistry>();
        var service = host.Context.Services.GetRequiredService<RoutineService>();
        RoutineDefinition? routine = null;
        if (inRoutine)
        {
            var drill = OwnRoutines.Activity(Exercises.Find("playback")!);
            routine = await service.MakeAsync("Ear practice", [drill]);
            var day = await service.DayAsync(routine.Revision);
            var url = await service.OpenAsync(day!.Id, drill.Recipe.Id);
            host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo(url);
        }
        var view = host.Context.Render<PlaybackPractice>();
        if (inRoutine) view.WaitForElement("[data-routine-context]");
        await view.WaitForElement(".reading-bar [data-piano=go]").ClickAsync(new MouseEventArgs());
        Assert.Empty(view.FindComponents<Sheet>());
        await view.InvokeAsync(registry.Current!.Finish);
        await view.WaitForElement(".reading-bar [data-piano=go]").ClickAsync(new MouseEventArgs());
        Assert.Empty(view.FindComponents<Sheet>());
        var run = registry.Current!;
        var played = run.Expected.Select((n, i) => new PlayedNote(n.Midi + (i == 1 ? 1 : 0), run.TimeAt(n.Beat), run.TimeAt(n.Beat + n.Beats), 80)).ToList();
        await view.InvokeAsync(() => run.Perform(played));
        var open = view.WaitForElement("[data-action=practice-phrase]");
        var score = view.FindComponent<Sheet>().Instance.Mei;
        var copy = Assert.Single(await host.Store.GetPieceRunsAsync(includeActivities: true)).Run;
        Assert.Equal(score, await host.Store.GetRunScoreAsync(copy.ScoreRevision!));
        Assert.True(copy.InTime);
        Assert.NotEmpty(copy.Trouble);
        var first = Assert.Single(await host.Store.GetAttemptsAsync(DateOnly.MinValue));
        using var notes = JsonDocument.Parse(first.Played);
        Assert.Equal(played.Count, notes.RootElement.GetArrayLength());
        var track = await host.Store.GetTrackAsync<DrillTrack>("drill:playback");
        Assert.NotNull(track);

        await open.ClickAsync(new MouseEventArgs());
        view.WaitForAssertion(() => Assert.Equal(score, view.FindComponent<Piece>().FindComponent<Sheet>().Instance.Mei));
        var player = view.FindComponent<PlayAlong>().Instance;
        Assert.Equal(inRoutine, view.FindAll("[data-routine-context]").Count == 1);
        Assert.Equal(run.Expected.Select(e => e.Midi), player.Music!.Notes.Select(n => n.Midi));
        await view.InvokeAsync(() => player.OnStarting.InvokeAsync());
        var count = player.Music.Notes.Count;
        var result = new PlayOutcome(PlayMode.WaitForMe, null, new WaitResult(count, count, count, 0, 3), [], false, 2);
        await view.InvokeAsync(() => player.OnFinished.InvokeAsync(result));
        await view.WaitForElement("[data-action=back-to-ear]").ClickAsync(new MouseEventArgs());
        view.WaitForAssertion(() => Assert.Empty(view.FindComponents<Piece>()));
        Assert.Equal(score, view.FindComponent<Sheet>().Instance.Mei);
        Assert.Equal(track, await host.Store.GetTrackAsync<DrillTrack>("drill:playback"));
        Assert.Single(await host.Store.GetAttemptsAsync(DateOnly.MinValue, "playback"));
        var practice = Assert.Single(await host.Store.GetPieceRunsAsync(includeActivities: true), p => p.Run.Id != copy.Id);
        Assert.Equal(copy.ScoreRevision, practice.Run.ScoreRevision);
        Assert.False(practice.Run.InTime);
        if (routine is not null)
            Assert.Equal(1, Assert.Single(await host.Store.GetRoutineExecutionsAsync(routine.Revision)).CompletedPasses);

        await view.WaitForElement(".reading-bar [data-piano=go]").ClickAsync(new MouseEventArgs());
        var reply = registry.Current!;
        Assert.Empty(reply.Expected);
        await view.InvokeAsync(() => reply.Perform([new PlayedNote(90, reply.TimeAt(1), reply.TimeAt(2), 60)]));
        view.WaitForElement(".reading-bar [data-piano=go]");
        var free = Assert.Single(await host.Store.GetAttemptsAsync(DateOnly.MinValue, "playback-answer"));
        Assert.Null(free.Headline);
        Assert.Equal(2, (await host.Store.GetPieceRunsAsync(includeActivities: true)).Count);
    }
}
