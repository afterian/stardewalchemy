# Episode 5: The Hollow Moon

Conventions, ids and rules: [00-conventions.md](00-conventions.md). Boss rules follow Stardew Baddies'
[world-boss rules](https://github.com/afterian/stardewbaddies/blob/main/docs/world-boss-fights.md); the fight is built
inside Stardew Alchemy with no dependency on Baddies.

Goal: on the night the player's Hollow Moon is full, Abigail breaks the promise and goes alone. You follow her trail through the forest to the
den behind the waterfall, and the two of you face the Hollow Wolf.

### Scene 5.1: Abigail is gone

- **Id:** `SA_E5_AbigailGone`
- **Trigger:** enter Pierre's General Store between 8 PM and 11 PM on the player's full Hollow Moon night named by `SA_Q5_FullMoon` (the
  store's back door is open that night for the story). If the player hasn't come by 11 PM, Caroline sends a letter that
  arrives at once (`SA_L5_Caroline`: "@, have you seen Abigail? She isn't in her room and her window is open. -Caroline")
  and the scene plays the next time the store is entered that night; if the night ends, the player's Hollow Moon is set 3 nights ahead and the episode waits for it.
- **Cast:** Pierre, Caroline.
- **Beats:** Pierre and Caroline are in the shop, worried. Caroline holds a folded note. They give it to the farmer.
- **Dialogue:**
  - Caroline: "@! Oh, thank goodness. Abigail said you'd be coming. But she's gone. Her window's wide open and her bed hasn't been slept in.$s"
  - Pierre: "She left this on her desk. It's addressed to you. I didn't read it. ...I read it."
  - Pierre: "What on earth is going on? What is she talking about? 'Follow the prints'?$a"
  - [?] Farmer:
    1. "I'll bring her home. I promise." → Caroline: "Please. Please, @.$s" (+10 Pierre, +10 Caroline)
    2. "She's hunting something. I'm going after her." → Pierre: "HUNTING? In the middle of the night? Abigail!$a"
  - Caroline: "Go. Go now. We'll keep the lights on."
- **Item:** `SA_AbigailsNote`, read automatically:
  > @,
  >
  > I'm sorry. I couldn't wait. I heard it howling at the edge of town right after dark, and it sounded so close.
  > I know I promised.
  >
  > I'll leave you a trail. Follow the prints. And the cans. You'll see.
  >
  > I'm sorry. Don't be mad. Okay, be a little mad.
  >
  > -Abby
- **Sets:** event seen; quest `SA_Q5_FullMoon` updates: "Abigail went alone. Follow her trail into Cindersap Forest."

### Scene 5.2: The chase

- **Id:** `SA_F5_Trail`
- **Trigger:** enter Cindersap Forest after `SA_E5_AbigailGone`, on the same night.
- **Gameplay:** a trail of eight marks leads from the forest's north entrance to the den entrance. Each is lit only once
  the one before it is inspected, as in scene 2.3. The marks alternate paw prints and things Abigail dropped.
  "Eyes in the dark" sprites watch from the tree line along the way (ambient, harmless) and blink out as you get close.
- **Marks and thoughts:**
  1. Paw print: "Fresh. The ground's still wet inside it."
  2. A tin can, standing upright on a stump: "One of Abigail's practice cans. She really did leave a trail."
  3. Paw print: "Big. Bigger than at Marnie's. It's grown."
  4. A strand of purple hair caught on a branch: "Abigail went this way. Running."
  5. Paw print, with a hen feather: "It brought something back this way too."
  6. *Two shadow wolves step out of the dark* (the boss's small adds, see 5.5; 30 health each, weak). After they're beaten: "Shadows that bite. The Wizard didn't mention those."
  7. Abigail's slingshot pebbles scattered on the path: "She was shooting at something here."
  8. At the river cliffs: "The prints go straight into the falling water."
- **Safety:** if the player faints on the trail, they wake at home the next morning, the quest says "Abigail came home at dawn, shaken. She wants to try again in three nights.", the player's Hollow Moon is set 3 nights ahead, and the episode waits for the next full moon (Abigail's lines in 5.1 change to "I'm not going without you this time. I mean it.").
- **Sets:** `SA_F5_Trail`.

### Scene 5.3: Behind the falling water

- **Id:** `SA_E5_DenEntrance`
- **Trigger:** inspect the eighth mark.
- **Beats:** the farmer walks into the waterfall. Behind it is a crack in the cliff. On the ground is a broken stone
  disc with a carved wolf on it (Hester's seal). The farmer picks up a piece and looks into the dark. A howl from inside, very close.
- **Dialogue:**
  - Farmer (thought): "A stone with a wolf carved on it. Cracked in two. This must be Hester's seal."
  - Farmer (thought): "...Abigail's in there. And so is it."
- **Then:** the player can enter the Hollow Den (new location `SA_HollowDen`) through the crack. From now on the crack
  is open (it stays open after the story as a quiet cave with the den's moonlight shafts).

### Scene 5.4: The Hollow Wolf

- **Id:** `SA_E5_Confront`
- **Trigger:** enter the Hollow Den.
- **Location:** a round cave, about 20 x 16 tiles. Five shafts of moonlight fall through cracks in the roof. Along the
  walls, Marnie's missing hens are curled up in nests of grass, asleep. Abigail is
  backed against the far wall, slingshot raised.
- **Cast:** Abigail, the Hollow Wolf.
- **Beats:**
  1. The farmer walks in. The camera pans to Abigail, then up to a pair of huge yellow eyes in the dark.
  2. The Hollow Wolf steps into a moonlight shaft and is seen clearly for the first time.
  3. It speaks. Its words appear as shaking text with no portrait, in a deep echo (sound).
  4. Abigail runs to the farmer's side. The fight begins.
- **Dialogue:**
  - Abigail: "@! You came! I'm so sorry, I'm so stupid, I'm so glad you're here!$s"
  - Abigail: "It hasn't hurt me. It just keeps... circling. Like it's waiting for something."
  - Hollow Wolf: "...PACK."
  - Hollow Wolf: "THE HERMIT DID NOT COME. YOU CAME INSTEAD."
  - Hollow Wolf: "STAY. STAY AND BE PACK. NO ONE LEAVES AGAIN."
  - [?] Farmer:
    1. "Your pack is gone. I'm sorry." → Hollow Wolf: "GONE... NO. NOT GONE. NOT ALONE. NOT AGAIN." (the fight starts)
    2. "Let Linus go, and the town." → Hollow Wolf: "MINE. ALL MINE. THE VALLEY IS MY DEN." (the fight starts)
  - Abigail: "Okay. Okay. Silver's in your bag. I've got your back. Let's DO this!"

### Scene 5.5: The fight (`SA_Boss_HollowWolf`)

The boss follows Stardew Baddies' world-boss rules: every attack has a windup pose, then a marked zone on the ground,
then a hold of at least 0.8 s (1 s or more on Relaxed) before it hits. You can always walk out of it. Three acts.
One signature mechanic. Two breakable parts. Moods on its name bar.

**Built inside Stardew Alchemy:** a boss data file (`assets/bosses/hollowwolf.json`) in Baddies' format, a tagged vanilla
monster (like every Baddies boss: co-op and saves stay safe; the host runs the AI and sends state through `modData`), and
Alchemy's own copies of the fairness check and the telegraph drawing. No code from Baddies; it works without Baddies and
alongside it.

**Numbers (Normal; Relaxed is the default and makes holds x1.5):**

| Stat | Value |
| --- | --- |
| Health | 1500 + 250 per Combat level (Combat 3: 2250). Plus 60% per extra player |
| Contact damage | none (only marked attacks hurt) |
| Poise | 20 (silver shot does 8 poise; 3 hits stagger it for 2.5 s, taking 1.5x damage) |
| Arena | The Hollow Den, 20 x 16 tiles, five moonlight shafts (each 3 x 3 tiles) |
| Target length | 3 to 5 minutes with a Steel Smallsword at Combat 3 |

**Signature: moonlight.** Outside the moonlight shafts the Hollow Wolf is drawn as eyes only, takes **half damage**, and
its attack zones show 0.3 s later (still never under the fairness minimum). Inside a shaft it is drawn in full, takes
**full damage**, and its zones show at once. Its lunges always end where it was aiming, so standing in a shaft and
stepping aside late pulls it into the light. The shafts move once per act (they follow clouds).

**Acts:**

| Act | Health | Mood | What happens |
| --- | --- | --- | --- |
| 1. Eyes in the Dark | 100-60% | Calm | Lunge and claw swipe. Teaches the moonlight rule. Abigail: "Get it into the light! It's solid in the light!" |
| 2. The Pack | 60-25% | Enraged (windups faster, holds the same) | It howls and calls shadow wolves (2 at a time, at most 4 alive). Adds the leap and the howl cone. Abigail calls out big attacks |
| 3. Moon-weary | 25-0% | Exhausted | All five shafts merge into one wide pool in the middle. It pants for 3 s after every second attack. At 10% it does the Last Leap once |

**Attacks:**

| Attack | Acts | Telegraph | Zone | Windup / hold / strike / recovery (ms) | Damage | How to play it |
| --- | --- | --- | --- | --- | --- | --- |
| Lunge | 1-3 | Low growl, crouches, its eyes narrow | Line 7 tiles long, 2 wide, toward you | 700 / 1000 / 400 / 1500 | 20 | Step off the line. It ends at the line's end: put a moonlight shaft there |
| Claw swipe | 1-3 | Rears up, one paw back | Half circle, radius 2, in front | 500 / 900 / 300 / 1000 | 15 | Step behind it or back out of reach. Weaker once the claws break |
| Leap | 2-3 | Crouches low, tail lashing | Circle radius 2 where you stand | 600 / 1100 / 500 / 2000 | 25 | Walk out of the circle. It lands and is open for 2 s |
| Howl cone | 2 | Throws its head back, chest swells | Cone 5 tiles long in front | 800 / 1000 / 600 / 1200 | 5, big push | Get to its side. Calls 2 shadow wolves while the mane is intact |
| Last Leap | 3, once at 10% | Climbs the den wall, all shafts flare | Circle radius 5 with a 1-tile safe spot under the main shaft | 1000 / 2000 / 600 / 5000 | 40 | Stand on the safe spot or leave the circle. Afterwards it lies stunned in the light for 5 s, the biggest opening |

**Shadow wolves (adds):** 30 health, contact damage none, one bite attack (windup 400, a 1-tile marked circle, hold 900, damage 8). They fade in moonlight (take double damage there).

**Parts:**

| Part | Exposed | Health | When broken |
| --- | --- | --- | --- |
| Shadow mane | During the howl cone | 300 | No more shadow wolves; the howl only pushes |
| Claws | While it recovers from a lunge or a swipe | 250 | Swipe damage 60%, and lunge recovery becomes 2500 |

**Tricks against it (two):**
- **Silver shot** (slingshot): 8 poise per hit; 3 hits stagger it.
- **A lure:** drop any raw fish or Abigail's Lure (she gives you 1 at the start). Once per act it stops to sniff it for 4 s with its back to you. Dropped in a moonlight shaft, it is a full-damage opening.

**Abigail (helper):**
- Follows at 3-5 tiles, stays out of marked zones (she reads them like the Dodger fight bot), shoots a pebble every 2 s (4 damage, 2 poise).
- Calls out each big attack 0.4 s before its zone shows. Lines (one per attack, randomised among two):
  - Lunge: "It's going to charge!" / "Straight line, move!"
  - Leap: "It's jumping! Get out from under it!" / "Above you!"
  - Howl: "Cover your ears!" / "Here come the shadows!"
  - Last Leap: "Under the moon! Get under the moon!"
  - When it is staggered: "Now! Hit it now!" / "It's open!"
- She can't be hurt (she flinches and steps back when a zone would hit her), so she never has to be protected.

**Losing:** if the player faints, they wake outside the waterfall at 6 AM with Abigail sitting beside them. The fight
resets; it can be tried again the next night (the den stays open, the moon counts as full for the story until it is won).
  - Abigail: "You're awake. Oh, thank goodness. It dragged us both out here and just... left us. Like it was tucking us in.$s"
  - Abigail: "We'll go back tonight. Together this time. For real."

**Tests:** the fairness rule passes for every attack at Relaxed, Normal and Souls; Mod Master's fight bots run it
(Dodger must win without a telegraphed hit; Statue takes every attack, damage matches this table; Average logs the kill
time, warns past 6 minutes); a render test checks eyes-only outside the shafts and full art inside.

### Scene 5.6: The Hollow Wolf goes home

- **Id:** `SA_E5_Victory`
- **Trigger:** the Hollow Wolf's health reaches 0.
- **Beats:**
  1. It staggers into the middle shaft and lies down.
  2. The shaft brightens. Its shape softens from the hollow creature into an old grey wolf made of light (art: defeat, fading).
  3. It speaks once more, quietly.
  4. Far off, many wolves howl together. It lifts its head, answers, and fades.
  5. Where it lay, a tuft of silver-grey fur glows.
  6. The hens wake up and wander about clucking. Abigail sits down hard and laughs.
- **Dialogue:**
  - Hollow Wolf: "...TIRED. SO TIRED."
  - Hollow Wolf: "I CAN HEAR THEM. OVER THE MOUNTAINS. THEY... NEVER STOPPED CALLING."
  - Hollow Wolf: "I WAS ONLY... LISTENING WRONG."
  - *(the far howls; it answers; it fades)*
  - Abigail: "...Did you hear that? They were calling it home. The whole time."
  - Abigail: "We did it, @. We actually did it.$h"
  - [?] Farmer:
    1. "You were amazing." → Abigail: "I was, wasn't I? You were pretty amazing too. For a farmer.$l" (+40 friendship)
    2. "Never run off alone again." → Abigail: "I won't. I promise. A real promise this time.$s" (+25 friendship)
  - Abigail: "Grab that fur. It's glowing. Glowing things are always important."
  - Abigail: "Come on. Let's get these hens home before Marnie has a heart attack. And then I'm going to sleep for a week."
- **Rewards:** `SA_HollowWolfFur`. The den's hens are returned to Marnie (shown at her ranch from the next day).
  Quest `SA_Q5_FullMoon` completes. Letters for tomorrow: `SA_L6_Marnie`, `SA_L6_Wizard` (Episode 6).
- **Then:** fade out; the farmer wakes at home the next morning (the night ends; no 2 AM faint penalty that night).
- **Play test (launched only):** goto 5.4, run the fight with the Dodger bot, check the victory event, the fur, both letters the next day, and that Linus's changing state is cleared.
