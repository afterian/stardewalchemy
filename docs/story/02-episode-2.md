# Episode 2: Tracks in the Forest

Conventions, ids and rules: [00-conventions.md](00-conventions.md).

Goal: the Wizard explains the old lore and the moon; you track the creature at night and lose it; Abigail suspects
Sebastian (a funny red herring); and Linus goes missing.

### Scene 2.1: Abigail's second letter

- **Id:** `SA_L1_Wizard` (sent at the end of scene 1.5).
- **Direction**

  - Letter paper "Abigail" (row 11, frame 2).
  - Arrives with `sfx_letter_creak`.
- **Letter:**
  > @,
  >
  > I didn't sleep. I kept seeing those eyes.
  >
  > I know who we need to ask. The Wizard. The weird guy in the tower past Marnie's. Everyone says he's a crank, but
  > he's the only person in this valley who knows anything about things that aren't supposed to exist.
  >
  > I'd come, but he gives me the creeps. And he once called me "child of violet." Go see him for both of us?
  >
  > -Abby
- **Sets:** quest `SA_Q2_Wizard`: "The Wizard's Tower" / "Abigail thinks the Wizard knows what the creature is." / Objective: "Visit the Wizard's tower."

### Scene 2.2: The Wizard's lore

- **Id:** `SA_E2_WizardLore`
- **Trigger:** enter the Wizard's tower (`WizardHouse`) between 6 AM and 11 PM with `SA_L1_Wizard` read.
- **Cast:** the Wizard.
- **Beats:** the Wizard is at his cauldron and speaks without turning around. The room darkens; a projection of the
  valley appears over the cauldron with wolves running through old trees (a simple screen tint and the cutscene werewolf
  shadow; art: none new, uses tints and emotes). He turns. A choice. He tells you about the Hollow Moon.
- **Direction**

  - **Title card:** "Episode 2: Tracks in the Forest" (row 104, card 2) over the first 2 s, with `mus_episode_sting`.
  - **Music:** the Wizard's vanilla tower ambience under `mus_old_valley` (a slow folk lament, the Hollow Wolf's theme
    in its gentle form; it returns in scenes 5.6 and 6.2).
  - **Light:** the tower's candles; when he tells the story, the room dims to 60% and the cauldron glows green.
  - **Camera:** opens behind the farmer at the door; slides to the Wizard at the cauldron.
  - **Blocking:**
    1. The Wizard stands at his cauldron, back to the door, stirring (Wizard sprite facing up).
    2. On "Sit. No. Not there.": a small stool by the door hops once (row 119, the biting stool prop) and the farmer side-steps.
    3. On "Long ago, before the railroad": the Wizard spreads his arms; green smoke rises from the cauldron (row 120).
    4. **The vision** (8 s): the screen fades into a painted vision card, the old valley in a smoky green frame (row 121,
       card 1: grey wolves running through old forest). A slow parallax drift. Cut to card 2 (settlers' lanterns at the
       treeline, the pack running over the mountain pass), then card 3 (one shape left behind, alone, looking back).
       Each card holds 2.5 s with a cross-fade. `mus_old_valley` carries it; one distant howl over card 3.
    5. Back in the tower: the smoke settles. The Wizard turns to face the farmer.
    6. On "I can see it on you": a faint silver shimmer runs over the farmer once (row 122, silver frost aura, 6 frames).
    7. On the moon icon line: a pale moon rises out of the cauldron smoke (row 123, 24x24 moon spirit) and flies to the
       clock corner, where the moon icon (row 98) appears with a chime (`sfx_moon_unlock`).
    8. On "Do not let it bite you.": the candles all flicker at once (code: light radius pulse).
