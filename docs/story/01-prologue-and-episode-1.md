# Prologue and Episode 1: Something in the Dark

Conventions, ids and rules: [00-conventions.md](00-conventions.md).

## Prologue: Eyes at the Bus Stop

Scenes P.1 and P.2 are built (0.2.0). Built ids: event `afterian.StardewAlchemy_Intro` (= `SA_E0_BusStop`) and letter
`afterian.StardewAlchemy_AbigailLetter` (= `SA_L0_Abigail`); keep them. **New:** scene P.0 now starts the story, and the
built bus stop scene must wait for it (code change: `StoryService.CanStartIntro` also needs `SA_F0_FoundFur`).

### Scene P.0: The strange fur (starts the story)

- **Id:** `SA_F0_FoundFur`
- **Where:** Cindersap Forest, on the path south of the farm's forest exit, by the bushes near the river bridge (tile
  picked with the map probe; it must be on the way most players walk, but not on the farm itself).
- **When:** any day, any season, any year, any time. Each player who hasn't started sees their own clue sparkle
  (art: `clue-sparkle`) there. A player who has started doesn't.
- **Interaction:** action button on the sparkle.
- **Dialogue:**
  - Farmer (thought): "A clump of grey fur, snagged on the thorns. It's coarse as wire, and far too long for a fox."
  - Farmer (thought): "It's warm. Like whatever it came off was here a moment ago."
  - *A faint howl, far off. The sparkle is gone.*
