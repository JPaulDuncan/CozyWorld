"""Balance assertions over the shipped JSON.  `python3 -m sim.tests`

These are not unit tests of Python code. They are assertions about the *game*:
that no strategy dominates, that nothing needed is unmakeable, that temper is
conserved, that the endgame scoring enforces the game's thesis. If one fails,
the design is wrong, not the code.
"""
from __future__ import annotations

import json
import math
import sys

from .content import load
from .model import (CropModel, Market, TemperField, band_factor,
                    gate_satisfiable, max_achievable_depth, variance_score)
from .farm import (chaff_arbitrage_profit, compare_processing,
                   compare_strategies, available)
from . import tune

RESULTS = []


def check(name, ok, detail=""):
    RESULTS.append((name, bool(ok), detail))
    print(f"  {'PASS' if ok else 'FAIL'}  {name}" + (f"   [{detail}]" if detail else ""))
    return ok


# ---------------------------------------------------------------------------

def t_species_bands(c):
    """The thesis, in data: a flattened valley must kill most of the ecology."""
    total = len(c.species)
    survive = [s for s in c.species.values() if s["band"][0] <= 1.0 <= s["band"][1]]
    check("31 native species defined", total == 31, f"got {total}")
    check("a flattened valley kills a large majority",
          len(survive) <= 10 and (total - len(survive)) >= 20,
          f"{len(survive)} survive, {total - len(survive)} lost")


def t_closed_forms(c):
    """The analytic growth/Depth solutions must match a direct integration.

    This is the one place the simulator checks *itself*: docs/04 states closed
    forms, and everything downstream uses them for speed. If they drift from the
    ODEs they claim to solve, every number in the report is wrong.
    """
    worst = 0.0
    for s in c.growable:
        cr = CropModel(c, s["id"])
        tau = cr.tau_optimal()
        h_closed = cr.hours_to_maturity(tau)
        d_closed = cr.depth_at_maturity(tau)
        dt = min(0.01, h_closed / 200.0)
        h_num, d_num = cr.integrate(tau, dt=dt)
        eh = abs(h_num - h_closed) / max(h_closed, 1e-9)
        ed = abs(d_num - d_closed) / max(d_closed, 1e-9)
        worst = max(worst, eh, ed)
    check("closed forms match numeric integration", worst < 0.02,
          f"worst relative error {worst:.4f}")


def t_optima(c):
    ok_pos, ok_band = True, True
    for s in c.growable:
        cr = CropModel(c, s["id"])
        t = cr.tau_optimal()
        if not (cr.tau_cap() > 0 and math.isfinite(cr.tau_cap())):
            ok_pos = False
        if not (cr.lo - 1e-9 <= t <= cr.hi + 1e-9):
            ok_band = False
        if cr.marks_per_hour(t) <= 0:
            ok_pos = False
    check("every crop has a finite positive optimum", ok_pos)
    check("every optimum lies inside its habitat band", ok_band)


def t_depth_gates(c):
    """Nothing the game requires may be unmakeable."""
    bad = []
    for rid in c.recipes:
        if float(c.recipes[rid].get("min_input_depth", 0.0)) <= 0:
            continue
        ok, good, depth, need = gate_satisfiable(c, rid)
        if not ok:
            bad.append(f"{rid}: needs {need}, {good} caps at {depth:.2f}")
    check("every recipe Depth gate is satisfiable", not bad, "; ".join(bad))


def t_regulator_chain(c):
    """The seven Regulators gate the whole game. Every material they demand must
    be makeable at the Depth they demand, or progression hard-locks."""
    bad = []
    for reg in c.regulators.values():
        for need in reg.get("cost_goods", []):
            have = max_achievable_depth(c, need["good"])
            if have < float(need.get("min_depth", 0.0)) - 1e-9:
                bad.append(f"{reg['id']} needs {need['good']} D>={need['min_depth']}, max {have:.2f}")
    check("all 7 Regulator material costs are achievable", not bad, "; ".join(bad))


