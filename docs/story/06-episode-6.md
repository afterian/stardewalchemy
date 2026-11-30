# Episode 6: Fur and Moonlight

Conventions, ids and rules: [00-conventions.md](00-conventions.md).

Goal: the morning after. Linus is free, Marnie gets her hens back, the town finally talks about it, the Wizard turns the
fur into your first real witchcraft, and Abigail gives you her notebook. The last scene sets up a sequel.

### Scene 6.1: Two letters

- **`SA_L6_Marnie`** (attached: 5 Large Eggs and 1 Heater):
  > @,
  >
  > Abigail knocked on my door at dawn with an armful of hens and a story I'll never believe and always believe.
  >
  > Hazel and Pepper and all the rest are home. Every one. Hazel laid an egg on my kitchen table this morning out of
  > pure cheek.
  >
  > Here's a little something. And the coop door is fixed, thank you very much.
  >
  > -Marnie
- **`SA_L6_Wizard`:**
  > Farmer,
  >
  > I felt it go. A hundred years and more that poor thing howled at the wrong moon, and last night it finally heard
  > the right one.
  >
  > You did it kindly. Hester would have liked you.
  >
  > Bring me what it left behind. There is something I have been meaning to give away for a very long time.
  >
  > -M. Rasmodius, Wizard
- **Sets:** quest `SA_Q6_Fur`: "What It Left Behind" / "The Wizard wants to see the Hollow Wolf's fur." / Objective: "Bring the fur to the Wizard's tower."

### Scene 6.2: Linus is himself

- **Id:** `SA_E6_LinusFree`
- **Trigger:** enter the Mountain map 6 AM to 6 PM the day after the fight.
- **Cast:** Linus.
- **Beats:** Linus is by his campfire, fire lit, cooking fish. He stands and stretches. No growl.
- **Dialogue:**
  - Linus: "@. Come sit. The fire's going again. It feels like the first fire I've ever lit."
  - Linus: "I woke up this morning and the ringing was gone. The smell of it was gone. Just... the ordinary forest again."
  - Linus: "And something else. Last night, right before dawn, I heard wolves. Far away, over the mountains. A whole pack, singing."
  - Linus: "I think it went home, @. I think you sent it home."
  - [?] Farmer:
    1. "Abigail did half the work." → Linus: "Then she has my thanks too. She has a good heart under all that purple.$h"
    2. "It wasn't angry. It was lost." → Linus: "Yes. I felt that, in the dark with it. I'm glad it isn't lost anymore.$h" (+20 Linus)
  - Linus: "Here. I caught it this morning. First fish of the rest of my life." (gives 1 Largemouth Bass)
- **Sets:** event seen; Linus's story state cleared for good.

### Scene 6.3: The Wizard's lesson

- **Id:** `SA_E6_WizardLesson`
- **Trigger:** enter the Wizard's tower 6 AM to 11 PM carrying the Hollow Wolf Fur, after `SA_L6_Wizard`.
- **Cast:** the Wizard.
- **Beats:** the Wizard takes the fur and holds it up to the cauldron light. He drops one hair into his cauldron; it
  flares silver. He explains what the fur can do, teaches the recipes, and has an old cauldron hauled up from his cellar
  for you.
- **Dialogue:**
  - Wizard: "There it is. Pack-spirit fur. I have not seen any in a century. Look at it shine."
  - Wizard: "There is a little of the Hollow Wolf's strength still in it. Not its hunger. That went home with it. Only its strength."
  - Wizard: "One hair of this in the right brew, and for one day a body can run as the pack ran. Fast feet. Sharp nose. Night eyes."
  - Wizard: "A werewolf, the town would say. A vulgar word. But it will do."
  - [?] Farmer:
    1. "Is it safe?" → Wizard: "Safer than most of the things on my shelves. You will be yourself by morning. Probably.$u"
    2. "Teach me." → Wizard: "Eager. Good. The eager ones learn quickest, and explode the least.$u"
  - Wizard: "I will teach you the Werewolf Draught. And the Wolfsbane Draught, so you may stop whenever you wish."
  - Wizard: "You will need a proper cauldron. Not a teakettle. A witch's cauldron, iron and old and stubborn."
  - Wizard: "There is one in my cellar. It has been waiting longer than I have. Take it. It knows what it is doing, even if you do not."
  - Wizard: "And farmer? A cauldron is only as strong as the place it lives. Make it a home. Candles. Herbs. A skull or two. You will see."
