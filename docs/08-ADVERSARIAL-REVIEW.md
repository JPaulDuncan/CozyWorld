# 08 — Adversarial Review

I attacked this design as three hostile readers: a **balance exploiter** looking for a strategy that
trivialises the game, a **new player** who will bounce off anything unexplained, and a **shipping
producer** asking what this actually costs to build.

Twenty-four findings were real. Every one is listed below with what happened to it. Ten more were
found and *not* fixed; those are in §3 with reasons, because an honest "accepted, deferred" is worth
more than a silent omission.

**Four of these would have been shipping disasters** (F3, F11, F23 and F24). None was found by reading the
design. F3 was found by the simulator; F11 by asking "where does this temper come from?" about a charm
I had already written, reviewed and committed; and **F23 by a user telling me the gameplay was not
obvious, which it was not.** The third is the one worth dwelling on: it was not an oversight but a
position I had argued for in a document, and no amount of re-reading that document would have found
it. Auditing the design against *what it demands of a player* did.

F24 is the most embarrassing and the most instructive: I published an interactive page three times
without once looking at it render. It was blank. The lesson is not "be more careful" — it is that
**a claim about something visual is not verified until it has been looked at**, and that is now a
tool (`tools/render_check.py`) rather than an intention.

---

## 1. What the process actually caught

A note on method, because it matters more than the findings. Three things did nearly all the work:

| Technique | Findings |
|---|---|
| **Making the balance executable** — a simulator reading the shipped JSON | F3, F4, F5, F6, F7, F8, F10, F14, F22 |
| **Arithmetic on my own prose** — multiplying out claims I had written in words | F13, F14, F17 |
| **Asking "where does this come from?" of every mechanic** | F11, F12, F15 |
| **Auditing a system against what it DEMANDS rather than what it says** | F22, F23 |
| **Actually looking at the output** — screenshots, console errors | F24 |

Reading the documents carefully found almost nothing. Running them found everything.

---

## 2. Findings — fixed

### F1 · A tension I claimed exists, doesn't
**Severity: design-integrity.** `docs/04` §2.2 originally claimed that Depth gates force you to grow
crops *below* their revenue optimum, creating a within-crop tension between profit and quality.

The algebra says otherwise. `τ_cap` is precisely where Depth reaches its cap, so the revenue optimum
and the maximum-Depth point are the same temper. There is no within-crop tension at all.

**Fixed** by stating the truth and replacing it with the tension that *is* real and is sharper: the
conflict is at the **portfolio** level (century-fruit earns ~⅓ of what table-peas do and you grow it
anyway because the finale needs it), plus **commitment cost** — a slow plot is occupied for weeks and
cannot answer a standing order.

### F2 · Basin budgets were internally inconsistent
Budgets were written as "1,000 grains over 34 cells", which at any sane grain unit is not a valley at
τ≈1. There was no defined relationship between grains, τ, and cells at all.
**Fixed:** defined `1 grain = 0.01 τ·cell`, recomputed all seven budgets, and added an assertion that
`budget = cells × τ × 100` for every basin.

### F3 · Bell bronze was unmakeable — a hard progression softlock ⚠️
**Severity: critical.** `bell_bronze` required input Depth ≥ 4. Its input `emberkin` has
`depth_max = 3.0`. Bell bronze is therefore impossible to make — and it gates **two Regulators**
(the Weft Comb and the Great Bell) and the Tier-3 Ladle.

A player would have hit this roughly twenty hours in, with no recourse and no explanation.
**Fixed:** `min_input_depth` 4.0 → 3.0. Now asserted for every recipe and every Regulator cost, by
walking the recipe graph back to its roots.

### F4 · Century preserve was unmakeable
Same class: required Depth 7 from `snowbell`, which caps at 6. **Fixed:** gate lowered to 6.0.

### F5 · Derived prices ignored a term in their own formula
Base prices were derived as `rate·T / (τ_cap · (D/5)^1.6 · base_yield)` — but actual yield is
`base_yield · τ^0.5`, so every crop with τ>1 was mispriced. Cinderstep crops were inflated ~2×.
**Fixed:** `sim/tune.py` now derives from the model's own `YieldAt()` rather than a restatement of it.

