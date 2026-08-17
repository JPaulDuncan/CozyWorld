# 04 — Economy

*Every formula here is implemented once in `Slowglass.Core` and mirrored in `sim/slowglass/model.py`,
both reading the same JSON. If a number appears in this document that is not in the JSON, this
document is wrong.*

---

## 1. Three currencies, deliberately non-convertible

| Currency | Symbol | What it is | Convertible? |
|---|---|---|---|
| **Kiln-marks** | ⌾ | Fired clay coins, guild-stamped. The soft currency. | ⌾ → goods, yes. Goods → ⌾, yes. |
| **Chaff** | grains | Raw temper. Harvested from wind, drawn from land. | **⌾ ⇄ chaff is deliberately blocked** at any decent rate |
| **Regard** | 0–5 per NPC | Standing. Gates recipes, land, story. | Never. Not purchasable. |

### Why chaff is not for sale

If you could buy temper with money, the whole game collapses into "earn ⌾ → buy fast time → earn more
⌾", an unbounded compounding loop. So:

- The **Chaffherd** will buy your chaff at **0.4 ⌾/grain** and sell it at **6.0 ⌾/grain** — a 15×
  spread that makes market temper a desperation purchase, never a strategy.
- No other NPC trades chaff at all.
- Chaff carry is hard-capped by Ladle tier (60 / 140 / 300 / 550 grains).

This is the single most important anti-exploit decision in the economy and it is why the design holds.

---

## 2. The growth model

Two quantities accrue on every growing, fermenting, or curing thing:

```
  GROWTH   dG/dt  =  (τ / T_g) · band_g(τ)              harvest when G ≥ 1
  DEPTH    dD/dt  =  r_g · τ^(−0.5) · band_g(τ)         clamped to [0, Dmax_g]
```

- `T_g` — base hours to maturity at τ = 1
- `r_g` — depth accrual rate
- `band_g(τ)` — the **habitat band**, see §2.1
- exponent **−0.5** on Depth is the global constant `depth_tau_exponent`

### 2.1 Habitat bands — the decisive constraint

Every species has a temper band `[lo, hi]` outside which it does not meaningfully grow:

```
band(τ) = 1                                  for lo ≤ τ ≤ hi
        = smoothstep from 1 → 0 over a margin m outside the band
        = 0                                  beyond the margin
```

Century-fruit's band is `[0.05, 0.22]`. There is no amount of cleverness that grows it quickly,
because outside 0.22 it does not grow *at all*. Ashweed's band is `[1.8, 5.0]` — it cannot be grown
in Hearthfall.

**Bands are why the world map matters.** They are also exactly the quantity the endgame Variance score
measures (`docs/01` §10), so the ecology and the scoring are the same system seen twice.

### 2.2 The interior optimum — why there is no dominant τ

Solve for revenue rate as a function of τ, inside the band.

Time to maturity: `t★ = T/τ`.
Depth at maturity: `D★ = min(Dmax, r · τ^(−0.5) · T/τ) = min(Dmax, rT · τ^(−1.5))`.
Value: `value = base · (D/5)^1.6 · demand`.
Revenue rate: `R(τ) = value / t★`.

**Uncapped regime** (τ high enough that D < Dmax):

```
R ∝ (τ^(−1.5))^1.6 · τ  =  τ^(−2.4) · τ  =  τ^(−1.4)      → slower is better
```

**Capped regime** (τ low enough that D = Dmax):

```
R ∝ Dmax^1.6 · τ                                          → faster is better
```

The two regimes meet at

```
  τ_cap = (rT / Dmax)^(2/3)
```

and **`τ_cap` is the revenue-optimal temper for that crop.** Below it you're wasting time on Depth you
can't bank; above it you're wasting Depth for speed.

Three consequences that make this good design rather than just tidy algebra:

1. **Every crop has a different sweet spot,** because `τ_cap` depends on `r`, `T`, and `Dmax`. The
   skill is knowing them.
2. **You cannot put every crop at its sweet spot,** because temper is conserved (§3). Allocation across
   a scarce budget is the actual strategy layer.
3. **The necessary crop is rarely the profitable crop.** Note carefully what the algebra does *not*
   say: within a single crop, `τ_cap` is where Depth hits its cap, so the revenue optimum and the
   maximum-Depth point coincide. There is no within-crop tension between profit and quality.
   (I initially claimed there was; the algebra says otherwise. See `docs/08` Finding-1.)

   The tension is at the **portfolio** level, and it is sharper for it. Century-fruit at its own
   optimum earns roughly a third of what table-peas earn per plot-hour — it is simply a bad crop by
   revenue. But it is the only source of the D≥8 material the finale needs, and every hour it occupies
   a Rimewick plot is an hour that plot is doing nothing else. **You grow it because you need it, not
   because it pays**, and it competes for the same conserved temper as everything that does pay.

4. **Commitment cost.** A slow plot is *occupied* for a long time. A 900-hour century-fruit at τ=0.16
   locks that plot for ~234 in-game days. When a standing order arrives on Berrin's board, your deep
   plots cannot answer it. Slow play buys Depth with **flexibility**, and that cost never appears in
   the ⌾/hour figure — which is exactly why the ⌾/hour figure is not the whole game.

> The sim reports actual per-crop `τ_cap` values and confirms no single crop dominates a portfolio.
> See `docs/08` Finding-3 and `sim/reports/`.

---

## 3. Conservation — the budget you're allocating