def t_reachability(c):
    """Every good must be obtainable: grown, gathered, or crafted from things
    that are. Catches orphan goods with no source."""
    orphans = [gid for gid in c.goods
               if gid not in c.good_source_species
               and gid not in c.good_source_recipe
               and c.goods[gid].get("category") not in ("gathered", "byproduct")]
    check("no orphan goods (everything has a source)", not orphans, ", ".join(orphans))
    zero = [gid for gid in c.goods if max_achievable_depth(c, gid) <= 0.0]
    check("every good reaches a positive Depth", not zero, ", ".join(zero))


def t_saturation(c):
    """Demand decay must actually bite, or flooding one market costs nothing."""
    m = Market(c)
    gid = "table_pea"
    first = m.price(gid, 5.0)
    m.sell(gid, int(c.goods[gid]["K"]) * 4, 5.0)
    after = m.price(gid, 5.0)
    check("saturation halves price or better after 4K units",
          after <= first * 0.5, f"{first:.2f} -> {after:.2f}")
    m.decay(hours=float(c.goods[gid]["halflife_days"]) * 24 * 6)
    check("saturation recovers with time", m.price(gid, 5.0) > after * 1.5)
    floors_ok = all(c.goods[g]["floor"] > 0 for g in c.goods)
    check("no good can ever be worth literally nothing (cozy contract)", floors_ok)


def t_chaff_not_purchasable(c):
    p = chaff_arbitrage_profit(c, 100.0)
    check("buying temper with money is strictly a loss", p < 0, f"{p:+.0f} marks")
    spread = (c.const("chaff_trade", "chaffherd_sells_at_marks_per_grain") /
              c.const("chaff_trade", "chaffherd_buys_at_marks_per_grain"))
    check("chaff spread is punishing enough to never be a strategy", spread >= 10.0,
          f"{spread:.1f}x")


def t_conservation(c):
    """Ladling moves temper; it never creates or destroys it."""
    worst = 0.0
    for bid in c.basins:
        f = TemperField(c, bid)
        for i in range(500):
            f.ladle(i % f.cells, (i * 7 + 3) % f.cells, 40.0, spill_rate=0.12)
        worst = max(worst, abs(f.ledger_balance()))
    check("temper is conserved across 500 ladle ops in every basin",
          worst < 1e-6, f"worst ledger drift {worst:.3e}")

    f = TemperField(c, "hearthfall")
    tau_min = c.const("temper", "tau_min")
    for i in range(4000):
        f.ladle(0, 1, 500.0, spill_rate=0.12)
    check("a cell can never be drained below tau_min",
          min(f.tau) >= tau_min - 1e-9, f"min tau {min(f.tau):.4f}")


def t_charms_conserve_temper(c):
    """No charm may create or destroy temper.

    The Even Hand set a cell to exactly 1.0 and booked the difference as inflow.
    In the Rimewick that is +210 grains a day against a 1,230-grain conserved
    budget: the entire basin, free, in six days. Conservation is the load-bearing
    rule of the whole economy, so this now has a test rather than a comment.
    """
    worst = 0.0
    for bid in c.basins:
        f = TemperField(c, bid)
        before = f.total_grains()
        for i in range(3 * 30):          # three uses a day for a month
            f.set_cell_conserving(i % f.cells, 1.0)
        worst = max(worst, abs(f.total_grains() - before))
    check("the Even Hand cannot conjure temper (30 days of use, every basin)",
          worst < 1e-3, f"worst net change {worst:.4f} grains")

    f = TemperField(c, "rimewick")
    before = f.total_grains()
    for i in range(200):
        f.set_cell_conserving(i % f.cells, 8.0)   # ask for the maximum, repeatedly
    check("even adversarial use of the Even Hand conserves",
          abs(f.total_grains() - before) < 1e-3,
          f"net {f.total_grains() - before:+.4f} grains")


def t_correspondence_fits_the_playthrough(c):
    """Osha's exchanges must fit inside a real playthrough.

    A day is 21 real minutes, so a ~45-hour game is about 128 in-game days. At the
    first draft's 28 days per exchange, the claimed 7-11 exchanges came to 69-108
    REAL hours — 240% of the stated playtime for one dialogue system.
    """
    corr = c.correspondence
    mins = c.const("clock", "real_minutes_per_day", default=21.0)
    cost_days = corr["exchange_cost_days"]
    lo, hi = corr["typical_exchanges_per_playthrough"]
    playthrough_hours = 45.0
    days_available = playthrough_hours * 60.0 / mins

    check("the claimed exchange count fits in a 45-hour playthrough",
          hi * cost_days <= days_available,
          f"{hi} x {cost_days}d = {hi*cost_days:.0f} days vs {days_available:.0f} available")
    check("the question pool is larger than any single playthrough can spend",
          len(corr["questions"]) > hi,
          f"{len(corr['questions'])} questions, at most {hi} exchanges")
    check("exchanges are rare enough to matter", lo >= 4,
          f"minimum {lo} exchanges")


