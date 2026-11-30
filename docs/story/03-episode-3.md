# Episode 3: The Witch of the Swamp

Conventions, ids and rules: [00-conventions.md](00-conventions.md).

Goal: three torn pages from an old wolf warden's diary lead you, through the Wizard, to the Witch. She tells you what
the creature really is. Then Linus comes back, bitten and changing, and the clock starts.

### Scene 3.1: The torn diary pages (gameplay)

Three readable items. Using one from the backpack shows its text in a letter-style box (art: `letter-moonlit` background)
and adds it to the Grimoire's Mystery chapter.

| Page | Where | How |
| --- | --- | --- |
| `SA_HunterPage1` | By Linus's empty tent (Mountain) | Clue sparkle, appears in scene 2.6 |
| `SA_HunterPage2` | The Saloon | Talk to Gus while `SA_Q3_Linus` is active |
| `SA_HunterPage3` | The Museum | Talk to Gunther while `SA_Q3_Linus` is active |

- **Gus** (gives page II): "@, hold on. Abigail said you're looking into all this. I found this stuffed behind the old cellar shelf when I was clearing it out last year. Looks like a page from somebody's journal. Real old. I almost threw it out."
- **Gunther** (gives page III): "Ah, @. I believe I have something for your... investigation. This page came in a box of donated papers decades ago. I never knew what to make of it. It speaks of wolves. And of a 'hut in the black water.' Perhaps it means something to you."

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
> The old woman who lives in the black water says it is the pack's own spirit, left behind when they went.
> A spirit without its pack goes hollow, she says. And a hollow thing will fill itself.
>
> She says it will want a pack again. And it will make one. One bite under a full moon.
>
> *- H.C.*

**Page III:**
> I went to her hut in the black water, past the wizard's tower. She gave me wolfsbane and silver.
>
> I found it in the den behind the falling water. I had it cornered, and I could not do it.
> It only wanted to go home. It only wanted its pack.
>
> So I sealed the den with her charm and left the valley for good.
>
> If you are reading this, the seal has broken. Go to her. Do what I could not, but do it kindly.
>
> *- Hester Crane, last warden of the valley*

- **Done when:** all three pages read (flags `SA_F3_Page1..3`). Quest `SA_Q3_Linus` updates: "The pages mention a hut in the black water, past the Wizard's tower. Ask the Wizard."

### Scene 3.2: The Wizard sends you to the swamp

- **Id:** `SA_E3_WizardSends`
- **Trigger:** enter the Wizard's tower 6 AM to 6 PM with all three pages read.
- **Cast:** the Wizard.
- **Dialogue:**
  - Wizard: "Hester Crane. I have not heard that name in a very long time."
  - Wizard: "Yes, I knew her. Everyone who matters knew her. A warden who could not bring herself to harm the thing she was set to guard."
  - Wizard: "The hut in the black water belongs to an old acquaintance of mine. We do not... speak. There was an incident with a toad."
  - Wizard: "But she will speak to you. She has been waiting for someone to come asking about the wolves, I think. For a hundred years or so."
  - [?] Farmer:
    1. "A hundred years?" → Wizard: "Give or take a century. Witches are not famous for their punctuality.$u"
    2. "Is she dangerous?" → Wizard: "Extremely. Be polite. Do not touch the cauldron. Do not eat anything green.$u"
  - Wizard: "I will open the way. It will hold until dawn. Go now, and be quick."
  - *He raises his staff. A flash of purple; the screen fades.*
