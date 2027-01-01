# Playground

Personal .NET 11 apps for the owner's devices, not for app stores: a Pixel phone (Android 17), a Lenovo Android tablet, and a
Galaxy Watch5 (Wear OS). Each app is a folder at the root with its own solution, README and `docs/concept.md`; they share the
build settings at the root. The owner reads the repo's docs and works in it from Visual Studio on Windows.

## Tools

The cloud environment's setup script, [tools/cloud-setup.sh](tools/cloud-setup.sh), installs .NET 11 at `/opt/dotnet` with the
`maui-android` workload and the Android SDK at `/opt/android-sdk` (API 37 and 36, with their build tools), and points every
shell at them, so a plain `dotnet build` works. If `dotnet` is missing, the script hasn't run in this environment: run it (`bash
tools/cloud-setup.sh`, about 90 seconds) and tell the owner to paste it into the environment's settings. The machine already has
Java 21, Node 22, Python 3 with Pillow, and headless Chromium under `/opt/pw-browsers`.

## Build and test

- Build the highest-level project a change touches, not a solution: `dotnet build Workout/src/AdaptiveWorkout.Phone/AdaptiveWorkout.Phone.csproj`
  builds the Core and UI under it too. Leave no warnings.
- Tests are xUnit v3 on Microsoft.Testing.Platform, for each app's business logic (`*.Core`) only:
  `dotnet test --project Workout/tests/AdaptiveWorkout.Core.Tests`. The Kit's libraries have their own:
  `dotnet test --project Kit/Playground.AI.Assist.Tests`, `Kit/Playground.Updates.Tests` and `Kit/Playground.Sync.Tests`.
- All output goes to `artifacts/` at the root.
- The apps' releases come from `.github/workflows/release.yml`, run from the repo's Actions tab: each app that changed, built,
  tested and signed with the owner's PC key, as its own release, described by `release.json` in its folder
  ([tools/release/README.md](tools/release/README.md)). The apps update themselves from them through `Kit/Playground.Updates`.
  A trial run (the workflow's **A trial run** box, or a run from any branch but `main`) tests, builds and signs the same way
  and publishes nothing: the way to find out whether a Release build works, or how big it is.

## Asking Claude

The apps ask Claude through `Kit/Playground.AI.Assist`: each question is a task with a typed answer, and its
[README](Kit/Playground.AI.Assist/README.md) covers tasks, wiring and the API key. The key lives only in a device's secure
storage: never in the repo, a build, an app's settings or SQLite, or the web view.

## Checking screens

A change the owner will see is checked rendered before it's done, in both of the app's looks at its devices' sizes, with
before-and-after screenshots when it shouldn't change anything else. Workout: Logbook and Telemetry at phone width, 390 px.
Prima (Music): Porcelain and Night on the tablet, landscape 1280 × 800 and portrait 800 × 1280, with motion on (the preview's
headless Chrome asks for reduced motion unless told otherwise, and a rule can hide behind that). Only the devices can test the watch
or the MIDI keyboard: say what's left for the owner to try.

Each app's screens have a preview host: its real UI as a Blazor Server page, against sample data in a SQLite file. For the
workout app, `Workout/tools/AdaptiveWorkout.Preview`:

```bash
TZ=America/Los_Angeles dotnet run --project Workout/tools/AdaptiveWorkout.Preview > <scratch>/preview.log 2>&1 &   # http://127.0.0.1:5199
curl -s http://127.0.0.1:5199/seed/today    # the scenarios are in Seed, in its Program.cs
node tools/screens/screens.mjs steps.json <scratch>/shots
```

The time zone is the owner's, so days turn over where the owner's do. [tools/screens/screens.mjs](tools/screens/screens.mjs) drives
the machine's headless Chromium over the DevTools protocol (not Playwright); its steps are listed at the top. To switch the look,
go to `settings` and tap `Telemetry` or `Logbook`. Telemetry writes dates "Sat 31 Oct", Logbook "Sat, Oct 31". A tap from a
script doesn't blur a field the way a finger does, so tap a form's Save with `realTap`. A new app gets a preview host of its own
the same way.

Prima's is `Music/tools/Prima.Preview` on http://127.0.0.1:5299, with its scenarios in its Program.cs. Its Library reads the
music in `Music/library` (kept in the repo, prepared by its tool) and stores it the first time it's opened. Its looks are switched in `settings?tab=look` with `{"tapSel": ".look-option[data-theme=porcelain]"}` (or `porcelain-night`), and Porcelain's accent there by tapping its name (`Blue`). Build it
with `dotnet build Music/src/Prima.Tablet/Prima.Tablet.csproj`, and test with `dotnet test --project Music/tests/Prima.Core.Tests`.

## Working alongside other sessions

There's a session per app or task, and they all push to `main`. Before pushing, `git pull --rebase origin main`. Stay in the app
the task is about; a change to the shared root files or another app's folder needs saying so in the commit message.

## Commits and docs

- Commit to `main` and push after each verified part, with a message that says what changed for the owner.
- An app's `docs/concept.md` describes what it does and how its data is shaped: change it with the behavior, and its README with
  how to build, run or deploy it.

## The look

Workout has two looks, **Logbook** (a printed log: warm paper, serif print, a red pen) and **Telemetry** (a dark instrument
panel, mono readouts on rulers), switched in its Settings. They live in [Kit](Kit/README.md): the themes' tokens, fonts and
shared pieces in `kit.css`, and the shared components. An app's own screens get their rules in the app's stylesheet, in the Kit's
tokens. A change to the Kit reaches every app that uses it: check each app's screens, and say so in the commit message.

Prima has two looks, both in `Music/src/Prima.UI/wwwroot/prima.css`: **Porcelain** (white cards on soft shadows over a light
grey, Instrument Serif for names and figures, Instrument Sans for words, black for what's chosen, one accent colour chosen in
Settings, red unless changed) and its dark version **Night** (near-black layers and hairlines, the same accent), at the file's
end under `html[data-theme^="porcelain"]`, over the base layer before it. Studio and Vinyl are gone (28 November 2026): add no
rules for them. Sheet music is black on paper in both. It uses the Kit only for the way back and the settings store.
