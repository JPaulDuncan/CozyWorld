"""The Slowglass reference model.

This is the Python mirror of `Slowglass.Core`. Every formula here corresponds
one-to-one with a method in the C#, and every constant is read from the shipped
JSON rather than written down twice.

The formulas, from docs/04:

    GROWTH   dG/dt = (tau^ge / T) * band(tau)              harvest at G >= 1
    DEPTH    dD/dt = r * tau^(-de) * band(tau)             clamped to [0, Dmax]
    YIELD    n     = max(1, floor(base_yield * tau^ye))
    VALUE    p     = base * (D / pivot)^ve * demand
    DEMAND   d     = clamp(1 / (1 + sat/K), floor, 1)
"""
from __future__ import annotations

import math
from dataclasses import dataclass, field

from .content import Content, load


# ---------------------------------------------------------------- habitat band

def band_factor(tau: float, lo: float, hi: float, margin_fraction: float) -> float:
    """1 inside the band, smoothstepping to 0 over a margin outside it."""
    if lo <= tau <= hi:
        return 1.0
    margin = (hi - lo) * margin_fraction
    if margin <= 0.0:
        return 0.0
    dist = (lo - tau) if tau < lo else (tau - hi)
    if dist >= margin:
        return 0.0
    x = 1.0 - dist / margin
    return x * x * (3.0 - 2.0 * x)  # smoothstep


# ------------------------------------------------------------------ crop maths

class CropModel:
    """Growth / Depth / yield / value for one growable species."""

    def __init__(self, c: Content, species_id: str):
        self.c = c
        self.s = c.species[species_id]
        if not self.s.get("growable"):
            raise ValueError(f"{species_id} is not growable")
        self.id = species_id
        self.good = c.goods[self.s["good"]]

        self.T = float(self.s["T"])
        self.r = float(self.s["r"])
        self.dmax = float(self.s["depth_max"])
        self.base_yield = int(self.s["base_yield"])
        self.lo, self.hi = float(self.s["band"][0]), float(self.s["band"][1])

        self.ge = c.const("growth", "growth_tau_exponent", default=1.0)
        self.de = c.const("growth", "depth_tau_exponent", default=0.5)
        self.ye = c.const("growth", "yield_tau_exponent", default=0.5)
        self.ve = c.const("value", "depth_exponent", default=1.6)
        self.pivot = c.const("value", "depth_pivot", default=5.0)
        self.margin = c.const("temper", "band_margin_fraction", default=0.15)

    # -- closed forms (valid where band == 1) --------------------------------

    def band(self, tau: float) -> float:
        return band_factor(tau, self.lo, self.hi, self.margin)

    def hours_to_maturity(self, tau: float) -> float:
        rate = (tau ** self.ge) / self.T * self.band(tau)
        return math.inf if rate <= 0 else 1.0 / rate

    def depth_at_maturity(self, tau: float) -> float:
        t = self.hours_to_maturity(tau)
        if math.isinf(t):
            return 0.0
        return min(self.dmax, self.r * (tau ** -self.de) * t)

    def yield_at(self, tau: float) -> int:
        if self.band(tau) <= 0.0:
            return 0
        return max(1, math.floor(self.base_yield * (tau ** self.ye) + 1e-9))

    def tau_cap(self) -> float:
        """The temper at which Depth exactly reaches its cap.

        Below it you accrue Depth you cannot bank; above it you trade Depth for
        speed. Derived in docs/04 section 2.2:  tau_cap = (rT / Dmax)^(2/3).
        """
        return (self.r * self.T / self.dmax) ** (2.0 / 3.0)

    def tau_optimal(self) -> float:
        """Revenue-optimal temper, clamped into the habitat band."""
        return min(self.hi, max(self.lo, self.tau_cap()))

    def max_achievable_depth(self) -> float:
        """Deepest this crop can be grown anywhere inside its band."""
        return self.depth_at_maturity(self.lo)

    # -- value ---------------------------------------------------------------

    def unit_value(self, depth: float, demand: float = 1.0) -> float:
        return float(self.good["base"]) * (depth / self.pivot) ** self.ve * demand

    def marks_per_hour(self, tau: float, demand: float = 1.0) -> float:
        t = self.hours_to_maturity(tau)
        if math.isinf(t) or t <= 0:
            return 0.0
        d = self.depth_at_maturity(tau)
        n = self.yield_at(tau)
        return self.unit_value(d, demand) * n / t

    # -- numeric integrator, used to cross-check the closed forms ------------

    def integrate(self, tau: float, dt: float = 0.01):
        """Step the ODEs directly. Returns (hours, depth). Used by tests to
        confirm the closed forms above are actually solutions."""
        b = self.band(tau)
        if b <= 0.0:
            return math.inf, 0.0
        g = 0.0
        d = 0.0
        t = 0.0
        guard = int(1e8)
        while g < 1.0 and guard > 0:
            g += (tau ** self.ge) / self.T * b * dt
            d = min(self.dmax, d + self.r * (tau ** -self.de) * b * dt)
            t += dt
            guard -= 1
        return t, d


