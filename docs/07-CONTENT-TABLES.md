# 07 — Content Tables

*Generated from the shipped JSON so it cannot drift from it. The JSON is the source
of truth; this exists because a reviewer cannot read 1,400 lines of it.*

Regenerate with `python3 tools/gen_content_tables.py`.

---

## Species (31)

`band` is the habitat window — outside it, growth is zero. `τ*` is the revenue-optimal
temper. `stage` is when the crop becomes available (0 = first hour). Exactly 8 of these
31 have a band containing τ=1.0, so flattening the valley to Even kills 23.

| species | basin | band | stage | τ* | D* | hours | yield | ⌾/h | max D |
|---|---|---|---|---|---|---|---|---|---|
| Blind newt | bellhollow | 0.35–0.90 | — | *fauna* | | | | | |
| Cave-cricket | bellhollow | 0.50–0.98 | — | *fauna* | | | | | |
| Hollow-fungus | bellhollow | 0.40–0.95 | 1 | 0.650 | 6.0 | 108 | 4 | 2.93 | 6.0 |
| Tube-nitre | bellhollow | 0.20–0.80 | 3 | 0.450 | 7.0 | 400 | 2 | 4.95 | 7.0 |
| Ashweed | cinderstep | 1.80–5.00 | 0 | 3.000 | 3.0 | 1 | 10 | 2.21 | 3.0 |
| Blister-melon | cinderstep | 2.20–4.50 | 1 | 3.200 | 4.0 | 3 | 5 | 4.11 | 4.0 |
| Emberkin | cinderstep | 3.00–6.50 | 2 | 4.500 | 3.0 | 1 | 8 | 9.54 | 3.0 |
| Kettle-fly | cinderstep | 1.60–4.00 | — | *fauna* | | | | | |
| Quickvine | cinderstep | 2.00–5.50 | 1 | 3.400 | 3.5 | 1 | 9 | 4.50 | 3.5 |
| Tenday oak | cinderstep | 2.80–6.00 | 2 | 4.000 | 6.0 | 12 | 16 | 8.57 | 6.0 |
| Ash-pear | hearthfall | 0.50–1.50 | 1 | 0.850 | 8.0 | 71 | 2 | 3.85 | 8.0 |
| Hearth-thyme | hearthfall | 0.70–1.80 | 0 | 1.100 | 5.0 | 13 | 2 | 2.83 | 5.0 |
| Roof-lichen | hearthfall | 0.40–1.20 | 2 | 0.700 | 7.0 | 286 | 5 | 5.25 | 7.0 |
| Table-pea | hearthfall | 0.60–1.60 | 0 | 0.900 | 6.0 | 9 | 3 | 2.26 | 6.0 |
| Century-fruit | rimewick | 0.05–0.22 | 3 | 0.160 | 10.0 | 1250 | 1 | 2.35 | 10.0 |
| Deepwort | rimewick | 0.08–0.35 | 2 | 0.200 | 8.0 | 1000 | 1 | 2.00 | 8.0 |
| Glacier-glass lichen | rimewick | 0.06–0.30 | 3 | 0.140 | 9.0 | 1571 | 1 | 2.05 | 9.0 |
| Rime-moss | rimewick | 0.10–0.45 | 1 | 0.250 | 7.0 | 520 | 4 | 1.50 | 7.0 |
| Slow hare | rimewick | 0.15–0.50 | — | *fauna* | | | | | |
| Snowbell | rimewick | 0.12–0.40 | 1 | 0.280 | 6.0 | 393 | 1 | 1.68 | 6.0 |
| Breath-mussel | sough | 1.20–2.20 | — | *fauna* | | | | | |
| Drowned-pear | sough | 1.05–1.75 | 3 | 1.300 | 7.0 | 85 | 4 | 13.04 | 7.0 |
| Fen-iris | sough | 1.10–2.00 | 2 | 1.499 | 6.0 | 24 | 3 | 10.20 | 6.0 |
| Heron | sough | 1.15–2.40 | — | *fauna* | | | | | |
| Sough-reed | sough | 1.10–1.90 | 1 | 1.400 | 5.0 | 17 | 7 | 5.72 | 5.0 |
| Water-thyme | sough | 0.70–1.50 | 1 | 1.000 | 5.0 | 20 | 3 | 4.05 | 5.0 |
| Chaff-moth | weft | 1.05–2.60 | — | *fauna* | | | | | |
| Cotton-sedge | weft | 0.60–1.90 | 1 | 1.198 | 5.0 | 33 | 4 | 4.91 | 5.0 |
| Curlew | weft | 0.50–2.00 | — | *fauna* | | | | | |
| Heather | weft | 0.55–1.70 | 0 | 1.000 | 6.0 | 90 | 5 | 2.31 | 6.0 |
| Weft pony | weft | 1.02–1.80 | — | *fauna* | | | | | |

