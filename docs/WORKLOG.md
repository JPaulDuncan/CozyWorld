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
