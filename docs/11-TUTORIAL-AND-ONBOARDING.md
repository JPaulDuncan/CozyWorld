# 11 — Tutorial & Onboarding

## 0. A correction

`docs/10` §7 was titled *"How a player learns temper without a tutorial"* and listed four staged
affordances: the laundry, the cat, a tally-post, and walking into the Cinderstep.

Audited against what the game actually requires, **all four teach the same single concept** — that
rate varies by place. The game needs fourteen. Onboarding covered **one of fourteen**, and the
thirteen it missed included every hard one: conservation, the growth/Depth tradeoff, habitat bands,
and processing.

"No tutorial" was a stance, not a design. The four affordances survive — they are good, and they are
now beats 1 and 6 of something larger. But the position they were serving was wrong, and this document
replaces it.

The anti-pattern list in `docs/10` §10 has been corrected to match: *no tooltips* remains, because
floating hover text is genuinely bad here. **Explicit teaching is not the same thing as a tooltip**,
and the game now does a great deal of it.

---

## 1. What has to be taught, and why each one is hard

| Concept | Needed by | Why it is genuinely non-obvious |
|---|---|---|
| Rate varies by place | 0.4 h | Nothing in the player's experience suggests time is terrain |
| Sow / tend / harvest / sell | 0.6 h | Not hard. Deliberately first, so there is one familiar thing to stand on |
| You can **read** temper | 1.0 h | The quantity is invisible and has no analogue in the player's hands |
| You can **move** temper | 1.5 h | Terrain is normally read-only; nothing signals this terrain is a fluid |
| **Moving it is zero-sum** | 2.0 h | **The hardest idea in the game.** Every resource the player has met is either infinite or spent — none is *conserved and merely relocated* |
| Ballast — your own tempo | 2.5 h | That the player is *also inside the simulation* is surprising, and being swept feels like a bug until named |
| **Growth ∝ τ, Depth ∝ τ⁻⁰·⁵** | 3.0 h | Two quantities on one plant pulling opposite ways against a single dial. Invisible without a controlled comparison |
| Value is superlinear in Depth | 3.0 h | Intuition badly underestimates a 1.6 exponent — Depth 10 is **40×** Depth 2, not 5× |
| **Outside its band, growth is zero** | 4.0 h | Produces the worst failure state in the game: a plot that looks fine and is doing nothing. Reads as a bug |
| Chaff Wind is the income | 5.0 h | Until this lands, conservation feels like a cage rather than a budget |
| The Long Table and Regard | 6.0 h | Not hard, but nothing *demands* it, so it can be missed for twenty hours |
| Each crop has a sweet spot | 10 h | Needs the tradeoff *and* the Depth cap held at once. Optional to finish; essential to play well |
| **Processing dodges saturation** | 12 h | The real economic escape, and it looks like a crafting flourish. Undiscovered, the economy reads as a treadmill |
| **Variance is the win condition** | 30 h | Runs against everything the genre trains. Players arrive expecting to tidy the valley into uniformity |

Five are flagged **critical**. `sim/tests.py` asserts every concept is taught before its deadline, that
no more than three land in the first hour, and that no two critical beats land within twenty minutes
of each other.

---

## 2. The frame: you inherit somebody's almanac

You do not arrive knowing nothing. You arrive with a **half-filled apprentice's almanac in someone
else's handwriting** — their notes, their diagrams of a flat palm held over the ground, their mistakes
written in the margins.

That solves four problems at once:

- The tutorial has a **voice** that is not the game talking to you.
- It explains why you own an Almanac at all, and why it is a book rather than a menu.
- Its pages are the same pages you will fill in for the next forty hours, so the tutorial *is* the
  tool.
- It can be re-read forever without any of it being "tutorial UI".

**And the twist, which the player will not see coming:** the almanac is Osha Tallowmere's, from sixty
years before she cracked the Kiln. You have been reading her handwriting since day two. When you
finally reach her in the Rimewick — a woman sitting at τ=0.02 whom the valley calls a vandal — you are
carrying her apprentice notes in your bag, and the game never points at it.

