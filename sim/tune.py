"""Derives base prices from design intent and writes them back into goods.json.

Prices are not guessed. Two rules produce all of them:

  RAW GOODS      base = target_rate(stage) * h*(tau*) / ((D*/5)^1.6 * yield(tau*))
                 i.e. "a crop available at stage S should earn the stage-S rate
                 per plot-hour when grown at its own optimum".

  PROCESSED      base = (materials + labour_rate * hours) * markup / output_qty
                 i.e. "you are paid for the inputs, for the time, and a margin".

The per-stage targets are the actual design lever: crops available at the same
time must earn comparably, or the player has one obvious choice rather than a
portfolio. Deep-tagged crops are deliberately scaled DOWN — they are grown
because the finale needs them, not because they pay.

Run:  python3 -m sim.tune --write
"""
from __future__ import annotations

import argparse
import json
import os

from .content import DATA_DIR, load
from .model import CropModel

# --- the design levers ------------------------------------------------------

STAGE_TARGET_RATE = {0: 2.5, 1: 4.5, 2: 7.5, 3: 11.0}   # marks per plot-hour
DEEP_MULTIPLIER = 0.40      # deep crops earn 40% of their stage rate, on purpose
LABOUR_RATE = 3.0           # marks per hour of processing time
MARKUP = 1.35               # margin on processed goods

# saturation shape by stage — cheap early goods tolerate volume, late goods don't
SATURATION = {
    0: {"K": 9, "halflife_days": 3, "floor": 0.14},
    1: {"K": 6, "halflife_days": 4, "floor": 0.14},
    2: {"K": 4, "halflife_days": 5, "floor": 0.16},
    3: {"K": 3, "halflife_days": 6, "floor": 0.18},
}
PROCESSED_SATURATION = {"K": 5, "halflife_days": 4, "floor": 0.15}


def raw_prices(c):
    out = {}
    for s in c.growable:
        cr = CropModel(c, s["id"])
        tau = cr.tau_optimal()
        h = cr.hours_to_maturity(tau)
        d = cr.depth_at_maturity(tau)
        n = cr.yield_at(tau)
        stage = int(s.get("stage", 0))
        rate = STAGE_TARGET_RATE[stage]
        if "deep" in s.get("tags", []):
            rate *= DEEP_MULTIPLIER

        # A plot is not the only scarce thing — temper is conserved, so a crop
        # wanting 2x the basin's natural temper crowds out two ordinary plots
        # and must earn 2x to be worth the space. Without this, crops with a low
        # tau* were strictly better inside a conserved budget and monoculture on
        # them beat any portfolio by ~35%.
        natural = float(c.basins[s["basin"]]["tau_natural"])
        rate *= tau / natural

        base = rate * h / ((d / 5.0) ** 1.6 * n)
        out[s["good"]] = (base, stage)
    return out


def processed_prices(c, prices):
    """Iterate the recipe graph until every processed good has a price."""
    gathered = {"clay": 2.0, "grog": 8.0}
    known = {g: p for g, (p, _) in prices.items()}
    known.update(gathered)

    for _ in range(12):  # depth of the deepest chain is far below this
        changed = False
        for rec in c.recipes.values():
            out_good = rec["output"]["good"]
            if out_good in known:
                continue
            ins = rec["inputs"] + ([rec["fuel"]] if "fuel" in rec else [])
            if not all(i["good"] in known for i in ins):
                continue
            materials = sum(known[i["good"]] * i["qty"] for i in ins)
            total = (materials + LABOUR_RATE * float(rec["hours"])) * MARKUP
            known[out_good] = total / float(rec["output"]["qty"])
            changed = True
        if not changed:
            break
    return known


def round_price(p):
    if p < 10:
        return round(p, 1)
    if p < 1000:
        return float(round(p))
    return float(round(p / 5.0) * 5)


def build(c):
    raws = raw_prices(c)
    all_prices = processed_prices(c, raws)

    goods = []
    for g in c.raw["goods"]["goods"]:
        gid = g["id"]
        new = dict(g)
        if gid in all_prices:
            new["base"] = round_price(all_prices[gid])
        if gid in raws:
            stage = raws[gid][1]
            new.update(SATURATION[stage])
            new["stage"] = stage
        elif g.get("category") in ("processed", "ware", "fuel"):
            new.update(PROCESSED_SATURATION)
        goods.append(new)
    return goods


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--write", action="store_true", help="write goods.json in place")
    args = ap.parse_args()

    c = load()
    goods = build(c)

    print(f"{'good':<22}{'old':>10}{'new':>10}   change")
    print("-" * 56)
    old_by_id = {g["id"]: g for g in c.raw["goods"]["goods"]}
    for g in goods:
        o = old_by_id[g["id"]]["base"]
        n = g["base"]
        mark = "" if abs(n - o) < 1e-9 else f"  x{n/o:.2f}" if o else ""
        print(f"{g['id']:<22}{o:>10.1f}{n:>10.1f}{mark}")

    if args.write:
        doc = dict(c.raw["goods"])
        doc["goods"] = goods
        doc["_derived_note"] = (
            "Base prices are DERIVED by sim/tune.py, not authored by hand. "
            "Raw goods: base = stage_target_rate * h*/( (D*/5)^1.6 * yield ). "
            "Processed: base = (materials + 3/hr labour) * 1.35 markup / output qty. "
            "Re-run `python3 -m sim.tune --write` after changing any species number."
        )
        path = os.path.join(DATA_DIR, "goods.json")
        with open(path, "w", encoding="utf-8") as fh:
            json.dump(doc, fh, indent=2, ensure_ascii=False)
        print(f"\nwrote {path}")


if __name__ == "__main__":
    main()
