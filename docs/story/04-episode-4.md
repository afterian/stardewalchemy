# Episode 4: Silver and Wolfsbane

Conventions, ids and rules: [00-conventions.md](00-conventions.md).

Goal: get ready for the full Hollow Moon. Clint makes silver shot, you grow wolfsbane, the Wizard brews a draught that holds
off Linus's change, Linus smells out the den, and Abigail makes you promise to go together. The three preparation
steps can be done in any order; the countdown quest `SA_Q4_Countdown` ticks each one off.

**Changed 2026-12-25 (user): no quest needs the Hollow Moon. No countdown, no sleeping charm letter; the promise is for "tomorrow night".**

### Scene 4.1: Silver from Clint

- **Id:** `SA_F4_SilverOrdered`, then `SA_F4_SilverShot`
- **Trigger:** talk to Clint at the Blacksmith with `SA_Q4_Countdown` active.
- **Direction**

  - **Title card** on the first talk with Clint: "Episode 4: Silver and Wolfsbane" (row 104, card 4), with `mus_episode_sting`.
  - Dialogue, not a cutscene. On the next-day hand-over, a short 3 s cutscene: Clint lifts a cloth off the anvil, and a
    pile of shining shot catches the forge light (row 135, silver shot pile prop with a 4-frame glint). `sfx_anvil_ring`.
- **Dialogue (first talk):**
  - Clint: "Silver shot? For a slingshot? ...Abigail put you up to this, didn't she."
  - Clint: "Look, I don't ask questions. Folks want strange things, I make strange things. Mostly."
  - Clint: "There's no silver ore in these mountains. But iron with a quartz coating, done right, shines like silver and hits like it, too."
  - Clint: "Bring me 2 iron bars and 3 quartz and I'll have a batch for you by tomorrow."
- **When the player has them** (talk again, or on the first talk if carried): Clint takes 2 Iron Bars and 3 Quartz.
  - Clint: "Right. Come back tomorrow. And @... whatever you're hunting, aim for the legs. Things that can't chase you can't catch you.$u"
- **Next day** (talk to Clint):
  - Clint: "Here. Thirty rounds. Shinier than I expected. Don't tell Emily, she'll want earrings made of it."
- **Rewards:** 30 `SA_SilverShot`. If the player has no slingshot, Clint adds: "You don't even have a slingshot? Here. It's a spare. Don't lose it." and gives a vanilla Slingshot.
- **Sets:** `SA_F4_SilverShot`; countdown objective 1 ticks.
- **Play test:** with the quest active and the materials in the backpack, talking to Clint takes them; after a new day he gives 30 shot (and a slingshot when none is carried).

### Scene 4.2: Wolfsbane

- **Id:** `SA_F4_Wolfsbane`
- **Direction**

  - The crop's last growth stage gives off a faint violet shimmer at night (row 42, a glow frame per stage 6). Harvesting
    plays `sfx_clue_found`.
- **Gameplay:** plant the 5 seeds from scene 3.3. The crop (art list rows 38, 42) grows in 6 days in any season, also
  in a garden pot indoors. Harvest gives 1 Wolfsbane each. **Done when** the player carries 3 Wolfsbane.
- **Safety:** if the countdown has 6 nights or fewer left when this step is still not done, the Wizard sends a letter
  (`SA_L4_WizardWolfsbane`) with 3 grown Wolfsbane attached:
  > Farmer,
  >
  > Your wolfsbane is dawdling. So is the moon, but not by much.
  >
  > Enclosed: three I grew in a teacup on my windowsill. Do not ask about the teacup.
  >
  > Bring them to the tower and I shall brew what is needed.
  >
  > -M. Rasmodius, Wizard
- If the player grew their own, no letter comes.

### Scene 4.3: The Wizard brews the draught

