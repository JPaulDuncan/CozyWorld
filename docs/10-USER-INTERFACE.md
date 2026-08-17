# 10 — User Interface

*Answering the question directly: what is the interface, and what does it look like?*

---

## 1. The governing rule

> **Every number the interface shows, the player could have learned by looking at the valley.**

The UI is never the source of truth. It is a *convenience* layered over cues that already exist in the
world — heat-haze, drifting chaff, the rate a plant's leaves move, where the cat is sitting. This is
not decoration or purism; it is what makes the game feel like a place rather than a spreadsheet with
scenery. A player who turns the entire UI off should still be able to farm, badly but genuinely.

Three consequences that constrain everything below:

1. **No information appears in the UI before it exists in the world.** The numeric temper readout is
   an unlock roughly four hours in — before that you read temper by feel, the way the valley's people
   do. That grounding is worth more than the convenience it delays.
2. **The UI has a physical location.** The Almanac is a book you open. The market board is a slate you
   walk up to. Your temper is in the ladle in your hand.
3. **Where diegesis would hurt, we drop it honestly.** Settings, accessibility, and save are a plain,
   well-set menu that does not pretend to be a scroll. Pretending is worse than not.

---

## 2. What is actually on screen, most of the time

**Almost nothing.** This is the answer to "what does the UI look like" for 80% of play:

```
┌────────────────────────────────────────────────────────────────┐
│                                                                │
│                                                                │
│                      [ the valley ]                            │
│                                                                │
│           heat-haze · chaff motes · everything moving          │
│              at the rate of the ground it stands on            │
│                                                                │
│                                                                │
│                                                                │
│                                                    ╭─────╮     │
│                                                    │ ▓▓▓ │     │  ← the Ladle
│  ⌾ 1,240        Bisque · day 12          06:40     ╰──┬──╯     │
└────────────────────────────────────────────────────────────────┘
     marks           the Even clock         hour      your temper
```

Four elements. That is the entire persistent HUD.

- **Marks** (bottom left) — small, quiet, ash-grey. Money is not the interesting constraint after
  hour 20 and the HUD should stop shouting about it.
- **The Even clock** — Firing, day, and hour on the valley's shared clock. This one matters: it is
  what you and everyone else are *not* synchronised to.
- **The Ladle** (bottom right) — see §3. It is the only element with colour.

Everything else — inventory, recipes, relationships, quests, the map — lives inside the Almanac,
which means it lives behind a deliberate gesture rather than a hotkey reflex.

---

## 3. The Ladle — the one persistent instrument

A fired-clay ladle, rendered as a real object in the lower right, held in the player's hand. Not an
icon. It rotates and settles as you move.

| What you see | What it means |
|---|---|
| **Gold liquid level in the bowl** | Chaff carried, against your ladle's capacity |
| **How fast the liquid moves** | The local temper — it sloshes quick in the Cinderstep, sits like syrup in the Rimewick |
| **Notches on the rim** | Your precision tier. A Cupped Hand has 2 coarse notches; a Kilnwright's Ladle has fine hairlines |
| **The collar** | Three to five ceramic charm tokens, visible, each with its own glaze |
| **A second bowl** | Only with the Split Lantern charm — the ladle physically grows a second cup |

**The ladle is the character sheet.** Your whole build is legible on one held object, at a glance,
without opening anything. Upgrading it is visible to other players in a screenshot.

### 3.1 The three verbs, as gestures

- **Feel** (hold) — a thread of chaff stretches from your hand to whatever you are pointing at, and
  a hum sounds at a pitch set by that cell's temper. The world's haze intensifies while held. *No
  number* until the Almanac unlock; after it, a small hand-inked numeral rides the end of the thread.
- **Draw** (hold + pull back) — the thread reverses and the bowl fills. The ground you drew from
  visibly cools: its haze slows, its motes thin.
- **Pour** (hold + push) — the bowl empties, and a fraction of what you poured *misses* and drifts
  downwind as visible loss. Spill is not a hidden percentage; you watch it blow away.

That third point matters more than it sounds. **Spill is the mechanic players most need to feel and
least want to read about**, so it is shown, never stated.

---

## 4. The Almanac — the menu, and it is a book

Press the menu key and your character **sits down and opens a book**. Not a pause overlay: a
two-second animation, and the world keeps running behind it at whatever rate it was running.
Opening the Almanac in a Fever zone is genuinely expensive, and that is intended.

Ash-toned paper, ink and pencil, a humanist serif set slightly small with generous leading. Six
sections, tabbed with sewn cloth markers:

