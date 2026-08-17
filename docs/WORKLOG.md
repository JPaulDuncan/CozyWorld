# Work Log

Chronological, honest, including dead ends. Newest entries at the bottom.

---

## Iteration 1 — Orientation, planning, design

**Repo state on arrival:** completely empty. No commits, correct branch already checked out.

**Environment probing.** Checked for Unity, dotnet, mono, csc — none present. Attempted to install the
.NET 8 SDK so I could at least compile the pure-C# layer against hand-written stubs; the agent proxy
returned `403 CONNECT` for `dot.net`, so the installer never downloaded. Recorded in `STATE.md` so I
don't waste time re-attempting it.

**This changed the architecture, for the better.** Since I can't compile C#, I decided the balance
logic had to be verifiable some other way. That pushed me to:

- put every tunable number in JSON rather than in code,
- keep `Slowglass.Core` free of any `UnityEngine` dependency,
- write a Python reference simulator that loads *the same JSON the game ships*.

That last point is the one that makes the verification honest rather than decorative — the sim will be
testing the actual shipped numbers, not a restatement of them.

**Theme selection.** I deliberately wrote a banned list first (grandparent's farm, witch's cottage,
animal island, coffee shop, autumn-forest-fox, fishing village, steampunk, pastel cottagecore) and then
applied one test to candidates: *does the theme generate mechanics, or is it a skin?* A cozy bakery
game is crop→process→sell with icing on it. I wanted the fiction and the system to be the same object.

Landed on **time as terrain**. It replaces the day/night cycle rather than reskinning it, it generates
the economy for free (quality vs. volume becomes literally slow vs. fast), and it produces a thesis:
the win condition is *variance*, and the opposing position — sincerely held by a likeable character —
is uniformity. A cozy game where tidying everything into sameness is the thing you're arguing against
is genuinely uncommon.

Aesthetic guardrail set immediately, because "time machine" drifts to steampunk by default:
**ceramics, not clockwork.** Time is fired, not wound.

**Dead end worth recording.** My first economy draft had value scaling as `D^1.6` with Depth accruing
as `τ^-0.5`, and I worked the algebra expecting it to balance. It doesn't — revenue rate comes out
proportional to `τ^-1.4`, meaning *slower is always better*, an unbounded dominant strategy. I nearly
wrote it up before checking.

The fix that actually works is two-part:
1. **Depth caps per crop**, which creates an interior optimum at `τ_cap = (rT/Dmax)^(2/3)` — a
   different sweet spot for every crop.
2. **Habitat bands** — species only grow inside a τ window — which makes the map matter and, neatly,
   turns out to be the same quantity the endgame Variance score measures.

So the ecology and the scoring are one system seen twice. That was the best moment of the design pass
and it came directly from catching my own broken algebra.

**Written this iteration:** `STATE.md`, `docs/00` development plan, `docs/01` GDD, `docs/02` world,
`docs/03` lore bible, `docs/04` economy, `docs/05` charms, `docs/09` art & audio.

**Next:** content JSON (phase 2), then the Unity project and C# (phase 3), then the simulator (phase 4)
which is where the design claims get tested for real.

---

## Iteration 2 — Content, simulator, code, and the adversarial pass

**Content (phase 2).** Seven JSON files, ~1,400 lines, holding every tunable in the game. Two
inconsistencies surfaced while writing them: the economy doc claimed a within-crop tension between
profit and Depth that the algebra does not produce, and basin budgets had no defined relationship to
the grain unit at all. Both fixed before any code read them.

**Simulator (phase 4, done before phase 3 deliberately.)** I built the balance model *before* the C#,
because I wanted the numbers settled before writing code that reads them. That ordering paid for
itself immediately — the first run found `bell_bronze` was unmakeable, and bell bronze gates two
Regulators and the Tier-3 Ladle. That is a twenty-hours-in hard softlock that no amount of careful
reading would have caught.

The tuning loop then went through five rounds, each one finding something:

1. Base prices ignored the yield-vs-temper exponent — Cinderstep crops inflated ~2×.
2. Monoculture beat a portfolio by up to 77%, because advanced crops sat in the starting basin with no
   availability gating. Added `stage`/`unlock`.
3. The Rimewick was the *richest* basin, because two crops were missing the `deep` pricing tag. Exact
   inversion of the design.
4. Prices equalised per plot-hour but temper is what's conserved, so low-τ crops were strictly better.
   Normalised by temper share.
5. A **bug in my own simulator**: a fixed 1-hour timestep clipped Cinderstep crops that mature in
   under an hour, making band-edge strategies look 94% better than they are. This is the finding I'm
   most glad I chased — a measurement error that *confirms* a plausible worry is the most dangerous
   kind, because you stop looking.