## Basins (7)

Budget is the conserved temper pool: `cells × τ_natural × 100` grains.

| basin | cells | τ natural | budget (grains) | τ range | market | decay | regulator |
|---|---|---|---|---|---|---|---|
| Hearthfall | 34 | 1.00 | 3,400 | 0.85–1.15 | yes | no | hearthstone |
| The Rimewick | 41 | 0.30 | 1,230 | 0.12–0.45 | no | no | rime_governor |
| The Cinderstep | 26 | 3.50 | 9,100 | 2.40–4.80 | no | yes | damper |
| The Sough | 38 | 1.10 | 4,180 | 0.60–1.60 | no | no | bellows |
| Bellhollow | 44 | 1.00 | 4,400 | 0.40–2.60 | no | no | great_bell |
| The Weft | 52 | 1.10 | 5,720 | 0.40–1.80 | no | no | weft_comb |
| The Kiln | 30 | 2.00 | 6,000 | 0.02–6.00 | no | yes | the_kiln |

## Recipes with Depth gates

Every one of these is asserted satisfiable by `sim/tests.py` — two were not,
and one of them (bell bronze) gated two Regulators.

| recipe | verb | hours | needs input D≥ | output | max achievable D |
|---|---|---|---|---|---|
| annealing_glaze | fire | 110 | 5.0 | annealing_glaze ×1 | 10.0 |
| bell_bronze | fire | 60 | 3.0 | bell_bronze ×1 | 8.0 |
| century_preserve | cook | 40 | 6.0 | century_preserve ×3 | 8.0 |
| deepwort_tincture | steep | 160 | 5.0 | deepwort_tincture ×2 | 9.0 |
| glazed_bowl | fire | 10 | 2.0 | glazed_bowl ×1 | 5.5 |
| heather_ale | steep | 72 | 2.0 | heather_ale ×3 | 7.2 |
| lichen_dye | steep | 96 | 3.0 | lichen_dye ×1 | 8.0 |
| pear_brandy | steep | 48 | 2.0 | pear_brandy ×2 | 9.0 |
| sedge_cloth | craft | 26 | 1.0 | sedge_cloth ×2 | 5.0 |
| slowglass_pane | fire | 180 | 7.0 | slowglass_pane ×1 | 10.0 |
| sough_glass | fire | 22 | 1.0 | sough_glass ×2 | 7.0 |

## Regulators (7) — the progression spine

| # | name | basin | grains | materials | reward |
|---|---|---|---|---|---|
| 1 | The Hearthstone | hearthfall | 0 | — | teaches, budget_delta |
| 2 | The Damper | cinderstep | 400 | 6× firebrick (D≥3) | caps_runaway_fever, budget_delta, charm_slot |
| 3 | The Weft Comb | weft | 900 | 1× bell_bronze (D≥5) | chaff_wind_yield_multiplier, budget_delta |
| 4 | The Bellows | sough | 1,400 | 6× sough_glass (D≥4) | unlock_charm, retune_oscillation, budget_delta |
| 5 | The Rime Governor | rimewick | 2,200 | 2× annealing_glaze (D≥6) | unlocks_region, budget_delta |
| 6 | The Great Bell | bellhollow | 2,900 | 3× bell_bronze (D≥7) | permanent_chamber_tau, budget_delta, charm_slot |
| 7 | The Kiln | kiln | 3,800 | 1× slowglass_pane (D≥7), 4× annealing_glaze (D≥6) | ending |

## Charms (16) — a charm changes a rule, never a number

There is no `+15% yield` charm in this table and there must never be one.

| charm | tier | effect | cost of wearing it |
|---|---|---|---|
| Ashheart | 1 | `freeze_carried_processes` | blocks_wanted_processes |
| Ballast Bead | 1 | `set_ballast` | — |
| Chaff Sieve | 1 | `passive_chaff_collection` | ladle_min_fill |
| Widow's Ear | 1 | `audio_temper_field` | music_duck |
| Kilnskin | 2 | `no_firing_failure` | depth_cap |
| The Long Wick | 2 | `simulate_plot_while_asleep` | redesignate_cost_days |
| The Patient Thumb | 2 | `perennial_harvest_above_depth` | no_effect_below_threshold |
| Reedbreath | 2 | `invert_ballast_on_hold` | fatigue_per_subjective_hour, carried_goods_age |
| Split Lantern | 2 | `dual_ladle_charge` | — |
| Beggar's Tally | 3 | `reveal_market_internals` | — |
| The Distributor's Mark | 3 | `remote_basin_target` | — |
| The Even Hand | 3 | `set_cell_exact_conserving` | uses_per_day |
| Grog Tooth | 3 | `grog_upgrade` | — |
| Hollowbell | 3 | `area_temper_redistribute` | loud, bellhollow_feedback |
| Slowglass Lens | 3 | `view_past` | — |
| The Sundering Coat | 3 | `show_subjective_clock` | — |