def t_deep_crops_fit_the_playthrough(c):
    """A crop the finale needs must be growable within a playthrough, counting the
    stage at which it unlocks."""
    mins = c.const("clock", "real_minutes_per_day", default=21.0)
    stage_start_hours = {0: 0.0, 1: 4.0, 2: 12.0, 3: 22.0}
    problems = []
    for s in c.growable:
        if "gate" not in s.get("tags", []) and "deep" not in s.get("tags", []):
            continue
        cr = CropModel(c, s["id"])
        hours = cr.hours_to_maturity(cr.tau_optimal())
        real_hours = hours / 24.0 * mins / 60.0
        finish = stage_start_hours.get(int(s.get("stage", 0)), 0.0) + real_hours
        if finish > 45.0:
            problems.append(f"{s['id']} finishes at ~{finish:.0f}h (game is ~45h)")
    check("every gated/deep crop can be finished inside a playthrough",
          not problems, "; ".join(problems))


def t_no_starvation(c):
    """A basin drained to the floor must recover from weather alone, or a player
    who over-ladles has permanently ruined their save."""
    f = TemperField(c, "hearthfall")
    for i in range(3000):
        f.ladle(i % f.cells, (i + 1) % f.cells, 200.0, spill_rate=0.12)
    drained = sum(f.tau) / f.cells
    lo, hi = c.circulation["chaff_wind_deposit_grains"]
    per_event = (lo + hi) / 2.0
    days = 0
    interval = c.const("weather", "chaff_wind_mean_interval_days", default=2.5)
    while sum(f.tau) / f.cells < float(c.basins["hearthfall"]["tau_natural"]) * 0.9:
        f.deposit(per_event)
        days += interval
        if days > 365 * 3:
            break
    check("a drained basin recovers from weather within a game year",
          days <= 365, f"drained to tau {drained:.3f}, recovered in {days:.0f} days")


def t_variance_scoring(c):
    def field_set():
        return [TemperField(c, b) for b in c.basins]

    flat = field_set()
    for f in flat:
        f.tau = [1.0] * f.cells
    flat_score = variance_score(flat)

    native = variance_score(field_set())

    tended = field_set()
    for f in tended:
        lo, hi = f.b["tau_range"]
        n = f.cells
        f.tau = [lo + (hi - lo) * i / max(1, n - 1) for i in range(n)]
    tended_score = variance_score(tended)

    target = c.const("variance_score", "target_for_finale", default=62.0)
    check("a flattened valley scores far below the finale gate",
          flat_score < target * 0.6, f"flat {flat_score:.1f} vs target {target}")
    check("doing nothing is not enough either",
          native < target, f"untouched {native:.1f} vs target {target}")
    check("a deliberately tended valley clears the gate",
          tended_score >= target, f"tended {tended_score:.1f} vs target {target}")
    check("tending beats flattening by a wide margin",
          tended_score > flat_score * 2.0,
          f"{tended_score:.1f} vs {flat_score:.1f}")


def basin_gate_requirements(c, basin_id):
    """{good: min_depth} that this basin must supply for progression.

    Per-GOOD, not a single depth number: a strategy that grows one deep crop is
    not gate-capable if the gate needs a different crop. (An earlier version of
    this test compared depths only, and passed a deepwort monoculture as capable
    of making annealing glaze — which needs glacier-glass and rime-moss.)
    """
    goods_here = {s["good"] for s in c.growable_in_basin(basin_id)}
    need = {}

    def require(good, depth):
        if good in goods_here:
            need[good] = max(need.get(good, 0.0), depth)

    for rec in c.recipes.values():
        d = float(rec.get("min_input_depth", 0.0))
        if d <= 0:
            continue
        for i in rec["inputs"]:
            require(i["good"], d)

    # Walk each Regulator's material back to its roots and charge the depth
    # to whichever of this basin's crops feed it.
    for reg in c.regulators.values():
        for cost in reg.get("cost_goods", []):
            frontier, seen = [cost["good"]], set()
            while frontier:
                g = frontier.pop()
                if g in seen:
                    continue
                seen.add(g)
                require(g, float(cost.get("min_depth", 0.0)))
                r = c.good_source_recipe.get(g)
                if r:
                    frontier += [i["good"] for i in r["inputs"]]
    return need