- **Rewards:**
  - The **Witch's Cauldron** (placeable; the mod's main machine, see the design plan Phase 3).
  - Recipes: **Werewolf Draught** (needs 1 hair of Hollow Wolf Fur the first time; after that the fur is kept and
    each draught uses ingredients only), **Wolfsbane Draught**.
  - The Grimoire opens chapters 2-4 (The Werewolf, The Witch's Cauldron, The Witch's Room).
- **Sets:** event seen; quest `SA_Q6_Fur` completes.

### Scene 6.4: The town talks

- **Id:** `SA_E6_Saloon`
- **Trigger:** enter the Saloon 7 PM to 11 PM, any day after `SA_E6_LinusFree`, not on a festival day.
- **Cast:** Gus, Lewis, Marnie, Shane, Pam, Abigail, Linus (yes, in the Saloon, for once), Sebastian, Sam.
- **Beats:** the Saloon is full and loud. Everyone turns when the farmer walks in. A cheer. Lewis tries to make a speech.
- **Dialogue:**
  - Gus: "There they are! The hero of the hen house!$h"
  - Lewis: "Ahem. Yes. Ahem. As mayor, I would like to say... that I may have been slightly wrong. About the foxes."
  - Marnie: "SLIGHTLY, Lewis?"
  - Lewis: "...Considerably wrong. Thank you, @. And Abigail. Pelican Town owes you a great deal."
  - Shane: "Told you it wasn't a bear.$h"
  - Pam: "You said it WAS a bear, Shane."
  - Shane: "...Told you it wasn't a FOX."
  - Sam: "Did it have glowing eyes? Did you hit it with a sword? Did it explode?"
  - Abigail: "Yes, yes, and kind of. It went home, Sam. To its family. It was sort of beautiful, actually."
  - Sebastian: "...So I'm officially not a werewolf, then."
  - Abigail: "The jury's still out on that one.$h"
  - Linus: "To @ and Abigail. And to the grey wolves, wherever they're running tonight."
  - *Everyone raises a glass.*
- **Rewards:** +50 friendship with every villager in the scene. Gus gives a free Pizza.
- **Sets:** event seen.

### Scene 6.5: Abigail's notebook

- **Id:** `SA_E6_Notebook`
- **Trigger:** enter Pierre's General Store 9 AM to 9 PM after both `SA_E6_WizardLesson` and `SA_E6_Saloon`, Abigail at home.
- **Cast:** Abigail.
- **Beats:** her room. The map on the wall is now covered in crossed-out pins. She hands back the notebook, which has
  a new cover: the player's name under hers. A choice.
- **Dialogue:**
  - Abigail: "Hey, partner. Come in. Look, I took the map down. Well, I crossed everything out. Same thing.$h"
  - Abigail: "I want you to have this. The notebook. For real this time. I wrote your name on it. Under mine. Obviously."
  - Abigail: "The Wizard told me what you can do with that fur. A werewolf draught. You're going to try it, aren't you?"
  - [?] Farmer:
    1. "Want to watch when I do?" → Abigail: "Are you KIDDING? Yes. A million times yes. I'll bring the camera.$h" (+30 friendship)
    2. "Maybe. Is that weird?" → Abigail: "It's the least weird thing that's happened this month.$h" (+15 friendship)
  - Abigail: "Hey, @? Thanks. For believing me. Back at the start, when nobody else did.$l"
  - Abigail: "If anything ever comes creeping out of those woods again... you know where to find me."
- **Rewards:** the notebook becomes "The Grimoire" (renamed item; same item, new name and description); +1 heart with Abigail (250 friendship, not past her normal cap).
- **Sets:** event seen. The story's main line is complete (`SA_F6_Complete`).

### Scene 6.6: The first Hollow Moon (epilogue)

