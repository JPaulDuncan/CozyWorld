# 03 — Lore Bible

*Spoilers throughout. This is the writers' document.*

---

## 1. The founding problem

Long before the Kiln, people lived in the Ollavale anyway, because the soil is extraordinary and the
water is clean. They lived there badly.

The valley's natural temper variance meant that a family spread across three terraces aged at three
different rates. A child sent up to the Rimewick to mind the goats for a summer came home to find her
mother grey. A man who took the low road to market came back to a wife who had waited eleven years for
a two-day trip. There is a word in old Ollavale — ***sundering*** — that means specifically this: to
be separated from someone you love by rate rather than by distance.

They kept careful records. They developed an entire folk mathematics of it. The **tally-posts** you
find scattered across the valley — notched stones at path junctions — are conversion tables, so you
could work out that six days on the Weft was nineteen at home. Reading them is the game's earliest
lore, and it's also *functionally a tutorial in τ ratios.*

---

## 2. The Evening

Around 600 years before the game, the valley did something remarkable: it built a machine to fix this.

Not a machine to control time — a machine to make it **even**. They called the project **the Evening**,
and the pun was deliberate and much-loved: making-even, and also the good quiet part of the day when
everyone is finally home together. *"See you at evening"* became the standard Ollavale farewell and
still is. Nobody in Hearthfall now remembers it was ever a political slogan.

The Kiln was built over four generations by the whole valley — potters, masons, bell-founders. It is
ceramic because ceramic is what they knew, and because fired clay holds temper the way iron holds
magnetism. It has no moving parts. It is a *shape*, at enormous scale, that averages the temper flowing
through it and returns it evenly to the valley.

It worked. For six hundred years the Ollavale ran at τ = 1.00 ± 0.04 everywhere, and it was, by every
account written down at the time, **wonderful**. Families stayed families. The word *sundering* fell
out of use.

This is important: **the Evening was good.** The game must never sneer at it. Corvin Bright wants it
back because it was genuinely, defensibly good, and the player should feel the pull of that.

---

## 3. What the Evening cost

Slowly, over six centuries, things went missing.

Century-fruit needs eighty years at τ<0.2 to ripen. Under the Evening, it never fruited again; the
trees stood there for six hundred years, alive, sterile, waiting. Glacier-glass lichen stopped laying
down its layers. The tenday oak, which needs τ>3 to complete its cycle, simply stopped completing it —
the seedlings would sprout and stall and die, every year, for six hundred years.

And there were people. The Rimewick families had lived slow for so long that slow was what they
*were* — a distinct way of being, with its own long-form language, its own music (a Rimewick song
takes four days), its own idea of a conversation. Under the Evening they were sped up to match
everyone else, for their own good, so they could participate. Within three generations there was no
one left who could hold a Rimewick sentence in their head.

Nobody did this maliciously. Every step was reasonable. **The Evening was a monoculture, and it took
six hundred years to notice, because six hundred years is not very long to a lichen and it is
forever to a person.**

---

## 4. Osha Tallowmere

The last Kilnwright. Eighty-two years before the game, she cracked the Kiln.

She was not mad and not a vandal. She had spent thirty years as the Kiln's keeper, which meant she
was the only person alive who read the old records in full — including the species censuses, which
the Kilnwrights had maintained continuously since the founding and which nobody else had any reason
to look at. She watched the count go from 340 native species to 31 over six hundred years of entries
in her predecessors' handwriting, and she was the first person to put the columns next to each other.

She petitioned. She was heard politely and refused, which was correct of them: she was proposing to
un-do the valley's greatest achievement and restore a condition that had, historically, destroyed
families, on the strength of a lichen count.

So she did it herself. She went up alone with a bell and a hammer and a very precise understanding of
where a ceramic structure that size would want to fail, and she cracked it along one seam from the
top down.

Then she walked to the Rimewick, sat down in the deepest slow pocket she could find, and stayed there.

**She is still there.** τ = 0.02 in that bowl. She has aged about four years in eighty. She is, by
Hearthfall reckoning, roughly sixty-four; by her own, thirty-one and a bit tired.

