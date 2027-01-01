# AdaptiveWorkout concept

The working spec for what the app does and how its data is shaped. Decisions are stated plainly; anything marked **(proposed)** is a suggestion still waiting for a yes or no. Open questions are collected at the end.

## What the app is

A personal data-collection app in the form of a workout tracker. One person, one phone, one Galaxy Watch.

**Right now, three things matter:**

1. **Did I go to the gym today?** Consistency.
2. **Was I under my calories today?**
3. **What do I weigh?**

**The long-term theme is adaptive.** Every time I do an exercise, the app should answer: *am I doing better than the last time I did it?* Which measure of "better" counts is my choice and comes later; the data to support it is recorded from day one.

Build the foundation first, then add on.

## Principles

- **Store raw facts with timestamps; calculate everything else.** Rest time, heart rate during a set, progress, consistency and calorie deficits are all derived, never stored. Those calculations are the business logic the tests cover. The exceptions are each workout's **improvement** and **average heart rate**: each is worked out once, right after Finish, and kept with the workout, so the trend and the calories never have to redo them.
- **Sessions are the center of workouts.** A session holds its sets and its heart rate. Calories and body weight happen on days, not in sessions, so they are simple daily logs.
- **No exercise library.** Exercises are whatever names I type. Typing a name I've used before links to it.
- **One button.** The app knows what's next and puts it on one big button. Everything else is one step away, never in the way.
- **Plain fields, no codes.** Weight and reps are typed into their own fields. Variations live in the exercise name.

## Words

| Word | Meaning |
|---|---|
| Routine | A named week, e.g. "Six-day split": a session or a rest day for each day. One is in use, or none. |
| Session template | A named list of exercises in order, e.g. "Back day". Any routine can use it on any days. |
| Session | One actual workout, from tapping Start to Finish workout. May come from a template or be "just tracking". |
| Exercise | A name I've typed, measured by **weight** (weight × reps) or by **time**. Variations are separate exercises: "flat chest press", "flat chest press dumbbells", "flat chest press machine". More measures can come later. |
| Set | One bout of an exercise: when it started and stopped, and what I did (weight × reps, or a duration). A 20-minute bike ride without stopping is one set. |
| Superset | Exercises done alternately as one block: pull-ups, dips, pull-ups, dips. |
| Rest | The gap between stopping one set and starting the next. Derived, never entered. |
| Warm-up, cool-down | Time at the start and end of a workout, with heart rate and nothing to enter. Each session turns them on or off. |
| Gym day | A day with at least one session, whatever it was, a walk included. |

## Today

The home screen answers the three questions at a glance. **(proposed)**

- **Last week** (or **This week**, once its last planned workout is done): Claude's sentence on the week, opening its look back in
  full (see *The week, looked back*). While it's being asked, a dot beats beside "Claude is looking back at your week…".
- **Gym today:** done, not yet, or **rest day**, plus this week's gym days (e.g. Mon, Wed, Thu) with the routine's rest days marked, and the streak. Tapping it opens **Gym**.
- **Calories:** eaten today against my goal (1,800) and maintenance, which goes up by what today's finished workouts burned, with a quick add. **Edit** lists today's entries, each deletable. Tapping its heading opens **Calories**.
- **Body weight:** the latest weigh-in and its trend, with a quick add. **Edit** lists the last 10 weigh-ins, each deletable.
- The big button: **Start Back day** (today's session in the routine). On a rest day, or once today is done, it reads **Start a workout** and opens the session picker. On a rest day, **Edit routine** sits under it.
- At the top right: **Ask Claude** (a spark), **Stats** (a little line chart), then **Settings**.

Every delete asks once (Keep or Delete) before anything is gone.

### Gym

Am I getting better, and everything I've done:

- **Improvement:** how much better my exercises are than the first time I did them, on average (**+12.8%** over 13 workouts), with the line of how it got there. Tapping the line picks a workout: its name, date and how it did against the last time. See *Adaptive* for how it's worked out.
- **Edit routine** opens the routines, to edit one or switch.
- **History:** every finished workout, newest first and grouped by month: its name, date, length, set count and improvement, with a delete on each row. Tapping one shows its numbers (time, sets, volume, average and highest heart rate, and roughly what it burned, with its likely range) and every set by exercise: weight × reps, how long the set took, and the heart rate during it. Tapping a set opens it to change its weight and reps (or time), Hit goal, what was left in the tank and whether it was a warm-up set (see *Warm-up sets*), or to delete just that set after asking once; that workout's improvement, and every later one's, is worked out again. A warm-up comes before the exercises and a cool-down after them, each with how long it took and its average and highest heart rate. **Delete workout** at the bottom removes it and its sets, so suggestions and the last three times forget it too.

### Stats

How am I doing at each routine, session and exercise? Each one is listed with its change since its first time, and tapping it opens its own improvement line:

- **Routines**, the one in use first.
- **Sessions**, in the order of the week in use, each with its days (Mon, Fri), so Monday's is easy to find.
- **Exercises**, the latest done first, with **Find** to type a name.

How have my Monday workouts gone? **A session** shows its improvement line, worked out among its own workouts only, so Monday's compares with last Monday's even when Thursday's had the same exercises in between. Under it are its exercises, each with its last sets there and its change in this session, then its workouts, each with its change against the one before.

How has my flat chest press been going? **An exercise** shows its line across every workout that had it, its heaviest set (the most reps for bodyweight, the longest for a time exercise), how many workouts since when, then every workout's sets with its change against the time before.

**A routine** shows its sessions' workouts on one line, whichever routine was in use then, and its week: each day's session and how it's going.

Which muscles did this week train? **Muscles**, after Calories at the top, says how many of the 15 got sets this week and which got
none yet, and opens the muscle map (see *Muscle map*). An exercise's page shows what it trains too, and a tap changes it.

Tapping a point on any line picks that workout in the list below, and tapping a workout opens it.

### Calories

How have I been eating, and why am I (not) losing weight? Opened from Today's calorie heading, or from the top of Stats:

- **Eaten:** a bar for each day of the last five weeks, or with **Weeks**, each week of the last six months as its average day. Each bar is solid up to the goal and hatched past it, with the goal across in ink and maintenance dashed (it steps as my weight changes, and up on the days I worked out). A day I forgot to log is an empty dashed bar up to maintenance, which it counts as; today's bar, still filling, is fainter. Tapping a bar shows its day (or week): eaten, how far over or under the goal and maintenance, and what its workouts burned. A day can be put right afterwards, there: **Add** puts an amount on it (what I forgot), and **Edit** lists its entries, each deletable.
- **This week**, its days that are over: the average day against my goal, how many days I logged (and how many I forgot, at maintenance), how far under maintenance, and what that should do to my weight so far.
- **Last 4 weeks:** the weight my logs add up to, against the scale's (the line through my weigh-ins). When the scale lost less, it says so: some of what I eat may not be logged, or my maintenance is lower than the formula's.
- **Every week** since I started logging, by month: its average day, the days logged, and the weight it should come to.

### Settings

The icon at the top right of Today, after Stats:

- **Look:** **Logbook**, a printed training log, warm paper and a red pen; or **Telemetry**, a dark instrument panel, with every number on a ruler. Choosing one switches the whole app at once.
- **Calories:** my goal a day (1,800 to start), and maintenance on a day without a workout, worked out from my body and latest weigh-in (see *Calories* below).
- **Body:** sex, age, height, and how I spend a usual day outside workouts: from sitting most of it to physical work all day. Each workout adds its own.
- **Claude:** the key on the phone, shown by its start and last four characters, with **Test** and **Remove**; without one, how to
  get it there (a key file copied over USB, taken into secure storage when the app opens, or now with **Look for the key file**).
  **Look back after each workout** and **Look back at each week**, each on or off, and what this month's look backs, questions,
  weeks and tagging of exercises cost. See *Claude's look back*, *Ask Claude*, *The week, looked back* and *Muscle map*.
- **Updates:** the version on the phone (1.0 for a build from the PC), and the newest release from the repo's GitHub releases
  (Workout 1.0.N), with its changes, **Check** and **Install**, through the Kit's shared updater. The app checks at most once a
  day. Installing downloads it, checks it against GitHub's fingerprint and that it's signed with the same key as the copy on the
  phone (so Android keeps my workouts), backs up all my data (Your data, below; the sentence under Install counts it up), and
  hands it to Android, which asks to confirm; the first time, Android asks to let the app install apps. If the backup can't be
  made, nothing is installed. The first time the app starts after the update, it checks my data holds all the backup did before
  a fresh backup takes its place.
- **Your data:** the app backs up everything but Claude's key to Documents/Workout backups on the phone, where uninstalling the
  app doesn't reach it, in a folder for each time the app was installed: as it opens when the last backup is a day old (the very
  first time, at once), after **Finish workout** the same way, and before each update and restore; never on its own while a
  workout is open. Only what changed is written. Settings shows the last backup, when and what it holds (workouts, sets, food
  entries and weigh-ins), and **Back up and restore** opens **Your data**: **Last backup** with its size, **Backups kept** (the
  three newest, one at least a week old, and any that are protected) and what they take, **Back up now**, **Export everything**
  (one zip for the share sheet, to Drive or the PC, which restores like a backup), and **Restore from a backup…**: this phone's
  backups, the backups of every install in a folder chosen with **Choose a folder…** (the phone's folder picker, opening on
  Documents/Workout backups), or with **Choose a file…** an export or a data file on its own, like those the app kept in
  Download/Workout backups before an update until backups were kept whole. Choosing one says what it replaces: everything, the
  workouts with their sets and heart rate, the routines, sessions and exercises, food, weigh-ins, Claude's look backs and
  answers, the settings and the look; Claude's key stays. **Restore this backup** backs up what's here first, as a protected
  backup, so the restore can be undone (not on a fresh install, with nothing of mine yet), then puts all of the backup in place,
  or nothing if any of it is damaged or it isn't Workout's, and opens Your data afresh, saying what was restored. If what's here
  can't be backed up, nothing is restored and it says why, and **Restore without a backup** restores all the same; **Keep what's
  here** leaves things as they are. A restore waits while a workout is open: finish it first, and it's backed up with the rest
  of what's here. A protected backup stands at the top, saying what it was made before (an update after which my data had less
  than the backup made just before it, with what was missing, or a restore) and when, with **Restore it…** and **Remove
  protection** of its own: it stays, whatever backups come after, until it's restored or its protection is removed. After an
  update, Settings says so too. A backup, restore or export under way shows its progress on a bar. Nothing leaves the phone
  unless I send it.