### The Valley
A hand-drawn map that **fills in as you walk**, in the style of a surveyor's field notebook —
confident ink where you have been, faint pencil guesses where you have only seen from a distance,
blank paper where you have not looked. Temper is annotated as marginal notes in your own handwriting,
not as a heatmap. No player marker; you orient by landmark. **There is no minimap and never will be.**

### Growing
One botanical plate per species. **The plate starts blank** and fills in as you observe:

| You have | The plate shows |
|---|---|
| Seen it in the wild | A pencil sketch and its name |
| Grown one | Ink illustration, its basin, rough time to ripen |
| Grown three at different tempers | The habitat band, drawn as a shaded strip |
| Grown one to full Depth | Its `τ*` marked with a small cross — the sweet spot |
| Failed it outside its band | A note in the margin: *"nothing, at 2.4"* |

**You write the Almanac by playing.** Nothing is handed to you, and the knowledge economy of the game
is the actual progression system — `Slowglass.Core/Almanac.cs` implements exactly this and it is
observation-driven, not unlock-flag-driven.

### The Market
A copy of Berrin's board, in your hand, one day stale — because you copied it this morning. Prices in
chalk-grey; goods you have flooded have their figures **struck through and rewritten smaller**.
With the Beggar's Tally charm, a second column appears in a different, neater hand: Berrin's own
saturation numbers, because he showed you.

### The Kiln
Recipes as a potter's notebook. Ingredients as small ink glyphs. **A recipe you cannot yet make shows
its gate in the margin** — *"needs glacier-glass, deeper than I have managed"* — so a Depth gate reads
as a goal rather than a locked door.

### People
One page each. A portrait that starts as a rough pencil outline and gains detail as Regard rises —
at Regard 5 it is a finished ink drawing. Below it, in your handwriting, things you have learned:
what they like, what they told you. Pell's page has his height marked against a door frame, twice.

### The Panes
Forty-four slots. Found panes show a still frame; empty ones show only where you heard it might be.
Selecting one **puts you inside it** — see §6.

---

## 5. The in-world boards

Some interfaces are objects in the valley you walk up to. This is not decoration: it means the market
has a *place*, and going there is a decision.

- **Berrin's demand board** — a slate wall, prices in chalk. When you saturate a good he walks over and
  rubs the number down with his sleeve, and you watch him do it. Standing orders are pinned paper.
- **The Long Table** — sixty metres of it. You place a cooked dish anywhere along it. Dishes left by
  NPCs accumulate through the day. There is no quest log; the Table *is* the social interface, and
  reading it tells you who has been home.
- **The tally-posts** — notched stones at path junctions, the valley's pre-Kiln conversion tables.
  Reading one is the earliest temper tutorial and it is a rock with scratches on it.
- **Regulators** — a mend interface at the machine itself: a cutaway of the mechanism with the missing
  parts drawn in ghost-line, and what you are carrying shown against them.

---

## 6. The two set-piece interfaces

### 6.1 The firing curve — the only skill check

Kiln-side, close. On the kiln's clay flank is a **scratched target curve** — a real potter's practice,
scored into the body so it survives the burn. Your actual temper traces over it in live ember-orange.

You steer with the ladle. Hitting the *shape* matters far more than hitting the line, and the
tolerance band is drawn as a soft double-scratch either side, so "am I doing well" is answerable at a
glance without a meter.

Outcomes are legible before they are told: the ware **glows through its colour** as it goes, and an
over-fired pot audibly cracks before the results screen. There is no failure screen — a crack yields
grog, and grog is a real material.

Players who dislike this may wear **Kilnskin** and skip it permanently, at a stated Depth cost.

### 6.2 The slowglass panes — the lore interface

Look through a pane and the present desaturates to nothing while **the past resolves inside the
frame**, at correct parallax. You can walk around it. Step through and you are standing in the scene —
you cannot interact, only look, and the people do not see you.

**There is no sound.** Glass does not carry it. Forty-four silent windows, in a game whose entire audio
design is about rate. The absence does the work, and no UI element explains this.

---

## 7. How a player learns temper

> **Superseded — see `docs/11-TUTORIAL-AND-ONBOARDING.md`.**
>
> This section originally read *"how a player learns temper **without a tutorial**"* and offered only
> the four affordances below. Audited against what the game actually requires, all four teach the
> **same single concept** — that rate varies by place — and the game needs fourteen. Coverage was
> 1 of 14, and the thirteen missing included conservation, the growth/Depth tradeoff, habitat bands,
> and processing.
>
> "No tutorial" was a stance, not a design. The four affordances are good and survive as beats 1 and 6
> of *The First Week*; the position they were serving does not.

The four ambient affordances, which still open the game:

1. **Minute 1 — laundry.** Hearthfall is strung with washing lines. Adjacent lines dry at visibly
   different rates. Nobody mentions it. It is simply the first thing you see, and it plants that
   *rate varies by place* before the word "temper" is ever used.
2. **Minute 4 — the cat.** Kettle sits in whatever cell is exactly τ=1.00. Players discover this,
   tell each other, and thereafter navigate Hearthfall by cat. Never explained, never in the Almanac.
3. **Minute 12 — a tally-post.** A notched stone reading *six days on the moor, nineteen at home.*
   Now the concept has a name and a folk mathematics, delivered as an artefact.
4. **Hour 2 — the Cinderstep.** You walk downhill and everything is fast. The lesson lands as a
   *place you went*, not a mechanic you were taught.

The word "τ" never appears in the fiction. NPCs say *even ground*, *running quick*, *sitting slow*,
*a long walk*.

### 7.1 The failure state that needs the most care

**"Nothing is happening"** is the worst state in the game: a crop outside its habitat band does not
grow at all, and silence reads as a bug. So it is never silent:

- The plant visibly **shuts** — leaves fold, colour drains toward grey-green
- A faint dry rustle plays on approach, distinct from the healthy idle
- The Almanac plate gains a margin note the moment you observe it
- Feel on that plot returns a *flat* hum — the pitch that means "outside the band"

---

## 8. Accessibility, as design rather than a settings tab

Temper is legible through **any one of three channels**, and each is a real in-game item:

| Channel | Route | Cost |
|---|---|---|
| **Visual** | Heat-haze, chaff density, ambient motion rate | default |
| **Audio** | The Widow's Ear charm — temper as an audio field, through terrain | ambient music ducks to 30% |
| **Numeric** | The Almanac's readout unlock | arrives ~4 hours in |

Plus: **Kilnskin** removes the only dexterity check permanently, and every good it locks out is
purchasable from an NPC, so no content is unreachable. No timers, no fail states, no reflex
requirements anywhere else. Rimewick dialogue is slow *in fiction*, so text-speed settings never fight
the writing.

Conventional options are also present and unglamorous: colourblind-safe palettes (Ember/Chaff-gold are
the only saturated hues, chosen to survive all three common deficiencies), full remapping, subtitle
size and background, camera-shake and motion reduction, and a "hold" alternative for every "press".

---

## 9. Where the enchantment actually comes from

Not from flourish. From five moments the systems produce for free:

1. **The Long Even.** Once a year the whole valley locks to τ=1.00 and every basin's music — which is
   the same composition played at each basin's rate — falls into phase and plays together, in tune,
   for one day. No UI. It is a consequence of the audio architecture, not an authored setpiece.
2. **Watching your own spill blow away** and understanding, without being told, that you are moving
   the valley eastward over months.
3. **The Almanac page you filled in yourself** three seasons ago, in your handwriting, being the thing
   that saves you.
4. **Kettle.** A cat as a scientific instrument.
5. **Spending an Osha question.** Six to nine in a playthrough, out of thirteen. No save-scum. The
   dialogue UI is a single line of text and a list you will not finish, and that scarcity does more
   than any presentation could.

---

## 10. Anti-patterns — what this game will not have

- **No minimap, no waypoint markers, no quest arrows.** The valley is built to be navigable by
  landmark and you can see everywhere you will ever go from the first minute.
- **No damage numbers, no XP popups, no level-up fanfare.** There are no levels.
- **No tooltips explaining mechanics.** Floating hover text is genuinely bad here — but note that
  *explicit teaching is not a tooltip*. The game teaches a great deal, deliberately and in fiction,
  and its hint ladder ends in plain words with the key to press. See `docs/11`.
- **No "!" over NPC heads.** You find out people need things by talking to them.
- **No inventory Tetris.** Slots are generous; management is not the game.
- **No timed pop-ups, no daily login, no notification badges.**
- **No loading screens inside the valley.**
- **No fog of war.** Nothing is hidden to be revealed; things are unknown until you look.

---

## 11. Implementation notes

- `Slowglass.Core/Almanac.cs` — observation-driven knowledge model. Pure, testable, engine-free.
  Entries advance from things the player *did*, and the model refuses to reveal a fact the player has
  not earned even if a caller asks for it.
- `Slowglass.Unity/LadleHud.cs` — binds the ladle's visual state to `LadleTool` and `TemperVolume`.
  Reads the authoritative field, never the render texture.
- UI Toolkit (UXML/USS) for the Almanac, so the book's typography is real text and stays crisp and
  localisable. World-space canvases for boards.
- **Every UI surface reads the same `ContentDatabase` as gameplay.** The market board cannot show a
  price the market would not charge.
