# 09 — Art & Audio Direction

---

## 1. The one-line brief

> **Wet volcanic glass and ash-glazed pottery in a cold high valley, at the hour the lamps come on.**

Not brass. Not gears. Not pastel. Not a storybook. The Ollavale is a working place in a hard climate
that people have made warm by effort, and every frame should show the effort.

---

## 2. Anti-references (what to steer away from)

Listed because "cozy" has a gravity well and the art team will fall into it by default:

- **No pastel palette.** No mint green, no blush pink, no lavender sky.
- **No chibi proportions.** Adults are adults.
- **No brass, no cogs, no goggles.** If it looks steampunk, it's wrong. Time here is *fired*.
- **No perpetual golden hour.** The Ollavale is overcast 60% of the time and that's the point — the
  warmth comes from windows and kilns, not from the sun.
- **No clutter-as-cosiness.** Ollavale interiors are sparse, swept, and well-made. Warmth is
  *craft*, not *stuff*.

---

## 3. Palette

Built around the fact that ash glaze is genuinely beautiful and genuinely muted.

| Role | Colour | Hex | Use |
|---|---|---|---|
| Ground / stone | Wet slate | `#3A4149` | terrain, walls, the default world |
| Deep shade | Rimewick blue | `#1E2E3D` | shadow, the slow basin, night |
| Ash glaze | Bone celadon | `#C8C6B4` | pottery, snow, the Kiln's exterior |
| Warm accent | Kiln ochre | `#C77B3C` | firelight, lamps, ripe things |
| Hot accent | Ember | `#E0562E` | fever zones, live coals — **used sparingly** |
| Cool accent | Sough teal | `#2E7C74` | water, dyes, glaze pools |
| Life | Moor green | `#5C6B44` | heather, moss, sedge — desaturated, never lime |
| Temper (visual) | Chaff gold | `#E8C87A` | the shimmer, the motes, the readout |

**Rule:** Ember and Chaff gold are the only saturated colours in the game. Everything else sits below
40% saturation. When you see bright colour, it *means something* — heat or temper. That's a legibility
system disguised as a palette.

---

## 4. Rendering temper — the hardest visual problem

Temper is invisible, continuous, spatial, and the player must read it at a glance. Four layered cues,
any one of which is sufficient (see accessibility, `docs/05` §5):

1. **Heat-haze refraction.** A screen-space distortion whose *frequency* tracks τ. Slow zones have a
   long, syrupy, low-frequency wobble; fast zones shimmer hard and dry. This is the primary channel
   and it works peripherally — you feel a fever zone before you look at it.
2. **Chaff motes.** Particles whose density is `|τ − 1|` and whose drift speed is τ. Slow zones have
   sparse motes hanging almost still in the air. It is one of the prettiest things in the game and it
   is just a particle system reading a scalar field.
3. **Ambient motion coupling.** *Everything* in a cell moves at τ — smoke, laundry, water, grass,
   insects, the NPC's hands. This is the honest cue, because it isn't an effect layered on top; it's
   the simulation being visible.
4. **The cat.** Kettle sits in whatever cell is exactly τ = 1.00. A diegetic, zero-UI, beloved
   instrument. (Discovered by players, never explained by the game.)

**Never:** a coloured overlay grid, a heatmap toggle, floating numbers by default. The Almanac's
numeric readout exists but is opt-in and late.

---

## 5. Architecture & objects

- **Corbelled stone**, dry-laid, with ash-glazed tile roofs in bone and ochre.
- **Every house has a kiln, and the kiln is the hearth.** Chimneys are the skyline.
- **Laundry lines everywhere in Hearthfall** — and they are a temper instrument: laundry drying at
  visibly different rates on adjacent lines is the first thing the player sees on arriving.
- **Cinderstep** is unglazed brick, casually built, constantly rebuilt, half of it fresh and half of it
  crumbling — a place that looks like it's being rebuilt because it is.
- **Bellhollow** is warm dry rock, bells hung on iron in the dark, bioluminescent fungus giving the
  only ambient light.
- **The Kiln** is the only object with colours found nowhere else: glazes in colours the valley can no
  longer make. It should read as *older and better made than everything around it*.

---

## 6. Character design

- Working clothes: wool, oilskin, felt, leather aprons. Layers, because it's cold.
- **Age is visible and specific**, because the game is about rate. Muri looks 26 and moves fast.
  Grandmother Tuil looks 90 and moves at 0.3×. Osha looks 31 and shouldn't.
- No armour. No weapons anywhere in the game, including as decoration.
- Hands matter — this is a game about craft. High-detail hand rigs, and every craft verb shows them.

---

## 7. Camera & scale

Third person, medium-close, slightly low. The valley is 1,400 m of relief and the vistas should sell
it — from Hearthfall's top terrace you can see the Sough below, the Weft above, and the Kiln's cracked
silhouette at the head of the valley from the first minute of the game. **You can see everywhere you
will ever go, on day one.** No fog-of-war, no map unlocks.

---

## 8. Audio

### 8.1 The rule: τ is audible

Every ambient loop, foley hit, and music stem is **pitch- and rate-shifted by local τ.** Walking from
Hearthfall into the Rimewick, the entire soundscape slows and drops in pitch, continuously. This is
not an effect on a bus — it's the same coupling as the visuals, applied to audio.

- Slow zones: everything low, long, wet, with enormous reverb tails
- Fast zones: dry, clipped, high, with almost no tail
- The transition between them, walked slowly, is the best audio moment in the game

### 8.2 Instrumentation

**Fired clay and struck metal.** Ocarinas, clay drums, udu, bowed glass, tuned bells, and one very
close-mic'd cello. No synthesisers, no choir pads, no tin whistle.

### 8.3 Music structure

Adaptive stems that are *literally the same performance* played at different rates — a single recorded
piece per basin, time-stretched by τ. Since the whole valley is one composition heard at different
speeds, walking the valley is walking through one piece of music. In **The Long Even** (τ=1.00
everywhere for a day) the entire valley falls into phase and plays it together, in tune, for the first
and only time. **That is the emotional peak of the game and it costs nothing to implement** — it's a
consequence of the system, not an authored setpiece.

### 8.4 Silence

The Slowglass panes have **no sound at all**, because glass doesn't carry it. Forty-four silent
windows into the past, in a game whose entire audio design is about rate. The absence does the work.

---

## 9. UI

- Diegetic-first. The Almanac is a physical book. The market board is a board.
- Temper is shown on the **Ladle itself** — a fill level and a colour — not on a HUD.
- No minimap. Navigation is by landmark, and the valley is built to make that possible.
- Text: a humanist serif with a slightly worn edge. Rimewick dialogue is set wider and slower.

---

## 10. Technical art constraints

- URP, forward+, target 60 fps at 1440p on a mid-range GPU; Steam Deck at 40 fps / 800p.
- Temper field is a 3D texture (`R16F`), 128×32×128 over the valley, sampled trilinearly in shaders
  — one texture drives haze, motes, animation rate, and audio. **One source, four channels of
  presentation.**
- Vegetation and props read τ via a global shader property fed from that texture, so ambient motion
  coupling is free rather than per-object script work.