Everything is remembered.

### Getting around

Every screen below Today has its way back at the top, naming the screen it goes back to, and the phone's back gesture does the same: one screen per step, back the way I came. Finishing what a screen was opened for (saving a session or routine, deleting a workout, resuming from the edit screen) also goes back there, never on to a fresh copy of a screen I'd already left, so back never walks through finished forms. Starting a workout from the session picker takes the screen's place instead of stacking up. Two or more screens in, **Today** at the top right (a house in Telemetry) goes straight home. Finishing a workout opens Claude's look back in its place (with a key on the phone), which goes back to Today; cancelling one lands on Today.

## Flows

### Start workout

The big button names today's session in the routine: **Start Back day**. One tap starts it.

Next to it, one step away (**Other session**), the session picker:
- **The routine in use** at the top, with its week; tap it to switch routines or edit one.
- **Any session**, whatever the routine says (today's is marked).
- **Just track:** a session with no template; pick or create exercises as I go.
- **New session:** name it and list its exercises (below).

With no routine, the button reads **Start a workout** and opens the picker, and **Set up a routine** sits under it.

The session's clock starts the moment I tap it. With a template, it goes straight to the first exercise (e.g. "Overhand rows") and its first set starts, unless the session starts with a warm-up (see *Warm-up and cool-down*).

While a workout is open, the session picker shows it at the top with **Resume**, **Finish** and **Cancel session**. Cancel deletes the workout and its sets, after asking once.

### Routines

A routine plans the week: each day has a session or is a rest day. Monday to Saturday with a different session each day and Sunday off is one routine; a five-day week is another. Sessions don't belong to a routine, so the same Chest day can sit in several, on any days.

- One routine is **in use**, or none. Switching is one tap in the routines list; editing a routine changes its name and days, and can put it in use.
- Editing a routine has **New session** under the week. Saving the new session comes back to the routine as I left it, changes not saved yet included, with the new session ready to pick for its days.
- Today's session comes from the routine in use. Doing a different session is always allowed.
- **Rest days are part of the plan:** Today says so, and they never break the streak.
- **No routine** is fine too: any day can be a gym day, and the streak counts weeks.

### Listing a session's exercises

A session's exercises are edited in the same list a workout is changed in (see *Changing today's workout*), so there's one way to do it: a line for each exercise in its place, with its sets and how it went last time, and arrows that move it a step. Tapping a line opens it:

- **Sets**, with − and +. **Auto** means as many sets as last time; + from there is one more than that.
- **Swap…** for another exercise, **Superset…** to pair it with another line of the session or with an exercise it doesn't have yet, and **Remove**.
- A superset is bracketed in the pen, under a heading of its own (**Superset · 3 rounds**) that opens its **Rounds**, **Split the superset** and **Remove**. One of its exercises opens to **Swap…**, **Take out** (it comes right after, alone) and **Remove**.

**Add exercise** opens the picker: the exercises done before, the latest first, or a name typed, which finds the ones that match and makes a new one when none has that name. A session is built one exercise after another, so here the picker stays open, starting over, until **Done**; a new session opens on it. An exercise the session already has asks once: **Its own line**, or **More sets of it**.

**Warm-up first** sits above the exercises and **Cool-down last** below them, where each one happens. Nothing is saved until **Save session**, and until then every change can be taken back with **Undo**.

**(later)** With many exercises, a picker grouped into categories.

### One screen to follow, one to change

The workout's screen holds the current step and one big button, and tapping through follows the plan. The plan is the session, or for exercises I've done before, what I did last time. A workout I make up on the spot is followed the same way for any exercise I link to past history. For the plan's order, see the next-step rules below.