### F6 · The Rimewick was the richest basin in the valley
`rime_moss` and `snowbell` were missing the `deep` tag, which is the pricing lever that scales a crop
to 40% of its stage rate. A snowbell monoculture earned 22,737⌾ over 60 days — making the *slow,
patient, deliberately income-poor* basin the best place to make money. An exact inversion of the design.
**Fixed:** every Rimewick crop now carries the tag, and the tag's role is documented in the data file
so it doesn't read as flavour.

### F7 · An endgame crop was available in the starting basin
There was no availability gating on crops at all. `roof_lichen` (a slow, high-value dye crop) sat in
Hearthfall from hour zero and out-earned everything else by 61%, collapsing the early game into one
correct answer.
**Fixed:** added `stage` and `unlock` to every species. Strategy comparisons are now **stage-local** —
comparing a stage-0 crop against a stage-3 crop is a progression question, not a balance question.

### F8 · Prices were fair per plot, but temper is what's scarce
Prices equalised marks-per-plot-hour. But temper is conserved, so a crop wanting 2× the basin's
natural temper crowds out two ordinary plots. Low-τ crops were strictly better inside the budget, and
monoculture on them beat any portfolio by ~35%.
**Fixed:** the derivation now multiplies the target rate by `τ*/τ_natural`. A crop that costs more
temper must earn more.

### F9 · The simulator was lying (a bug in my tool, not the design)
Band-edge strategies looked **+94%** better than a portfolio in the Cinderstep. The cause was a fixed
1-hour timestep: Cinderstep crops mature in under an hour at their optimum, so each step could only
ever bank one harvest, and Depth over-accumulated before being banked.
**Fixed:** adaptive timestep sized to the fastest plot. Recorded because it is the most dangerous
category of finding — a measurement error that *confirms* a plausible-sounding worry.

### F10 · Saturation does not defeat monoculture, and I said it did
`docs/04` §4.2 claimed demand decay was the anti-monoculture mechanism. It isn't. Once *every* good
you produce is pinned at its price floor, the ratio between them is unchanged, so the highest-rate
crop still wins by exactly its rate advantage. Saturation cannot fix this in principle, at any
tuning.

**Fixed by finding the mechanism that does work:** processing. A pear and a pear-brandy saturate
*independently*, so value-adding buys a fresh market at demand 1.0. Measured across 12 basin/stage
cells: processing **never loses** and is worth up to **3.46×**. A diversified farm beats a monoculture
once both are processing, because a portfolio has more distinct recipes open to it.

The balance lever is workshop slots, not the demand curve. §4.2b of the economy doc now says so.
**This is a better economy than the one I designed on paper**, and I only got it by refusing to
believe a simulator result.

### F11 · The Even Hand charm conjured a basin out of nothing ⚠️
**Severity: critical.** The Even Hand sets a cell to exactly τ=1.000, three times a day. It did that
by overwriting the cell and booking the difference as inflow.

In the Rimewick (τ=0.30) that is **+210 grains per day against a 1,230-grain conserved budget** — the
basin's entire temper supply, free, every six days. Conservation is the load-bearing rule that makes
the valley a zero-sum budget you landscape. Without it there is no strategy layer left.
**Fixed:** `SetCellConserving` takes the difference from the rest of the basin. Now asserted: 30 days
of use in every basin, plus adversarial repeated use, net change < 0.001 grains.

### F12 · Hollowbell had the same bug
An area temper *push* with no stated source. **Fixed:** redistributes within its radius, net zero.
A rule was added to `charms.json`: **no charm may create or destroy temper.**

### F13 · The signature narrative mechanic was 240% of the playtime ⚠️
Osha lives at τ=0.02, so one reply takes an in-game season — 28 days. A day is 21 real minutes.

> 11 exchanges × 28 days × 21 min = **108 real hours**, against a stated ~45-hour playthrough.