### Why she sat down

The game lets you ask her, and her answer takes a season to arrive. It is, roughly:

> "I didn't run away. I sat where I could still be asked."
>
> "If I'd stayed at evening I'd have been dead in forty years and the argument would have died with
> me and they'd have mended it. Up here I get to still be here when someone finally comes to check
> the numbers."
>
> "You took your time."

She is not a hermit and not a martyr. She is a woman who made herself into a **very slow letter** and
mailed herself eighty years into the future, because she calculated — correctly — that it would take
about that long for the valley to start noticing what came back.

---

## 5. The correspondence mechanic

Talking to Osha is the game's signature narrative device.

She lives at τ = 0.02. You live at ~1.0. **One of her sentences takes an in-game season.** You ask a
question, walk away, come back in Anneal, and she has finished answering. Then you get to ask one more.

The game gives you roughly **eleven exchanges** across a full playthrough. Eleven. That's the whole
relationship. Players report — in the design's intent, at least — treating those eleven questions with
a care they have never given a dialogue tree, because there is no save-scum: the question is spent and
the season is gone.

Mechanically: `osha_correspondence.json` holds a question pool that opens as you learn things elsewhere
in the valley. The best questions are the ones you can only think to ask after finding the census
records in the Kiln, or after Wen Slate tells you what the Rimewick songs were like, or after Corvin
shows you his very reasonable plan.

**And here is the sting:** if you spend the whole game rushing, you get more exchanges — because you
cover ground faster — but worse questions, because you know less. If you take your time, you get maybe
seven exchanges and every one lands. The narrative system enforces the game's thesis on itself.

---

## 6. What's actually inside the Kiln

Nothing lives in the Kiln basin. Not a lichen, not a moth. The player will notice this well before
they understand it.

The reason: the Kiln is still running. Cracked, unbalanced, but running — and what it does is *average*
temper. Inside its structure the averaging is so aggressive and so fast, cycling across the whole band
from 0.02 to 6.0 in metres, that nothing can complete any biological process at all. Every organism
that has ever tried has been alternately frozen and burned out on a timescale of seconds.

The Kiln is not dead. It's the most alive thing in the valley and it is **churning**, and the reason
the valley outside it works at all is that Osha's crack lets the churn *leak* rather than propagate.

**The finale question:** you can mend it. You have the skill by then, and the mend is genuinely
possible, and Corvin will help you, and half of Hearthfall will thank you. Or you can do what Osha
did but properly — not crack it further, but *retune* it, from an averager into a **distributor**: a
machine that takes the valley's temper and deliberately sorts it, sending slow to the Rimewick and
fast to the Cinderstep and holding Hearthfall at evening.

The second option is harder, requires the Variance score, and is the thesis. **The first option is
not presented as wrong.** It has a real, warm, well-written ending in which the valley is safe and
uniform and everybody's family stays together and, in the epilogue, the last century-fruit tree dies
without ever having fruited, in one line, without comment.

---

## 7. The Slowglass panes

The lore collectibles, and the best idea in the fiction.

**Slowglass** is glacier-glass that formed at τ < 0.1. Light entering it takes years to come out the
other side. A pane made in 1490 is, right now, still emitting the light that fell on it in 1490.

Look through one and you see **what was in front of it, then**. Not a cutscene — a window. You can walk
around it; the parallax is right; you can see the room from the angle you're standing at. There is no
sound, because glass doesn't carry it, so the panes are all silent, and that silence does a great deal
of work.

There are **44** in the game. They are not a checklist; each is a specific moment somebody chose to
capture, and several of them are heartbreaking in ways the game never comments on:

- **Pane 03** *(Hearthfall, third terrace, 1491)* — the Long Table at the Evening's completion festival.
  Two hundred people. You can pick out ancestors of NPCs you know.
- **Pane 11** *(Rimewick, 1088, pre-Evening)* — nine people singing. Four days of a song, compressed
  into a pane you can watch for as long as you want. This is the only surviving record of Rimewick
  music, and it is silent.
