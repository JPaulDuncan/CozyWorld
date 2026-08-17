"""Multi-plot farm simulation over the conserved temper budget.

This is what actually decides whether the economy works. A strategy chooses a
crop and a target temper for each plot; the temper allowance is capped by
conservation, so strategies genuinely compete for the same scarce resource.
"""
from __future__ import annotations

import math
from dataclasses import dataclass

from .content import Content
from .model import CropModel, Market


@dataclass
class Plot:
    crop: CropModel
    tau: float
    growth: float = 0.0
    depth: float = 0.0
    fallow: bool = False


class Farm:
    """`n_plots` plots inside one basin, sharing a conserved temper allowance.

    The allowance models the conservation rule honestly: a player working N
    cells in a basin whose natural temper is t can hold those cells at t on
    average for free. Anything faster has to be ladled in from somewhere, and
    anything slower frees temper up. Total is what's scarce.
    """

    def __init__(self, c: Content, basin_id: str, n_plots: int = 6):
        self.c = c
        self.basin = c.basins[basin_id]
        self.n_plots = n_plots
        self.allowance = n_plots * float(self.basin["tau_natural"])
        self.market = Market(c)
        self.marks = 0.0
        self.plots: list[Plot] = []
        self.harvest_log: dict[str, int] = {}
        self.depth_log: dict[str, float] = {}   # good -> best Depth produced

    # ---------------------------------------------------------------- setup

    def assign(self, plan: list[tuple[str, float]]) -> None:
        """plan = [(species_id, desired_tau), ...] of length n_plots.

        Scales the plan down to fit the conserved allowance. Plots that cannot
        be held inside their habitat band go fallow rather than silently
        producing nothing at an impossible temper.
        """
        crops = [CropModel(self.c, sid) for sid, _ in plan]
        desired = [tau for _, tau in plan]

        # clamp desires into their bands first
        desired = [min(cr.hi, max(cr.lo, t)) for cr, t in zip(crops, desired)]

        total = sum(desired)
        if total > self.allowance:
            # Reduce toward each crop's band floor, proportionally.
            floors = [cr.lo for cr in crops]
            slack = total - sum(floors)
            need = total - self.allowance
            if slack <= 0:
                # Even at band floors we cannot fit: fallow the greediest plots.
                order = sorted(range(len(crops)), key=lambda i: -floors[i])
                used = 0.0
                keep = [False] * len(crops)
                for i in sorted(range(len(crops)), key=lambda i: floors[i]):
                    if used + floors[i] <= self.allowance:
                        used += floors[i]
                        keep[i] = True
                desired = [floors[i] for i in range(len(crops))]
                self.plots = [
                    Plot(crops[i], desired[i], fallow=not keep[i])
                    for i in range(len(crops))
                ]
                return
            frac = need / slack
            desired = [d - (d - f) * frac for d, f in zip(desired, floors)]

        self.plots = [Plot(cr, t) for cr, t in zip(crops, desired)]

    def temper_used(self) -> float:
        return sum(p.tau for p in self.plots if not p.fallow)

    # ------------------------------------------------------------- stepping

    def step(self, hours: float) -> None:
        self.market.decay(hours)
        for p in self.plots:
            if p.fallow:
                continue
            cr = p.crop
            b = cr.band(p.tau)
            if b <= 0.0:
                continue
            p.growth += (p.tau ** cr.ge) / cr.T * b * hours
            p.depth = min(cr.dmax, p.depth + cr.r * (p.tau ** -cr.de) * b * hours)
            if p.growth >= 1.0:
                n = cr.yield_at(p.tau)
                gid = cr.s["good"]
                self.marks += self.market.sell(gid, n, p.depth)
                self.harvest_log[gid] = self.harvest_log.get(gid, 0) + n
                self.depth_log[gid] = max(self.depth_log.get(gid, 0.0), p.depth)
                p.growth = 0.0
                p.depth = 0.0

    def run(self, days: int, dt_hours: float | None = None) -> float:
        """Integrates with a timestep small enough for the FASTEST plot.

        A fixed 1-hour step silently clipped Cinderstep crops, which mature in
        under an hour at their optimum: each step could only ever produce one
        harvest, and Depth over-accumulated before being banked. That made
        band-edge strategies look ~90% better than they are. Adaptive dt fixes
        both. (Found by disbelieving a suspicious simulator result — the bug was
        in the tool, not the design.)
        """
        if dt_hours is None:
            fastest = min(
                (p.crop.hours_to_maturity(p.tau) for p in self.plots if not p.fallow),
                default=1.0)
            dt_hours = max(0.002, min(0.25, fastest / 8.0))
        steps = int(days * 24 / dt_hours)
        for _ in range(steps):
            self.step(dt_hours)
        return self.marks