The correspondence alone was 2.4× the whole game. Nothing flagged this because it lived across three
documents; it only appeared when I multiplied it out.
**Fixed:** 14 days per exchange (half a Firing — thematically cleaner anyway), 6–9 exchanges against a
13-question pool, so no playthrough ever sees them all. Now asserted against `real_minutes_per_day`.

### F14 · Century-fruit could not be finished in a playthrough
1,625 valley hours at its optimum = 23.7 real hours, unlocking at stage 3 (~22h in) → harvest at
~46h in a ~45h game. The game's signature slow crop was unobtainable.
**Fixed:** `T` 260 → 200 (≈18 real hours — still the longest commitment in the game), `r` re-derived
to hold `τ_cap` at 0.16. Now asserted for every gated and deep crop.

### F15 · Fever Haze did nothing
A headline weather event, documented as multiplying temper ×2.2. `WeatherDirector` deliberately did
*not* apply it to the field (correctly — that would create grains and break conservation) and instead
exposed `FeverMultiplier()` for consumers to read. **No consumer read it.** `PlotBehaviour.Tau`
ignored weather entirely.
**Fixed:** folded into the plot's temper getter, where it belongs — it multiplies the *rate things
experience* without adding temper to the basin.

### F16 · A magic number in code, violating my own invariant
`ConstantsExtensions.TauEven()` returned a hardcoded `1.0f` while `constants.json` also defined
`tau_even`. Invariant #1 of this project is that no tunable is written down twice.
**Fixed:** read from JSON, extension class deleted.

### F17 · No inventory limits existed anywhere
Storage decay only applies above τ=1, which correctly makes the Rimewick perfect cold storage. But
with no carry or storage cap, "stockpile everything in slow ground and dump when demand recovers" was
unbounded.
**Fixed:** added `inventory` caps to `constants.json` (24 carry slots, 120 home, 300 leased warehouse)
and wired them into `Constants`. Slow ground still preserves perfectly — that's thematic and correct —
but you can only hold so much of it.

### F18 · The linter was passing vacuously
First clean-looking run reported 26 errors, all false: it flagged *properties* (`db.Goods.TryGetValue`)
as undeclared types. Had I "fixed" those I'd have damaged working code.
**Fixed:** negative lookbehind for a preceding dot, plus an exclusion set built from every member
declaration in the tree. Then **verified against four deliberately planted defects** — an unbalanced
brace, a duplicate type, an undefined type, and a `using UnityEngine` inside Core — rather than trusted
on a clean run.

### F19 · A test that quietly became vacuous
I had an assertion that high-earning naive strategies *exist* and are traps. When the economy was
tuned well enough that nothing out-earned a portfolio by 25%, the test found zero traps and failed —
correctly revealing that it was asserting a coincidence rather than a design property.
**Fixed:** replaced with a direct check — no crop is ever deeper when grown fast (22/22 lose >1.0
Depth at the fast edge), and annealing glaze specifically cannot be made from fast-grown Rimewick
material (2.9 < 5.0 required). That claim is true regardless of tuning.

### F20 · Floating-point truncation in yield
`floor(8 × 4.0^0.5)` returned 15, because `pow(8, 2/3)` is `3.9999999999999996`. **Fixed** with an
epsilon.

### F21 · No save system
An open-world game with a hand-shaped world state and no serialisation. Worse: the temper fields
*are* the save, and the spill/received ledger has to round-trip or conservation silently rebases on
load — a bug invisible until someone noticed their valley gaining time overnight.
**Fixed:** `SaveState.cs` with a line-based text format, `TemperField.RestoreFrom` preserving the
ledger, and a documented contract that callers check `LedgerDrift` after restore and refuse a save
that drifts.

### F22 · The Almanac's own progression was unreachable with the starting ladle ⚠️
Found while implementing the Almanac, not while designing it. Its habitat-band page required
observing a crop at **three distinct tempers** — and the numeric temper readout is gated behind two
such pages.

