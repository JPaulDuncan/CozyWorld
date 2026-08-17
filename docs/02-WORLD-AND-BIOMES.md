# 02 — The Ollavale: World & Basins

**Total playable area:** ~4.1 km² horizontal, ~1,400 m of vertical relief.
**Structure:** one contiguous open valley, no loading screens, streamed in 128 m tiles.
**Traversal:** walking, a coracle in the Sough, a cable-hoist between three fixed points, and
time-dilated travel (§7.4 of the GDD). No mounts. No teleport.

> **Unit note.** Temper is measured in **grains**, where `1 grain = 0.01 τ·cell`. A cell is one
> 32 m tile of the temper grid. So a cell sitting at τ = 1.00 holds 100 grains, and a Tier-1 Ladle
> (60 grains) can shift a single cell by 0.6 τ — enough to move a crop into or out of a habitat band,
> which is the scale the whole game is tuned around. A basin's **budget B** is the conserved sum over
> its *workable* cells; unworkable scenery terrain is a fixed background field and is not part of the
> conserved pool.

The valley runs roughly north (high, cold, slow) to south (low, warm, quick). Temper genuinely
correlates with altitude and geology, so the map reads as a real place rather than an arbitrary
patchwork — cold dense air pools in the high cirques and holds slow time like it holds frost.

```
                    ▲ N (high, slow)
        ┌───────────────────────────────┐
        │        THE KILN (7)           │   1,900 m — the shattered engine
        │      ╲    τ 0.02 ↔ 6.0   ╱    │
        ├──────╲───────────────╱────────┤
        │  RIMEWICK (2)  │   THE WEFT (6)│   1,500 m — slow shelf / windy moor
        │   τ ≈ 0.30     │   τ ≈ 1.1 ±   │
        ├────────────────┴───────────────┤
        │      HEARTHFALL (1)  τ ≈ 1.0   │   1,100 m — town, terraces
        ├─────────────┬──────────────────┤
        │ THE SOUGH(4)│   CINDERSTEP (3) │     800 m — flooded orchard / scree
        │ τ 0.6↔1.6   │     τ ≈ 3.5      │
        └──────┬──────┴──────────────────┘
               │  BELLHOLLOW (5)  τ unstable      600 m — beneath everything
               ▼ S (low, quick)
```

---

## Basin 1 — HEARTHFALL
*The terraces. Home.*