# ------------------------------------------------------------------ strategies

def available(c: Content, basin_id: str, stage: int):
    """Crops the player can actually plant in this basin at this progression
    stage. Comparing a stage-0 crop against a stage-3 crop is not a balance
    question, it is a progression question — so the comparison is stage-local."""
    out = [s for s in c.growable_in_basin(basin_id) if int(s.get("stage", 0)) <= stage]
    return sorted(out, key=lambda s: s["id"])


def strat_monoculture(c: Content, basin_id: str, species_id: str, n: int):
    cr = CropModel(c, species_id)
    return [(species_id, cr.tau_optimal())] * n


def strat_diversified(c: Content, basin_id: str, n: int, stage: int = 3,
                      relevance: float = 0.6):
    """Spread across the crops still worth planting.

    Deliberately NOT "plant one of everything": a player who has unlocked
    stage-1 crops stops planting the stage-0 crop they have outgrown. Keeping
    obsolete crops in the portfolio made diversification look ~18% worse than
    monoculture, which was an artefact of the strategy being naive rather than a
    property of the economy.
    """
    crops = available(c, basin_id, stage)
    rated = [(s, CropModel(c, s["id"])) for s in crops]
    rated = [(s, cr, cr.marks_per_hour(cr.tau_optimal())) for s, cr in rated]
    best = max((r for _, _, r in rated), default=0.0)
    keep = [(s, cr) for s, cr, r in rated if best <= 0 or r >= relevance * best]
    if not keep:
        keep = [(s, cr) for s, cr, _ in rated]
    plan = []
    for i in range(n):
        s, cr = keep[i % len(keep)]
        plan.append((s["id"], cr.tau_optimal()))
    return plan


def strat_band_edge(c: Content, basin_id: str, n: int, edge: str, stage: int = 3):
    """All plots pushed to the fast or slow extreme of their band.

    These two are the naive 'just go fast' / 'just go slow' players. If either
    beats a considered portfolio, the core economic claim of the game is wrong.
    """
    crops = available(c, basin_id, stage)
    plan = []
    for i in range(n):
        s = crops[i % len(crops)]
        cr = CropModel(c, s["id"])
        plan.append((s["id"], cr.hi if edge == "fast" else cr.lo))
    return plan


def strat_greedy_best(c: Content, basin_id: str, n: int, stage: int = 3):
    """Monoculture of whatever crop has the highest unsaturated marks/hour —
    the strategy a min-maxer finds in the first ten minutes with a spreadsheet."""
    best, best_rate = None, -1.0
    for s in available(c, basin_id, stage):
        cr = CropModel(c, s["id"])
        rate = cr.marks_per_hour(cr.tau_optimal())
        if rate > best_rate:
            best, best_rate = s["id"], rate
    return strat_monoculture(c, basin_id, best, n), best


def compare_strategies(c: Content, basin_id: str, days: int = 60, n_plots: int = 6,
                       stage: int = 3):
    """Runs every stage-legal strategy in one basin.

    Returns {name: (marks, best_depth)}. `best_depth` is the deepest item the
    strategy produced — a strategy can win on marks and still be unable to make
    the materials the game gates progression behind, which is exactly the shape
    the design intends for the fast-edge player.
    """
    crops = available(c, basin_id, stage)
    if not crops:
        return {}

    greedy_plan, greedy_crop = strat_greedy_best(c, basin_id, n_plots, stage)
    plans = {
        "diversified": strat_diversified(c, basin_id, n_plots, stage),
        f"greedy-mono:{greedy_crop}": greedy_plan,
        "all-fast-edge": strat_band_edge(c, basin_id, n_plots, "fast", stage),
        "all-slow-edge": strat_band_edge(c, basin_id, n_plots, "slow", stage),
    }
    for s in crops:
        plans[f"mono:{s['id']}"] = strat_monoculture(c, basin_id, s["id"], n_plots)

    results = {}
    for name, plan in plans.items():
        farm = Farm(c, basin_id, n_plots)
        farm.assign(plan)
        marks = farm.run(days)
        best_depth = max(farm.depth_log.values(), default=0.0)
        results[name] = (marks, best_depth, dict(farm.depth_log))
    return results


