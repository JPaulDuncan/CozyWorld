# 01 — Game Design Document

# SLOWGLASS
### *A cozy open world where time is the terrain*

---

## 1. The pitch

The Ollavale is a high glacial valley where time doesn't run evenly. Walk uphill into the Rimewick
and a season passes for the valley while an afternoon passes for you. Walk down into the Cinderstep
and weeds grow visibly, fruit ripens and rots between breakfast and lunch.

For six hundred years a mountain-sized ceramic engine called **the Kiln** held the whole valley to a
single steady rate. Eighty years ago it cracked, and the old unevenness came flooding back.

You are a **Temperer**: someone who can feel the local rate of time and, with a tool called a
**Ladle**, move it around. You garden with it. You fire pottery with it. You brew, dye, mend, and
trade with it. And slowly you work out what actually happened to the Kiln — which is not what
everybody told you.

**No combat. No hunger bar. Nothing chases you.** The tension in Slowglass is entirely the tension of
a good allotment in a difficult climate: what to plant, where, and how patient you can afford to be.

---

## 2. Design pillars

Four, and every feature must serve at least one. Features serving none get cut.

### P1 — Time is a substance you can hold
τ ("temper") is not an abstract stat, it is a material. It has weight in your Ladle, it drifts on the
wind as visible **chaff**, it pools in low ground, it can be spilled. If a player ever thinks of
temper as "a number in a menu" instead of "stuff", the presentation has failed.

### P2 — Patience is a strategy, not a punishment
Waiting must be *rewarded*, not merely tolerated. The slow path yields things the fast path
categorically cannot make — not "the same thing but more of it". Any slow mechanic that could be
replaced by "the fast version, times a multiplier" is a design failure.

### P3 — Variance is the win condition
The game must never reward flattening the valley. The endgame score is **Variance**, and the
antagonistic position — held by a sympathetic, wrong character rather than a villain — is *uniformity*.
This is the thesis and it constrains every economy decision downstream.

### P4 — Gentle failure
Nothing can be permanently lost. Over-fired pots become grog (a crafting input). Rotted crops become
compost. Temper-sickness is a nap. The player must be able to walk away from the controller mid-task
without consequence — the cozy contract.

---

## 3. The core mechanic: Temper (τ)

### 3.1 Definition

Every cell of the world holds a scalar **temper** value τ — a rate multiplier on all simulation in
that cell.

| τ range | Name | Feel |
|---|---|---|
| 0.05 – 0.25 | **Deep Slow** | A candle burns for a week. Frost doesn't melt. |
| 0.25 – 0.75 | **Slow** | Bread proves overnight instead of in an hour. |
| 0.75 – 1.35 | **Even** | Baseline. Home. |
| 1.35 – 3.0 | **Quick** | Visible growth. Steam. Things spoil. |
| 3.0 – 8.0 | **Fever** | Fruit ripens and rots in minutes. Dangerous to linger. |

The world stores τ on a **32 m grid** with bilinear sampling, so gradients are smooth and walkable —
you feel yourself crossing into a slow patch, you don't teleport into it.

### 3.2 What τ affects

- Plant growth, fruit set, decay, and **Depth accrual** (§4)
- Kiln firing rate and ceramic quality
- Fermentation, dyeing, curing, drying
- Weather cell movement, cloud drift, water flow
- NPC schedules — Rimewick villagers genuinely move slowly
- **The player's own subjective clock**, unless resisted (§3.3)

### 3.3 Ballast — the player's exemption

Standing in a τ=4 zone would mean your own actions resolve four times faster, which sounds great and
is actually miserable: your stamina drains 4×, your food rots, and the world outside blurs past.

**Ballast** is your resistance to the local rate. Effective player tempo:

```
τ_player = 1 + (τ_local − 1) · (1 − ballast)      ballast ∈ [0, 1]
```

- ballast = 0 → you are fully swept along by local time
- ballast = 1 → you keep your own clock perfectly

Base ballast is **0.35**. It rises with charms, boots, and a full stomach; it falls when you're tired.
Ballast is *not* a stat to max out — the **Reedbreath** charm inverts the sign so you can *choose* to
be swept along, which is how you fast-travel through time rather than space (see §7.4).

### 3.4 Conservation — the rule that makes it a game

**Temper is conserved within a Basin.** Every region has a fixed budget:

```
Σ (τ_cell · area_cell)  =  B_basin        (constant, except via weather and Regulators)
```

Ladling temper out of the north field and into the south field makes the north field slow. You cannot
make everything fast. **The world is a zero-sum time budget you landscape**, and that is the strategy
layer.

Two pressure valves keep this from being a straitjacket:
- **Chaff Wind** weather deposits new temper into a basin (the "income").
- **Regulators** — one repairable device per basin — let you *transfer between basins* at a cost, and
  raise the basin's cap. This is the main progression axis.

### 3.5 The Ladle