- **Id:** `SA_E4_WizardBrews`
- **Trigger:** enter the Wizard's tower 6 AM to 11 PM carrying 3 Wolfsbane.
- **Cast:** the Wizard.
- **Direction**

  - **Music:** the tower ambience; a bubbling loop (`sfx_cauldron_bubble`) under the scene.
  - **Blocking:**
    1. The Wizard takes the wolfsbane and holds one sprig up to the light. He sniffs it; *x* emote; he coughs.
    2. He drops the three sprigs into his cauldron one by one (row 136, item-drop splash on the cauldron, tintable; each
       splash a little bigger).
    3. Thick green smoke boils up and fills the room (row 120, scaled up), the screen fades to green for 0.5 s, and he
       coughs again (`sfx_cough`).
    4. When it clears, his hat is askew (row 137, Wizard "hat askew" portrait or a frame overlay). He straightens it with dignity.
  - **Next day:** a short scene: he pours the draught into a vial under a ray of starlight from the window (row 94 small),
    and it glows silver-green for a moment (row 138, potion glow effect). Item pop.
- **Dialogue:**
  - Wizard: "Wolfsbane. Good. I could brew this in my sleep. I have, in fact, brewed things in my sleep. It was a difficult decade."
  - *He takes the wolfsbane, drops it in his cauldron. Green smoke; he coughs.*
  - Wizard: "Ugh. Potent stuff. Come back tomorrow, farmer. It must sit under the stars for one night."
- **Next day** (enter the tower):
  - Wizard: "Your draught. It will hold back the change for a little while. A cure, it is not."
  - Wizard: "Only the Hollow Wolf can release what the Hollow Wolf has claimed. Remember that."
- **Rewards:** 1 `SA_WolfsbaneDraught`; 3 Wolfsbane removed. Countdown objective 2 ticks.

### Scene 4.4: Linus finds the den

- **Id:** `SA_E4_LinusDen`
- **Trigger:** talk to Linus (wherever he is) carrying the Wolfsbane Draught. The draught is given automatically.
- **Cast:** Linus. (Abigail joins if she is on the Mountain map; otherwise her lines are skipped.)
- **Beats:** Linus drinks. He shudders, sits down hard, and his eyes go back to normal. He takes a deep breath and
  points: he can still smell the Hollow Wolf, and now he can tell where it is.
- **Direction**

  - **Music:** `mus_old_valley` in its fragile form; it resolves to a warm chord when the draught takes.
  - **Blocking:**
    1. Linus sits by his fire (row 99 sitting). The farmer hands him the vial (item pop).
    2. He sniffs it (*x* emote), then drinks it in one go.
    3. A shudder: his sprite shakes for 1 s (code), a ring of silver mist leaves him (row 122 reused, outward), his eyes
       flash yellow once, then normal (row 99 eye-flash, then off). He sits back hard (row 99, "sits back" frame).
    4. "Oh, that's better": the music warms; birdsong returns (`amb_birds_morning`).
    5. On "Cindersap. Where the river runs under the cliffs": the camera does a slow 4 s glide away from the camp,
       across a map card of the valley (row 139, illustrated map overlay of Cindersap), ending on the waterfall with a
       small pulsing marker (row 140). Then back.
    6. The den marker is added to the Grimoire map with `sfx_moon_unlock`.
- **Dialogue:**
  - Linus: "Is that for me? It smells like a wet sock that's been sad for a very long time."
  - *(he drinks; a shudder; he sits)*
  - Linus: "Oh. Oh, that's better. The ringing's stopped. I can think again.$h"
  - Linus: "But... I can still smell it, @. That's the strange part. I can smell it like I could smell my own campfire."
  - Linus: "Cindersap. Where the river runs under the cliffs and the water falls into the rocks. There's a gap behind the falling water. That's where it kept me."
  - Linus: "It will be waiting there on the full moon. For me. And it will be angry when I don't come."
  - [?] Farmer:
    1. "You stay here. We'll go." → Linus: "I don't like it. But I'd only slow you down. Bring Abigail. And be kind to it if you can.$s" (+15 Linus)
    2. "Can you show us the way?" → Linus: "If I go near it on the full moon, I'm not sure I'll come back out as me. I'm sorry, @.$s"
- **Sets:** event seen. Countdown objective 3 ticks. Linus's portrait goes back to normal; the "changing" walk stops.
  The den entrance (scene 5.3) is now marked in the Grimoire. (Engineers: pick the den entrance tile at a Cindersap
  waterfall or the river cliffs with the map probe; it stays a blank cliff until Episode 5.)