def chaff_arbitrage_profit(c: Content, grains: float = 100.0) -> float:
    """Buy chaff from the Chaffherd, sell it straight back. Must be negative,
    or money converts to time and the whole economy unravels."""
    buy = c.const("chaff_trade", "chaffherd_sells_at_marks_per_grain", default=6.0)
    sell = c.const("chaff_trade", "chaffherd_buys_at_marks_per_grain", default=0.4)
    return grains * (sell - buy)


# ------------------------------------------------------- processing strategies

class Workshop:
    """A small number of parallel steeping/firing slots at tau = 1.

    Processing does not consume temper — it consumes *slots* and *time*. That
    matters, because it is the only way to sell into a saturation pool other
    than the one your crop already flooded.
    """

    def __init__(self, c: Content, slots: int = 3):
        self.c = c
        self.slots = slots
        self.busy = []          # [(hours_left, recipe_id, depth)]
        # good -> the cheapest recipe that consumes it
        self.consumers = {}
        for r in c.recipes.values():
            if r["verb"] not in ("steep", "cook", "craft"):
                continue      # firing needs fuel; keep the model honest
            for i in r["inputs"]:
                self.consumers.setdefault(i["good"], r)

    def try_start(self, good, qty, depth):
        """Returns units consumed."""
        rec = self.consumers.get(good)
        if rec is None or len(self.busy) >= self.slots:
            return 0
        need = next(i["qty"] for i in rec["inputs"] if i["good"] == good)
        if qty < need:
            return 0
        out_depth = depth + float(rec.get("output_depth_bonus", 0.0))
        out_depth = min(float(rec["output_depth_max"]), out_depth)
        if out_depth < float(rec.get("min_input_depth", 0.0)):
            return 0
        self.busy.append([float(rec["hours"]), rec, out_depth])
        return need

    def step(self, hours, market):
        earned = 0.0
        still = []
        for job in self.busy:
            job[0] -= hours
            if job[0] <= 0:
                rec = job[1]
                earned += market.sell(rec["output"]["good"],
                                      int(rec["output"]["qty"]), job[2])
            else:
                still.append(job)
        self.busy = still
        return earned


class ProcessingFarm(Farm):
    """A farm that routes what it can through a workshop before selling."""

    def __init__(self, c, basin_id, n_plots=6, slots=3):
        super().__init__(c, basin_id, n_plots)
        self.shop = Workshop(c, slots)

    def step(self, hours):
        self.market.decay(hours)
        self.marks += self.shop.step(hours, self.market)
        for p in self.plots:
            if p.fallow:
                continue
            cr = p.crop
            b = cr.band(p.tau)
            if b <= 0.0:
                continue
            p.growth += (p.tau ** cr.ge) / cr.T * b * hours
            p.depth = min(cr.dmax, p.depth + cr.r * (p.tau ** -cr.de) * b * hours)
            if p.growth >= 1.0:
                n = cr.yield_at(p.tau)
                gid = cr.s["good"]
                used = self.shop.try_start(gid, n, p.depth)
                if n - used > 0:
                    self.marks += self.market.sell(gid, n - used, p.depth)
                self.harvest_log[gid] = self.harvest_log.get(gid, 0) + n
                self.depth_log[gid] = max(self.depth_log.get(gid, 0.0), p.depth)
                p.growth = 0.0
                p.depth = 0.0


def compare_processing(c: Content, basin_id: str, days: int = 60,
                       n_plots: int = 6, stage: int = 3):
    """Raw-selling vs processing, for both monoculture and a portfolio.

    The design claim under test: processing is what defeats monoculture, because
    a pear and a pear-brandy saturate independently — and a portfolio has more
    distinct recipes available to it than a monoculture does.
    """
    greedy_plan, greedy_crop = strat_greedy_best(c, basin_id, n_plots, stage)
    div_plan = strat_diversified(c, basin_id, n_plots, stage)
    out = {}
    for label, plan, cls in (
        (f"mono:{greedy_crop} raw",       greedy_plan, Farm),
        (f"mono:{greedy_crop} processed", greedy_plan, ProcessingFarm),
        ("diversified raw",               div_plan,    Farm),
        ("diversified processed",         div_plan,    ProcessingFarm),
    ):
        f = cls(c, basin_id, n_plots)
        f.assign(plan)
        out[label] = f.run(days)
    return out