Everything else is one tap away, in one place: **Edit**, beside **Finish** in the masthead, opens the screen that changes today's workout, and every **Change** on the way opens that same screen on its exercise (see *Changing today's workout*). There's no second view of the workout to switch to.

### The set loop

```
 Set running ──► Stop ──► Break (log the set here) ──► Start <next> ──► Set running
                                     │
                                     └──► Finish workout
```

1. **Set running.** Front and center:
   - **the set's timer**, the biggest thing on screen
   - live heart rate
   - **the last three times** I did this exercise, compactly:
     - `3 × 10 at 100`
     - `8, 9, 8 at 100`
     - `8 at 100 · 8 at 105 · 8 at 110`
   - the big **Stop** button

   A superset's round runs both exercises at once, split side by side: each one's name with its own **Change**, one timer, and each one's last three times under it.
2. **Stop** ends the set, and rest starts counting.
3. **Break.** The rest timer, live heart rate (in Telemetry with its last minute, the set's stop marked on it), and the set just done, or a superset's round, under its place in the plan (**Set 2 of 3**, **Superset · round 1 of 3**): for each exercise its name, then weight × reps and **Hit goal** on one line, pre-filled, and under them how many more reps I could have done, if I like (**Left in the tank: 0 · 1 · 2 · 3+**, one tap, again to clear, in hairline boxes until one is picked). Every change is saved as it's made, so there's nothing to confirm, and a note shows only when a tick does something: **Next time: 105 lb** beside the name once Hit goal is ticked. A bodyweight set has no unit. A **⋯** button at the end of the name opens what's rarely needed: **Warm-up**, for a lighter set done to get ready (see *Warm-up sets*); **Assisted**, when the weight is help from the machine (kept as a minus); and **Edit workout**, the edit screen open on this exercise's sets, where tapping a set changes its numbers, Hit goal or Warm-up, or deletes it (a set done by mistake), after asking once. Time exercises need nothing: the stopwatch was the duration. With nothing to enter (after a time exercise, or when the workout is opened again), the break shows **Today so far** instead: every exercise done in this workout in short form (`3 × 10 at 100`, with a warm-up set written small under it: `Warm-up 12 at 60`), with **Edit** to the edit screen. One big button at the bottom names what's next: **Start set 3**, or **Start pull-ups**. It only starts the next set, closing the lines as they stand. Above it, **Next** says where it is in the plan (**Next · Set 1 of 3**, **Next · Superset · round 1 of 3**), then its name and the weight and reps it starts at (`140 lb × 8`, each exercise of a round on its own line, and a note when it went up for a hit goal, and **Flat for 4 workouts** when the exercise has gone flat: see *Plateaus*), so the weights can be ready before the rest is up, with **Change** beside it. More of what I just did starts from the numbers in the lines above, so then Next is one line (**Next · Set 3 of 3**, with the flat note when there is one); after a warm-up set it shows its numbers again, since the next set starts from another weight.
4. **Finish workout** is always reachable, in every state.

A button holds its words. When a name is too long for it, the big button says **Start next exercise** or **Start superset**, and the ones above it **Another set** or **Move on**; Next, above them, names it in full.

The break screen reads **Rest 0:48**: the word big beside the timer, counting up. **Tapping the time** turns it into a countdown (and back); the choice sticks for later rests.

- **It learns:** the countdown after an exercise starts from the one I set for it last time; never set, from how long I usually rested after it last time (the middle rest, to the nearest 15 seconds); with nothing to go on, 1:30. **−15s** and **+15s** adjust it, and that's remembered.
- **At zero** the watch buzzes, and the next set starts by itself. The phone buzzes and beeps instead only when no watch is connected (no heart rate in the last 15 seconds), so they never both go. The last ten seconds turn red. After the last exercise, a cool-down waits for a tap.
- With the watch on, the watch keeps the time: at zero it starts the next set on the phone wherever the phone is, in a pocket with its app asleep included. The phone checks the countdown the watch heard is still this rest's, so one that changed meanwhile starts nothing.
- Without a watch, starting by itself and the phone's buzz need the app open on the break screen (the phone's screen can be off). A countdown that ran out while I was on another screen, or while the phone slept, doesn't start anything; it shows how far over I am (**+0:23**).

**The notification:** the workout also sits in the notification bar and on the lock screen, so the phone can stay in a pocket: **Rest** with the countdown (or the time since the set, counting up) and what's next, or the running set and its time. The system keeps the timer ticking without the app. On Android 16 and newer it's a Live Update, which puts the timer in a chip in the status bar. Tapping it opens the app.

### Pre-filled and suggested values