- **Pane 19** *(Cinderstep, 1502)* — a tenday oak seedling, sprouting and stalling. Somebody set a pane
  in front of it and came back every year for thirty years to watch it fail. The notches on the frame
  are the count.
- **Pane 27** *(the Kiln, 1943)* — Osha, alone, with the hammer, sitting down for a while first.
- **Pane 38** *(Rimewick bowl, ongoing)* — a pane Osha herself set, facing *outward*, at τ=0.02. It's
  showing about four years ago and gaining on the present at 2% speed. It will catch up in about nine
  hundred years. It's a message to whoever's here then.
- **Pane 44** *(the player's own)* — you make it, in the finale, and choose what to point it at.

---

## 8. Cast

| Name | Where | What they are | Regard unlocks |
|---|---|---|---|
| **Osha Tallowmere** | Rimewick bowl, τ=0.02 | The last Kilnwright. Eleven conversations. | The truth, in pieces |
| **Berrin Cove** | Hearthfall market | Market-keeper. Cheerful, ruthless about demand curves. Teaches you the economy because he thinks it's beautiful. | Demand board, Beggar's Tally charm, warehouse lease |
| **Muri Ashgate** | Cinderstep | Lives at τ≈3, talks fast, twenty-six for four years, gloriously alive and quietly frightened. | Fast-crop recipes, the Damper mend, Ashheart charm |
| **Wen Slate** | Bellhollow | Master bell-founder. Deaf; reads temper through her hands. The best Temperer alive and doesn't say so. | Bell-casting, Widow's Ear, Hollowbell |
| **Halda Fen** | The Sough | Boatwright. Built her house on a raft so it rides the breath. Dry, kind, a bit sad. | Coracle, Bellows retuning, dye recipes |
| **Grandmother Tuil** | Rimewick | τ=0.3. Mid-sentence forever. Remembers being sped up as a child and hasn't forgiven it. | Rimewick language, Patient Thumb, century-fruit |
| **Pell** | Hearthfall | A child. Ages exactly normally. Notices when you don't. | Nothing. That's the point. |
| **The Chaffherd** | The Weft, moving | Nameless, ageless-looking, sells charms, follows the drifts. May be more than one person using the title. | Charm trading, the Split Lantern |
| **Corvin Bright** | Arrives Bisque, Hearthfall | Outside surveyor. Wants to mend the Kiln and restore the Evening. Is not wrong. Is very likeable. | The counter-argument, and the second ending |
| **Kettle** | Hearthfall, wherever it likes | A grey cat. Sits in whatever cell is exactly τ=1.00. **Follow the cat to find even ground.** | Purring |

### Pell

Pell deserves a note. Pell is eight and stays eight for exactly as long as a child should. If the
player spends heavy time in the Rimewick or lets fever zones sweep them, Pell notices, out loud,
without drama:

> *"You were gone a while."*
> *"You look the same."*
> *"Dad says don't say that."*

Pell gets one line per season and by Anneal of year two those lines are doing something the game never
explains. Pell is how the player finds out that **the mechanic they've been optimising has a cost**,
and Pell is never a quest.

---

## 9. Language & naming rules for writers

- **Ceramic, not clockwork.** Time is *fired*, *cured*, *tempered*, *annealed*, *slumped*, *quenched*.
  Never *wound*, *ticked*, *geared*, *cogged*.
- **"Evening"** is always doing double duty. Use it.
- **Nobody says "time dilation."** They say *the sundering*, *running quick*, *sitting slow*,
  *a long walk* (meaning a walk that costs you years), *even ground*.
- Rimewick speech is long-form, with clauses that suspend across what would be several turns. Write it
  as one enormous correct sentence delivered in fragments across days.
- Cinderstep speech is clipped, elliptical, and interrupts itself.
- **No prophecies. No chosen one. No ancient evil.** The antagonist is a good idea that went on too long.
- The word ***cozy*** never appears. The valley is often cold, wet, and difficult, and it is home.
