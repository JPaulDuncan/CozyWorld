# STATE — Resume Ledger

> Single source of truth for "where am I". Updated at the end of every work iteration.
> If interrupted, read this file first, then `docs/WORKLOG.md` for narrative detail.

**Project:** SLOWGLASS — a cozy open-world game of tempered time
**Branch:** `claude/cozy-game-unity-prototype-l15fdd`
**Engine target:** Unity 6000.0 LTS (URP)
**Started:** 2026-08-17

---

## Environment facts (learned, do not re-discover)

| Fact | Value |
|---|---|
| Unity Editor available? | **No** — cannot open/build the project here |
| .NET SDK available? | **No** — `dot.net` blocked by agent proxy (HTTP 403 CONNECT) |
| Python | 3.11.15 ✅ |
| Node | 22.22.2 ✅ |
| Chromium | ✅ at `/opt/pw-browsers/chromium-1194/chrome-linux/chrome` — drive it via CLI flags; the Playwright npm package is NOT installed |
| Consequence | C# cannot be compiled in this environment. Verification strategy is: (a) all balance logic lives in **pure C# with no UnityEngine dependency**, (b) all tunable numbers live in **JSON**, (c) a **Python reference simulator reads the same JSON** and asserts balance properties, (d) a **hand-written static C# linter** checks structure/type-resolution. Limits of this are stated honestly in `docs/08-ADVERSARIAL-REVIEW.md`. |

---

## Phase board

| # | Phase | Status | Artifact |
|---|---|---|---|
| 0 | Repo scaffold, resume ledger, development plan | ✅ done | `STATE.md`, `docs/00-DEVELOPMENT-PLAN.md` |
| 1 | Design docs — GDD, world, lore, economy, charms | ✅ done | `docs/01`–`docs/05`, `docs/09` |
| 2 | Content data (JSON, single source of truth) | ✅ done | `unity/Slowglass/Assets/StreamingAssets/Data/*.json` |
| 3 | Unity project + C# (`Slowglass.Core` pure, `Slowglass.Unity` adapters) | ✅ done | `unity/Slowglass/` — 18 files, linter clean |
| 4 | Python reference simulator + balance tests | ✅ done | `sim/` — 67/67 assertions pass |
| 5 | Static C# linter, run + fix findings | ✅ done | `tools/csharp_lint.py` — verified vs 4 planted defects |
| 6 | Adversarial review, gap list, corrections, re-verify | ✅ done | `docs/08` — 22 findings fixed, 10 accepted with reasons |
| 7 | Commit, push | ✅ done | branch pushed |
| 8 | User interface design + Almanac observation model | ✅ done | `docs/10`, `Core/Almanac.cs` — closed gap A10, produced F22 |
| 9 | Tutorial & onboarding | ✅ done | `docs/11`, `tutorial.json`, `Core/Tutorial.cs` — F23; coverage went 1/14 → 14/14 |
| 10 | Artifact render verification | ✅ done | `tools/render_check.py` — F24; the published UI page was blank |

---

## Verification — run these to confirm the state

```bash
python3 -m sim.tests                  # 67/67 assertions over the shipped JSON
python3 -m sim.run                    # regenerates sim/reports/balance.md
python3 tools/csharp_lint.py unity/   # clean
python3 tools/gen_content_tables.py   # regenerates docs/07 from the JSON
python3 tools/render_check.py page.html --click '.tab'   # render, catch JS errors, screenshot
python3 -m sim.tune --write           # re-derives all base prices after a species change
```

## Next actions (if resuming)

Nothing is half-finished. Ranked follow-ups, all from `docs/08` §3 and §5:

- [ ] **Playtest Day 3** — the "why did my mum's beans go slow?" beat. If conservation does not land
      there, the strategy layer never lands, and nothing else in the design compensates. This is now
      the highest-value unknown in the project.
- [ ] **A1** Scope down to a three-basin vertical slice (Hearthfall + Cinderstep + Weft). This is the
      most important open item — the full design is a 4-6 year, 40-person project and says so.
- [ ] **A3** Renormalise Variance to exclude native-less basins (the Kiln gets 6.4 points free).
- [ ] **A7** Build the firing-curve minigame in Unity — now specified and mocked up (`docs/10` §6.1), but unimplemented.
- [ ] **A8** Implement Bellhollow's sound-coupling — `sound_coupling: 0.42` is in the data, unread by code.
- [ ] **A4** Consumable cost pass on processing (currently limited only by workshop slot count).
- [ ] A second simulator that plays *badly* — every modelled strategy is competent, and the cozy
      contract exists for the player who is not.

## Invariants I must not break

1. **JSON is the single source of truth for balance.** Never hardcode a tunable number in C# or Python. If a number appears in two places, it is a bug.
2. **`Slowglass.Core` must not `using UnityEngine`.** It is the testable layer. The linter enforces this.
3. **Temper is conserved per Basin.** Any feature that creates temper from nothing breaks the core economy.
4. **No strategy may strictly dominate.** Fast-shallow and slow-deep must both be viable; the sim asserts this.
5. **The endgame goal is variance, not uniformity.** Any system that rewards flattening the valley contradicts the thesis.
