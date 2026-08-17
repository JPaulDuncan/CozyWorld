#!/usr/bin/env python3
"""Regenerates docs/07-CONTENT-TABLES.md from the shipped JSON.

The JSON is the source of truth for every tunable in the game, which makes it
unreadable to a human reviewer — 1,400 lines of it. This generates the companion
table so the design stays reviewable without ever becoming a second place where
numbers live.

Run:  python3 tools/gen_content_tables.py
"""
from __future__ import annotations

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

from sim.content import load                                   # noqa: E402
from sim.model import CropModel, max_achievable_depth          # noqa: E402

OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
                   "docs", "07-CONTENT-TABLES.md")


def build():
    c = load()
    L = []
    A = L.append

    A("# 07 — Content Tables\n")
    A("*Generated from the shipped JSON so it cannot drift from it. The JSON is the source")
    A("of truth; this exists because a reviewer cannot read 1,400 lines of it.*")
    A("\nRegenerate with `python3 tools/gen_content_tables.py`.\n")

    A("---\n\n## Species (31)\n")
    A("`band` is the habitat window — outside it, growth is zero. `τ*` is the revenue-optimal")
    A("temper. `stage` is when the crop becomes available (0 = first hour). Exactly 8 of these")
    A("31 have a band containing τ=1.0, so flattening the valley to Even kills 23.\n")
    A("| species | basin | band | stage | τ* | D* | hours | yield | ⌾/h | max D |")
    A("|---|---|---|---|---|---|---|---|---|---|")
    for s in sorted(c.species.values(), key=lambda s: (s["basin"], s["id"])):
        if not s.get("growable"):
            A(f"| {s['name']} | {s['basin']} | {s['band'][0]:.2f}–{s['band'][1]:.2f} | "
              f"— | *fauna* | | | | | |")
            continue
        cr = CropModel(c, s["id"])
        t = cr.tau_optimal()
        A(f"| {s['name']} | {s['basin']} | {s['band'][0]:.2f}–{s['band'][1]:.2f} | "
          f"{s.get('stage', '-')} | {t:.3f} | {cr.depth_at_maturity(t):.1f} | "
          f"{cr.hours_to_maturity(t):.0f} | {cr.yield_at(t)} | "
          f"{cr.marks_per_hour(t):.2f} | {cr.max_achievable_depth():.1f} |")

    A("\n## Basins (7)\n")
    A("Budget is the conserved temper pool: `cells × τ_natural × 100` grains.\n")
    A("| basin | cells | τ natural | budget (grains) | τ range | market | decay | regulator |")
    A("|---|---|---|---|---|---|---|---|")
    for b in c.basins.values():
        A(f"| {b['name']} | {b['workable_cells']} | {b['tau_natural']:.2f} | "
          f"{b['budget_grains']:,} | {b['tau_range'][0]:.2f}–{b['tau_range'][1]:.2f} | "
          f"{'yes' if b['has_market'] else 'no'} | "
          f"{'yes' if b['storage_decay'] else 'no'} | {b['regulator']} |")

    A("\n## Recipes with Depth gates\n")
    A("Every one of these is asserted satisfiable by `sim/tests.py` — two were not,")
    A("and one of them (bell bronze) gated two Regulators.\n")
    A("| recipe | verb | hours | needs input D≥ | output | max achievable D |")
    A("|---|---|---|---|---|---|")
    for r in sorted(c.recipes.values(), key=lambda r: r["id"]):
        if float(r.get("min_input_depth", 0)) <= 0:
            continue
        A(f"| {r['id']} | {r['verb']} | {r['hours']} | {r['min_input_depth']:.1f} | "
          f"{r['output']['good']} ×{r['output']['qty']} | "
          f"{max_achievable_depth(c, r['output']['good']):.1f} |")

    A("\n## Regulators (7) — the progression spine\n")
    A("| # | name | basin | grains | materials | reward |")
    A("|---|---|---|---|---|---|")
    for r in sorted(c.regulators.values(), key=lambda r: r["order"]):
        mats = ", ".join(f"{g['qty']}× {g['good']} (D≥{g.get('min_depth', 0):.0f})"
                         for g in r["cost_goods"]) or "—"
        A(f"| {r['order']} | {r['name']} | {r['basin']} | {r['cost_grains']:,} | "
          f"{mats} | {', '.join(r['reward'])} |")

    A("\n## Charms (16) — a charm changes a rule, never a number\n")
    A("There is no `+15% yield` charm in this table and there must never be one.\n")
    A("| charm | tier | effect | cost of wearing it |")
    A("|---|---|---|---|")
    for ch in sorted(c.charms.values(), key=lambda ch: (ch["tier"], ch["id"])):
        cost = ch.get("cost")
        cost = "—" if not cost else ", ".join(cost)
        A(f"| {ch['name']} | {ch['tier']} | `{ch['effect']}` | {cost} |")

    A("\n## Ladles — precision matters more than capacity\n")
    A("A 0.50-grain ladle cannot land inside a habitat band 0.17 wide, so whole")
    A("categories of crop are gated behind Tier 2.\n")
    A("| tier | name | capacity | reach | grain | spill |")
    A("|---|---|---|---|---|---|")
    for l in sorted(c.ladles.values(), key=lambda l: l["tier"]):
        A(f"| {l['tier']} | {l['name']} | {l['capacity_grains']} gr | {l['reach_m']} m | "
          f"{l['grain']} | {l['spill'] * 100:.1f}% |")

    A("\n## Goods — market saturation\n")
    A("`K` is units sold before demand halves; `floor` is the minimum you are ever paid.\n")
    A("| good | base ⌾ | K | halflife (d) | floor | category |")
    A("|---|---|---|---|---|---|")
    for g in sorted(c.goods.values(), key=lambda g: -g["base"]):
        A(f"| {g['name']} | {g['base']:,.1f} | {g['K']} | {g['halflife_days']} | "
          f"{g['floor']} | {g['category']} |")

    return "\n".join(L) + "\n"


if __name__ == "__main__":
    with open(OUT, "w", encoding="utf-8") as fh:
        fh.write(build())
    print(f"wrote {os.path.relpath(OUT)}")