- **Id:** `SA_E6_Epilogue`
- **Trigger:** the first time the player drinks a Werewolf Draught on one of their full Hollow Moon nights after
  `SA_F6_Complete`, outdoors on the Farm. (Their cycle carries on every 14 days from the fight night. If they drink one
  on another night, nothing extra happens; the epilogue waits for their next full Hollow Moon.)
- **Beats:** the change plays as normal (see [werewolf-design.md](../werewolf-design.md)). The werewolf stands on the
  farm under the moon. It howls (the howl ability plays automatically). A pause. From very far away, a single howl
  answers. Then another, from a different direction. The werewolf's ears go up. Fade to the farmhouse lights.
- **Dialogue:**
  - Farmer (thought, after the answer): "...That wasn't the grey pack. That was something else."
  - Farmer (thought): "Something closer."
- **Sets:** event seen (`SA_E6_Epilogue`). A hook for a sequel; nothing else starts.
- **Play test (launched only):** goto 6.6 on the player's full Hollow Moon at 9 PM, drink a draught on the farm, check the epilogue plays once.

## Optional: the Witch remembers

The Witch is a mid-to-late-game character in vanilla, so she is never needed and never mentioned until the player has
met her in the base game. This one scene adds to the story for players who do meet her, whenever that is.

- **Id:** `SA_EX_WitchRemembers`
- **Trigger:** the player has met the Witch in the base game (they have been inside the Witch's Hut, `WitchHut`, the
  vanilla way), and has reached at least scene 3.2 of this story. It plays the first time they enter the Witch's Hut
  after both are true: during the story or long after it. The story never moves the player to the swamp and never
  changes how vanilla reaches it.
- **Cast:** the Witch (art list rows 53 and 85; only needed for this scene and later optional brews).
- **Two versions**, picked by how far the player is:

**A. During the story (scenes 3.2 to 5.6 reached, fight not won yet):**
  - Witch: "You've got that old fool Rasmodius's wolfsbane on your boots. And something else. Grey fur. Pack-spirit fur."
  - Witch: "So the seal broke. I told Hester a charm wouldn't hold forever. She never did listen to me."
  - Witch: "Listen, farmer. The Wizard will tell you silver and wolfsbane. He's right. But he won't tell you the most important thing, because he doesn't know it."
  - Witch: "It isn't angry. It's listening for its pack. Fight it in the moonlight, and it might hear them again."
  - Witch: "Here. Take this. It'll help you in the dark." *(gives 1 Witch's Lantern Brew: night vision for one night; a bonus, never needed)*
  - *Sets `SA_FX_WitchTip`. In scene 5.6 the Hollow Wolf's last line gets one extra line: "THE OLD WOMAN WAS RIGHT. THEY... NEVER STOPPED CALLING."*

**B. After the story (fight won):**
  - Witch: "So you're the one who sent the Hollow Wolf home. I heard the whole pack sing about it, clear over the mountains."
  - Witch: "Hester Crane tried a hundred years ago. She couldn't do it. Too kind. You were kind AND stubborn. That's the trick."
  - Witch: "That cauldron Rasmodius gave you? That was mine, once. He 'borrowed' it in 1872. Tell him I want the lid back."
  - Witch: "Come back any time. I know a few brews he doesn't. Nastier ones. Funnier ones."
  - *Sets `SA_FX_WitchMet`. Unlocks the Witch as a recipe source for the later prank brews (design plan Phase 5), as a bonus: every prank brew can also be learned without her.*

- **Rules:** neither version gates anything in the main line; the main line never refers back to them except the one
  extra line above. If the mod is added to a save where the player already knows the Witch, version A or B plays the first
  time they visit her once the story has reached 3.2.
- **Play test:** a save that has visited the Witch's Hut and is at scene 4.1 plays version A on entering; one that has won
  the fight plays version B; a save that has never visited her sees no mention of her anywhere in the story.

## After the story

- Abigail's daily lines get a small set of story-aware chats ("Seen anything weird lately?", "I still dream about the den sometimes.").
- Marnie's ranch, Linus's camp and the den stay as the story left them.
- The rest of the mod (brews, pranks, the witch's room, more forms) opens from the Wizard's lesson, as planned.