- **Dialogue:**
  - Wizard: "You've come about the creature. Don't look so surprised. The forest has been whispering about it for weeks."
  - Wizard: "Sit. No. Not there. That stool bites."
  - Wizard: "Long ago, before the railroad, before the town had a name, wolves ran in this valley. Grey wolves, in great packs."
  - Wizard: "And where there are packs, there are pack spirits. Old, patient things that keep a pack together. That remember the way home."
  - Wizard: "When the settlers came, the wolves were driven out. Hunted, chased over the mountains. The last pack went... and its spirit was left behind."
  - Wizard: "A pack spirit without a pack, @, is a hollow thing. And a hollow thing will try to fill itself."
  - [?] Farmer:
    1. "Fill itself with what?" → Wizard: "With a new pack, of course. First the small and the easy. Chickens. Then larger things.$u" → continues.
    2. "So it's a ghost wolf?" → Wizard: "Crude. But not wrong. A ghost with teeth.$u" → continues.
  - Wizard: "And you have touched its fur. I can see it on you. A faint silver, like frost on a window."
  - Wizard: "Those touched by a pack spirit see the moon it hunts by. The Hollow Moon. The rest of the valley sees only the sky."
  - *He waves a hand. A small pale moon appears beside the clock (the moon icon unlocks, showing this player's Hollow Moon).*
  - Wizard: "It grows strongest when that moon is full. Yours will be full in {{nightsToHollowMoon}} nights. Watch it. And watch the forest from a distance."
  - Wizard: "It leaves a trail when it hunts. Look for it at night in Cindersap Forest. And, farmer..."
  - Wizard: "Do not let it bite you."
- **Rewards:** the Hollow Moon icon by the clock (this player's own phase) and the Grimoire's moon page. Quest `SA_Q2_Wizard` completes.
  New quest `SA_Q2_Tracks`: "Tracks by Moonlight" / "The Wizard says the creature leaves a trail when it hunts." / Objective: "Search Cindersap Forest at night."
- **Done when:** event seen.

### Scene 2.3: Tracks by moonlight (gameplay, not a cutscene)

- **Id:** `SA_F2_Tracks`
- **Trigger:** be in Cindersap Forest (`Forest`) after 8 PM with `SA_Q2_Tracks` active. Five paw-print clues
  (art: paw prints) appear in a line along the pond's north bank and out onto its wooden pier (user, 2026-12-11: "by the bridge by the lake"), about 4 tiles apart. Only the first
  is lit; each one you inspect lights the next.
- **Direction**

  - **Music / ambience:** no music while tracking; ambience `amb_forest_night` with water sound growing as you near it.
    Each print inspected plays `sfx_clue_found` (soft) and a footstep thud.
  - **Light:** night; the prints have a faint moonlit outline (row 51, glow variant) so they read in the dark.
  - The 5th print: the camera eases 2 tiles toward the far bank on its own for 1.5 s (code: viewport nudge), showing
    the dark trees across the pond and two eyes (row 89) that blink once and are gone. Then the howl (`sfx_howl_near`),
    a 0.3 s screen shake, birds burst from the trees across the pond (row 101).
- **Inspecting each print** (action button) gives a one-line thought:
  1. "Paw prints. Big ones. Bigger than my hand."
  2. "They're deeper here. It was carrying something."
  3. "A feather caught on a bush. Marnie's hen..."
  4. "The prints turn toward the pond. It's not even trying to hide."
  5. *At the end of the pier:* "...and they stop. Right at the water. Like it walked straight in and never came out."
- **After the 5th print:** a distant howl (sound) and a short screen shake; the farmer shows a *!* emote.
  - Farmer (thought): "That came from somewhere across the water. I'm not following that in the dark. Not alone."
- **Sets:** `SA_F2_Tracks`. Quest `SA_Q2_Tracks` completes. Letter `SA_L2_Suspect` for tomorrow.
- **Play test:** at 9 PM in the forest, walk to each print in turn; each lights the next; the 5th completes the quest. At 7 PM the prints are not there.

### Scene 2.4: Abigail's suspect

- **Id:** `SA_L2_Suspect`
- **Direction**

  - Letter paper "Abigail" (row 11, frame 2). A tiny doodle of Sebastian with fangs is drawn in the corner as paper frame 3 (row 11).
- **Letter:**
  > @,
  >
  > I figured it out. Don't laugh.
  >
  > Sebastian. He goes out EVERY night. He comes back muddy. He sleeps until noon. He hates crowds. He wears black.
  > He's practically a textbook case.
  >
  > Meet me at the mountain lake tonight after 11. He always goes down there. We'll catch him in the act.
  >
  > -Abby
  >
  > P.S. If it IS him, we'll need a plan. I don't have a plan.
- **Sets:** quest `SA_Q2_Suspect`: "The Suspect" / "Abigail thinks Sebastian is the creature." / Objective: "Meet Abigail at the mountain lake after 11 PM."

### Scene 2.5: The suspect at the lake

- **Id:** `SA_E2_Lake`
- **Trigger:** be on the Mountain map near the lake (the dock area by Robin's house) between 11 PM and 1:30 AM, with `SA_Q2_Suspect` active. Not raining (rain: it waits; Abigail: "Even werewolves stay in when it rains, probably.").
- **Cast:** Abigail, Sebastian, Sam.
- **Beats:** Abigail is hiding behind a rock and pulls the farmer down. Sebastian walks to the dock. He looks around.
  He crouches. Abigail jumps up and shouts. Sebastian falls over in fright. Sam pops up from behind the dock holding a
  telescope. It's a stargazing night. Everyone is embarrassed.
- **Direction**

  - **Music:** `mus_comedy_sneak` (pizzicato, tiptoe), stopping dead on "AHA!", then `mus_starlight` (gentle, the
    meteor shower) from Sam's line to the end.
  - **Light:** night, clear sky; the lake reflects stars (code: sparkles on the water, row 124). Meteors streak across
    the top of the screen every 3-5 s once Sam appears (row 125, meteor streak).
  - **Staging:** a boulder prop for Abigail to hide behind (vanilla rock); Sam's telescope on its tripod (row 126) on the dock.
  - **Blocking:**
    1. Abigail is crouched behind the boulder (row 113). She pulls the farmer down beside her (both crouched).
    2. Sebastian walks out onto the dock, hands in pockets, looks left, right (vanilla Sebastian).
    3. He crouches at the dock's edge (Sebastian sitting frame). Abigail mouths the countdown: *...* then three small
       number pops over her head (row 127, 3-2-1 bubbles).
    4. "AHA!": Abigail leaps up (vanilla jump) with her arms up. Sebastian falls backwards onto the dock (row 128, Sebastian startled and fallen frames); a pebble he was holding plops into the lake (`sfx_plop`, vanilla water ripple).
    5. Sam pops up from behind the telescope (row 126 tripod; Sam standing). *!* emote.
    6. On "...Sam? Why do you have a telescope?": a meteor streaks right over them, brighter than the rest (row 125, big frame). Everyone looks up (all facing up) for 1 s.
    7. Choice. Then Sebastian gets up and dusts off.
    8. Sebastian's warning line: the music drops out; one far howl, very quiet.
    9. Sebastian and Sam go back to the telescope; Abigail walks the farmer to the path; the meteors keep falling behind them.
- **Dialogue:**
  - Abigail (whisper): "There he is. Look at him. Skulking.$h"
  - Abigail (whisper): "He's crouching. He's about to change. Get ready. On three. One, two..."
  - Abigail: "AHA! CAUGHT YOU!"
  - Sebastian: "AAAH! What the... Abby?!$a"
  - Sam: *(popping up)* "Whoa, whoa! What's going on? Is it a raid? Seb, is this a raid?!$h"
  - Abigail: "...Sam? Why do you have a telescope?"
  - Sam: "It's the meteor shower! Well. It was SUPPOSED to be the meteor shower. Seb said it would be clearer up here."
  - Sebastian: "We come up here a couple nights a week. To look at stars. Is that... a crime now?$s"
  - Abigail: "I thought you were a werewolf.$s"
  - Sebastian: "You thought I was a WHAT."
  - [?] Farmer:
    1. "In her defence, you do wear a lot of black." → Sebastian: "...Okay. That's fair.$h" Sam: "HA! Got you, Seb." (+10 friendship with Sebastian and Sam)
    2. "Sorry. We're hunting something real." → Sam: "Wait, like a REAL monster? That's so cool. Can I help?" Abigail: "No.$a" (+10 friendship with Abigail)
  - Sebastian: "Look. I've heard something howling out past the forest too. Every night this week. It's not me. I don't howl."
  - Sebastian: "...And Abby? Be careful. Whatever it is, it doesn't sound friendly."
  - *Sebastian and Sam go back to the telescope. Abigail walks the farmer to the path.*
  - Abigail: "Well. That was the most embarrassing moment of my life. And I once fell into the fountain at the Egg Festival."
  - Abigail: "At least we know who it isn't. Let's call it a night. Tomorrow I want to check on Linus. He's closest to the woods."
- **Sets:** event seen. Quest `SA_Q2_Suspect` completes. Flag `SA_F2_LinusMissing` (this player's) set at day end.
- **Play test:** at 11:30 PM by the lake with the quest active, the event plays and the Linus flag is set at day end.

### Scene 2.6: Linus is gone

- **Id:** `SA_E2_EmptyTent`
- **Trigger:** enter the Mountain map between 6 AM and 6 PM on any day after `SA_E2_Lake`.
- **What changes, for this player only:** while `SA_F2_LinusMissing` is set and `SA_E3_LinusReturns` isn't, Linus
  isn't drawn for this player and they can't talk to him or bump into him; his tent looks ripped open and the campfire
  cold to them. His schedule, his real position and what other players see don't change, so nothing in the shared
  world is touched and nothing is left behind if the story is reset or the mod removed.
- **Cast:** Abigail.
- **Beats:** Abigail stands by the cold campfire. She shows the farmer the tent flap ripped open and three deep claw marks
  on a tree beside it (map decoration, art: claw marks). A torn page flutters by the tent (the first diary page; picking
  it up starts Episode 3).
- **Direction**

  - **Music:** none, then `mus_dread_low` (a held cello note) on "And look at the tent".
  - **Light:** grey morning; drizzle overlay if it is raining (vanilla rain), otherwise a cold blue tint (15%).
  - **Staging (this player only):** the tent flap torn (row 129, torn tent overlay), the campfire cold and scattered
    (row 130, cold fire prop), three claw marks on the tree (row 97), Linus's blanket snagged on a bush (row 131), the
    torn diary page fluttering under a stone (sparkle, row 13).
  - **Blocking:**
    1. Abigail kneels by the cold fire, holding a charred stick (row 113, kneel pose).
    2. She stands and walks to the tent; the camera follows and lingers on the torn flap (1.5 s).
    3. "And the tree.": the camera tilts up the tree trunk to the claw marks, well above the farmer's head (2 s), then back.
    4. After the choice, Abigail runs off toward town; the camera stays on the empty camp. The page flutters (sparkle pulses). Control returns.
- **Dialogue:**
  - Abigail: "@. He's not here. His fire's cold. Linus NEVER lets his fire go out.$s"
  - Abigail: "And look at the tent. That's not a rip from the wind."
  - Abigail: "And the tree. Look at the tree."
  - *(the farmer looks: three claw marks, higher than a person's head)*
  - [?] Farmer:
    1. "We'll find him." → Abigail: "...Yeah. We will. We have to.$s" (+15 friendship)
    2. "Maybe he just went for a walk?" → Abigail: "With his door ripped open? No. Something took him.$a"
  - Abigail: "I'm telling Lewis. He HAS to listen now. You... look around. See if there's anything we missed."
  - *Abigail leaves toward town.*
- **Sets:** event seen. Quest `SA_Q3_Linus`: "Where is Linus?" / "Linus is gone. His tent was ripped open." / Objective: "Search for clues around the valley."
- **Town reaction for the next days** (each villager's first chat of the day while Linus is missing, one line each):
  - Lewis: "Linus has probably just wandered off. He does that. There's no need to go spreading panic, @.$a"
  - Marnie: "Linus is missing? Oh, the poor dear. He was the only one who ever believed me about the coop.$s"
  - Gus: "Linus used to come by the back door for leftovers. Three nights, now. I've been leaving the plate out anyway."
  - Pam: "First the chickens, now people. I'm keeping the bus lights on all night, and I don't care what Lewis says."
- **Play test:** the day after the lake, Linus isn't drawn for this player and can't be talked to, the event plays at the tent; a second player still sees and talks to Linus; a reset shows him again at once.