---

## 3. The First Week

Seven days, roughly ninety minutes. One concept per beat. Days are a **schedule, not a corridor** —
you may walk out of Hearthfall on day one and go anywhere; beats wait.

### Day 1 · *Two lines of washing* → rate varies by place
Two washing lines, four metres apart. The left one is bone dry and snapping. The right one is still
dripping. Nobody says anything about it. Pell is sitting on the wall between them, kicking his heels.

### Day 1 · *The pea patch* → the loop
Berrin walks you to one prepared bed. *"Table-peas. Put them in, come back tomorrow, bring them to me.
That is the whole of it, and you can eat the mistakes."* One familiar loop to stand on before anything
strange happens.

### Day 2 · *Your hand knows* → you can read temper
The Almanac falls open at a page you have not read, with a small drawing of a flat palm. *"Hold your
hand out flat and wait. You are not feeling for warm or cold. You are feeling for how fast."* It sends
you back to the two washing lines and gives you an instrument for what you already noticed — **the
concept arrives second, as confirmation rather than instruction.**

### Day 3 · *The ladle* → you can move temper
Your first Cupped Hand. *"Draw is pulling. Pour is pushing. It is heavier than it looks and you will
spill, and everyone spills."* Drawing visibly cools the source cell, and you watch a fraction of your
pour miss and blow away downwind. **Spill is shown, never stated.**

### Day 3 · *Where did it go?* → conservation ⚠ critical
The cell you drew from is your neighbour's. Their beans are visibly slower, and they were fine an hour
ago. **Pell asks the question in front of you:**

> *"You made your peas fast. Why did my mum's beans go slow?"*

He is eight and he genuinely wants to know. Nobody is angry, nothing is lost, and you can undo it. But
you did that, and you can see that you did that.

**This is the most important thirty seconds in the game.** Conservation cannot be taught as a rule in
a menu — it has to be a consequence you caused and a child noticed.

### Day 4 · *Standing in the fever* → ballast
Muri, talking fast because she lives at τ≈3: *"You will feel it pulling. Everyone does at first. Lean
against it — that is all ballast is, leaning."* Your animation quickens, stamina drains, and the pear
in your bag goes soft. Being swept reads as a bug until it is named in the moment it happens.

### Day 4 · *Two pots of the same pea* → the tradeoff ⚠ critical
From the inherited almanac: *"Same seed, same day, two beds. I set one quick and one slow to see what
I would get. I got two different things."*

The quick bed finishes first: a heap of small pale peas. The slow bed takes three times as long: four,
dark and heavy. They sit side by side in your hands.

**The tradeoff is invisible without a controlled comparison, so the tutorial makes you run the
experiment rather than describing the result.**

### Day 4 · *Berrin's chalk* → value is superlinear
*"Eleven for the heap. Forty-two for the four. No, I have not made a mistake. Feel the weight of one."*
Being paid four times more for a third as many things is the only way a 1.6 exponent lands.

### Day 5 · *Nothing at all* → habitat bands ⚠ critical
You are given ashweed seed. Planted on your terrace it does **nothing** — leaves folded, colour
drained, a dry rustle as you walk past. The Almanac writes *"nothing, at 1.00"* in your own hand.

Muri: *"It is not sulking, it is not sick, and you have not done anything wrong. It just will not take
here. Bring it down to me."* Carried to the Cinderstep it explodes.

**This deliberately induces the game's worst failure state under supervision, while the player still
trusts the game** — so that when it happens for real in hour nine, they recognise it instead of filing
a bug report.

### Day 6 · *The wind off the Weft* → income
The Chaffherd: *"It comes in off the west most days. Stand in a hollow, hold it open, and let it
fill."* The first Chaff Wind is **scheduled, not rolled** — it arrives on day six whatever else is
happening, because the beat that turns conservation from a cage into a budget must not be left to
chance.

