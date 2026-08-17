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
| Consequence | C# cannot be compiled in this environment. Verification strategy is: (a) all balance logic lives in **pure C# with no UnityEngine dependency**, (b) all tunable numbers live in **JSON**, (c) a **Python reference simulator reads the same JSON** and asserts balance properties, (d) a **hand-written static C# linter** checks structure/type-resolution. Limits of this are stated honestly in `docs/08-ADVERSARIAL-REVIEW.md`. |

---

## Phase board

| # | Phase | Status | Artifact |
|---|---|---|---|
| 0 | Repo scaffold, resume ledger, development plan | ✅ done | `STATE.md`, `docs/00-DEVELOPMENT-PLAN.md` |
| 1 | Design docs — GDD, world, lore, economy, charms | 🔄 in progress | `docs/01`–`docs/05`, `docs/09` |
| 2 | Content data (JSON, single source of truth) | ⬜ todo | `unity/Slowglass/Assets/StreamingAssets/Data/*.json` |
| 3 | Unity project + C# (`Slowglass.Core` pure, `Slowglass.Unity` adapters) | ⬜ todo | `unity/Slowglass/` |
| 4 | Python reference simulator + balance tests | ⬜ todo | `sim/` |
| 5 | Static C# linter, run + fix findings | ⬜ todo | `tools/csharp_lint.py` |
| 6 | Adversarial review, gap list, corrections, re-verify | ⬜ todo | `docs/08-ADVERSARIAL-REVIEW.md` |
| 7 | Commit, push, summary artifact | ⬜ todo | branch pushed |

---

## Next actions (if resuming)

- [ ] Finish Phase 1 design docs, then proceed down the phase board in order.

## Invariants I must not break

1. **JSON is the single source of truth for balance.** Never hardcode a tunable number in C# or Python. If a number appears in two places, it is a bug.
2. **`Slowglass.Core` must not `using UnityEngine`.** It is the testable layer. The linter enforces this.
3. **Temper is conserved per Basin.** Any feature that creates temper from nothing breaks the core economy.
4. **No strategy may strictly dominate.** Fast-shallow and slow-deep must both be viable; the sim asserts this.
5. **The endgame goal is variance, not uniformity.** Any system that rewards flattening the valley contradicts the thesis.