def t_no_dominant_strategy(c):
    """No strategy may dominate on BOTH marks and progression.

    A naive band-edge strategy is *allowed* to out-earn a considered portfolio —
    that is the trap the game sets, and it is the whole point of Depth gates.
    What it must not do is out-earn AND still make the materials progression
    needs. If it can do both, the patience layer is decorative.

    (This assertion started life as a flat 25% cap on raw marks. It failed on
    Rimewick fast-edge at +67% — and the failure was the test's, not the
    design's: that strategy earns more and produces Depth-2.9 material that
    cannot become annealing glaze, so it cannot mend the Rime Governor or open
    the Kiln. The corrected assertion is the one that was always meant.)
    """
    traps, dominators = [], []
    for stage in (0, 1, 2, 3):
        for bid in c.basins:
            if not available(c, bid, stage):
                continue
            res = compare_strategies(c, bid, days=60, n_plots=6, stage=stage)
            if "diversified" not in res:
                continue
            div_marks = res["diversified"][0]
            if div_marks <= 0:
                continue
            gates = basin_gate_requirements(c, bid)
            if not gates:
                continue
            for name, (marks, _best, per_good) in res.items():
                if name == "diversified":
                    continue
                edge = marks / div_marks - 1.0
                if edge <= 0.25:
                    continue
                missing = [g for g, d in gates.items()
                           if per_good.get(g, 0.0) < d - 1e-9]
                if missing:
                    traps.append(f"{bid} s{stage} {name} +{edge*100:.0f}% "
                                 f"but cannot supply {missing[0]}")
                else:
                    dominators.append(f"{bid} s{stage} {name} +{edge*100:.0f}% "
                                      f"and still gate-capable")

    check("no strategy out-earns a portfolio AND stays gate-capable",
          not dominators, "; ".join(dominators[:3]))
    if traps:
        check("any strategy that does out-earn is a trap (cannot supply its gates)",
              True, f"{len(traps)} found, e.g. {traps[0]}")


def t_speed_costs_depth(c):
    """Pushing a crop to the fast edge of its band must cost it the Depth that
    progression is gated behind.

    This is the substantive design claim behind 'patience is a strategy'. It is
    checked directly rather than as a side effect of whether a fast strategy
    happens to out-earn a portfolio in a 60-day window — an earlier version of
    this test asserted that traps EXIST, which quietly became vacuous the moment
    the economy was tuned well enough that nothing out-earned by 25%.
    """
    gate = max(float(r.get("min_input_depth", 0.0)) for r in c.recipes.values())
    failures, demonstrated = [], []

    for s in c.growable:
        cr = CropModel(c, s["id"])
        d_slow = cr.depth_at_maturity(cr.lo)
        d_fast = cr.depth_at_maturity(cr.hi)
        if d_fast > d_slow + 1e-6:
            failures.append(f"{s['id']}: fast edge is DEEPER ({d_fast:.1f} > {d_slow:.1f})")
        if d_slow - d_fast > 1.0:
            demonstrated.append(s["id"])

    check("no crop is ever deeper when grown fast", not failures, "; ".join(failures[:3]))
    check("speed costs real Depth on most crops",
          len(demonstrated) >= len(list(c.growable)) * 0.6,
          f"{len(demonstrated)}/{len(list(c.growable))} lose >1.0 Depth at the fast edge")

    # And specifically: the Rimewick crops that gate the finale must fail their
    # gate if grown fast, or the slow basin has no reason to exist.
    blocked = []
    for sid in ("glacier_glass_lichen", "rime_moss"):
        cr = CropModel(c, sid)
        need = float(c.recipes["annealing_glaze"]["min_input_depth"])
        if cr.depth_at_maturity(cr.hi) < need:
            blocked.append(f"{sid} {cr.depth_at_maturity(cr.hi):.1f} < {need}")
    check("annealing glaze cannot be made from fast-grown Rimewick material",
          len(blocked) == 2, "; ".join(blocked))