- **Rewards:** item `SA_StrangeFur` (can't be sold or trashed while the story runs). The player's Hollow Moon starts
  (see [00-conventions.md](00-conventions.md)).
- **Hint if nobody finds it:** from the 7th day a player has played without finding it, Linus's first chat of the day
  (once) is: "Something's been leaving fur on the thornbushes down by the river, @. Grey fur. I don't know any animal
  in these woods with fur like that." Nothing else nudges the player; the story is theirs to find.
- **Done when:** item picked up.
- **Play test:** a player who hasn't started sees the sparkle; picking it up gives the item and sets the moon start; a
  second (farmhand) player still sees their own sparkle.

### Scene P.1: The bus stop (built)

- **Trigger:** walking from the Farm into the Bus Stop, first time after scene P.0 (the same day or any day after). Not on festival days.
- **Beats:** the game takes control at the farm entrance (11, 23). The farmer walks to (20, 23). A hunched creature at
  (29, 23) is gnawing at something. The farmer stops (*?* emote). The creature looks back (*!* emote, a bark-like sound),
  then runs right off the path toward town. The farmer: *!* emote.
- **Dialogue:**
  - Farmer (thought box): "...What was THAT?"
- **Done when:** event seen.

### Scene P.2: Abigail's letter (built)

- **Trigger:** the morning after P.1 (sent at day end, so it arrives even if P.1 was skipped).
- **Letter (built text):**
  > @,
  >
  > I know you saw it too. By the bus stop.
  >
  > Come see me. Don't tell anyone else, okay?
  >
  > -Abigail
- **Done when:** letter received (read).

## Episode 1: Something in the Dark

Goal: Abigail recruits you, you gather witnesses and a first clue, and a night stakeout at Marnie's ends with a real sighting.

### Scene 1.1: Abigail's room

- **Id:** `SA_E1_AbigailRoom`
- **Trigger:** enter Pierre's General Store (`SeedShop`) between 9 AM and 9 PM, the day after reading Abigail's letter or later. The shop is locked on Wednesdays, so on those days the scene waits.
  Abigail must be at home (not on an outing in her schedule); if she isn't, it waits for the next visit.
  The event starts in her room (`SeedShop`, Abigail's bedroom area); the player is placed in the doorway.
- **Cast:** Abigail.
- **Beats:** Abigail is at her desk with a map pinned on the wall, covered in red pins. She jumps when you come in,
  then waves you over. She shows the map, then a battered notebook. A choice. She hands you the notebook.
- **Dialogue:**
  - Abigail: "@! You came. Shut the door, quick. Dad thinks I'm 'researching colleges.'$h"
  - Abigail: "Okay. So. You saw it. At the bus stop, right? Hunched over, way too big to be a dog?"
  - [?] Farmer:
    1. "It looked right at me." → Abigail: "Same. That's how it was with me, too. Like it KNEW I was there.$u" (+25 friendship)
    2. "Maybe it was a bear?" → Abigail: "Bears don't run on two legs, @. Trust me, I checked.$a" (no change)
    3. "I'm still not sure what I saw." → Abigail: "That's fine. That's what the notebook is for.$h" (+10 friendship)
  - Abigail: "I've been seeing it for weeks. Always at night. Always at the edge of things. The trees, the fences, the end of the street."
  - Abigail: "Every pin on that map is a sighting. Mine, and ones I heard about. See how they all circle the forest?"
  - Abigail: "Nobody believes me. Mayor Lewis says it's foxes. FOXES. Foxes don't bend a chicken coop door outward."#$b#Abigail: "...Which is a thing that happened at Marnie's. Two nights ago."
  - Abigail: "Here. This is my monster notebook. Everything I know is in there. Which, okay, isn't a lot yet.$s"
  - *She presses the notebook into your hands.*
  - Abigail: "I need someone who's out early and late. Someone who walks the whole valley. Which is basically you, farmer.$h"
  - Abigail: "Ask around. Marnie lost the chicken. Linus lives right by the woods. And Shane keeps telling the whole Saloon he saw something."
  - Abigail: "Write down what they say. Then come find me. ...And @? Don't go out at night alone. Not yet."
- **Rewards:** item `SA_AbigailsNotebook` (opens the Grimoire; chapter 1, The Mystery). Quest `SA_Q1_Witnesses`.
- **Quest `SA_Q1_Witnesses`:** "Three Witnesses" / "Abigail wants to know what Marnie, Linus and Shane saw." / Objective: "Talk to Marnie, Linus and Shane (0/3)."
- **Done when:** event seen.
- **Play test:** enter the store at 10 AM after the letter: the event plays, the notebook is in the backpack, the quest is in the log.

### Scene 1.2: The witnesses (three talks, any order)

Each is a one-time dialogue that replaces the villager's first chat of the day while `SA_Q1_Witnesses` is active. Each
sets its flag and updates the quest objective count. Works wherever the villager is standing.

#### Marnie (`SA_F1_TalkedMarnie`)

- Marnie: "Oh, @. You're asking about my poor hen, aren't you? Abigail said you might.$s"
- Marnie: "Hazel. Best layer I had. Two nights ago I heard the whole coop go up in a racket, and by the time I got out there with my lantern..."
- Marnie: "The door was bent. Bent OUTWARD, like something pushed its way out, not in. And Hazel was gone."
- Marnie: "Lewis says foxes. I've lived beside this forest thirty years. I know fox mischief. This wasn't that."
- Marnie: "There was fur caught on the fence by the coop, too. Grey, coarse stuff. I didn't have the heart to touch it.$s"
- *Sets `SA_F1_TalkedMarnie`; makes the clue in scene 1.3 appear.*

#### Linus (`SA_F1_TalkedLinus`)

- Linus: "You've seen it too, then. I can tell. You've got that look, like you keep checking the treeline."
- Linus: "I live out here with the wind and the owls, @. I know every sound the mountain makes at night. Lately there's a new one."
- Linus: "A low sound. Not a growl, not quite. More like something... remembering how to howl."
- Linus: "And eyes. Yellow, high up, where no deer's eyes would be. They watched my fire for an hour last week. Then they were gone."
- Linus: "I'm not frightened of it. Not exactly. It feels lonely, more than anything. But lonely things can be dangerous, too."
- *Sets `SA_F1_TalkedLinus`.*

#### Shane (`SA_F1_TalkedShane`)

Only in the Saloon (5 PM to midnight). Anywhere else he gives his normal line.

- Shane: "Let me guess. Abigail sent you. Great. Now I've got TWO people laughing at me.$a"
- [?] Farmer:
  1. "I'm not laughing. What did you see?" → Shane: "...Fine. Huh. Okay." (+15 friendship) → continues below.
  2. "Was it before or after your fifth beer?" → Shane: "Get lost.$a" (-10 friendship). The talk still counts; he finishes, grudging: "...It was a bear. Big one. On two legs. Whatever. Leave me alone."
- Shane (if choice 1): "I was walking home from here. Late. Cutting past Marnie's toward the ranch."
- Shane: "Something stood up out of the bushes. STOOD UP. Taller than me. It looked at me, and I swear it was... sniffing."
- Shane: "Then Marnie's dogs went off and it just... folded back down into the dark and was gone."
- Shane: "Everybody figures I was drunk. And, yeah, okay. But I know what I saw.$s"
- *Sets `SA_F1_TalkedShane`.*

- **Done when:** all three flags set. The quest updates to: "Tell Abigail what you've found."

### Scene 1.3: The first clue

- **Id:** world clue `SA_C1_FurTuft`
- **Trigger:** after `SA_F1_TalkedMarnie`, a clue sparkle (art: `clue-sparkle`) shows for that player on the fence by
  Marnie's coop (Forest, beside the ranch; tile to check). Day or night.
- **Interaction:** action button on the sparkle.
- **Dialogue:**
  - Farmer (thought): "Grey fur, coarse as wire. It smells like rain and wet earth... and something else. Something wild."
  - Farmer (thought): "It's the same as the fur I found by the river. The same animal. If it is an animal."
- **Rewards:** item `SA_GreyFurTuft`; the Grimoire's Mystery chapter gets its first clue entry.
- **Done when:** item picked up (flag `SA_F1_FurTuft`).

### Scene 1.4: Abigail makes a plan

- **Id:** `SA_E1_Plan`
- **Trigger:** all three witness flags and `SA_F1_FurTuft`. Talk to Abigail anywhere (dialogue), any time.
- **Dialogue:**
  - Abigail: "You found FUR? Let me see. ...Ugh, it smells like a wet dog that rolled in a swamp. This is amazing.$h"
  - Abigail: "Wait. You've got TWO? One from the river and one from Marnie's? It's been all the way across the forest."
  - Abigail: "Okay, putting it together: it's big, it walks on two legs, it's been at Marnie's, and it watches Linus's fire."
  - Abigail: "It keeps coming back to the ranch. So that's where we wait for it."
  - Abigail: "Tonight. Ten o'clock. Meet me behind Marnie's coop. Bring a flashlight. Or a sword. Or both. Both is good.$h"
- **Sets:** `SA_F1_PlanMade`. The quest becomes `SA_Q1_Stakeout`: "Stakeout" / "Meet Abigail behind Marnie's coop at 10 PM." / Objective: "Be at Marnie's ranch between 10 PM and midnight."
- **Note:** if it's already past 10 PM when you talk to her, she says "Tomorrow night" instead and the window is the next night.

### Scene 1.5: The stakeout

- **Id:** `SA_E1_Stakeout`
- **Trigger:** be in the Forest near Marnie's ranch (within 8 tiles of the coop) between 10 PM and midnight, on or after the night set by 1.4. Not raining (if it rains, Abigail sends a one-line letter: "Rain. It never comes out in the rain. Tomorrow.").
- **Cast:** Abigail, the cutscene werewolf (art row 59), a hen (vanilla chicken sprite).
- **Beats:**
  1. Abigail crouches behind the coop. The farmer joins her. The screen darkens to night with a lantern glow.
  2. A long quiet pause. Crickets.
  3. Two yellow eyes appear at the forest edge to the west (art: eyes in the dark). Abigail grabs the farmer's sleeve.
  4. The eyes vanish. A second later the coop door bangs open. The creature is there, hunched, a hen in its jaws.
  5. It looks at them. Abigail stands up. It runs west into the trees.
  6. Abigail chases three steps and stops. The farmer and Abigail stand in the dark.
- **Dialogue:**
  - Abigail (whisper): "Okay. Okay. This is fine. We're just two normal people, crouching behind a chicken coop at night.$h"
  - Abigail (whisper): "...You hear that? The crickets stopped."
  - *(the eyes)* Abigail (whisper): "@. @. Look. The trees."
  - *(the coop door bangs open)* Abigail: "HEY!"
  - *(it runs)* Abigail: "No no no, come BACK here!"
  - Abigail: "...It's gone. Into the forest. It just carried that hen off like it was a sandwich."
  - [?] Farmer:
    1. "Are you okay?" → Abigail: "My heart's going about a million miles an hour. ...Thanks for asking.$l" (+25 friendship)
    2. "That was incredible." → Abigail: "RIGHT? I mean, terrifying. But RIGHT?$h" (+15 friendship)
  - Abigail: "That was no fox. That was no bear. That was a... I'm not even going to say it. You know what it was."
  - Abigail: "We need someone who knows about this stuff. Like, actually knows. Not just reads about it on forums at 3 AM."
  - Abigail: "Let me think about it tonight. Go home, @. Lock your door. I mean it."
- **Sets:** event seen. Quest `SA_Q1_Stakeout` completes. Letter `SA_L1_Wizard` for tomorrow (Episode 2 starts).
- **Marnie** the next day (one line): "Another one gone last night. Little Pepper. I'm putting a second lock on that coop, but I don't think locks are going to help.$s"
- **Play test:** set the plan flag, warp to the ranch at 10:10 PM: the event plays, the quest completes, the letter is queued; at 9 PM nothing plays; in rain nothing plays and the rain letter is queued.
