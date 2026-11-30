# Episode 6: Fur and Moonlight

Conventions, ids and rules: [00-conventions.md](00-conventions.md).

Goal: the morning after. Linus is free, Marnie gets her hens back, the town finally talks about it, the Witch turns the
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
- **`SA_L6_Witch`:**
  > Farmer,
  >
  > I felt it go. A hundred years I've listened to that poor thing howl at the wrong moon, and last night it finally
  > heard the right one.
  >
  > You did it kindly. Hester would have liked you.
  >
  > Bring me what it left behind. The old goat will open the way for you. Tell him I said please. It will annoy him.
  >
  > -The Witch
- **Sets:** quest `SA_Q6_Fur`: "What It Left Behind" / "The Witch wants to see the Hollow Wolf's fur." / Objective: "Ask the Wizard to send you to the Witch."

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

### Scene 6.3: The Witch's lesson

- **Id:** `SA_E6_WitchLesson`
- **Trigger:** enter the Wizard's tower carrying the Hollow Wolf Fur after `SA_L6_Witch`; the Wizard sends you (as in
  scene 3.2, shorter), then the event plays in the Witch's Hut.
- **Wizard (short):**
  - Wizard: "She said PLEASE? ...She's mocking me. I can tell. Fine. Go."
- **Cast:** the Witch.
- **Beats:** the Witch takes the fur and holds it up to the cauldron light. She drops one hair into the cauldron; it
  flares silver. She explains what the fur can do. She gives you the recipes, and a cauldron of your own.
- **Dialogue:**
  - Witch: "There it is. Pack-spirit fur. I haven't seen any in a century. Look at it shine."
  - Witch: "There's a little of the Hollow Wolf's strength still in it. Not its hunger. That went home with it. Just its strength."
  - Witch: "One hair of this in the right brew, and for one day a body can run as the pack ran. Fast feet. Sharp nose. Night eyes."
  - Witch: "A werewolf, the town would say. Silly word. But it'll do."
  - [?] Farmer:
    1. "Is it safe?" → Witch: "Safer than most of the things in my cupboard. You'll be yourself by morning. Probably.$h"
    2. "Teach me." → Witch: "Ha! Eager. Good. The eager ones learn fastest and blow up the least.$h"
  - Witch: "I'll teach you the Werewolf Draught. And the Wolfsbane Draught, so you can stop whenever you like."
  - Witch: "You'll need a proper cauldron. Not one of those dainty little kettles the young people use these days."
  - Witch: "Take my old one. It's been in the cellar since 1872. It knows what it's doing even if you don't."
  - Witch: "And farmer? A cauldron's only as strong as the place it lives. Make it a home. Candles. Herbs. A skull or two. You'll see."
- **Rewards:**
  - The **Witch's Cauldron** (placeable; the mod's main machine, see the design plan Phase 3).
  - Recipes: **Werewolf Draught** (needs 1 hair of Hollow Wolf Fur the first time; after that the fur is kept and
    each draught uses ingredients only), **Wolfsbane Draught**.
  - The Grimoire opens chapters 2-4 (The Werewolf, The Witch's Cauldron, The Witch's Room).
  - The Witch becomes a character you can visit (through the Wizard) for recipes later.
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
- **Trigger:** enter Pierre's General Store 9 AM to 9 PM after both `SA_E6_WitchLesson` and `SA_E6_Saloon`, Abigail at home.
- **Cast:** Abigail.
- **Beats:** her room. The map on the wall is now covered in crossed-out pins. She hands back the notebook, which has
  a new cover: the player's name under hers. A choice.
- **Dialogue:**
  - Abigail: "Hey, partner. Come in. Look, I took the map down. Well, I crossed everything out. Same thing.$h"
  - Abigail: "I want you to have this. The notebook. For real this time. I wrote your name on it. Under mine. Obviously."
  - Abigail: "The Witch told me what you can do with that fur. A werewolf draught. You're going to try it, aren't you?"
  - [?] Farmer:
    1. "Want to watch when I do?" → Abigail: "Are you KIDDING? Yes. A million times yes. I'll bring the camera.$h" (+30 friendship)
    2. "Maybe. Is that weird?" → Abigail: "It's the least weird thing that's happened this month.$h" (+15 friendship)
  - Abigail: "Hey, @? Thanks. For believing me. Back at the start, when nobody else did.$l"
  - Abigail: "If anything ever comes creeping out of those woods again... you know where to find me."
- **Rewards:** the notebook becomes "The Grimoire" (renamed item; same item, new name and description); +1 heart with Abigail (250 friendship, not past her normal cap).
- **Sets:** event seen. The story's main line is complete (`SA_F6_Complete`).

### Scene 6.6: The first full moon (epilogue)

- **Id:** `SA_E6_Epilogue`
- **Trigger:** the first time the player drinks a Werewolf Draught on a full moon night after `SA_F6_Complete`, outdoors
  on the Farm. (If they drink one on another night, nothing extra happens; the epilogue waits for a full moon.)
- **Beats:** the change plays as normal (see [werewolf-design.md](../werewolf-design.md)). The werewolf stands on the
  farm under the moon. It howls (the howl ability plays automatically). A pause. From very far away, a single howl
  answers. Then another, from a different direction. The werewolf's ears go up. Fade to the farmhouse lights.
- **Dialogue:**
  - Farmer (thought, after the answer): "...That wasn't the grey pack. That was something else."
  - Farmer (thought): "Something closer."
- **Sets:** event seen (`SA_E6_Epilogue`). A hook for a sequel; nothing else starts.
- **Play test (launched only):** goto 6.6 on a full moon at 9 PM, drink a draught on the farm, check the epilogue plays once.

## After the story

- Abigail's daily lines get a small set of story-aware chats ("Seen anything weird lately?", "I still dream about the den sometimes.").
- Marnie's ranch, Linus's camp and the den stay as the story left them.
- The rest of the mod (brews, pranks, the witch's room, more forms) opens from the Witch's lesson, as planned.
