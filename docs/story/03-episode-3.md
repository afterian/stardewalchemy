# Episode 3: The Warden's Pages

Conventions, ids and rules: [00-conventions.md](00-conventions.md).

Goal: three torn pages from an old wolf warden's diary lead you back to the Wizard, who knew her. He tells you what
the creature really is. Then Linus comes back, bitten and changing, and the clock starts.

The Witch is **not** part of the main line (in vanilla she is a mid-to-late-game character). Her optional scene is in
[06-episode-6.md](06-episode-6.md#optional-the-witch-remembers): it plays only if and when the player has met her in the
base game, before or after the story, and the story never mentions her before that.

### Scene 3.1: The torn diary pages (gameplay)

Three readable items. Using one from the backpack shows its text in a letter-style box (art: `letter-moonlit` background)
and adds it to the Grimoire's Mystery chapter.

- **Direction**

  - Each page opens in a letter box on aged paper (row 11, frame 4 "Hester": yellowed, water-stained, with a pressed
    wolfsbane flower in the corner on page III). Page text is shown line by line (code: typewriter speed 2x slower than
    normal), with `mus_old_valley` in its music-box form (`mus_old_valley_box`) while reading.
  - After page III closes, a 2 s vision card fades in and out: a woman in a long coat with a lantern, standing at a
    waterfall, seen from behind (row 121, card 4). No dialogue.
| Page | Where | How |
| --- | --- | --- |
| `SA_HunterPage1` | By Linus's empty tent (Mountain) | Clue sparkle, appears in scene 2.6 |
| `SA_HunterPage2` | The Saloon | Walk in while `SA_Q3_Linus` is active: Gus calls you over to the bar (scene 3.1c below) |
| `SA_HunterPage3` | The Museum | Walk in while `SA_Q3_Linus` is active: Gunther calls you over (scene 3.1b below) |

- **Gus** (gives page II): "@, hold on. Abigail said you're looking into all this. I found this stuffed behind the old cellar shelf when I was clearing it out last year. Looks like a page from somebody's journal. Real old. I almost threw it out."
- **Gunther** (gives page III): "Ah, @. I believe I have something for your... investigation. This page came in a box of donated papers decades ago. I never knew what to make of it. It speaks of wolves. And of a 'tower by the forest.' Perhaps it means something to you."

#### Scenes 3.1b and 3.1c: Gunther and Gus call you over

- **Ids:** `SA_E3_GuntherPage` (museum, page III), `SA_E3_GusPage` (Saloon, page II)
- **Trigger:** enter the museum (open 8 AM to 6 PM) or the Saloon (Gus behind the bar from noon) after scene 2.6, before
  that page, with the villager in the room. Both stand behind a counter and can't be reached to talk to (play tester and
  play test, 2026-12-08), so these replace the talks. Saves already stuck at this step get the scene on their next visit.
