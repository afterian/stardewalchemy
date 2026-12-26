# Episode 5: The Hollow Moon

Conventions, ids and rules: [00-conventions.md](00-conventions.md). Boss rules follow Stardew Baddies'
[world-boss rules](https://github.com/afterian/stardewbaddies/blob/main/docs/world-boss-fights.md); the fight is built
inside Stardew Alchemy with no dependency on Baddies.

Goal: on the night the player's Hollow Moon is full, Abigail breaks the promise and goes alone. You follow her trail through the forest to the
den behind the waterfall, and the two of you face the Hollow Wolf.

### Scene 5.1: Abigail is gone

**Changed 2026-12-25 (user): no quest needs the Hollow Moon. 5.1 plays on any evening from 8 PM, from the day after the promise, and Pierre's door is open for it. No Caroline letter; giving up the trail means trying again the next evening.**

- **Id:** `SA_E5_AbigailGone`
- **Trigger:** enter Pierre's General Store between 8 PM and 11 PM on the player's full Hollow Moon night named by `SA_Q5_FullMoon` (the
  store's back door is open that night for the story). If the player hasn't come by 11 PM, Caroline sends a letter that
  arrives at once (`SA_L5_Caroline`: "@, have you seen Abigail? She isn't in her room and her window is open. -Caroline")
  and the scene plays the next time the store is entered that night; if the night ends, the player's Hollow Moon is set 3 nights ahead and the episode waits for it.
- **Cast:** Pierre, Caroline.
- **Beats:** Pierre and Caroline are in the shop, worried. Caroline holds a folded note. They give it to the farmer.
- **Direction**

  - **Title card:** "Episode 5: The Hollow Moon" (row 104, card 5), with a darker `mus_episode_sting_dark`.
  - **Light:** night; the store lights are on but flickering (code: light pulse). Through the window, a huge full
    Hollow Moon hangs low (row 144, Hollow Moon sky backdrop drawn behind every outdoor scene on that player's full
    Hollow Moon night: big, pale, with a faint ring).
  - **Music:** `mus_dread_low`, then `mus_chase` begins on "Go. Go now." and carries into scene 5.2.
  - **Blocking:**
    1. Caroline is pacing behind the counter (Caroline walking left-right loop); Pierre stands by the stairs.
    2. On entry both turn. Caroline hurries over.
    3. Pierre holds out the folded note; it shows in a "you got" pop, then opens straight into the letter box.
    4. After the choice, Caroline takes the farmer's hands (row 145, Caroline "holding hands" pose), then steps back.
    5. The farmer turns to the door; the camera holds on Pierre and Caroline in the doorway light as the door closes.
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

**Changed 2026-12-26 (user): the trail can be followed by day or night, over as many days as it takes, with a glowing paw print on every tile from the town and farm roads to the next mark. Scene 5.1 also plays at any time of day. Fainting or going to bed no longer ends the trail.**

- **Id:** `SA_F5_Trail`
- **Trigger:** enter Cindersap Forest after `SA_E5_AbigailGone`, on the same night.
- **Direction**

  - **Music:** `mus_chase` (driving strings, building); it drops to silence when the shadow wolves appear, then a combat
    stinger (`mus_combat_sting`) and a short fight loop until they are beaten.
  - **Light:** the Hollow Moon backdrop (row 144); heavy moonlight tint; fog banks rolling between the trees (row 112, animated);
    the trail marks glow (row 51, glow variant).
  - **The forest watches:** along the trail, pairs of eyes (row 89) open in the dark at the screen edges, close as the
    player gets near, and open again behind them. On mark 5 the edges of the screen darken in a slow pulse (row 134).
  - **Shadow wolves (mark 6):** they rise out of a pool of shadow (row 92, fade frames reversed), with `sfx_shadow_rise`;
    when beaten they collapse into smoke (row 92 fade) that drifts toward the river, showing the way.
  - **Mark 8:** the river roar grows; the camera eases toward the cliffs and holds on the waterfall, moonlight catching the spray (row 146, waterfall spray overlay, animated).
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

**Changed 2026-12-26 (user): the way in is a dark opening behind a waterfall in the south-facing cliff west of the river, not at the river cliffs. The trail's last marks lead there. You walk up into it, or press the action button.**

- **Id:** `SA_E5_DenEntrance`
- **Trigger:** inspect the eighth mark.
- **Beats:** the farmer walks into the waterfall. Behind it is a crack in the cliff. On the ground is a broken stone
  disc with a carved wolf on it (Hester's seal). The farmer picks up a piece and looks into the dark. A howl from inside, very close.
- **Direction**

  - **Blocking:**
    1. The farmer walks into the waterfall; the screen fills with spray (row 146), the roar peaks (`amb_waterfall_close`).
    2. Cut inside: a narrow ledge, dripping (row 147, drip effect). The broken seal stone lies at the farmer's feet (row 52).
    3. The farmer kneels and picks up a piece (item pop of the seal shard, row 52 frame 2). The wolf carving glows faintly.
    4. The crack in the rock (row 96) breathes cold air: mist flows out of it (row 112, a thin stream).
    5. The howl from inside (`sfx_howl_near`, echoed). The screen shakes. Small stones fall (row 148, falling pebbles).
  - **Music:** silence except water, then the howl.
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
- **Direction**

  - **Music:** none on entry; a low choir hum (`mus_hollow_choir`) rises as the eyes appear; on "...PACK." the boss theme
    intro (`mus_boss_hollow_intro`) starts and leads straight into the fight music.
  - **Light:** the den is near-black. Five moonlight shafts (row 94) fall through roof cracks. Dust motes drift in the
    shafts (row 149). The sleeping hens glow faintly in their nests where the moonlight touches them.
  - **Camera:** a slow push in from the entrance (3 s), then a pan across the sleeping hens (2 s), to Abigail against the
    far wall, then up and into the darkness above her, where the eyes open.
  - **Blocking:**
    1. The farmer enters at the bottom of the den.
    2. Abigail, slingshot raised and trembling (row 100 aim, 2-frame tremble), sees the farmer. Her line.
    3. The eyes (row 89, 32x16) open high in the dark above her: huge. Hold 2 s. The choir hum swells.
    4. **The reveal:** the Hollow Wolf steps down into the central shaft (row 150, reveal: 8 frames, stepping from shadow
       into light). As each part enters the light it becomes solid; the rest stays shadow. Screen shake on its last step.
    5. Its words appear as shaking text with no portrait, letter by letter, in a ghostly font colour (code; text box style row 151).
       Each line is followed by a low echo of the same line (`sfx_spirit_voice`).
    6. After the choice: it rears up (row 87 howl), the name bar slides in from the top (row 152, boss name bar frame and
       mood icons) reading "The Hollow Wolf", with the mood icon Calm.
    7. Abigail runs to the farmer's side, says her last line, and the fight begins.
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

- **Direction**

  - **Music:** `mus_boss_hollow` in three layers, one per act (Act 1 tense and sparse; Act 2 adds drums and choir; Act 3
    drops to the gentle `mus_old_valley` melody played huge, because the wolf is tired, not angry).
  - **Act changes** play a 3 s mini-cutscene with the fight paused: Act 2: it howls (row 87), the shafts shift with
    clouds (row 94 dim/brighten), shadow wolves rise; the mood icon changes to Enraged. Act 3: the roof cracks wider and
    moonlight floods the middle (row 153, the merged pool of moonlight, 64x64 tiles of light); it staggers and pants (row 88); the mood icon changes to Exhausted.
  - **Hit feedback:** a hit in moonlight flashes the wolf white (code) with `sfx_hit_heavy`; a hit in the dark gives a
    dull `sfx_hit_shadow` and a puff of shadow (row 154). A stagger shows stars over its head (vanilla) and a big shake.
  - **Telegraphs:** zones draw with Alchemy's own art (row 93) in the moon colour (pale silver-blue), pulsing faster as
    the hold ends. Abigail's callouts show as short shout boxes over her head (row 155, shout bubble), not as dialogue.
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
- **Direction**

  - **Music:** the fight music cuts on the killing blow. Silence for 2 s. Then `mus_old_valley` in full, swelling on the
    far howls, and resolving into `mus_promise` for Abigail's lines.
  - **Blocking:**
    1. The killing blow: a slow-motion moment (code: game speed 30% for 1 s), a white flash, the wolf staggers.
    2. It walks slowly into the central pool of light and lies down (row 88, defeat lie-down).
    3. The light brightens around it; its hollow, ragged shape softens frame by frame into an old grey wolf made of
       light (row 90, 8 frames).
    4. Its last lines (spirit text style, row 151), softer now, no shake.
    5. The far howls: the camera pans up through the roof crack to the sky (row 156, night sky card over the mountains),
       where a line of wolf silhouettes runs along the ridge under the Hollow Moon (row 157, distant pack, 8-frame run).
    6. Back down: the wolf lifts its head and answers (`sfx_spirit_howl`). It rises into motes of light (row 158, spirit
       motes) that drift up through the crack. Hold on the empty pool of light for 2 s.
    7. Where it lay, a tuft of silver fur glows (row 50 Hollow Wolf Fur, with row 138 glow).
    8. The hens wake one by one (cluck sounds) and wander about. Abigail sits down hard on the ground (row 142, sitting on
       the ground variant) and laughs (*happy* emote), then wipes her eyes.
    9. After the choice: Abigail picks up a hen under each arm (row 159, Abigail carrying hens), and nods at the fur.
    10. The farmer picks up the fur (item pop). Fade to white, then to the next morning.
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