| | |
|---|---|
| **Temper** | τ 0.85 – 1.15, the most Even ground in the valley |
| **Budget B** | **3,400 grains** over 34 workable cells (avg τ 1.00) |
| **Weather** | Even Rain (common), Chaff Wind (rare — it's leeward of nothing) |
| **Guild** | The Marks — potters, market, coinage |
| **Regulator** | *The Hearthstone* — already working; the tutorial mend is cosmetic |

Corbelled stone houses with ash-glazed tile roofs, stacked on nine terraces cut into the south face.
Laundry lines everywhere, because Hearthfall is the only place where laundry dries at a predictable
rate — a small joke the world tells about itself. Smoke from domestic kilns; every house has one, and
the hearth *is* the kiln.

**The Long Table** runs the length of the third terrace: a 60-metre communal table under a slate roof.
Cooking a dish and leaving it on the Table unlocks NPC conversation and is the game's main social
system.

**Why it's here mechanically:** a stable τ≈1 baseline the player can always retreat to. If you wreck
your temper landscaping elsewhere, Hearthfall still works. Safety without a safe *room*.

**Native life:** table-pea, ash-pear, hearth-thyme, roof-lichen, the grey terrace cat (Kettle).

---

## Basin 2 — THE RIMEWICK
*The slow shelf. Where old things still are.*

| | |
|---|---|
| **Temper** | τ 0.12 – 0.45. Deep Slow. |
| **Budget B** | **1,230 grains** over 41 workable cells (avg τ 0.30) — *deliberately temper-poor* |
| **Weather** | Stillfall (dominant), Even Rain (rare, and it's a crisis here — it speeds things up) |
| **Guild** | The Wick — nobody really; three families and a very old woman |
| **Regulator** | *The Rime Governor* — mend #5, needs annealing glaze (D≥6) |

A north-facing shelf above the treeline, in permanent blue shadow for eight months. Frost that fell
sixty years ago is still there. Snow doesn't compact; it just *sits*. The lichen on the boulders is
older than Hearthfall.

The people here move slowly — genuinely, not stylistically. A Rimewick conversation takes real in-game
days. **Grandmother Tuil** is mid-sentence when you arrive and mid-sentence when you leave. Players
initially read this as a riddle mechanic; it isn't. She's just talking at 0.3×.

At the far end, in a natural bowl where τ bottoms out at **0.02**, sits **Osha Tallowmere**, the last
Kilnwright, who has been sitting there for eighty years and has aged about four. (See `docs/03`.)

**Why it's here mechanically:** the only place Depth ≥ 7 is achievable without enormous ladle work.
Everything that gates the late game routes through the Rimewick, so patience is structurally required.
It is *temper-poor* on purpose: you cannot speed it up much even if you want to, because there simply
isn't the budget.

**Native life:** century-fruit (D≥8), glacier-glass lichen, rime-moss, the slow hare (visibly moves
at 0.3× and is trivially easy to approach — a lovely small delight), snowbell.

---

## Basin 3 — CINDERSTEP
*The fever field. Everything at once, nothing for long.*

| | |
|---|---|
| **Temper** | τ 2.4 – 4.8 |
| **Budget B** | **9,100 grains** over 26 workable cells (avg τ 3.50) — temper-*rich* |
| **Weather** | Fever Haze (dominant), Chaff Wind (frequent — it's the windward slope) |
| **Guild** | The Quick — Muri Ashgate and a rotating cast of people who don't stay |
| **Regulator** | *The Damper* — mend #2, the first real one |

Black volcanic scree below a warm vent, south-facing, steaming after rain. Plants here complete a full
life cycle in an afternoon and the ground is thick with their compost. Nothing built here lasts —
timber greys and splits in a season, so structures are unglazed brick, rebuilt constantly and casually.

**Storage decay is real here.** Anything in a container in Cinderstep loses Depth over time. You cannot
warehouse your wealth in the fast basin, which closes the obvious exploit.

**Muri Ashgate** talks fast because she lives at τ≈3. She's been "twenty-six" for four years of valley
time and is very aware of it. She is not sad about it; she is having an excellent time and is a little
worried about how that will end.

**Why it's here mechanically:** volume. This is where you generate the raw throughput that funds
everything, and it's the main **source** of surplus temper to ladle elsewhere (drawing τ down here is
both profitable and, note, *makes Cinderstep less good at its own job* — a real tradeoff).

**Native life:** ashweed (3 harvests/day), quickvine, blister-melon, kettle-fly, the tenday oak
(sprouts, matures and dies in ten days, and its wood is the only fuel hot enough for glaze firings).

---

## Basin 4 — THE SOUGH
*The drowned orchard. It breathes.*

| | |
|---|---|
| **Temper** | Oscillates: τ = 1.1 + 0.5·sin(2π t / 6h). A **six-hour breath.** |
| **Budget B** | **4,180 grains** over 38 workable cells (avg τ 1.10) |
| **Weather** | Even Rain (dominant), Glaze-season storms |
| **Guild** | The Fen — boatwrights, dyers, reed-cutters |
| **Regulator** | *The Bellows* — mend #4; the one that *causes* the oscillation, and you can retune its period |

A shallow flooded basin, 1–3 m deep, where an orchard drowned when a moraine dammed the outflow. The
trees are still there, still alive, standing in water, fruiting above the surface. You travel it by
coracle between their crowns.

The whole basin inhales and exhales on a six-hour cycle. At the bottom of the breath everything slows
and the water goes glassy and you can see all the way down to the orchard floor and the old stone
walls. At the top, the surface stipples and the reeds visibly grow.

**Timing is the Sough's puzzle.** Plant on the exhale, harvest on the inhale. Once you've mended the
Bellows you can *retune the period* — shortening it to 4h for throughput, or stretching it to 18h to
get one enormous deep swing per day. This is the single most expressive tool in the game.

**Why it's here mechanically:** teaches temper as a *dynamic* rather than static field, and it's where
dyeing lives (dye uptake depends on the phase of the breath, giving a colour range no other basin can
produce).

**Native life:** sough-reed (blue dye), drowned-pear, water-thyme, breath-mussel (opens at the top of
the cycle), heron.

---

## Basin 5 — BELLHOLLOW
*Under everything. Sound sets the rate.*

| | |
|---|---|
| **Temper** | Unstable, 0.4 – 2.6, and **coupled to sound amplitude** |
| **Budget B** | **4,400 grains** over 44 workable cells, 3 vertical levels (avg τ 1.00) |
| **Weather** | None — it's underground. Instead: **resonance events** |
| **Guild** | The Founders — bell-casters |
| **Regulator** | *The Great Bell* — mend #6; not a machine, a bell |

A lava-tube complex beneath the valley floor, three connected levels, warm and dry. Bellhollow's
peculiarity: **temper here responds to sound.** Loud, low frequencies push τ up locally; silence lets
it sag. The founders discovered this centuries ago and built an entire civic technology on it — a
carillon of 200 bells whose ringing patterns hold different chambers at different rates.

Half the bells are cracked. Restoring them is a lore-and-logistics campaign: cast a bell (needs bell
bronze, D≥5), tune it, hang it, and it permanently holds its chamber at a τ you chose.

**Wen Slate**, the master founder, is deaf. She reads the bells through the floor with her feet and
her palms and is the best temper-reader in the valley precisely because she never learned to rely on
the sound. She teaches you the **Widow's Ear** charm, which is the game quietly making a point.

**Why it's here mechanically:** the only basin where you get *permanent, precise* τ placement (via
hung bells) rather than the transient ladle-work everywhere else. It is the "build your machine" basin.

**Native life:** hollow-fungus (bioluminescent, grows toward sound), cave-cricket, blind newt,
tube-nitre (a crafting salt).

---

## Basin 6 — THE WEFT
*The windy moor. Where temper comes from.*

| | |
|---|---|
| **Temper** | τ ≈ 1.1, but wildly noisy — ±0.7 gusts on a 40-second period |
| **Budget B** | **5,720 grains** over 52 workable cells (avg τ 1.10) — *and the only basin with net inflow* |
| **Weather** | Chaff Wind (dominant — this is the source) |
| **Guild** | None. The **Chaffherd** passes through. |
| **Regulator** | *The Weft Comb* — mend #3; increases Chaff Wind yield valley-wide |

High rolling moorland above Hearthfall, peat and heather and standing water, open to the western
weather. Loose temper blows across it as **chaff** — visible motes, like pollen with a shimmer, piling
into drifts against walls and in hollows.

This is the mine. You come here with an empty Ladle and go home full. Chaff drifts accumulate where
the terrain traps them, so learning the wind's shape across the moor *is* the prospecting skill.

The **Chaffherd** — no other name given — walks a permanent circuit of the Weft, following the drifts.
They sell charms, they buy raw chaff at a poor rate, and they know more than they say. They are the
only NPC who is never in the same place twice.

**Why it's here mechanically:** the income source, and a soft daily/weekly cadence that isn't a
quest-log entry. It's also the *sink* end of the spill mechanic (§3.5) — temper you waste elsewhere
eventually blows back onto the Weft, so nothing is truly lost, valley-wide.

**Native life:** heather, cotton-sedge, peat, chaff-moth (eats loose temper, and following them finds
drifts), curlew, the Weft ponies (feral, ignorable, occasionally follow you home).

---

## Basin 7 — THE KILN
*The shattered engine at the head of the valley.*

| | |
|---|---|
| **Temper** | τ 0.02 – 6.0 within a few hundred metres. Extreme, banded, structured. |
| **Budget B** | **6,000 grains** over 30 workable cells (avg τ 2.00) |
| **Weather** | All of them, simultaneously, in different bands |
| **Guild** | Nobody. It's been sealed for eighty years. |
| **Regulator** | *The Kiln itself* — mend #7, the finale, and you choose what to do with it |

A ceramic structure the size of a small mountain, built into the head-wall cirque: interlocking fired
segments, glazed in colours that don't occur anywhere else in the valley, cracked along one enormous
seam from the top down. Cold. Silent. Still faintly working.

Inside, the bands of temper are *organised* — corridors running at 0.02 next to galleries at 6.0,
separated by ceramic baffles. Traversal is the puzzle: you cross a fever gallery quickly by letting it
sweep you, then need slow time to actually *do* anything, so you ladle a working pocket into existence
and stand in it while the world screams past outside.

This is the endgame region, gated behind five mended Regulators, and it holds the answer to what Osha
actually did.

**Native life:** none. Nothing lives here. That is a plot point, not set dressing — see `docs/03` §6.

---

## Cross-basin systems

### The chaff wind map
Prevailing wind is west→east, so spilled temper migrates: Weft → Hearthfall → Cinderstep, and Rimewick
is in a wind shadow (which is *why* it's temper-poor and slow — a physical explanation, not a rule).
Over a full year the sim shows a net eastward drift of ~180 grains, which the Weft's inflow replaces.
The valley is in rough equilibrium, and the player can tip it.

### Vertical connections
- Hearthfall ↔ Bellhollow: three shaft entrances, one with a working hoist
- Rimewick ↔ Kiln: the Cirque Stair, sealed until Regulator 5
- Sough ↔ Bellhollow: a sump that only drains at the bottom of the breath — **a door that opens on a
  six-hour cycle**, and one of the game's best "oh!" moments
- Cinderstep ↔ Weft: the Scree Path, walkable but everything in your bag ages on the way

### What lives where — the fit constraint
Each species has a required τ band (`species.json`). The Variance endgame score (§10 of the GDD)
measures how many species have their band satisfied *in their native basin*. Flatten the valley to
τ=1 and 23 of the 31 species fail their band. This is the mechanical statement of the game's thesis:
**a uniform world is a dead one.**