- **Beats:** the villager looks up ("!") and calls you over (Gunther: "@! Over here, if you have a moment."; Gus: "@! Got
  a second? Come on over to the bar."). The farmer walks up to the counter. He turns to the shelf behind him, a paper
  rustle, turns back and gives his line above, then the page.
- **Art:** none new (base-game Gunther, the page item's existing art).

**Page I:**
> *Third winter in the valley.*
>
> The last of the grey wolves went over the pass today. The town rang the church bell and cheered.
> I did not cheer. I have hunted them for six years and I did not cheer.
>
> That night something howled from the forest. It was not a wolf. I know every wolf's voice.
> It sounded like the whole pack at once, and none of them.
>
> *- H.C., warden*

**Page II:**
> It takes the hens first. Then a calf from the Pell farm. Then the miller's dog.
>
> The young wizard in the tower by the forest says it is the pack's own spirit, left behind when they went.
> A spirit without its pack goes hollow, he says. And a hollow thing will fill itself.
>
> She says it will want a pack again. And it will make one. One bite under a full moon.
>
> *- H.C.*

**Page III:**
> I went to the tower again. The wizard gave me wolfsbane and silver, and a charm to seal a door.
>
> I found it in the den behind the falling water. I had it cornered, and I could not do it.
> It only wanted to go home. It only wanted its pack.
>
> So I sealed the den with his charm and left the valley for good.
>
> If you are reading this, the seal has broken. Go to the tower. Do what I could not, but do it kindly.
>
> *- Hester Crane, last warden of the valley*

- **Done when:** all three pages read (flags `SA_F3_Page1..3`). Quest `SA_Q3_Linus` updates: "The pages mention a wizard in a tower by the forest. Ask the Wizard."

### Scene 3.2: The Wizard and the warden

- **Id:** `SA_E3_WizardWarden`
- **Trigger:** enter the Wizard's tower 6 AM to 11 PM with all three pages read.
- **Cast:** the Wizard.
- **Beats:** the Wizard reads the pages in silence. He takes a small cracked stone charm with a carved wolf from a
  shelf (the twin of the den's seal). He tells you the rest of the story Hester never wrote down, and gives you
  wolfsbane seeds.
- **Direction**

  - **Title card:** "Episode 3: The Warden's Pages" (row 104, card 3), with `mus_episode_sting`.
  - **Music:** silence while he reads; `mus_old_valley` from "Hester Crane." onward.
  - **Light:** the tower's candles; a single shaft of daylight (or moonlight at night) through the window falls on the
    shelf he walks to (code: a light source, row 94 reused small).
  - **Blocking:**
    1. The farmer hands over the pages (item pop). The Wizard reads in silence for 3 s, pages rustling (`sfx_paper`).
    2. He sets them down slowly, walks to the shelf, and takes down the cracked wolf charm (row 132, charm prop, held).
    3. On "I was young once. Briefly.": the vision card of a young wizard handing a charm to Hester (row 121, card 5), 2.5 s.
    4. On "She chose the charm": he turns the charm over in his hand; it catches the light (sparkle).
    5. On "The thing in the forest": the room dims; green smoke; the Hollow Wolf's shape forms in the smoke for 2 s
       (row 133, smoke silhouette of the Hollow Wolf, 6 frames), then breaks apart when he waves his hand.
    6. Seeds: the Wizard tosses a small pouch; the farmer catches it (item pop with the seed icon).
- **Dialogue:**
  - Wizard: "Hester Crane. I have not heard that name in a very long time."
  - Wizard: "Yes. The 'young wizard in the tower' is me. Do not look so surprised. I was young once. Briefly."
  - Wizard: "She came to me when the hens began to vanish. A warden who could not bring herself to harm the thing she was set to guard."
  - Wizard: "I gave her wolfsbane, and silver, and a charm to seal the den. She chose the charm. I have always wondered if she chose right."
  - Wizard: "The thing in the forest is the Hollow Wolf. The spirit of the last grey pack. Old as the mountain, gentle as moss, once."
  - Wizard: "Left behind, alone, it went hollow. And for a pack spirit, loneliness is a kind of hunger."
  - Wizard: "It took the hens because hens are easy. And now it has taken your hermit."
  - [?] Farmer:
    1. "Is Linus alive?" → Wizard: "Oh, he is alive. It does not want him dead. It wants him PACK.$u" → continues.
    2. "Why Linus?" → Wizard: "He lives in the wild and speaks to owls. To a wolf spirit, that is halfway to family already.$u" → continues.
  - Wizard: "One bite under the full Hollow Moon and he becomes its pack for good. Grey and four-legged and never coming home."
  - Wizard: "It will keep him close until then. That is your time. Not a great deal of it."
  - Wizard: "You will need three things. Silver, to make it stand still. Wolfsbane, to keep your hermit himself. And the den, behind the falling water in Cindersap."
  - Wizard: "Here. Wolfsbane seeds. They grow in shade and spite. Plant them somewhere dark."
  - Wizard: "And take the purple-haired one with you. The one who leaves salt circles around her father's shop. She has the right instincts."
- **Rewards:** 5 `SA_Wolfsbane` seeds (the crop grows in 6 days, any season, indoors or in shade; if the player can't
  plant yet, the Wizard's letter in Episode 4 gives 3 grown Wolfsbane instead). Quest `SA_Q3_Linus` updates: "The Wizard says Linus is alive."
- **Done when:** event seen.
- **Play test:** with the three pages read, entering the tower plays the event and gives the seeds; nothing warps the player anywhere.

### Scene 3.4: Linus comes back

- **Id:** `SA_E3_LinusReturns`
- **Trigger:** the morning after `SA_E3_WizardWarden`, enter the Mountain map 6 AM to 2 PM.
- **For this player:** Linus is visible again from this day on (the missing flag clears), but to them he is changing
  (portrait set "changing" and an unsteady walk until Episode 4's draught; art list). Other players see Linus as usual.
- **Cast:** Linus, Abigail.
- **Beats:** Abigail is kneeling beside Linus at the tree line. Linus is shaking, wrapped in a torn blanket. He has a
  bandage on his arm. He looks up; his eyes flash yellow for a moment. He growls without meaning to, and is horrified.
- **Direction**

  - **Music:** `mus_dread_low`, softening into a fragile version of `mus_old_valley` on Linus's "It sang to me".
  - **Light:** early morning mist (row 112 fog overlay, heavier), sunlight breaking through at the end of the scene.
  - **Blocking:**
    1. Opens on the tree line: Abigail kneels beside Linus (row 113 kneel; row 99 Linus sitting wrapped in the blanket, shaking 2-frame loop).
    2. The farmer runs over (speed up). Camera closes in on the three of them.
    3. On "picked me up. Like a mother wolf picks up a pup": a short vision card (row 121, card 6: a wolf shape carrying
       a small figure into falling water), 2 s, through the mist.
    4. The growl: Linus's eyes flash yellow (row 99, eye-flash overlay), a low growl (`sfx_wolf_growl_low`), the screen
       pulses red-dark at the edges once (row 134, vignette). He claps a hand over his mouth (row 99, "hand over mouth" frame). Abigail flinches back a step.
    5. On "Seven nights.": the moon icon by the clock glows and shows the countdown "7" under it for 3 s (code; row 98).
    6. Last line: Abigail looks at the farmer (*...* emote), then the sun breaks through and the mist thins.
- **Dialogue:**
  - Abigail: "@! Over here! He just walked out of the trees an hour ago. He can barely stand.$s"
  - Linus: "@... it's alright. I'm alright. Mostly. I think."
  - Linus: "It came into the tent. It didn't hurt me. It just... picked me up. Like a mother wolf picks up a pup."
  - Linus: "It kept me in the dark somewhere. Somewhere wet, with falling water. It brought me fish. It sang to me. If you can call it singing."
  - Linus: "Last night it bit my arm. Not hard. Almost gently. And then it let me go."
  - *(Linus's eyes flash; a low growl; he claps a hand over his mouth)*
  - Linus: "...That wasn't me. That sound. That wasn't me.$s"
  - [?] Farmer:
    1. "We know what's happening. We'll fix it." → Linus: "...Thank you, @. I believe you.$h" (+25 friendship with Linus)
    2. "The Wizard told us everything." → Abigail: "You went to the creepy tower WITHOUT me? Again?$a" Linus: "Abigail. Focus.$u" (+10 friendship with Abigail)
  - Abigail: "The Wizard said the full moon. That Hollow Moon thing you can see. How long have we got?"
  - [?] Farmer: "Seven nights." *(the story sets this player's next full Hollow Moon 7 nights from today)*
  - Abigail: "Seven nights. So we get silver. We get wolfsbane. We find the den. We save Linus."
  - Abigail: "Easy. Totally easy. ...I'm going to be sick.$s"
- **Sets:** event seen. Quest `SA_Q3_Linus` completes. New quest `SA_Q4_Countdown` (type: shows a countdown):
  "Before the Hollow Moon" / "The Hollow Wolf will claim Linus when the Hollow Moon is full." / Objectives: "Get silver from Clint", "Grow wolfsbane", "Help Linus", with "{{nights}} nights until the Hollow Moon."
  The countdown is this player's: 7 nights from this scene, whatever the date. It never ends the quest by itself: if the
  player isn't ready, Linus holds on with the Wizard's charm (scene 4.4 note) and the moon is set 7 nights ahead again.
- **Town reaction** (first chat of the day, once each, while Linus is changing):
  - Lewis: "Linus is back! See? I told everyone. Just wandered off. ...Why is he wearing a blanket in this weather?"
  - Marnie: "I took Linus a pot of soup. He ate it all in one go and then growled at the spoon. Is he alright, @?$s"
  - Robin: "Linus came by asking if I had any spare silver nails. Silver! I don't think he knows what he's asking for."
- **Play test:** the morning after the Wizard's scene, Linus shows for this player with the changing portrait; the event plays; the countdown says 7 nights, also when started on the 27th of a season and in year 2.