def t_processing_is_the_answer(c):
    """The design's intended discovery: value-adding dodges your own saturation.

    A pear and a pear-brandy saturate independently, so processing must be a
    real and large win — otherwise the anti-monoculture pressure in the economy
    is only theoretical.
    """
    wins, total = 0, 0
    best_gain = 0.0
    for stage in (1, 3):
        for bid in c.basins:
            if not available(c, bid, stage):
                continue
            r = compare_processing(c, bid, days=60, stage=stage)
            raw = r["diversified raw"]
            proc = r["diversified processed"]
            if raw <= 0:
                continue
            total += 1
            if proc >= raw * 0.999:
                wins += 1
            best_gain = max(best_gain, proc / raw)
    check("processing never loses money versus selling raw", wins == total,
          f"{wins}/{total} basins")
    check("processing is a substantial win where recipes exist", best_gain >= 2.0,
          f"best {best_gain:.2f}x")


def t_prices_are_derived(c):
    """goods.json must still match what sim/tune.py derives.

    Guards against someone hand-editing a price and quietly desynchronising the
    economy from the design intent that produced it.
    """
    derived = {g["id"]: g["base"] for g in tune.build(c)}
    drift = [(gid, c.goods[gid]["base"], derived[gid])
             for gid in derived
             if abs(c.goods[gid]["base"] - derived[gid]) > 0.01]
    check("shipped prices match sim/tune.py's derivation", not drift,
          "; ".join(f"{g}: {a}!={b}" for g, a, b in drift[:4]))


def t_band_function(c):
    m = c.const("temper", "band_margin_fraction")
    check("band is 1 inside", band_factor(1.0, 0.5, 1.5, m) == 1.0)
    check("band is 0 well outside", band_factor(5.0, 0.5, 1.5, m) == 0.0)
    mid = band_factor(1.5 + (1.0 * m) / 2, 0.5, 1.5, m)
    check("band falls off smoothly at the edge", 0.0 < mid < 1.0, f"{mid:.3f}")


def t_almanac_is_completable(c):
    """The Almanac fills in by observation, so every page must be reachable.

    Its top stage ("mastered", which marks the crop's sweet spot with a cross)
    requires growing one to its full Depth. If a species cannot reach its own
    depth_max anywhere inside its habitat band, that page can never be finished
    and the book has a permanent hole in it that no player can close.
    """
    unreachable = []
    for s in c.growable:
        cr = CropModel(c, s["id"])
        if cr.max_achievable_depth() < float(s["depth_max"]) - 0.05:
            unreachable.append(f"{s['id']} caps at {cr.max_achievable_depth():.2f} "
                               f"of {s['depth_max']}")
    check("every species page can be completed to 'mastered'",
          not unreachable, "; ".join(unreachable[:3]))

    # The habitat-band page needs either three distinct tempers inside the band, or
    # two plus one failure outside it. A ladle can only place tau at
    # `natural + k*grain`, so this counts the tempers actually REACHABLE rather than
    # approximating from band width.
    def reachable(species, grain):
        natural = float(c.basins[species["basin"]]["tau_natural"])
        lo, hi = species["band"]
        hits = 0
        for k in range(-60, 61):
            t = round(natural + k * grain, 6)
            if t > 0 and lo - 1e-9 <= t <= hi + 1e-9:
                hits += 1
        return hits

    tier1 = min(l["grain"] for l in c.ladles.values() if l["tier"] == 1)
    finest = min(l["grain"] for l in c.ladles.values())

    never = [s["id"] for s in c.growable if reachable(s, finest) < 2]
    check("every band admits at least two placements at full precision",
          not never, "; ".join(never))

    # With the starting ladle, a stage-0 crop must be learnable by SOME route:
    # three placements, or two placements plus overshooting the edge once.
    stuck = [f"{s['id']} ({reachable(s, tier1)} placements)"
             for s in c.growable
             if int(s.get("stage", 0)) == 0 and reachable(s, tier1) < 2]
    check("every stage-0 crop is learnable with the starting ladle",
          not stuck, "; ".join(stuck))

    two_only = [s["id"] for s in c.growable
                if int(s.get("stage", 0)) == 0 and reachable(s, tier1) == 2]
    check("the two-placements-plus-a-failure route is load-bearing, not decorative",
          len(two_only) > 0,
          f"{len(two_only)} stage-0 crop(s) depend on it: {', '.join(two_only)}")