Per `docs/01` §3.4, each basin conserves temper:

```
  Σ_cells ( τ_cell · area_cell )  =  B_basin
```

So the player's real optimisation problem is:

> Given basin budget **B** spread over **N** cells, and a set of crops each with a habitat band and a
> revenue optimum, choose an allocation of τ across cells and an assignment of crops to cells that
> maximises... whatever you actually want this season.

It is a constrained portfolio problem with integer assignment, which is to say it is a **puzzle**, and
it is different every season because bands shift with the Firing and the market shifts with demand.

**Income against the budget:** Chaff Wind deposits 40–90 grains into the leeward basin, roughly every
2.5 days. Mended Regulators raise `B_basin` permanently. Spill (§3.5 of the GDD) leaks temper
downwind, so the valley has a slow circulatory flow rather than a static allocation.

---

## 4. The market

### 4.1 Price

```
  price(g, D)  =  base_g · (D / 5)^1.6 · demand_g · quality_bonus
```

Normalised so a Depth-5 item sells for exactly `base_g`. Depth 10 is `(2)^1.6 ≈ 3.03×`. Depth 1 is
`(0.2)^1.6 ≈ 0.076×` — shallow goods are nearly worthless, which is correct: nobody wants a pear that
grew in four hours.

### 4.2 Demand decay — the anti-grind mechanism

Each good carries a **saturation** value:

```
  on sale of n units:   sat_g += n
  continuously:         sat_g(t+Δ) = sat_g(t) · 2^(−Δ / halflife_g)
  demand_g = clamp( 1 / (1 + sat_g / K_g),  floor_g,  1.0 )
```

`K_g` is the saturation constant (units before price halves) and `halflife_g` is typically 3–6 days.
`floor_g` is 0.22–0.35, so a saturated market still pays something — you are never punished for
harvesting, only for monoliths.

**What this kills:** the classic cozy-game degenerate loop of finding the single most profitable crop
and planting nothing else forever. Sell twelve ash-pears in a week and the thirteenth is worth 31% of
the first.

**What this rewards:** portfolio breadth, and *processing* — a pear and a pear-brandy are different
goods with independent saturation, so value-adding is a real dodge around your own saturation. That's
the intended, discoverable, satisfying answer.

### 4.3 Standing orders

Berrin's board carries 3–5 **standing orders** at any time: "18 Depth-4+ bowls by the end of Glaze,
paying 1.35×." These are the closest thing to quests. They never fail — they expire, and expiry costs
nothing but the opportunity.

---

## 5. Sinks — where ⌾ and grains actually go

An economy without sinks inflates. Slowglass has six, sized so that a competent player is comfortable
but never idle-rich:

| Sink | Currency | Scale |
|---|---|---|
| **Regulator mends** (×7) | grains + goods | 400 → 3,800 grains each. The dominant chaff sink by an order of magnitude. |
| **Kiln fuel** | ⌾ | 4–30 ⌾ per firing depending on ware. Constant drip. |
| **Tool wear** | ⌾ | Ladles lose precision with use; re-lapping costs 45–200 ⌾ |
| **Land leases** | ⌾ | Each new plot outside Hearthfall: 150–900 ⌾, one-off |
| **The Long Table** | goods | Cooking for the community. Pure sink, pays Regard only. |
| **Shipping** | ⌾ | Selling from a basin without a market costs 8–18% |

**Designed pressure curve:** by mid-game a player has more ⌾ than uses and *far* less chaff than uses.
That's intentional — money stops being the interesting constraint around hour 20, and **time itself
becomes the scarce resource**, which is thematically exactly right.

---

## 6. Regard

Per-NPC, 0–5. Rises from:

| Action | Regard |
|---|---|
| Gift, Depth ≥ 6, that NPC's liked category | +0.30 |
| Gift, shallow or disliked | +0.02 to −0.10 |
| Cooking their dish at the Long Table | +0.25 |
| Completing a request | +0.4 to +1.0 |
| Mending something in their basin | +0.5 |

**Diminishing returns:** gift Regard for a given NPC is capped at **+0.6 per week**. You cannot
daily-click your way to a relationship. A single Depth-9 gift you spent a season growing counts more
than fourteen cheap ones, which is the relationship system agreeing with the rest of the game.

---

## 7. Known failure modes, and what stops them

Written before the adversarial pass so the pass can check my homework.

| Exploit | Stopped by |
|---|---|
| "Farm one high-value crop forever" | Demand saturation (§4.2) |
| "Buy time with money" | 15× chaff spread + carry cap (§1) |
| "Make everything fast, print goods" | Conservation (§3) |
| "Stockpile in a fast basin and dump" | Storage decay in Cinderstep; goods lose Depth |
| "Sit at τ=0.05 forever, sell only Depth-10" | Habitat bands (§2.1) — almost nothing grows there; and `τ_cap` says it's rate-negative |
| "Rush the whole game at high τ" | You age. Pell notices. Osha gives you worse questions (`docs/03` §5) |
| "Ignore temper entirely, just farm at τ=1" | Bands: 19 of 31 species can't grow at τ=1. You'd have a third of the content. |
| "Infinite chaff from ladle spill loops" | Spill is a *loss*, not a duplication. Conservation is enforced at the field level, not per-transaction. |

Findings from the actual adversarial pass — including the ones I *didn't* anticipate here — are in
`docs/08-ADVERSARIAL-REVIEW.md`.