- **Then:** the farmer is warped to the Witch's Swamp (`WitchSwamp`) at the hut door, 8 PM (the clock jumps to 8 PM if
  earlier; if it is already later, it stays). The swamp is reachable this way only while the Episode 3-6 story needs it
  (vanilla access through the Wizard's basement is unchanged). A warp back to the Wizard's tower is offered at the swamp's exit until dawn.
- **Done when:** event seen.

### Scene 3.3: The Witch

- **Id:** `SA_E3_Witch`
- **Trigger:** enter the Witch's Hut (`WitchHut`) after `SA_E3_WizardSends`.
- **Cast:** the Witch (new character: portraits and a walking sheet, art list). She stays in her hut, at her cauldron.
- **Beats:** the Witch stirs the cauldron with her back to you. She turns. She reads the pages. She tells the truth
  about the creature. She tells you about Linus. She gives wolfsbane seeds and asks you to come back.
- **Dialogue:**
  - Witch: "Well, well. A farmer. In my swamp. Smelling of chicken feed and that old fool's tower.$h"
  - Witch: "Don't stand there gawping like a frog. Come in, come in. Wipe your boots. Or don't. It's a swamp."
  - Witch: "You've got Hester's pages. I can smell her ink from here. So the seal finally broke."
  - Witch: "Sit. I'll tell you what Hester never wrote down."
  - Witch: "The thing in the forest is the Hollow Wolf. The spirit of the last grey pack. Old as the mountain, gentle as moss, once."
  - Witch: "When the wolves were driven out, it was left behind. Alone. And loneliness, for a pack spirit, is a kind of hunger."
  - Witch: "It took the hens because hens are easy. It took the dog because dogs are almost wolves. And now it has taken your hermit."
  - [?] Farmer:
    1. "Is Linus alive?" → Witch: "Oh, he's alive. It doesn't want him dead. It wants him PACK.$s" → continues.
    2. "Why Linus?" → Witch: "Because he lives in the wild and talks to owls. To a wolf spirit, that's halfway to family already.$u" → continues.
  - Witch: "One bite under the full moon and he becomes its pack for good. Grey and four-legged and never coming home."
  - Witch: "It will keep him close until the moon is full. That's your time. Not a lot of it."
  - Witch: "You'll need three things. Silver, to make it stand still. Wolfsbane, to keep your hermit himself. And the den, behind the falling water in Cindersap."
  - Witch: "Here. Wolfsbane seeds. They grow in shade and spite. Plant them somewhere dark."
  - Witch: "And bring your friend next time. The purple-haired one who keeps leaving salt circles around her house. She has the right instincts.$h"
  - Witch: "Now go. Dawn's coming, and that old goat's door won't hold."
- **Rewards:** 5 `SA_Wolfsbane` seeds (the crop grows in 6 days, any season, indoors or in shade; if the player can't
  plant yet, the Witch's letter in Episode 4 gives 3 grown Wolfsbane instead). Quest `SA_Q3_Linus` updates: "The Witch says Linus is alive."
- **Done when:** event seen.

### Scene 3.4: Linus comes back

- **Id:** `SA_E3_LinusReturns`
- **Trigger:** the morning after `SA_E3_Witch`, enter the Mountain map 6 AM to 2 PM.
- **World:** Linus is back from this day on (the missing flag clears), but he is changing (portrait set "changing" and
  an unsteady walk until Episode 4's draught; art list).
- **Cast:** Linus, Abigail.
- **Beats:** Abigail is kneeling beside Linus at the tree line. Linus is shaking, wrapped in a torn blanket. He has a
  bandage on his arm. He looks up; his eyes flash yellow for a moment. He growls without meaning to, and is horrified.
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
    2. "The Witch told us everything." → Abigail: "The WITCH? You met a WITCH? Without ME?$a" Linus: "Abigail. Focus.$u" (+10 friendship with Abigail)
  - Abigail: "The Witch said the full moon. Right? That's how long we've got."
  - Abigail: "The next full moon is in {{daysToCountdown}} days. So we get silver. We get wolfsbane. We find the den. We save Linus."
  - Abigail: "Easy. Totally easy. ...I'm going to be sick.$s"
- **Sets:** event seen. Quest `SA_Q3_Linus` completes. New quest `SA_Q4_Countdown` (type: shows a countdown):
  "Before the Full Moon" / "The Hollow Wolf will claim Linus on the next full moon." / Objectives: "Get silver from Clint", "Grow wolfsbane", "Help Linus", with "{{days}} days until the full moon."
  The countdown targets the next full moon at least 5 days away and never ends the quest by itself: if the player isn't
  ready, Linus holds on with the Witch's help (scene 4.4 note), and the climax waits for the next full moon after all three are done.
- **Town reaction** (first chat of the day, once each, while Linus is changing):
  - Lewis: "Linus is back! See? I told everyone. Just wandered off. ...Why is he wearing a blanket in this weather?"
  - Marnie: "I took Linus a pot of soup. He ate it all in one go and then growled at the spoon. Is he alright, @?$s"
  - Robin: "Linus came by asking if I had any spare silver nails. Silver! I don't think he knows what he's asking for."
- **Play test:** the morning after the Witch, Linus is on the Mountain map with the changing portrait; the event plays; the countdown quest shows the right number of days for a mid-season and an end-of-season start.