# --------------------------------------------------------------------- market

@dataclass
class Market:
    """Per-good saturation with half-life decay."""
    c: Content
    sat: dict = field(default_factory=dict)

    def decay(self, hours: float) -> None:
        for gid in list(self.sat):
            hl = float(self.c.goods[gid]["halflife_days"]) * 24.0
            self.sat[gid] *= 0.5 ** (hours / hl)
            if self.sat[gid] < 1e-6:
                del self.sat[gid]

    def demand(self, good_id: str) -> float:
        g = self.c.goods[good_id]
        s = self.sat.get(good_id, 0.0)
        raw = 1.0 / (1.0 + s / float(g["K"]))
        return max(float(g["floor"]), min(1.0, raw))

    def price(self, good_id: str, depth: float) -> float:
        g = self.c.goods[good_id]
        ve = self.c.const("value", "depth_exponent", default=1.6)
        pivot = self.c.const("value", "depth_pivot", default=5.0)
        return float(g["base"]) * (depth / pivot) ** ve * self.demand(good_id)

    def sell(self, good_id: str, qty: int, depth: float) -> float:
        """Sells unit by unit so saturation bites within a single transaction."""
        total = 0.0
        for _ in range(qty):
            total += self.price(good_id, depth)
            self.sat[good_id] = self.sat.get(good_id, 0.0) + 1.0
        return total


# ------------------------------------------------------------- temper / basins

class TemperField:
    """A basin's conserved temper pool.

    Invariant: total grains never changes except through explicitly logged
    inflow (weather) and outflow (spill to the next basin downwind).
    """

    def __init__(self, c: Content, basin_id: str):
        self.c = c
        self.b = c.basins[basin_id]
        self.id = basin_id
        self.cells = int(self.b["workable_cells"])
        self.gpt = c.const("temper", "grains_per_tau_cell", default=100.0)
        self.tau = [float(self.b["tau_natural"])] * self.cells
        self.spilled = 0.0   # left the basin downwind — NOT destroyed
        self.received = 0.0  # weather + inbound spill

    # -- invariants ----------------------------------------------------------

    def total_grains(self) -> float:
        return sum(self.tau) * self.gpt

    def budget(self) -> float:
        return float(self.b["budget_grains"])

    def ledger_balance(self) -> float:
        """total + spilled - received - initial. Must stay ~0 always."""
        return self.total_grains() + self.spilled - self.received - self.budget()

    # -- operations ----------------------------------------------------------

    def ladle(self, src: int, dst: int, grains: float, spill_rate: float) -> float:
        """Move temper between cells. Returns grains actually delivered.
        `spill_rate` of the moved amount leaves the basin downwind."""
        tau_min = self.c.const("temper", "tau_min", default=0.02)
        available = (self.tau[src] - tau_min) * self.gpt
        moved = max(0.0, min(grains, available))
        lost = moved * spill_rate
        delivered = moved - lost
        self.tau[src] -= moved / self.gpt
        self.tau[dst] += delivered / self.gpt
        self.spilled += lost
        return delivered

    def deposit(self, grains: float) -> None:
        """Weather inflow, spread evenly."""
        self.received += grains
        per = grains / self.gpt / self.cells
        for i in range(self.cells):
            self.tau[i] += per

    def set_cell_conserving(self, cell: int, target_tau: float) -> float:
        """Set a cell exactly, taking the difference from the rest of the basin.

        Mirrors TemperField.SetCellConserving in the C#. Backs the Even Hand charm,
        which in its first draft conjured the difference out of nothing — worth the
        Rimewick's entire conserved budget every six days.
        """
        tau_min = self.c.const("temper", "tau_min", default=0.02)
        tau_max = self.c.const("temper", "tau_max", default=8.0)
        target = max(tau_min, min(tau_max, target_tau))
        need = target - self.tau[cell]
        if abs(need) < 1e-9 or self.cells < 2:
            return 0.0

        if need > 0:
            available = sum(max(0.0, self.tau[i] - tau_min)
                            for i in range(self.cells) if i != cell)
            take = min(need, available)
            if take <= 0:
                return 0.0
            frac = take / available
            for i in range(self.cells):
                if i != cell:
                    self.tau[i] -= max(0.0, self.tau[i] - tau_min) * frac
            self.tau[cell] += take
            return take * self.gpt

        give = -need
        self.tau[cell] -= give
        per = give / (self.cells - 1)
        for i in range(self.cells):
            if i != cell:
                self.tau[i] = min(tau_max, self.tau[i] + per)
        return give * self.gpt

    def entropy_normalised(self) -> float:
        """Shannon entropy of the tau distribution, normalised to [0,1]."""
        bins = int(self.c.const("variance_score", "entropy_bins", default=12))
        lo = self.c.const("temper", "tau_min", default=0.02)
        hi = self.c.const("temper", "tau_max", default=8.0)
        counts = [0] * bins
        for t in self.tau:
            frac = (math.log(max(t, lo)) - math.log(lo)) / (math.log(hi) - math.log(lo))
            idx = min(bins - 1, max(0, int(frac * bins)))
            counts[idx] += 1
        n = sum(counts)
        if n == 0:
            return 0.0
        h = 0.0
        for ct in counts:
            if ct:
                p = ct / n
                h -= p * math.log(p)

        return h / math.log(bins)

    def native_band_fit(self) -> float:
        """Fraction of this basin's native species whose band is satisfied by at
        least one cell. This is the ecological half of the Variance score."""
        natives = self.c.species_in_basin(self.id)
        if not natives:
            return 1.0  # the Kiln has no natives; it cannot fail this term
        margin = self.c.const("temper", "band_margin_fraction", default=0.15)
        ok = 0
        for s in natives:
            lo, hi = s["band"]
            if any(band_factor(t, lo, hi, margin) > 0.5 for t in self.tau):
                ok += 1
        return ok / len(natives)