def t_tutorial_teaches_before_it_demands(c):
    """Every concept must be taught before the game first requires it.

    This is the assertion the whole tutorial exists to satisfy. A player who
    meets content that assumes a mechanic nobody has explained is not being
    challenged, they are being failed — and in a game with no combat and no fail
    states, confusion is the ONLY way to lose a player.

    Before this suite existed, the onboarding taught 1 of 14 concepts. All four
    of its 'staged affordances' taught the same one (rate varies by place), and
    nothing at all covered conservation, Depth, habitat bands, or processing.
    """
    taught = {}
    for b in c.beats.values():
        cid = b["teaches"]
        h = float(b["taught_at_hour"])
        if cid not in taught or h < taught[cid]:
            taught[cid] = h

    untaught = [cid for cid in c.concepts if cid not in taught]
    check("every concept the game requires is taught somewhere",
          not untaught, ", ".join(untaught))

    late = []
    for cid, concept in c.concepts.items():
        if cid not in taught:
            continue
        need = float(concept["required_by_hour"])
        if taught[cid] >= need:
            late.append(f"{cid} taught at {taught[cid]}h, needed by {need}h")
    check("nothing is required before it is taught", not late, "; ".join(late))

    orphan = [b["id"] for b in c.beats.values() if b["teaches"] not in c.concepts]
    check("every beat teaches a concept that exists", not orphan, ", ".join(orphan))


def t_tutorial_pacing(c):
    """The first week must be paced, not dumped.

    Fourteen concepts is far too many to front-load. The test enforces a ceiling
    on how much a player is asked to absorb per hour early on, and requires that
    the hardest concepts are not crammed together.
    """
    beats = sorted(c.beats.values(), key=lambda b: float(b["taught_at_hour"]))

    first_hour = [b for b in beats if float(b["taught_at_hour"]) <= 1.0]
    check("at most 3 concepts in the first hour", len(first_hour) <= 3,
          f"{len(first_hour)}: {', '.join(b['id'] for b in first_hour)}")

    first_session = [b for b in beats if float(b["taught_at_hour"]) <= 6.0]
    check("the first week covers most of the core, but not all of it",
          8 <= len(first_session) <= 12,
          f"{len(first_session)} beats in the first 6 hours")

    # No two beats flagged critical may land within 20 minutes of each other.
    crit = [b for b in beats if b.get("critical")]
    crowded = []
    for i in range(1, len(crit)):
        gap = float(crit[i]["taught_at_hour"]) - float(crit[i-1]["taught_at_hour"])
        if gap < 0.33:
            crowded.append(f"{crit[i-1]['id']} -> {crit[i]['id']} ({gap*60:.0f} min)")
    check("critical concepts are not crowded together", not crowded, "; ".join(crowded))
    check("the hardest concepts are explicitly flagged", len(crit) >= 4,
          f"{len(crit)} critical beats")


def t_tutorial_is_kind(c):
    """The tutorial must never be the reason a player is stuck.

    A designer's stance on tooltips is not worth a player abandoning the game
    over. So: an escalation ladder that ends in plain words, a plain-language
    mode available from the first run, and no beat that can be failed or that
    blocks play.
    """
    esc = c.tutorial["escalation"]
    check("the escalation ladder ends in plain words",
          any(e["kind"] == "explicit" for e in esc),
          f"{len(esc)} rungs, ending in '{esc[-1]['kind']}'")
    check("escalation rungs are ordered by time",
          all(esc[i]["after_minutes"] < esc[i+1]["after_minutes"] for i in range(len(esc)-1)))
    check("nobody waits more than 15 minutes for a plain answer",
          max(e["after_minutes"] for e in esc) <= 15,
          f"last rung at {max(e['after_minutes'] for e in esc)} min")

    modes = c.tutorial["hint_modes"]["modes"]
    check("a plain-language mode exists and can be chosen at any time",
          "plain" in modes and "off" in modes, ", ".join(modes))

    g = c.tutorial["guardrails"]
    for key in ("no_fail", "no_lockout", "skip", "replay"):
        check(f"guardrail present: {key}", key in g and len(g[key]) > 20)

    # Weather-dependent beats must not be left to a dice roll.
    weather_beats = [b for b in c.beats.values()
                     if "wind" in b["id"] or "rain" in b["id"]]
    check("weather-dependent beats are scheduled, not rolled",
          "scheduled_weather" in g and len(weather_beats) > 0,
          f"{len(weather_beats)} weather beat(s)")