But a ladle can only place temper at `natural + k · grain`, and the Tier-1 ladle's grain is 0.50. So
in Hearthfall (τ_natural = 1.00), `table_pea`'s band of 0.60–1.60 admits exactly **two** placements:
1.00 and 1.50. Same for `hearth_thyme`. Two of the three opening crops could never finish their page,
which meant **the numeric readout was silently gated behind buying a better ladle** rather than
arriving around hour four as designed.

**Fixed with a better rule rather than a looser one:** three successful tempers *or* two plus a
failure — because **you learn an edge by overshooting it.** Planting something where it will not take
is a real observation and now writes itself into the margin *and* completes the band. The two-plus-a-
failure route is not a convenience; `sim/tests.py` asserts it is load-bearing for exactly those two
starting crops.

The test that caught it originally approximated from band *width*; it now enumerates the tempers a
given ladle can actually reach, which is why it found the real constraint instead of a proxy for it.

### F23 · The onboarding taught 1 of 14 concepts ⚠️
**Severity: critical, and I defended it for two iterations.**

`docs/10` §7 was headed *"How a player learns temper **without a tutorial**"* and offered four staged
affordances: the laundry, the cat, a tally-post, and walking into the Cinderstep. The anti-pattern
list forbade tooltips outright.

Audited against what the game actually requires, **all four teach the same single concept** — that
rate varies by place. The game needs fourteen. The thirteen with no coverage at all included every
hard one:

- **conservation** — that moving temper is zero-sum, which is the entire strategy layer and which
  nothing in a player's experience of resources prepares them for
- **growth vs Depth** — two quantities on one plant pulling opposite ways against a single dial
- **habitat bands** — which produce the game's worst failure state, a plot that looks fine and is
  doing nothing
- **processing** — the actual answer to market saturation, without which the economy reads as a
  treadmill

I did not find this. A user told me the gameplay was not obvious, and they were right. My four
affordances were elegant and they were doing about 7% of the job, and "no tutorial" was a **stance
rather than a design** — the kind of purity that reads well in a document and loses players in the
first hour. In a game with no combat and no fail states, **confusion is the only way to lose someone**,
which makes onboarding the single highest-stakes system in it.

**Fixed** with `docs/11-TUTORIAL-AND-ONBOARDING.md`, `tutorial.json`, and
`Slowglass.Core/Tutorial.cs`: fourteen beats, one concept each, framed as an inherited apprentice's
almanac — which turns out sixty hours later to be Osha's, so the tutorial is written by the character
the whole game is spent trying to reach.

Now asserted (20 new checks): every concept taught before the game first requires it, at most three
in the first hour, no two critical beats within twenty minutes, an escalation ladder that ends in
**plain words within fifteen minutes**, a plain-language mode selectable at any time with nothing
withheld, and every teacher, crop and basin referenced actually existing.

The anti-pattern list now says what it should have said: *no tooltips* stands, because floating hover
text is bad here — but **explicit teaching is not a tooltip**, and the game does a great deal of it.

### F24 · The published interface artifact was completely blank ⚠️
**Severity: critical, and entirely self-inflicted.** A user said "the HUD is blank." It was — the
whole page was a flat dark rectangle with no HUD, no valley, and no controls bar.

Cause: a patch script anchored on `      <!-- controls -->` (six spaces) when the file had four.
`str.replace` matched nothing, **returned the string unchanged, and wrote it back happily.** The
first-week panel `<div>` was never inserted, so `renderWeek()` dereferenced null, and the exception
killed the rest of the boot sequence — canvas sizing, every render call, the controls builder, and
the animation loop. Every tab was dead, not just the first.

**The real failure is that I published an interactive visual artifact three times without ever
looking at it render.** No screenshot, no console check. The design was reasoned about carefully and
never once observed. That is the same category as F9 (trusting a simulator I had not verified), and I
had already written that finding up.

**Fixed, in three parts:**