**The claim I had to retract.** `docs/04` said demand saturation defeats monoculture. It doesn't, and
it can't at any tuning: once every good is pinned at its price floor the ratio between them is
unchanged. What actually works is **processing** — a pear and a pear-brandy saturate independently, so
value-adding buys a fresh market at demand 1.0. Measured: never a loss across 12 basin/stage cells, up
to 3.46×. The economy is better for the correction, and I only got there by disbelieving a result.

**Code (phase 3).** `Slowglass.Core` with `noEngineReferences: true` so the compiler enforces the
purity rule, carrying its own JSON parser so the balance layer runs headless. `Slowglass.Unity` as
thin adapters. One deliberate architectural decision worth recording: `TemperVolume` drives haze,
motes, ambient motion, and audio from a single 3D texture, but *gameplay reads the conserved field
directly* — so a stale render frame can never desynchronise the simulation from what the player sees
in a way that matters.

**Linter (phase 5).** First run reported 26 errors, all false — it was flagging properties
(`db.Goods.TryGetValue`) as undeclared types. Had I "fixed" those I'd have damaged working code. After
correcting it I planted four deliberate defects and confirmed it catches all four, rather than
trusting a clean run.

**Adversarial pass (phase 6).** Three hostile readers: a balance exploiter, a new player, a shipping
producer. Twenty-one real findings, all fixed; eleven accepted with written reasons.

Two were serious. **The Even Hand charm conjured temper out of nothing** — three uses a day in the
Rimewick is the basin's entire conserved budget, free, every six days, which dissolves the strategy
layer completely. And **the Osha correspondence was 240% of the stated playtime**: 11 exchanges × 28
in-game days × 21 real minutes per day = 108 real hours against a ~45-hour game. Neither was found by
reading. The first came from asking "where does this temper come from?" of a charm I had already
written and committed; the second came from multiplying out a claim I had written in words across
three separate documents.

Also caught: Fever Haze, a headline weather event, did nothing at all — `WeatherDirector` correctly
declined to mutate the field and exposed a multiplier instead, and no consumer ever read it.

**The finding I did not fix** is the most important one. The scope is not achievable: 4.1 km² of
hand-built world, 44 bespoke volumetric historical scenes, ~200 tunable bells, ten NPCs across two
in-game years. That is four to six years for forty-plus people, and the pitch's cozy-indie register
contradicts it flatly. `docs/08` §A1 says so plainly and proposes a three-basin vertical slice.

**Final state:** 43/43 balance assertions pass, linter clean, content tables generated from the JSON
so they cannot drift from it.

---

## Iteration 3 — The interface

The adversarial review's own gap list had **A10: no UI exists** — `docs/09` gave five lines of
principle (diegetic-first, no minimap, temper on the ladle) and nothing else. Asked what the interface
actually is, that was the honest answer: undesigned.

**What the interface turned out to be.** The governing rule wrote itself once stated: *every number
the UI shows, the player could have learned by looking at the valley.* That makes the UI a convenience
over cues that already exist rather than the source of truth, and it settles most of the downstream
questions. The persistent HUD is four elements — marks, the valley's shared clock, and the ladle in
your hand. Everything else lives in the Almanac, which is a book your character sits down and opens
while the world keeps running behind it.

The ladle doing double duty as the character sheet is the piece I'm happiest with: fill level is your
chaff, how fast the liquid sloshes is the local temper, notches on the rim are your precision tier,
and the charm collar is visible on it. Your entire build is legible on one held object in a
screenshot, with no panel open.

**F22, found by implementing rather than designing.** `Slowglass.Core/Almanac.cs` models the claim
that you *write* the Almanac — pages advance from observations, not from quest flags. Its habitat-band
stage originally required observing a crop at three distinct tempers, and the numeric temper readout
is gated behind two such pages.

Then the test suite pointed out that a ladle can only place temper at `natural + k · grain`, and the
starting ladle's grain is 0.50. In Hearthfall that gives `table_pea` exactly two placements inside its
band. Two of the three opening crops could never finish their page, so the numeric readout was
silently gated behind buying a better tool rather than arriving around hour four as designed.

The fix is better than the rule it replaced: three successful tempers **or two plus a failure**,
because you learn an edge by overshooting it. Planting something where it will not take is a real
observation, and it now both writes a margin note in the player's own hand and completes the band.
The suite asserts that route is load-bearing rather than decorative — two starting crops depend on it.

Worth noting the test itself was wrong first: it approximated learnability from band *width*, which
flagged `heather` as broken when it is fine. Rewriting it to enumerate the tempers a given ladle can
actually reach is what found the real constraint instead of a proxy for it. That is the second time
this project a test has been the thing that needed fixing.

**Also written:** `docs/10-USER-INTERFACE.md` — the five surfaces, how a player learns temper across
four staged affordances with no tutorial, the four simultaneous cues for the "nothing is happening"
state, accessibility as three in-game routes rather than a settings tab, and an explicit anti-pattern
list. Plus an interactive mockup of all five surfaces.

**State:** 47/47 assertions, linter clean, A10 closed.