The app is suggestive:
- Weight and reps pre-fill from the previous set in this session; the first set of an exercise pre-fills from the first set the last time I did it. Warm-up sets are passed over, in this session and last time's.
- **Hit goal:** every set's line on the break screen has a **Hit goal** tick box. Next time, that exercise's first set suggests the weight of the set I marked plus 5 (in that set's unit), and the following sets pre-fill from it as usual. Assisted weights move toward less assistance (−40 becomes −35); bodyweight stays bodyweight.
- **Claude's plan:** once a look back's plan is taken (**Use for next time**), the next time I do each of its exercises, the first set pre-fills from Claude's weight × reps instead, and Next on the break screen says **From Claude's look back**. Its sets count where the session doesn't plan them, and its rest becomes the exercise's countdown. It's for that one time: once the exercise is done again, the rules above are back.

### Next-step rules

Today's workout is its lines in the order they're done: each line is an exercise in its place, and each set belongs to the line it was done on. The same exercise can be on two lines, each with its own sets. What the big button offers is the first line, in that order, with sets still to do:

1. A line is done after its count: the sets the session gives it, or the ones set on the edit screen.
2. Without a count, if I've done the exercise before, it's done after as many sets as last time.
3. Between sets I can **move on to the next exercise** at any count. If I leave after two of three, those two are my finished exercise. While a set is running, **Skip set and move on** drops the unfinished attempt and leaves the next exercise ready to start. In a superset this applies to the whole round.
4. The remaining exercises follow their order in the editor. I can use the arrows to postpone an exercise, or add a fresh line to do the same exercise again later.
5. When I complete the planned count, **Another set of rows** or **Another round** lets me do one extra right away. Explicitly finishing or switching exercises clears that suggestion, including after I reopen the workout.

A warm-up set says where I am in the plan without being one of the exercise's sets: after it, the same set is still next.

When nothing planned is left, the big button is **Finish workout**, with **Another set** and **Add more** above it. When just tracking, nothing is planned, so an exercise is done when I move on from it: the break screen always offers **Different exercise** and **Finish workout** above the big button, and picking a different one closes the one I was on with the sets it has. With a cool-down, Finish workout reads **Start cool-down** instead.

### Warm-up and cool-down

A session can start with a warm-up and end with a cool-down, each turned on in its list of exercises. Both are only time and heart rate: nothing to enter.

- **Warm-up:** Start opens it in place of the first set: the time since Start, live heart rate, and what's next with **Change**. The big button, **Start overhand rows**, ends it and starts the first set. The watch and the notification show **Warm-up** like a rest, so the watch's **Start overhand rows** works too.
- **Cool-down:** where the big button would finish the workout, it reads **Start cool-down**. The cool-down shows its time and live heart rate, and its big button is **Finish workout**. A set started during it (from the watch, say) puts the cool-down off until the end again.
- **Finish** in the masthead still finishes at once, with no cool-down. Finishing during the warm-up makes the whole workout warm-up.
- **Edit** works during both; **Today so far** starts with the warm-up's time.

### Warm-up sets

Some days an exercise needs a lighter set first: biceps at the end of leg day, hamstrings after nothing but quads. It depends on the day, so it isn't planned in a session: it's said set by set. On the break screen, **Warm-up** is a tick box behind the **⋯** button at the end of the exercise's name; a set opened on the edit screen or on a workout's page in history has it too. A set ticked is kept, with its time and heart rate, and counted differently:

- **It isn't one of the exercise's sets.** The plan's count doesn't move (after a warm-up, **set 1 of 3** is still next), and neither does the masthead's tally. Its line says **Warm-up** beside the name, and has no Hit goal or Left in the tank: they fade.
- **No weight starts from it.** The next set pre-fills as if it weren't there, and so does next time.
- **It's left out of how I'm doing:** the last three times, improvement and its trends, plateaus, volume, each muscle's hard sets, and the rest the countdown learns from.
- **Claude is told it was a warm-up** (see *Claude's look back*), so the lighter weight isn't read as a slip and the plan for next time comes from the other sets. An exercise I only warmed up with gets no plan.
- **It's still shown:** **W** in place of its number among a workout's sets, **Warm-up 12 at 60** under the exercise in Today so far, **Warmed up** on the edit screen for a line with nothing else yet, and **14 + 1 warm-up** as a workout's Sets. The workout's time and what it burned count it like any set.

Unticking it makes it an ordinary set again. Time exercises have no warm-up sets.

### Changing today's workout

Machines are taken all the time, and some days go another way entirely, so a workout never has to follow its session. Each workout gets its own copy of the session's exercises when it starts, and all of it can be changed while it's going: what's left, what's done, and what's running. Changing it never touches the session, unless I say so.

**One screen does it: Edit workout.** **Edit** beside Finish opens it, and so does every **Change** (beside a running exercise, beside Next, beside each exercise of a superset's round), **Edit** on Today so far, **Edit workout** behind a set's ⋯, and **Add more**. Change opens it on that exercise's line, brought into view.

**Opening it pauses the workout.** A stamp says **Paused**, and until I leave nothing starts by itself: a rest countdown that runs out starts no set, on the phone or from the watch, whose countdown is called off, and the watch and the notification say **Paused**. A set that was running holds its clock (**Set 1 of 3 was running · held at 0:42**), and the time it was held isn't part of how long it ran; **Discard** throws it away, for one a countdown started that I'm not doing. Rest is the time since the last set whatever the app does, so it goes on counting: back on the break screen, a countdown that ran out meanwhile shows how far over it is and waits for a tap. **Resume workout**, the big button, goes back, and so does the way back at the top. A workout left paused when the app closes carries on when it opens again. Picking an exercise to start (**Different exercise**, when just tracking) pauses it the same way.

**The whole workout is one list**: a line for each exercise in its place, each with its own sets. **Done** comes first, ticked, with what was done (`3 × 10 at 60`); then **Still to do**, in the order it will be offered: the pen's dot on what's now or next, and for each line what's done of it, what's left, and how it went last time (`Now · 12 at 30 · 2 to go`, `3 sets · last 10, 10, 9 at 95`). A superset is bracketed in the pen under a heading of its own (**Next · Superset · 3 rounds**). Arrows move a line (a superset as a whole) a step up or down among the ones still to do; one with a set running stays where it is.

Tapping a line opens it:

- **Its sets**, one a row. Tapping one changes its weight, reps, Hit goal, Left in the tank or Warm-up, or deletes it after asking once. **It was another exercise…** puts the set on another of today's lines, or on a line of its own for an exercise today doesn't have. **Log a set I did** writes in one done off the clock, from the numbers it would have started with; it has no time of its own, and says **logged**.
- **Sets** and **Rounds** show the planned count or the count suggested from previous workouts. With a target of three, one tap on minus changes it to two. The minimum is the number completed. Reaching that minimum drops an unfinished set or round. An exercise with no target or history shows **Auto** until I start it, then shows the set I'm on or about to start.
- **Finish exercise** keeps my completed sets and leaves the next exercise ready. **Switch to…** finishes the exercise and lets me choose which one comes next. **Do this next** on another line does the same. The other pending exercises keep their order.
- **Change…** on an upcoming exercise replaces it in that slot. Choosing another scheduled exercise exchanges the two, keeping their line identities and any superset partners. **Replace in superset…** changes a member of the active superset while its partners carry on. The editor also lets me correct an exercise recorded under the wrong name.
- **Superset…** pairs the line with another one still to do, or with an exercise today doesn't have. It counts from the next round, and joins a round that's running, on the same clock. Said after rounds were done, it asks whether the other went with them: **Add it** writes its sets in beside those rounds, at their times, to be put right; **From now on** leaves them.
- **Remove** takes the line out of today, asking first when it has sets done, which go with it.
- A superset's heading opens its **Rounds**, **Do this next**, **Split** (each exercise alone, for the rounds it had; a running round goes on as a set of the first) and **Remove**. One of its exercises has **Take out** in Superset's place: it comes right after, alone.

Under the list, **Add exercise** adds a line after the others and **Add a session** adds a whole other session's exercises (an ab session after the bike): **After the others**, or **Replace what's left**, which keeps what's started and lets go of the rest.

To repeat an exercise later, use **Add exercise** and **Its own line**. The new entry counts its sets independently. **More sets of it** lets me deliberately extend an existing entry.

**What's done stays done.** Deleting a set from a line that was done, or saying it was another exercise, leaves the line done with the sets it has left, rather than bringing it back as something to do; with no set left, the line goes. A line still to do keeps its count.

**Every change is made at once and can be taken back**: the last one is named above the big button with **Undo** (`Removed Incline chest press`), one after another back to how the workout was when the screen opened. Resuming keeps them.

**Today only, unless I say so.** Under the list: *Today only. Push day itself stays as it is.* **Save as Push day too…** asks once, then makes the session these exercises in this order, with their sets and supersets, from next time on. Workouts already done stay as they are, and Undo takes that back too.

A workout that was open when the app was updated to this is carried over once, as it's opened: each set goes to the line it counted for, a set of an exercise the plan no longer had gets a line of its own, an exercise I'd gone past waits right after the one I'm on, and one with no count that I'd moved on from stays done.

### Speed

Every tap has to feel instant. The open workout lives in memory: Stop, Start and the break screen change on the spot, and saving happens in the background, one write at a time and in order. Buttons react the moment they're pressed, and each step slides in, already mostly visible so the slide never reads as waiting. Debug builds run compiled code too (the Android interpreter is off), so testing feels like the real thing.

Opening has to be quick, and stay quick as the log grows. Today reads only what it shows: the list of workouts for the week and the streak, today's food, and the last 30 days of weigh-ins (plus the latest few for the list). The workout history behind suggestions and the last three times, every set ever logged, loads once Today is up, so it never holds Today up and is usually ready before Start or Resume needs it. The history screens read only what they show too: a past workout reads its own sets and the heart rate during it, and Gym reads how many sets each workout had of each exercise rather than every set. Stats works from the history already in memory and draws each line from the sets as it opens: a few milliseconds a line, even over years of workouts. Calories takes each workout's kept average heart rate, never the readings behind it.

### Supersets

My back days are almost all supersets: a back exercise paired with a triceps exercise, like pull-ups and dips, or skull crushers straight into rows. I go from one to the other without stopping, so a round is one activity: **Start pull-ups + dips** starts both, the screen shows both side by side, and one **Stop** ends the round. The break comes after each round, and that's where both are entered. Each round stores a set of each exercise, in order, with the round's start and stop, so both get the same time and the same heart rate. The session says which exercises go together, and today's workout can say otherwise: two can be paired on the edit screen, even after a round is done, and a superset taken apart (see *Changing today's workout*). Swapping one of them part way keeps the round count: the new one joins the next round.

**(later)** Other patterns, like many sets of one rep, are just many sets; nothing special is needed.

### A new exercise

When I start a set of something that isn't in the session's template:

1. Type its name. Names I've used before are offered; picking one links to that exercise.
2. For a new name, choose **Weight** or **Time**.
3. The set starts. With a key on the phone, Claude tags the new exercise with its muscles meanwhile (see *Muscle map*).

### Logging after the fact

If I worked out without my phone, I can fill in a session afterward: pick the date, add exercises, and type weight × reps or a duration for each set. Such a session has no heart rate and no rest times, and is marked as logged afterward so the analysis can tell. It still counts as a gym day.

### Time-based exercises (planks, walking, cardio)

The stopwatch is the duration. Biking 5 minutes, resting 30 seconds and biking 5 more is two sets with a rest between, the same loop as lifting. A 20-minute ride without stopping is one set. Typing a duration is only for logging afterward.

## Adaptive: am I doing better?

My method: pick a weight and aim for three sets of 10. If I hit 10, 10, 10, the next time I do that exercise I go up in weight and aim for 10, 10, 10 again. Hitting every target is the win; missing reps means stay at that weight.

Sets vary (3 × 10 one day, 5 × 5 another, 2 × 6 then 2 × 12 at a lower weight), so each exercise is compared with the last session that had it on several signals, each up, flat or down. I choose which signal leads.

| Signal | Example |
|---|---|
| Heaviest weight | 100 → 105 lb |
| Reps at that weight | 10, 10, 8 → 10, 10, 10 |
| Total work (weight × reps, all sets) | 3,000 → 3,150 lb |
| Heart rate during sets, for the same work | avg 142 → 136 bpm |
| Time (time exercises) | 20:00 → 24:00 |

"Flat" over a stretch (the same weight × reps for a month) is a signal too: time to push.

Suggestions from my method ("Last time 10, 10, 10 at 100. Try 105.") come from Claude's look back after each workout (see *Claude's look back*).

### Improvement (the default lead signal)

Until I choose a lead signal, one number stands for "better", so the Gym trend has something to show:

- **Each exercise** counts as its sets' average estimated one-rep max, weight × (1 + reps ÷ 30), so heavier and more reps both count, however the sets were split (10, 10, 8 → 10, 10, 10 at 100 is +1.7%; 100 → 105 is +5%). Bodyweight and assisted sets lift my body too, at my last weigh-in before the workout, the same for both workouts (−50 → −40 assist at 200 lb is +6.7%); with no weigh-in, plain bodyweight compares by reps alone. Time exercises count their average set length. Warm-up sets count for nothing.
- **A workout's improvement** is how its exercises did against the last time I did each, averaged (the geometric mean, so +10% and the same ratio down even out). Exercises done for the first time are left out; with none to compare, a workout has no improvement. It's worked out once after Finish and stored; workouts finished before this existed get theirs the first time Gym opens.
- **The trend** is each exercise's change since its first time, averaged over every exercise compared so far. More workouts in a week don't inflate it: bench +10% and curls +10% is +10%.
- **A trend of some workouts** (a routine's, a session's or an exercise's, on Stats) compares each of them only with the last of them that had each exercise, the other workouts left out. It's worked out from their sets when Stats opens, not stored.

## Plateaus

An exercise has gone flat when its best workout came 4 or more of its workouts ago and none since beat it. A workout's score is the
same one the improvement uses (its sets' average estimated one-rep max, so heavier or more reps both count), and matching the best
doesn't beat it. Bodyweight and assisted exercises count one body weight for every workout, the latest weigh-in's, so losing
weight doesn't read as getting weaker.

- On the rest screen, Next says **Flat for 4 workouts** in the pen.
- An exercise's Stats page says **Flat since Fri, Oct 9: 4 workouts without a new best**.
- Claude's look back is told, and tries in this order: chasing reps at the same weight; a step back for a week, then building
  again; or a different rep range for a few weeks. Never a week off, and never a swap.

## Muscle map

Which muscles did this week train, and which did it miss? **Stats › Muscles**:

- A figure from the front and one from the back, each muscle shaded by the week's hard sets: hatched in ink in Logbook, denser as
  they add up and cross-hatched from 10; lit in the training channel's lime in Telemetry, brighter as they add up. A key under
  them: none, 1–4, 5–9, 10+.
- **Missing:** the muscles at none, in the pen: **Abs 0 · Calves 0**.
- Each muscle's sets on a line against a band from 10 to 20, hatched past 20. **Last week** shows the week before.
- **Exercises' muscles** lists every exercise with what it trains, and who said so; a tap opens one, where each muscle is **Main**,
  **Helps**, or neither (all clear for cardio). Mine is kept as I save it, and Claude never changes it.

How it counts: a set counts 1 for each muscle its exercise is mainly for, and ½ for each one that helps; counted this way, sets
predicted growth best (Pelland 2024). About 10 to 20 hard sets a week grows a muscle well, with less to gain past 20 (Schoenfeld
2017). A week runs Monday to Sunday, by the day each workout started. Empty sets don't count, and neither do warm-up sets or exercises not
tagged yet. The 15 muscles: chest; front, side and rear delts; biceps, triceps and forearms; lats, upper back and lower back; abs; glutes,
quads, hamstrings and calves.

**Claude tags them** (task `workout.tag-exercises`, at low effort): every exercise not tagged yet, in one question, with its name,
weights or time, and how I did it last, and with the ones I tagged myself, to follow where one is alike. It's asked when an
exercise is made, when the muscle screens open, and before a look back that needs the week's muscles; one asking at a time, and an
exercise made during one is tagged right after. Its answer is checked: each exercise once, one to three main muscles and up to
three that help, none of them both, and cardio with none. When it goes wrong, the screens say why, with **Try again**, and the same
exercises aren't asked about again on their own until a new one is made. Without a key, the screens say how many aren't tagged, and
I can tag them myself. It costs a few cents a time.

## Claude's look back

After **Finish**, with a key on the phone and the look back on in Settings, the screen fades into a look back at the workout, by
Claude through the apps' shared [framework](../../Kit/Playground.AI.Assist/README.md):

- **At once,** the workout's own numbers: time, sets, volume and heart rate. **While Claude reads,** a heartbeat runs across a monitor
  at a resting 72 a minute: the pen drawing on a strip of ECG paper in Logbook, the heart channel's trace on the panel in
  Telemetry, with how long it's been. It takes about half a minute.
- **Then Claude's words,** line by line: a sentence or two on the day; a few lines on what went up or slipped; **Next time**, each
  weight exercise's sets × reps at a weight, its rest, how it moves from today (Up 5, Same weight, More reps), and why, from the
  numbers; and **Sets that looked off**, each with what the app saw and what Claude made of it (counted, its time left out, left
  out, or a typo?), with **Fix a set** opening the workout to change one.
- **Use for next time** takes the plan (see *Pre-filled and suggested values*); the stamp says it's set. **Not now** leaves my own
  suggestions as they are.
- **Trouble** says what it was: no connection, Claude busy, the key or the month's credit or the spend limit. **Try again** asks
  once more, or **Claude in Settings** goes to the key.
- **It's kept** with the workout: the workout's page shows its first lines and opens it again. A workout from before, or one finished
  with the look back off, has **Look back with Claude** there instead.
- **Leaving the app doesn't lose it.** While Claude reads, the phone keeps the app going, so opening another app, locking the phone
  or swiping the app off the recent apps leaves Claude reading; after ten seconds a quiet notification says **Looking back at your
  workout**, and tapping it opens the app. The look back is kept when it comes, and opening the app again shows it, or the
  heartbeat if Claude's still reading, never a second asking. Every question to Claude does the same: Ask Claude says **Answering
  your question**, the week's look back **Looking back at your week**, and the muscle tagging **Tagging your exercises with their
  muscles**. Android lets the app do this only while it's on screen, which it is when each of them starts.

What Claude is sent, and what holds it to its answer:

- **The workout as the app reads it,** and nothing else: each set's weight, reps, Hit goal and what was left in the tank, how long
  it ran, the rest before it, and the heart rate at its start, through it, at its lowest in the rest before, and how far it fell in
  the minute after; each exercise's planned sets, rest countdown, what the last look back said for today, its last three times
  before this workout, and whether it's gone flat (see *Plateaus*); the hit-goal step, my weigh-in before it, and my calorie goal
  against maintenance. Never the raw heart-rate stream.
- **The week's muscles,** only on the week's last planned workout (the routine in use has nothing on a later day): each muscle's
  hard sets from Monday to this workout, the ones at none, and the week's exercises not tagged yet, which are tagged first. When
  some got none, the last highlight names them, as a fact: never a swapped, added or changed exercise. On the other days it says
  nothing about muscles, since the week's other workouts are still to come.
- **Warm-up sets** are sent marked as such, with no number among the exercise's sets and nothing flagged as odd about them.
  Claude leaves them out of the exercise's reps, weight and plan, and an exercise with only a warm-up isn't planned; its answer is
  held to that, since a weight is checked against the working sets only.
- **What was left in the tank** is read across an exercise's sets, never from one, since people guess about a rep low: every set at
  its reps with 3+ left means two steps up where that's within a tenth of the weight; 0 left on the last set, one step; reps
  missed with 2+ left, the same weight and a push closer.
- **What looks off, found by the app,** so Claude only judges it: a set over 3 minutes or 3 times its usual length (a late tap on
  Stop, or the walk to the next machine); a rest under 30 seconds or half its countdown; heart rate climbing by 15 through a rest
  and falling by 10 through the set after it (the set done before Start was tapped); a weight 2.5 times (or under 0.4 times) the
  exercise's others, or 30 reps and more that are 3 times its others (a typo); and Hit goal ticked on fewer reps than an earlier set
  at the same weight, or left empty when every set reached last time's goal.
- **My method is the rule** (see *Adaptive*): up a step after a hit goal, or when every set reached its reps; the same weight when
  reps fall short; down only after two short workouts running. Never a swapped or added exercise, until I'm lighter and steady.
  While I eat below maintenance, a flat day isn't a failure. Rest gets longer when reps drop set to set and shorter when they hold;
  heart rate only weighs in beside the reps, since a watch reads it poorly at the wrist while lifting, and a low one is never a
  reason to go heavier.
- **Its answer is checked** before it's shown: one plan for each weight exercise of the workout and none for timed ones; 1 to 10
  sets, 1 to 50 reps, a rest of 30 seconds to 5 minutes in steps of 15; a weight whole hit-goal steps from one used today or in its
  last times, by at most a tenth of it or one step; bodyweight stays bodyweight; notes only about the workout's sets. An answer
  that fails is asked for once more, with what was wrong.
- **Cost:** about 10 to 25 cents a workout on Claude Opus 5.5 at medium effort, from the plan's monthly API credits; Settings shows
  this month's.

## Ask Claude

The spark at the top of Today opens **Ask**: a box for a question about my training, with three to start from, **What should I do
next workout?**, **What muscles am I missing?** and **How's the weight loss going?**

- **While Claude reads,** the question waits above the look back's heartbeat, with how long it's been.
- **Then its words,** line by line: a sentence that answers, and a few short paragraphs from my numbers. Where it says what to lift
  next time, **Next time** lists each exercise as the look back does (3 × 10 at 105 lb, Up 5, its rest and why), and **Use for next
  time** takes them the same way (see *Pre-filled and suggested values*).
- **Asked before:** my last few questions stay below, each a tap from its answer; the newest ones go with a new question, so a
  follow-up reads as one.
- **Trouble** says what it was, as the look back's does, with **Try again** or **Claude in Settings**. Without a key, the page says
  where to put one.
- **Leaving the app** doesn't lose the answer, as with the look back (see *Claude's look back*).

What Claude is sent with a question (task `workout.ask`, Opus 5.5 at medium effort): the last 8 weeks, week by week, each with its
workouts against the routine's gym days, each muscle's hard sets and the ones with none (see *Muscle map*), the food days logged
and forgotten with their average eaten and under maintenance, and my average weigh-in; each exercise done in them, with what it
trains, its times there, whether it's gone flat, and any plan waiting for its next time; my latest weigh-in and how my weight
moved over 4 weeks by the line through the weigh-ins, my calorie goal, and maintenance by the formula and by the scale; the routine
day by day, and its next workout with what each first set starts from. Exercises not tagged yet are tagged first.

My method is the rule there too: up a step after every set hits its reps, the same weight until it does, never a swapped, added or
dropped exercise, and a muscle the weeks miss is pointed out, never fixed with a new exercise. Its plans are checked like the look
back's: each exercise once, a weight exercise from what it was sent, 1 to 10 sets, 1 to 50 reps, a rest of 30 seconds to 5 minutes in
steps of 15, and a weight whole steps from one in its times, by at most a tenth of it or one step. About 10 to 25 cents a question.

## The week, looked back

On the Monday after a week, or once the week's last planned workout is done (no planned day left after today, and today's done if
it's one), the app asks Claude to look back at it as Today opens: never in the background, and no notification says when it's ready
(while Claude reads, the one that keeps the app going says **Looking back at your week**; see *Claude's look back*). Without a
routine, only on Monday. A week with no workouts isn't looked back at, and each week is asked once.

- **Today** shows its card while it's the latest: **Last week** (or **This week**), with Claude's sentence on it.
- **Its page,** a tap away: the week's **Gym days** against the plan, naming a planned day missed; **What went up**, each lift with its
  numbers; **Muscles**, the ones that got no sets (pointing out only, with **Sets by muscle**); **Calories**, the week's food against
  maintenance and what the scale's line did, with **Day by day**; and one or two things for the week after, in the pen. The weeks
  before are listed under it.
- **Trouble** shows on the page as the look back's does, with **Try again** or **Claude in Settings**.

What Claude is sent (task `workout.week`, Opus 5.5 at medium effort): the week as Ask Claude sums weeks up (see *Ask Claude*), each of
its days with the session planned and the workouts done, the 4 weeks before it, its exercises with their times over the 8 weeks to its
end, my body at its end, the routine and its next workout. The same method holds: never a swapped, added or dropped exercise. Its
answer is checked to have the gym days and calories, one or two things for the week, at most six lines of what went up, and no
missed muscles when none were. About 10 to 25 cents a week; Settings › Claude turns it off.

## Consistency

Derived from session dates alone:
- gym days per week, out of the routine's planned days
- the streak: with a routine, gym days in a row, where a planned day I skipped ends it, rest days never do, a workout on one still counts, and today only counts once I've been; with no routine, weeks in a row with at least one gym day
- for time exercises like walking: total time per day and per week

## Weight

- Pounds by default, switchable to kilograms.
- An empty weight means bodyweight (push-ups).
- Negative weights are allowed, for assisted exercises (assisted pull-ups, assisted dips).
- **(proposed)** Store each weight exactly as entered (number + unit) and convert only for display and comparison, so a logged 100 lb never turns into 45.36 kg.

## Heart rate

The watch streams heart rate (about once a second) for the whole session, sets and breaks alike. The phone tells the watch when a session starts and finishes. From one stream the app derives:

- heart rate during each set (readings between the set's start and stop)
- heart rate during the warm-up and the cool-down
- heart rate while resting (readings between sets), and how far it falls after each set: from the peak within 10 seconds of the stop (it keeps climbing a moment after) to now. It's shown during the rest as it is, never as a rest to wait for: no study gives a heart rate to wait for between sets
- the whole session's curve
- the workout's average, from Start to its last set (through a cool-down, to Finish), for what it burned (see *Calories*)

How it runs:

- **Start** on the phone opens the heart rate screen on the watch; I never touch the watch. If the watch can't be opened directly, it gets a "Workout started" notification instead. With the watch screen off, that notification opens the heart rate screen on its own.
- **The watch screen** wears the phone's theme, colors and fonts (Logbook's paper and ink, or Telemetry's dark panel and lime): the time up top, then what the workout is doing (**Rest 1:12** counting down, or the set and its time), heart rate big in the middle, and how long the workout has run. Its button is the phone's big button, in the workout time's place: **Stop** while a set or a superset's round runs, **Start pull-ups** (or **Start cool-down**) between them. Finishing stays on the phone. When the watch screen times out, the app stays up, dimmed to light print on black, for the whole workout instead of going back to the watch face: the workout is an ongoing activity, whose icon on the watch face also taps straight back in. **(later)** A small graph or a zone scale under the number.
- The phone tells the watch what the workout is doing on every change: a set started or stopped, a rest countdown turned on or adjusted.
- **Rest is up:** when the countdown hits zero, the watch buzzes, starts the next set on the phone, and, if its app isn't showing, comes up on its own with the set running. The phone's app doesn't need to be open: the watch keeps the time, and the phone hears it in the background. Out of the phone's reach it still buzzes, and shows **Rest is up +0:05** with **Start pull-ups** for when the phone is back.
- The watch keeps reading with its screen off, and holds readings while the phone is out of reach, then sends them all.
- **The phone** shows the live number on the set and break screens, and saves every reading, even with the phone app in the background. Without a recent reading it says it's waiting and offers **Open on watch**.
- **Finish** (or cancelling an empty session) closes the watch app. If that message doesn't arrive, the next reading the phone gets for a finished workout sends it again, and the watch stops on its own after 4 hours.
- Opening the watch app by hand works too: it reads until I close it.
- **Kept averages:** Finish works out the workout's average heart rate and keeps it with the workout. Readings the watch held and sends after Finish are taken in then, and deleting a set of a past workout works it out again. Workouts from before averages were kept get theirs once, after Today is up.

## Calories

- Just what I ate. Not tied to sessions.
- Enter one total before bed, or add amounts through the day; both are entries summed per day, by the day on the clock when I ate. Every entry is kept, so every day is there to look back on; a day counts once it's over.
- Goal 1,800 a day, changed in Settings.
- **Maintenance** is what would keep my weight where it is: resting calories by the Mifflin-St Jeor formula (10 × kg + 6.25 × cm − 5 × age, then +5 for a man or −161 for a woman), times how I spend a usual day outside workouts (1.2 sitting most of it, 1.375 on my feet some of it, 1.55 on my feet most of it, 1.725 physical work all day). Each day takes the weigh-in nearest before it ended, so maintenance follows my weight down. Until my sex, age, height and a weigh-in are in, Today takes it as 2,200.
- **Each workout** adds what it burned on top of resting to the maintenance of the day it started: (METs − 1) × kg × its time, from Start to its last set (to Finish when a cool-down ran, so a workout left open isn't counted on). Lifting is 3.5 METs (weight training, in the 2024 Adult Compendium of Physical Activities), rising to 6 (vigorous) as the workout's average heart rate goes from 64% to 77% of my maximum (208 − 0.7 × age); a workout of only timed exercises, like a walk or a run, goes on to 8.8 at 96%. Without heart rate or my age, it's 3.5; without a weigh-in, nothing. It's rough, within about a third either way at best, so a workout shows its likely range. A rest day is maintenance alone, and today's goes up once a workout is finished.
- **A day I forgot to log** (it's over, and I'd started logging by then) counts as eating exactly maintenance: no loss and no gain, until I pick it on Calories and add what I ate. The averages count it that way, and say how many days were logged and how many were taken at maintenance. What my logs should do to my weight is the deficits added up ÷ 3,500 a pound (7,700 a kilogram); a day that counts neither way, like one before I started logging, counts as an average one.
- **The scale's change** is read off the straight line through the weigh-ins in that time, so one heavy morning doesn't swing it. It needs two weigh-ins a week apart.
- **Worth a look:** Calories asks once about what looks like a slip in the last four weeks. A day logged under half my usual day (the middle of my logged days, once there's a week of them): **Was that all on Thu, Nov 5? 850, under half your usual 2,068**, with **Count at maintenance** (it then counts like a day I forgot, everywhere; the day on the chart offers **Count as logged** to take it back), **Add food** (opens the day on the chart), or **It's right**. A weigh-in more than 4 lb off the line through the others within two weeks either side (or 2% of my weight, if that's more): **Keep it** or **Delete it**.
- **Maintenance by the scale:** under the last four weeks, when the logs and the scale disagree by 100 a day or more, Calories says **By your scale, your maintenance is about 2,150 a day, not 2,400**, with **Use it**. It's what I ate on the days I logged, on average, plus the scale's change worth in calories a day; days I forgot are left out, since they count at maintenance and would pull it toward itself. It needs three weeks, two thirds of the days logged, and weigh-ins at least twice a week across two weeks. Used, maintenance everywhere moves by the difference, rounded to 50 (**Maintenance −250 by your scale, since Nov 8**, with **Undo**), and Settings says so; it's offered again at most every four weeks. When logs and scale disagree it's usually food that didn't get logged, not metabolism, and this takes it in either way.

## Body weight

A weigh-in whenever I step on the scale, charted over time.

## Data model

```
Routine            Id, Name
RoutineDay         RoutineId, Day (Monday 0 to Sunday 6), TemplateId (empty = rest day)
SessionTemplate    Id, Name, Order, WarmUp, CoolDown
Setting            Key, Value                    (the routine in use, the theme, rest countdowns, the calorie goal, sex, birth year, height, usual day)
TemplateExercise   TemplateId, ExerciseId, Order, PlannedSets (optional), SupersetGroup (optional)
SessionExercise    SessionId, ExerciseId, Order, PlannedSets, SupersetGroup, FinishedByUser   (the workout's own lines, changed as it goes)
                   Line                          (the line's number in its workout, kept while it moves; its sets carry it)
Session            Id, TemplateId (empty = just tracking), StartedAt, FinishedAt, LoggedAfterward
                   WarmUp, WarmUpEndedAt         (copied from the template at Start; warming up from StartedAt until the first set)
                   CoolDown, CoolDownStartedAt   (cooling down from Start cool-down until FinishedAt)
                   AverageBpm                    (worked out at Finish; 0 without readings)
                   PausedAt                      (while a screen that changes the workout is open; empty otherwise)
Exercise           Id, Name (unique, ignoring case and extra spaces), Measure (Weight | Time)
                   TaggedBy                     (who tagged its muscles: claude or owner; empty until tagged)
ExerciseMuscle     ExerciseId, Muscle, Main     (the muscles an exercise trains: Main for the ones it's done for, else it helps)
Set                Id, SessionId, ExerciseId, Order,
                   Line                         (the workout's line it was done on; 0 in workouts from before lines)
                   StartedAt, StoppedAt         (empty when logged afterward; the same moment for a set written in on the edit screen)
                   Weight, WeightUnit, Reps     (weight exercises; empty weight = bodyweight, may be negative)
                   Duration                     (time exercises; from the stopwatch or typed)
                   HitGoal                      (checked on any break screen)
                   RepsLeft                     (how many more reps it had in it: 0 to 3, 3 meaning three or more; empty when not said)
                   WarmUp                       (a lighter set done to get ready: kept, but not one of the exercise's sets)
                   PausedSeconds                (how long it was held while the workout was paused: not part of how long it ran)
HeartRateSample    At, Bpm                      (matched to sessions, sets and rests by time)
FoodEntry          Id, At, Calories
BodyWeightEntry    Id, At, Weight, WeightUnit
Settings           CalorieGoal 1800, Sex, BirthYear, HeightCm, DailyActivity (Sitting), Unit lb; maintenance 2200 until it can be worked out
DataCheck          Kind, Item, Answer   (what I said about a slip: a day (its date) to count at maintenance or that's right; a weigh-in (its id) to keep)
LookBack           SessionId, At, Kind, Summary, Notes, Input, Answer, Cost, AppliedAt   (Claude's look back at a workout, one each, as JSON;
                                                                                      gone with its workout)
Question           Id, At, Question, Kind, Summary, Notes, Input, Answer, Cost, AppliedAt   (a question asked of Claude, with what it was sent
                                                                                      and said as JSON, and when its plan was taken)
WeekLook           Monday, At, Kind, Summary, Notes, Input, Answer, Cost   (Claude's look back at a week, one each by its Monday, as JSON)
ClaudeCall         Id, At, SessionId, Task, Version, Model, Attempt, Kind, Summary, Question, Reply, tokens in and out, Cost, Ms, MessageId, Error
                                                                                     (every call to Claude, kept for the month's cost;
                                                                                      a tagging's has no SessionId)
```

Settings also keep, by key, what the scale added to maintenance (`MaintenanceAdjust`, with when, and what it was before, for Undo), each exercise's rest countdown (`RestTarget:<exercise>`), Claude's plan for its next time once taken
(`Trainer:<exercise>`: the workout it looked back at, weight, unit, reps, sets and rest), `LookBack` = `off` when the look back
is turned off, and `WeekLookBack` = `off` when the week's is. The Claude key is never in the data file: it's in the phone's secure storage.

All of it is in one SQLite file on the phone, `adaptiveworkout.db`, backed up whole to Documents/Workout backups (Settings ›
Your data) through the Kit's sync: read with SQLite's backup while the app has it open, kept under its fingerprint, so a backup
with nothing changed since the one before adds nothing, and searched for Claude's key, which a backup never holds. A backup
restores only into Workout: it must have Exercise, WorkoutSession, WorkoutSet, FoodEntry and BodyWeightEntry, as every version's
data file has, and one from an older version is brought up to date as the app opens it. What's counted as mine, which the first
start after an update finds none of with fewer rows than the backup made just before it, is every table but ExerciseMuscle
(Claude tags the exercises again) and ClaudeCall (a log of what each call cost); the settings count too, but on their own they
don't make a fresh install's data worth backing up before a restore. Backups to Google Drive as well, later.

## Build order

1. **Today:** calories, weigh-ins and the gym-day check, with storage on the phone. *Built.*
2. **Sessions:** routines, templates, the set loop, the last three times, supersets, Hit goal. *Built.*
3. **Live heart rate** from the watch during sessions, with the rest timer on the watch and in the notification. *Built; needs its first run on the real watch.*
4. **Changing a workout as it goes** and logging after the fact. *The edit screen is built: reorder, swap, superset, remove, add, fix or move a set, log a set, undo, save as the session. Logging a whole workout after the fact not yet.*
5. **Adaptive comparisons** and charts. *The improvement trend is built, on Gym for every workout and on Stats for each routine, session and exercise; choosing the lead signal not yet.*

## Later

What's next, in order, with the research behind each part: [plan.md](plan.md). Further off:

- Goals and suggestions: a target per exercise (sets × reps), "try 105 today".
- Choosing which "better" signal leads.
- More exercise measures (distance, reps only).
- A categorized exercise picker.
- Macros.
- Backups to Google Drive with a Google account, as well as the phone's own in Documents (the Kit's sync has a place for it).

## Open questions

None right now.