### Day 7 · *The Long Table* → community
*"Put it anywhere. Somebody will eat it and somebody will ask who made it."* Sixty metres of table
with other people's dishes already on it. The week closes with a meal you did not have to attend.

---

## 4. The three later beats

The first week cannot carry fourteen concepts. Three arrive when the player has the context to use
them.

**~8 h · *The cross on the page*** → the sweet spot. Arrives only after the player has grown the same
crop several ways, so it **formalises an intuition instead of front-loading a formula.**

**~11 h · *A pear and a pear brandy*** → processing ⚠ critical. **Triggered by flooding a market**, not
by the clock: the first time you saturate a good, Berrin refuses the eleventh pear and points at the
still. It arrives exactly when it is the answer to a problem you currently have.

**~24 h · *What Osha counted*** → variance ⚠ critical. The census panes in the Kiln, in handwriting
you have been reading since day two. The endgame goal cannot be a late surprise; it has to be an
argument the player has been quietly assembling since the first week.

---

## 5. The escalation ladder — nobody stays stuck

A designer's taste in tooltips is not worth a player abandoning the game. In a game with no combat and
no fail states, **confusion is the only way to lose someone.**

| Stuck for | What happens |
|---|---|
| always | The ambient world cue is running — laundry, smoke, motes, the plant's posture |
| 2 min | A line surfaces in the margin of the open Almanac page, in the apprentice's hand |
| 5 min | **Kettle gets up, walks to the place that matters, and sits down again** |
| 9 min | The nearest NPC says the thing plainly, unprompted, without condescension |
| 14 min | The Almanac states the objective in plain words, with the key to press |

Note the fifth rung. **It exists, and it is plain.** The ladder is diegetic for as long as that works
and then it stops being precious.

### Hint modes, asked in plain language on first run

> *"How much would you like the valley to explain itself?"*

- **Off** — ambient cues only, for players who want to be lost on purpose
- **Diegetic** *(default)* — the ladder above
- **Plain** — the objective stated immediately, always

Changeable at any time. **No penalty, no achievement withheld, nothing gated behind picking the hard
one.**

---

## 6. Guardrails

- **Nothing can be failed.** No beat blocks play; every one can be abandoned and returned to.
- **No corridor.** Leave Hearthfall on day one and go anywhere. Beats fire when their conditions are
  met, in any order.
- **Weather is scripted here.** Chaff Wind on day 6 and Even Rain on day 3 are scheduled rather than
  rolled, so two weather-dependent beats cannot be missed by chance.
- **Skip.** *"I have played this before"* jumps to hour 6 with the first week marked taught and the
  Almanac filled to match.
- **Replay.** Every line and staging is re-readable forever under *The first week*. Nothing taught is
  ever unavailable again.

---

## 7. What is verified

`sim/tests.py`, over `tutorial.json`:

- Every one of the 14 concepts is taught somewhere
- **Nothing is required before it is taught** — the assertion the tutorial exists to satisfy
- At most 3 concepts in the first hour; 8–12 beats in the first six
- No two critical beats within 20 minutes of each other
- The escalation ladder is ordered, ends in plain words, and nobody waits more than 15 minutes
- A plain-language mode exists and is selectable at any time
- All four guardrails present; weather-dependent beats are scheduled
- Every beat's teacher, crop and basin exists in the shipped content

Runtime: `Slowglass.Core/Tutorial.cs` — engine-free, beats as a schedule rather than a corridor,
prefix-matched objective verification, and the skip and recap paths.

---

## 8. What is still unverified

Whether it *works*. Concept coverage and ordering are checkable and checked; whether a real person
comes out of the first week understanding conservation is a playtest question and nothing here can
answer it. **The single thing I would test first** is Day 3 — if *"why did my mum's beans go slow?"*
does not land, the strategy layer never lands either, and no amount of the rest of this compensates.