def t_tutorial_uses_real_content(c):
    """Beats must reference species, basins and NPCs that actually exist —
    otherwise the tutorial drifts from the game it is teaching."""
    bad = []
    for b in c.beats.values():
        t = b.get("teacher")
        if t and t not in c.npcs and t not in ("the world", "the almanac"):
            bad.append(f"{b['id']}: unknown teacher '{t}'")
    check("every beat's teacher exists", not bad, "; ".join(bad))

    text = json.dumps(c.tutorial)
    for sid in ("table_pea", "ashweed"):
        if sid not in c.species:
            bad.append(f"missing species {sid}")
    check("the crops the tutorial names are real", not bad, "; ".join(bad))

    for bid in ("cinderstep", "weft"):
        check(f"the tutorial's basin '{bid}' exists", bid in c.basins)


def t_content_integrity(c):
    ids = [s["id"] for s in c.species.values()]
    check("no duplicate species ids", len(ids) == len(set(ids)))
    check("16 charms defined", len(c.charms) == 16, f"got {len(c.charms)}")
    numeric = [ch["id"] for ch in c.charms.values()
               if any(k in str(ch.get("effect", "")) for k in ("bonus_percent", "multiplier_stat"))]
    check("no charm is a flat stat multiplier (design rule)", not numeric, ", ".join(numeric))
    check("7 regulators, ordered 1..7",
          sorted(r["order"] for r in c.regulators.values()) == list(range(1, 8)))
    bad_budget = [b["id"] for b in c.basins.values()
                  if abs(b["workable_cells"] * b["tau_natural"] * 100 - b["budget_grains"]) > 1]
    check("every basin budget equals cells x tau x 100", not bad_budget, ", ".join(bad_budget))
    q = c.correspondence["questions"]
    check("Osha's question pool exceeds the exchanges available",
          len(q) > c.correspondence["typical_exchanges_per_playthrough"][1],
          f"{len(q)} questions, max {c.correspondence['typical_exchanges_per_playthrough'][1]} exchanges")


# ---------------------------------------------------------------------------

def main():
    c = load()
    groups = [
        ("Content integrity", [t_content_integrity, t_band_function, t_reachability]),
        ("The Almanac fills in by observation", [t_almanac_is_completable]),
        ("The tutorial teaches before the game demands",
            [t_tutorial_teaches_before_it_demands, t_tutorial_pacing,
             t_tutorial_is_kind, t_tutorial_uses_real_content]),
        ("Model correctness", [t_closed_forms, t_optima]),
        ("Progression is not soft-locked", [t_depth_gates, t_regulator_chain]),
        ("Economy", [t_saturation, t_chaff_not_purchasable, t_prices_are_derived]),
        ("Temper conservation", [t_conservation, t_charms_conserve_temper, t_no_starvation]),
        ("Pacing arithmetic", [t_correspondence_fits_the_playthrough,
                               t_deep_crops_fit_the_playthrough]),
        ("The thesis is enforced by scoring", [t_species_bands, t_variance_scoring]),
        ("No dominant strategy", [t_no_dominant_strategy, t_speed_costs_depth,
                                  t_processing_is_the_answer]),
    ]
    for title, fns in groups:
        print(f"\n{title}")
        for fn in fns:
            fn(c)

    passed = sum(1 for _, ok, _ in RESULTS if ok)
    print(f"\n{'='*64}")
    print(f"{passed}/{len(RESULTS)} assertions passed")
    failures = [(n, d) for n, ok, d in RESULTS if not ok]
    if failures:
        print("\nFAILURES:")
        for n, d in failures:
            print(f"  - {n}   {d}")
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