1. `tools/render_check.py` — renders any HTML page in the bundled Chromium, captures uncaught
   exceptions and unhandled rejections, flags canvases with a zero backing store, and screenshots
   every tab. No npm, no Playwright. It found two further real bugs the moment it existed.
2. Patch scripts now use a guarded `sub()` that **raises if the anchor does not match exactly once**.
   It caught two more bad anchors of mine within minutes, including one in the very next edit.
3. An art pass, once the page could actually be seen: the HUD text was pale cream on a pale overcast
   sky and effectively illegible in light theme (now a bottom scrim and text-shadow, which is what
   shipping games do); the ladle rendered as a black frying pan (now fired clay with a visible fill);
   there was not a single lit window in a game whose art bible says *the warmth comes from windows and
   kilns, not the sun*; and Kettle the cat was sitting on the laundry line.

**Two bugs found by the new tool, not by reading:**

- **`kilnCanvas` had a zero backing store.** It was sized at boot while its panel was `display:none`,
  so `getBoundingClientRect()` returned 0×0 and nothing ever re-measured it. The firing-curve tab was
  permanently blank. Nobody would have noticed without opening that tab and looking.
- **My first fix for that caused a fresh instance of the same bug** — re-sizing *all* canvases on tab
  switch zeroed whichever were currently hidden. Caught on the very next run, before shipping.

---

## 3. Findings — accepted, not fixed

### A1 · The scope is not achievable ⚠️ *the biggest honest criticism*
This design describes 4.1 km² of hand-built world, seven basins with distinct ecologies, 31 species,
44 bespoke volumetric historical scenes you can walk around inside, ~200 individually castable and
tunable bells, ten NPCs with per-season dialogue across two in-game years, an adaptive score that is
one composition time-stretched per basin, and an endgame that branches into two fully-written endings.

That is a **four-to-six year project for a team of forty-plus**. It is not a cozy indie game. The
pitch's register and the content budget are in flat contradiction, and no amount of clever
architecture closes that gap.

**Why not "fixed":** cutting it here would mean discarding most of the design, which is not what was
asked for. What I'd actually do is ship a **vertical slice**: Hearthfall + Cinderstep + the Weft,
three basins, the full temper mechanic, one Regulator, six Slowglass panes, and Osha reachable but
with three exchanges. That proves the hook in ~4 hours of play and about 8% of the content. The rest
of the design survives as a target, which is what a design bible is for.

### A2 · Reedbreath makes waiting free, which undercuts pillar P2
Hold Reedbreath in deep-slow ground and you experience a fraction of the valley's hours — a season
passes in an afternoon. The game's second pillar is "patience is a strategy".

**Accepted, deliberately.** Every cozy game has a time skip; sleep is already one. The cost of waiting
was never meant to be the player's boredom — it's **opportunity cost**, and that is undiminished:
while you sit out a season you are not landscaping, not trading, not building Regard. The design is
consistent; the *rhetoric* in pillar P2 slightly oversells it, which I'd rather note than paper over.

### A3 · The Kiln gets a free 6.4 points of Variance
The Kiln basin has no native species, so `NativeBandFit` returns 1.0 (nothing lives there — a plot
point, not a scoring failure). But that means it contributes `0.45 × 1.0` unconditionally: about 6.4
of the 100-point Variance scale is free and unearnable-against.

**Accepted for now** because the finale gate (62) was tuned against the current scale, so changing it
means retuning. The right fix is to exclude basins with no natives from the fit term and renormalise.
Logged rather than silently left.

### A4 · Processing is very strong and under-costed
3.46× is a large reward, and the only limiter modelled is workshop slot count (3). `steep`/`cook`/
`craft` recipes consume no fuel, no water, no facility upkeep. **Accepted** because the direction is
right — processing *should* be the answer to saturation — but it wants a consumable cost pass before
it would survive contact with a real economy player.

### A5 · The C# has never been compiled
No .NET SDK in this environment; the installer host is blocked by the outbound proxy. The linter
checks structure, not types — no overload resolution, no nullability, no generic constraints.
**Unfixable here**, stated in the README, the linter's own docstring, and this document.

