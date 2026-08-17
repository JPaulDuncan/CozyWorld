<div align="center">

# SLOWGLASS

### *A cozy open world where time is the terrain*

**Unity 6000.0 LTS · URP · no combat · no hunger bar · nothing chases you**

</div>

---

The Ollavale is a high glacial valley where time doesn't run evenly. Walk uphill into the Rimewick and
a season passes for the valley while an afternoon passes for you. Walk down into the Cinderstep and
fruit ripens and rots between breakfast and lunch.

For six hundred years a mountain-sized ceramic engine called **the Kiln** held the whole valley to one
steady rate. Eighty years ago it cracked.

You are a **Temperer**. You can feel the local rate of time, and with a tool called a **Ladle** you can
move it around — pull it out of one field and pour it into another. You garden with it. You fire
pottery with it. You brew, dye, mend, and trade with it.

And slowly you work out what actually happened to the Kiln, which is not what everybody told you.

---

## The idea in one mechanic

Every point in the valley has a **temper** value `τ` — a rate multiplier on everything simulated
there. Plants, weather, fermentation, NPCs, and your own subjective clock.

Two things accrue on anything that grows:

```
GROWTH  ∝  τ          →  fast time gives you many shallow things
DEPTH   ∝  τ^(−0.5)   →  slow time gives you few deep things
```

Value is superlinear in Depth. Production rate is linear in τ. **Temper is conserved within each
basin** — making the north field fast means making the south field slow. So the game is a constrained
portfolio problem you solve with a ladle, and the strategy is *where you spend your patience.*

The endgame score is **Variance**: you win by making the valley *more different from itself*, in the
specific ways its life needs. A valley flattened to `τ = 1` everywhere scores near zero — and that is
exactly what the antagonist wants, sincerely, for good reasons.

---

## Repository map

| Path | What's in it |
|---|---|
| **`docs/`** | The design. Start with `00-DEVELOPMENT-PLAN.md`, then `01-GAME-DESIGN-DOCUMENT.md`. The interface is `10-USER-INTERFACE.md`, the tutorial `11-TUTORIAL-AND-ONBOARDING.md`. |
| **`unity/Slowglass/`** | The Unity project. `Assets/Scripts/Core` is pure C# with zero engine dependencies; `Assets/Scripts/Unity` is thin adapters. |
| **`unity/.../StreamingAssets/Data/`** | **All tunable numbers.** Single source of truth, read by both C# and the simulator. |
| **`sim/`** | Python reference simulator + balance test suite. Loads the shipped JSON. |
| **`tools/`** | Static C# linter. |
| **`STATE.md`** | Resume ledger — where the work stands. |
| **`docs/WORKLOG.md`** | What was done, in order, including the dead ends. |
| **`docs/08-ADVERSARIAL-REVIEW.md`** | Where I attacked my own design and what broke. |

---

## Verification, and its honest limits

There is **no Unity Editor and no .NET SDK** in the environment this was built in, so the C# has never
been compiled and the game has never been run. Rather than pretend otherwise, the project is
architected so that the half that *can* be checked, is:

- **Balance is executable.** `sim/` loads the same JSON the game ships and asserts real properties —
  no dominant strategy, no unbounded loop, no starvation, no softlock. Run `python3 -m sim.run`.
- **Structure is linted.** `tools/csharp_lint.py` resolves type references, checks class/file
  agreement, and enforces the rule that `Core` never imports `UnityEngine`.
- **Fun is not verified.** It can't be, without playtesting. Nothing here claims it.

Full accounting in `docs/08-ADVERSARIAL-REVIEW.md`.

---

## Quick start

```bash
python3 -m sim.run          # run the balance simulation + report
python3 -m sim.tests        # run the balance assertions
python3 tools/csharp_lint.py unity/   # lint the C#
```

Open `unity/Slowglass/` in Unity 6000.0 LTS or newer.