- **If the countdown runs out first:** on the full Hollow Moon night the Wizard's letter arrives at once: "I have put
  a sleeping charm on your hermit. It will hold for one more moon. One. -M.R." The player's Hollow Moon is set 7 nights ahead
  again. This happens once; after that the charm simply keeps holding (we never punish the player with a permanent loss).

### Scene 4.5: Abigail's promise

- **Id:** `SA_E4_Promise`
- **Trigger:** all three countdown objectives done. Enter Town between 6 PM and 10 PM, not raining, not on the player's full Hollow Moon night itself.
  If all three are done with fewer than 2 nights left, the player's Hollow Moon moves to 2 nights after this scene, so there is always a night between the promise and the climax.
- **Cast:** Abigail.
- **Location:** the graveyard at the south of Town (where Abigail likes to spend evenings). She is lining up tin cans on a gravestone wall.
- **Beats:** Abigail is practising with her slingshot. She misses twice, then hits three cans in a row. She talks about being scared. She makes you promise.
- **Direction**

  - **Music:** `mus_promise` (a quiet guitar piece, Abigail's own theme for the mod; it returns in scenes 5.6 and 6.5).
  - **Light:** sunset into dusk over the scene's length (the tint shifts warm orange to purple over 60 s of scene time).
  - **Staging:** five tin cans on the graveyard wall (row 141, tin can props: standing and knocked-over frames).
  - **Blocking:**
    1. Opens on Abigail aiming (row 100, aim). She shoots (row 100, shoot): a miss, the pebble pings off the wall (`sfx_ping`). A second miss.
    2. The farmer arrives; she says her first line, turns, then fires three times without looking back: three cans fly
       off the wall one after another (row 141, knocked-over frames, `sfx_can_hit` x3).
    3. She sits on the wall (row 142, Abigail sitting on the wall, facing down), and the farmer sits beside her (farmer sitting frame).
    4. On "I'm so scared I can't sleep": she pulls her knees up (row 142, "knees up" frame). The music drops to a single held note.
    5. The pinky swear: a close-up card of two hands with pinkies hooked (row 143, full-screen card) for 2 s, `sfx_sparkle_soft`.
    6. Last line: she hops off the wall and walks backwards a few steps, waving, then turns and jogs home.
- **Dialogue:**
  - Abigail: "Don't watch. I'm terrible at this. ...Okay, you can watch now. I'm amazing at this.$h"
  - Abigail: "Linus told me about the den. Behind the waterfall. On the full moon."
  - Abigail: "I've wanted something like this my whole life, you know? Something real. Something that isn't just... this town."
  - Abigail: "And now it's here, and it's real, and I'm so scared I can't sleep.$s"
  - [?] Farmer:
    1. "I'm scared too." → Abigail: "...Good. I mean, not good. But good. It's less weird if we're both scared.$l" (+30 friendship)
    2. "We've got silver. We'll be fine." → Abigail: "Yeah. Silver. And a farmer with a sword. What could go wrong.$h" (+15 friendship)
    3. "You don't have to come." → Abigail: "Are you kidding? This is MY monster. I found it first.$a" (no change)
  - Abigail: "Promise me something. On the full moon, we go together. Nobody runs off alone. Nobody plays hero."
  - Abigail: "Promise?"
  - [?] Farmer:
    1. "I promise." → Abigail: "Pinky swear. No, seriously, give me your pinky.$h"
    2. "Only if you promise too." → Abigail: "...Fine. I promise. Pinky swear.$h"
  - Abigail: "Okay. Full moon. My place at eight. Bring the silver. Bring snacks. Mostly the silver."
- **Sets:** event seen. Quest `SA_Q4_Countdown` completes. Quest `SA_Q5_FullMoon`: "The Hollow Moon" / "You promised Abigail you'd face the Hollow Wolf together." / Objective: "Meet Abigail at her house at 8 PM when the Hollow Moon is full ({{nights}} nights)."
- **Done when:** event seen.
- **Play test:** with all three objectives done, entering Town at 7 PM plays the event; the quest counts the right nights, and moves the moon when it was 1 night away.