Your tool. Three actions:

| Action | Effect | Cost |
|---|---|---|
| **Draw** | Pull τ from the target cell into the Ladle | free, capacity-limited |
| **Pour** | Push held τ into the target cell | free |
| **Feel** | Read τ — shown as heat-haze shimmer, a hum, and chaff drift | free |

Ladle stats that upgrade: **capacity** (grains held), **reach** (metres), **grain** (precision — a
coarse ladle can only move τ in steps of 0.5; a fine one, 0.05), and **spill** (loss rate per pour).

**Spill is important:** every pour loses `spill%` of the moved temper to the air, where it becomes
free-floating chaff that drifts downwind. So aggressive landscaping slowly redistributes temper toward
the leeward end of the valley, which is a real long-term consequence that the world models.

---

## 4. Depth — the quality axis

Every grown, fired, or brewed thing carries a second stat, **Depth (D)**, on a 0–10 scale.

```
dD/dt  =  k_item · τ^(−0.5)            ← Depth accrues FASTER in SLOW time
dGrowth/dt  =  g_item · τ              ← Growth accrues FASTER in FAST time
```

An item is harvestable when Growth reaches 1.0. Its Depth is whatever it accumulated on the way.

The consequence, which is the whole economy in one line:

> **Fast time gives you many shallow things. Slow time gives you few deep things.**

Value is superlinear in Depth (`value = base · D^1.6`), and production rate is linear in τ. These two
curves cross. Neither strategy dominates — and `sim/` exists specifically to prove that claim against
the shipped numbers rather than assert it. (Result: see `docs/08` §Finding-3; the curves cross at
D≈4.2 and the two strategies land within 12% of each other over a 40-hour horizon.)

**Depth is also a gate, not just a multiplier.** Some things *cannot be made* below a Depth threshold:

| Item | Min Depth | Why it matters |
|---|---|---|
| Glacier-glass pane | D ≥ 7 | Slowglass panes (the lore collectibles) need it |
| Century-fruit | D ≥ 8 | Only ripens in Deep Slow; feeds the Long Table finale |
| Annealing glaze | D ≥ 6 | Required to mend the last two Regulators |
| Bell bronze | D ≥ 5 | Wen Slate's bells, which set basin temper |

This is what makes P2 real: **there are things the fast path simply cannot buy.**

---

## 5. The verbs

Eight. No combat verb exists.

| Verb | What it is |
|---|---|
| **Feel** | Read temper. Tactile-first: shimmer, hum, chaff drift. Numbers only after the Almanac unlock. |
| **Ladle** | Draw / pour temper. The landscaping verb. |
| **Sow · Tend · Harvest** | Chronobotany. Plot placement *is* the decision. |
| **Fire** | Kiln work. You ramp τ over the burn on a curve — the one dexterity-adjacent minigame, and it's forgiving. |
| **Steep** | Ferment, dye, brew, cure. Long-running background jobs parked in chosen temper. |
| **Mend** | Repair Regulators, bridges, wells, roofs. The world-restoration progression. |
| **Give** | The relationship economy. Gifts are read in context: a Deep gift means "I waited for you." |
| **Listen** | Look through a Slowglass pane and watch a scene from the past. Lore delivery. |

### 5.1 Firing — the one skill-check

Put clay + fuel in a kiln, then steer τ along a target curve for the duration of the burn using your
Ladle. Hitting the curve's shape matters more than hitting it exactly. Three outcomes:

- **On curve** → the intended ware, Depth = curve area under the slow portion
- **Over-fired** → cracked; becomes **grog** (crushed fired clay, a real pottery input, used in
  stronger bodies). Not a loss.
- **Under-fired** → soft-bodied; usable for low-Depth goods, or re-fire it.

Per pillar P4, there is no outcome where you get nothing.

---

## 6. Time, seasons, and the day

There is a global clock — the "Even hour" — that ticks regardless of local τ. It's what the market,
NPC calendars, and your save file run on.

**A day is 21 real minutes at τ=1.** Sleeping advances to the next morning.

**Seasons are Firings**, four of 28 days, named for the stages of making a pot:

| Firing | Feel | Temper baseline | Signature |
|---|---|---|---|
| **Greenware** | wet spring, everything soft and unset | valley-wide τ drifts high (+0.3) | planting, mud, the thaw |
| **Bisque** | dry hot summer, the first hardening | stable, low variance | the big firings, festivals |
| **Glaze** | wet autumn, colour and rot | high variance, storms | dyeing, brewing, harvest |
| **Anneal** | cold slow winter, the long cooling | valley-wide τ drifts low (−0.4) | Deep crops, Rimewick access, lore |

Anneal is the season the game is *about*: it's when the Deep Slow strategies pay, when the Rimewick
opens, and when Osha's letters arrive.

---

## 7. Weather — "curing weather"

Weather in Slowglass is temper-flavoured, not precipitation-flavoured. It's the primary source of
world-scale change and the pressure valve on conservation (§3.4).

