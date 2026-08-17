# 00 — Development Plan

*Written before implementation. Kept honest afterwards: deviations are recorded at the bottom
rather than edited away.*

---

## 1. What I was asked for

> One-shot an open world "cozy game" you can use Unity. Pick a random theme, build out the rules,
> environment, world, economy, power-ups, and lore. Create documentation and log your work.
> Go nuts and don't be cliché. Check your work with an adversarial view, identify gaps, and correct
> them. Keep track of your work so you can pick up if interrupted. Plan deeply and carefully first.

Reading that carefully, there are **eight** deliverables, and only five of them are design:

1. Theme (must be non-cliché — this is a stated constraint, not a preference)
2. Rules
3. Environment / world
4. Economy
5. Power-ups
6. Lore
7. **Documentation + work log**
8. **Adversarial self-review with corrections** — and resumability

Items 7 and 8 are where most "design a game" outputs fail. I am treating them as first-class.

---

## 2. The constraint that shapes everything: I cannot run Unity

There is no Unity Editor and no .NET SDK in this environment, and the .NET installer host is blocked
by the outbound proxy. So I cannot compile or play what I write. I have three honest options:

| Option | Verdict |
|---|---|
| Write C# anyway and *claim* it works | Dishonest. Rejected. |
| Write only prose design docs | Under-delivers; the ask says "you can use Unity". Rejected. |
| Write real Unity C#, but **architect it so the important half is verifiable without Unity** | ✅ Chosen. |

### The architecture that makes option 3 real

```
                   ┌──────────────────────────────────────────┐
   JSON content ──▶│  unity/.../StreamingAssets/Data/*.json    │  ← single source of truth
   (all tunables)  └───────────────┬──────────────┬───────────┘
                                   │              │
                   ┌───────────────▼──┐      ┌────▼─────────────────┐
                   │ Slowglass.Core   │      │ sim/  (Python)        │
                   │ pure C#          │      │ reference model       │
                   │ NO UnityEngine   │      │ + balance test suite  │
                   └───────────────┬──┘      └────┬─────────────────┘
                                   │              │
                   ┌───────────────▼──┐           ▼
                   │ Slowglass.Unity  │      RUNS HERE. Actually
                   │ MonoBehaviours,  │      executes. Actually
                   │ thin adapters    │      catches design bugs.
                   └──────────────────┘
```

Three properties this buys me:

- **The balance is genuinely tested.** The Python simulator loads the *same JSON files the game
  ships*, so when it says "slow-deep and fast-shallow are within 18% of each other at hour 40", that
  is a claim about the real content, not about a paraphrase of it.
- **The C# is structurally checkable.** A hand-written linter (`tools/csharp_lint.py`) resolves every
  type reference across the project, checks class/file agreement, brace balance, and enforces the
  "Core must not import UnityEngine" rule. It is not a compiler and I will say so plainly.
- **A human with Unity can pick this up.** Core is engine-agnostic; the Unity layer is thin enough to
  re-target.

**What this does NOT buy me, stated up front:** no proof the C# compiles, no proof the scenes load,
no proof it is *fun*. Fun is unverifiable without playtesting and I will not pretend otherwise.

---

## 3. Theme selection — and the anti-cliché process

Rather than pick the first cozy idea, I listed the attractor states the genre falls into and banned
them outright:

**Banned list:** farm inherited from a grandparent • witch's cottage / potion shop • animal-villager
island • coffee shop / bakery sim • autumn forest with a fox • fishing village • "you moved to the
country to escape the city" • steampunk brass-and-gears • pastel cottagecore • capitalism-with-a-smile
where the only verb is *sell more*.

Then the test for a candidate: **does the theme generate mechanics, or just a skin?** A cozy game
about a bakery is a skin — the mechanics underneath are still crop→process→sell. I wanted a theme
where the *fiction is the system*.

**Chosen: time as terrain.** A valley where time cures at different rates in different places, and
the player's job is to landscape it. This passes the test because:

- It replaces the day/night cycle with something new (temper fields) rather than reskinning it.
- It generates an economy for free (quality vs. volume becomes literally slow vs. fast).
- It generates a *thesis*: the twist is that making everything uniform is the villain's goal, not the
  player's. A cozy game whose win condition is **variance, not tidiness** is genuinely rare.
- It generates a mechanic no other game has: an NPC living at τ=0.02 whom you correspond with across
  time dilation, one reply per season.

Aesthetic guardrail so it doesn't drift back to steampunk: **ceramics, not clockwork.** Time here is
*fired*, not wound. Wet volcanic glass, ash glaze, wool, peat smoke, slate. Andean–Nordic hybrid.
Full treatment in `docs/09-ART-AUDIO-DIRECTION.md`.

---

## 4. Phase plan

| Phase | Output | Done when |
|---|---|---|
| **0. Scaffold** | `STATE.md`, this plan | Resume ledger exists and is accurate |
| **1. Design** | GDD, world bible, lore bible, economy, charms, art direction | Every system has stated rules *and* stated failure modes |
| **2. Content** | `Data/*.json` — crops, recipes, charms, basins, market, weather, NPCs | Schema documented; no tunable lives outside it |
| **3. Code** | `Slowglass.Core` + `Slowglass.Unity` + project files | Linter clean; Core has zero engine imports |
| **4. Simulate** | `sim/` reference model + balance suite | Tests execute and pass against shipped JSON |
| **5. Lint** | `tools/csharp_lint.py` | Runs clean on the tree |
| **6. Adversarial** | `docs/08-ADVERSARIAL-REVIEW.md` | ≥12 real findings, each Fixed / Accepted-with-reason |
| **7. Ship** | commits + push | Branch pushed, worklog complete |

Phase 6 is not a rubber stamp. I plan to attack the design as three hostile readers — a **balance
exploiter**, a **new player**, and a **shipping producer** — and I expect to find genuine problems.
Findings that I choose not to fix get written down with a reason, because an honest "accepted,
deferred" is worth more than a silent omission.

---

## 5. Risk register

| Risk | Mitigation |
|---|---|
| Design is broad but shallow — lots of nouns, no working systems | Force every system through JSON + sim. A system that can't be expressed as data doesn't exist. |
| Economy has a dominant strategy | Sim explicitly searches for one and fails the suite if found. |
| Time-dilation is confusing to a new player | Dedicated onboarding beat design; a "Feel" verb that makes τ *tactile* before it's ever numeric; `docs/08` reviews from a new-player seat. |
| The zero-sum temper rule frustrates rather than delights | Chaff Wind weather injects fresh temper on a schedule, so the budget grows slowly. Verified in sim as "no permanent starvation". |
| C# doesn't compile and I never find out | Linter + strict architecture + honest disclosure. Not solvable further here. |
| Interruption loses context | `STATE.md` updated every iteration; commits are small and frequent. |

---

## 6. Definition of done

- [x] A theme that passes the anti-cliché test with a written justification
- [x] Rules, world, economy, power-ups, lore — each with numbers, not just adjectives
- [x] Unity project that a human could open, with real C#
- [x] Balance claims backed by an executable simulator over the shipped data
- [x] An adversarial review with findings that were actually *corrected*, not just listed
- [x] A work log and a resume ledger
- [x] Everything committed and pushed

---

## 7. Deviations from this plan

*(Appended during execution — see `docs/WORKLOG.md` for full narrative.)*

- **D1.** Planned to compile C# against hand-written UnityEngine stubs. Abandoned: without a .NET SDK
  there is nothing to compile *with*, so stubs would have been busywork. Replaced by the static linter.
- **D2.** Added `docs/07-CONTENT-TABLES.md` late — the JSON is authoritative but unreadable to a human
  reviewer, so a generated-by-hand companion table was needed for the design to be reviewable.
- **D3.** Charm count grew from a planned 12 to 16 during adversarial review, because three review
  findings were best fixed with a charm that changes a rule rather than with a numeric tweak.