### A6 · Nobody knows if it is fun
Unverifiable without playtesting. The design has a hook I believe in and a thesis I like; neither is
evidence. The single riskiest unknown is whether **conservation reads as an interesting constraint or
as the game taking things away from you** — that is a playtest question and nothing else can answer it.

### A7 · The firing minigame is prose only
"Steer τ along a target curve" has no input model, no curve authoring format, no failure feedback
spec, and no controller mapping. It is the only dexterity element in the game and it is the least
specified thing in the design.

### A8 · Bellhollow's sound-coupling is specified but unimplemented
`sound_coupling: 0.42` exists in the data. No code reads it. The entire bell-hanging system — which
`docs/02` calls the reason Bellhollow exists — is design-only.

### A9 · Roughly none of the dialogue is written *(partially reduced)*
The tutorial's fourteen beats are now written — every teacher line, staging note and objective. That
is the opening ninety minutes.
Ten NPCs × four seasons × two in-game years, plus 13 Osha exchanges, plus Pell's one line per season
doing the emotional work of the whole theme. The lore bible establishes voice; that is perhaps 3% of
the writing job.

### ~~A10 · No UI exists~~ — **closed**
Was: `docs/09` specified UI *principles* in five lines and nothing else — no screens, no wireframe, no
implementation. Now designed in full in `docs/10-USER-INTERFACE.md`, with the Almanac's
observation model implemented in `Slowglass.Core/Almanac.cs` and an interactive mockup of all five
surfaces. Closing it immediately produced F22 below, which is the usual pattern: the gap was hiding a
bug, not just an absence.

### A11 · Entropy binning is coarse in small basins
Variance entropy is binned over workable cells only — the Cinderstep has 26 cells across 12 bins, so
its entropy term is inherently chunky and a single ladle operation can move the valley score more
than it should. Wants area-weighting.

---

## 4. Current verification state

```
python3 -m sim.tests          67/67 assertions pass
python3 -m sim.run            regenerates sim/reports/balance.md from shipped JSON
python3 tools/csharp_lint.py  clean; verified against 4 planted defects
```

Headline measured results:

| Claim | Measured |
|---|---|
| A flattened valley kills most of the ecology | 23 of 31 species lose their habitat band |
| Flattening scores near-zero on the endgame measure | 23.0 vs a 62.0 finale gate |
| Doing nothing isn't enough either | untouched valley 38.0 |
| A tended valley clears the gate | 68.6 |
| Temper is conserved | ledger drift 6.8 × 10⁻¹² over 500 ladle ops per basin |
| Charms cannot conjure temper | < 0.001 grains over 30 days of Even Hand use |
| Money cannot buy time | −560⌾ on a 100-grain round trip; 15× spread |
| Speed genuinely costs Depth | 22 of 22 crops lose >1.0 Depth at their fast edge |
| No strategy dominates | none out-earns a portfolio *and* stays gate-capable |
| Processing is the anti-monoculture mechanism | never a loss across 12 cells; up to 3.46× |
| A drained basin recovers | 118 days from weather alone |
| Nothing needed is unmakeable | all recipe gates and all 7 Regulator costs satisfiable |
| Every Almanac page can be completed | all 22 species reach their own depth_max in-band |
| Every starting crop is learnable with the starting ladle | via 3 tempers, or 2 plus an overshoot |
| Every concept is taught before the game demands it | 14 of 14, with margin |
| Nobody waits more than 15 minutes for a plain answer | escalation ends at 14 min |

## 5. What I would check next, given more time

1. **Playtest conservation.** A5's unknown. Everything else is secondary to it.
2. **A three-basin vertical slice** (A1), which would also force A7 to become real.
3. **Renormalise Variance** to exclude native-less basins (A3) and area-weight the entropy (A11).
4. **A consumable cost pass on processing** (A4).
5. **A second simulator that plays badly** — the current strategies are all competent. I have no model
   of a player who makes poor temper decisions, and that player is the one the cozy contract is for.