def variance_score(fields) -> float:
    """The endgame measure. High when the valley is richly different from
    itself IN THE WAYS ITS LIFE NEEDS. A flat valley scores near zero."""
    if not fields:
        return 0.0
    c = fields[0].c
    we = c.const("variance_score", "entropy_weight", default=0.55)
    wf = c.const("variance_score", "fit_weight", default=0.45)
    total = sum(we * f.entropy_normalised() + wf * f.native_band_fit() for f in fields)
    return total * 100.0 / len(fields)


# ------------------------------------------------------------ depth reachability

def max_achievable_depth(c: Content, good_id: str, _seen=None) -> float:
    """Deepest a good can be made, following the recipe graph back to roots.

    Used to prove every Depth gate in the game is actually satisfiable — the
    check that catches 'this required item cannot be made' softlocks.
    """
    _seen = _seen or set()
    if good_id in _seen:
        return 0.0
    _seen = _seen | {good_id}

    if good_id in c.good_source_species:
        return CropModel(c, c.good_source_species[good_id]["id"]).max_achievable_depth()

    g = c.goods[good_id]
    if g.get("category") in ("gathered", "byproduct"):
        return c.const("gathered", "default_depth", default=3.0)

    rec = c.good_source_recipe.get(good_id)
    if rec is None:
        return 0.0

    depths = [max_achievable_depth(c, i["good"], _seen) for i in rec["inputs"]]
    if not depths:
        return 0.0
    mode = rec["output_depth"]
    cap = float(rec["output_depth_max"])

    if mode == "min":
        out = min(depths)
    elif mode == "bonus":
        out = sum(depths) / len(depths) + float(rec.get("output_depth_bonus", 0.0))
    elif mode == "curve":
        out = sum(depths) / len(depths) + float(c.firing.get("curve_max_depth_gain", 3.0))
    else:  # mean, weighted
        out = sum(depths) / len(depths)
    return min(cap, out)


def gate_satisfiable(c: Content, recipe_id: str):
    """(ok, worst_input, worst_depth, required) for a recipe's min_input_depth."""
    rec = c.recipes[recipe_id]
    need = float(rec.get("min_input_depth", 0.0))
    worst_good, worst = None, math.inf
    for i in rec["inputs"]:
        d = max_achievable_depth(c, i["good"])
        if d < worst:
            worst, worst_good = d, i["good"]
    return (worst >= need - 1e-9), worst_good, worst, need


def load_model() -> Content:
    return load()