## Ladles — precision matters more than capacity

A 0.50-grain ladle cannot land inside a habitat band 0.17 wide, so whole
categories of crop are gated behind Tier 2.

| tier | name | capacity | reach | grain | spill |
|---|---|---|---|---|---|
| 1 | Cupped Hand | 60 gr | 2.0 m | 0.5 | 12.0% |
| 2 | Fired Ladle | 140 gr | 4.0 m | 0.2 | 7.0% |
| 3 | Bellmetal Ladle | 300 gr | 7.0 m | 0.05 | 3.0% |
| 4 | Kilnwright's Ladle | 550 gr | 12.0 m | 0.01 | 0.5% |

## Goods — market saturation

`K` is units sold before demand halves; `floor` is the minimum you are ever paid.

| good | base ⌾ | K | halflife (d) | floor | category |
|---|---|---|---|---|---|
| Slowglass pane | 12,970.0 | 5 | 4 | 0.15 | ware |
| Annealing glaze | 5,190.0 | 5 | 4 | 0.15 | ware |
| Bell bronze | 2,670.0 | 5 | 4 | 0.15 | ware |
| Deepwort tincture | 2,235.0 | 5 | 4 | 0.15 | processed |
| Glacier-glass | 1,260.0 | 3 | 6 | 0.18 | raw |
| Century preserve | 1,145.0 | 5 | 4 | 0.15 | processed |
| Century-fruit | 968.0 | 3 | 6 | 0.18 | raw |
| Deepwort | 943.0 | 4 | 5 | 0.16 | raw |
| Lichen dye | 862.0 | 5 | 4 | 0.15 | processed |
| Tube-nitre | 578.0 | 3 | 6 | 0.18 | raw |
| Snowbell | 493.0 | 6 | 4 | 0.14 | raw |
| Fungus lamp | 367.0 | 5 | 4 | 0.15 | processed |
| Pear brandy | 226.0 | 5 | 4 | 0.15 | processed |
| Sedge cloth | 218.0 | 5 | 4 | 0.15 | processed |
| Glazed bowl | 180.0 | 5 | 4 | 0.15 | ware |
| Roof-lichen | 175.0 | 4 | 5 | 0.16 | raw |
| Heather ale | 166.0 | 5 | 4 | 0.15 | processed |
| Drowned-pear | 161.0 | 3 | 6 | 0.18 | raw |
| Iris purple | 160.0 | 5 | 4 | 0.15 | processed |
| Rime-moss | 114.0 | 6 | 4 | 0.14 | raw |
| Sough-glass | 90.0 | 5 | 4 | 0.15 | ware |
| Thyme oil | 88.0 | 5 | 4 | 0.15 | processed |
| Reed blue | 66.0 | 5 | 4 | 0.15 | processed |
| Ash-pear | 64.0 | 6 | 4 | 0.14 | raw |
| Fen-iris | 61.0 | 4 | 5 | 0.16 | raw |
| Hollow-fungus | 59.0 | 6 | 4 | 0.14 | raw |
| Pea pottage | 59.0 | 5 | 4 | 0.15 | processed |
| Firebrick | 58.0 | 5 | 4 | 0.15 | ware |
| Cotton-sedge | 41.0 | 6 | 4 | 0.14 | raw |
| Jar | 33.0 | 5 | 4 | 0.15 | ware |
| Heather | 31.0 | 9 | 3 | 0.14 | raw |
| Water-thyme | 27.0 | 6 | 4 | 0.14 | raw |
| Bowl | 25.0 | 5 | 4 | 0.15 | ware |
| Hearth-thyme | 18.0 | 9 | 3 | 0.14 | raw |
| Roof tile | 17.0 | 5 | 4 | 0.15 | ware |
| Melon conserve | 15.0 | 5 | 4 | 0.15 | processed |
| Sough-reed | 14.0 | 6 | 4 | 0.14 | raw |
| Quickvine cord | 13.0 | 5 | 4 | 0.15 | processed |
| Oak charcoal | 12.0 | 5 | 4 | 0.15 | fuel |
| Grog | 8.0 | 10 | 3 | 0.28 | byproduct |
| Ashweed paper | 8.0 | 5 | 4 | 0.15 | processed |
| Table-pea | 5.0 | 9 | 3 | 0.14 | raw |
| Tenday wood | 4.8 | 4 | 5 | 0.16 | raw |
| Emberkin | 3.6 | 4 | 5 | 0.16 | raw |
| Blister-melon | 3.3 | 6 | 4 | 0.14 | raw |
| Clay | 2.0 | 10 | 3 | 0.28 | gathered |
| Quickvine | 1.3 | 6 | 4 | 0.14 | raw |
| Ashweed | 0.5 | 9 | 3 | 0.14 | raw |