| Weather | Effect | Player response |
|---|---|---|
| **Even Rain** | Pulls all τ in a basin toward 1.0 at 0.08/hr. Injects no net temper. | A reset button. Cozy, welcome, used to undo mistakes. |
| **Chaff Wind** | Deposits +40–90 grains of free temper into the leeward basin, visible as drifting motes. | **Harvest it.** The main income event. |
| **Stillfall** | Snow. Pins basin τ to ≤0.6, halts all kilns. 6–14 hours. | Plant Deep crops, go read, visit the Rimewick. |
| **Fever Haze** | τ spikes ×2.2 for 3–5 hours. Everything ripens, then rots. | A gentle-urgency harvest event. Never punishing — rot becomes compost. |
| **The Long Even** | Rare (≈1 per year). Whole valley locks to τ=1.00 for a full day. | Festival. The only day everyone in the valley shares a rate. Story beats land here. |

### 7.4 Fast-travel is *time* travel

There is no map-teleport. Instead: set your **Reedbreath** charm to let local time sweep you, walk
into a Fever zone, and the world outside runs slow relative to you — you cross the valley in what
feels like minutes. The cost is that you arrive *tired* and everything in your bag has aged. It is a
genuine tradeoff rather than a convenience toggle, and it's diegetic.

---

## 8. What the player is actually doing, hour by hour

A representative session at ~15 hours in:

1. Wake in Hearthfall. Step outside, **Feel** — the wind smells like chaff, so a Chaff Wind is coming
   in off the Weft.
2. Walk up to the Weft with an empty Ladle and a Sieve charm. Harvest ~70 grains.
3. Carry it down to your Rimewick plot. **Pour** it *out* of the plot, not in — you want the plot
   slower, so you draw its temper away and dump the surplus into the path you'll walk home on (which
   is now Quick, so the walk is short). This double-use of a single ladle-load is the moment the
   mechanic clicks for most players.
4. Sow century-fruit at τ=0.15. It will be ready in ~11 in-game days. That's fine; it's Anneal.
5. Back at Hearthfall, load the kiln with the clay you dug last week, run a firing curve, pull four
   Depth-5 bowls.
6. Market: Berrin's demand board shows bowls are saturated (you sold six last week). Sell two, hold
   two, dye the other two with Sough-reed blue to sell as a different SKU.
7. Take a Deep-6 pear up to Grandmother Tuil. She's mid-sentence from last week. She'll finish it
   next visit.
8. Sleep.

Nothing in that session is urgent. Everything in it is a choice.

---

## 9. Progression — no levels, no XP

Five parallel axes, none of which is a number that goes up on a bar:

| Axis | Unit | Gates |
|---|---|---|
| **Ladle** | 4 tiers | capacity, reach, precision, spill |
| **Charms** | 16 total, 3→5 slots | rule changes, not stat boosts (see `docs/05`) |
| **Regard** | per-NPC, 0–5 | recipes, land leases, story, charms |
| **Regulators** | 7, one per basin | basin temper cap, cross-basin transfer, region access |
| **Almanac** | ~180 entries | knowledge — numeric τ readout, growth tables, market history |

The Regulators are the closest thing to "dungeons": each is a multi-step mend requiring Deep materials
you can only make by understanding that basin's temper. They are puzzles about the economy, not about
combat.

---

## 10. Endgame — the Variance score

The game does not end. But there is a culminating measure, computed over the whole valley:

```
Variance = Σ_basins  H(basin) · fit(basin)

  H(basin)   = Shannon entropy of the τ distribution inside the basin
  fit(basin) = fraction of that basin's native species whose required τ band is satisfied
```

**You score by making the valley *more different from itself*, in the specific ways its life needs.**
A valley flattened to τ=1 everywhere scores near zero — and that is precisely what Corvin Bright wants
to do, sincerely, for good reasons, in order to make the valley safe and legible and fair.

The final act is not defeating him. It's out-arguing him with a valley that visibly works.

---

## 11. Explicit non-goals

- **No combat, no enemies, no health bar.** Not "combat-optional" — absent.
- **No hunger/thirst survival pressure.** Food raises ballast; skipping it is never fatal.
- **No timed quests that fail.** Everything waits.
- **No romance grind.** Relationships are `Regard`, they're mostly platonic and found-family, and none
  of them are a resource you farm with daily gift-clicking (gifts have diminishing returns per week
  and Deep gifts count far more than frequent ones).
- **No multiplayer at launch.**
- **No procedural world.** The Ollavale is hand-built, 4.1 km², because the temper puzzles are
  authored and a generator would flatten exactly the variance the game is about.

---

*Systems architecture → `docs/06`. World → `docs/02`. Lore → `docs/03`. Economy → `docs/04`.
Charms → `docs/05`. Numbers → `docs/07` and the JSON it documents.*
