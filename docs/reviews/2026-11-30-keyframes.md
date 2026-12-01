# Keyframe review, 2026-11-30 (main 819581f plus the story thread's local story code)

Pictures from `alchemy:keyframes-<id>` on the PC (`%LOCALAPPDATA%\StardewAlchemy\keyframes\<scene>\`). All 97 checks
passed, but the pictures show problems the checks didn't catch. Those checks are stricter now (ccbb4db).

**Limits of this run:** the game window was 3840x2160, so the game drew the whole map and the actors are tiny. Pictures
of lines were taken just before the box opened, so they show no dialogue. Both are fixed in ccbb4db: lines wait for
their box, and every moment also gets a close-up at Steam Deck framing.

## P.1 The bus stop (6:00 AM)

| # | Moment | Verdict |
| --- | --- | --- |
| 1 | arrive | Black frame (the warp fade). Retake: fixed in the kit. |
| 2 | farmer stops | OK: farmer at (20, 23) with ?, the werewolf hunched on the path at (29, 23). |
| 3 | werewolf sees you | OK: ! over the werewolf. |
| 4 | werewolf runs | Runs upright on two legs (walk frames). The direction says it drops onto all fours to run; that needs art. |
| 5 | what was that | OK: the farmer alone, "...What was THAT?" box. |

Scene-wide: daylight blue morning light, with no dusk tint (the direction's "if it is day, tint toward dusk 25%" isn't built).

## 1.1 Abigail's room (10:10 AM)

| # | Moment | Verdict |
| --- | --- | --- |
| 1 | start | The title card "Episode 1: Something in the Dark" shows. OK. |
| all | blocking | **Wrong room:** the farmer at (33-36, 10) and Abigail at (36-39, 9) are in the kitchen (top right), not Abigail's bedroom (top left). The current script puts them at (8, 8) and (6, 5), so this may already be fixed; retake to confirm. |
| all | light | The room is lit normally. The direction asks for curtains drawn and 20% dimmer, with a desk-lamp glow. |
| 4-14 | lines | No dialogue in the pictures (kit timing, fixed). |
| all | outfit | Abigail in her normal sprite (`Characters\Abigail`), no hat. OK. |

## 1.5 The stakeout (10:20 PM)

| # | Moment | Verdict |
| --- | --- | --- |
| all | light | **Daylight at 10:20 PM.** The script's `ambientLight 40 40 10` is a very weak night tint, so the ranch looks like noon. Use the game's own night light, or a much stronger value, and retake. The night check passed only because its threshold was too lax (fixed). |
| all | blocking | The farmer and Abigail stand in the open on the path in front of the ranch, not crouched behind Marnie's coop. |
| 5-6 | the werewolf appears | It comes out of the trees on the left and closes to (86, 18) beside them. OK. |
| 8-15 | after it runs | **It stays in sight:** after "It's gone. Into the forest" it stands on the path at (72, 18) until the end. Move it off screen or `warp` it away. No hen is carried (no hen prop or actor). |
| all | outfit | Abigail normal sprite, no hat. OK. |

## Retake

`alchemy:keyframes-bus-stop,alchemy:keyframes-abigail-room,alchemy:keyframes-stakeout` (launched run) after the
stakeout light and werewolf exit are fixed.

# Retake, 2026-11-30 21:00 (close-ups at Steam Deck framing, lines on screen)

All 74 checks pass. Pictures: `%LOCALAPPDATA%\StardewAlchemy\keyframes\<scene>\` (close-up plus `-whole`).

| Scene | Fixed | Still open |
| --- | --- | --- |
| P.1 Bus stop | The first picture is no longer black. The werewolf is hunched at the fence, startles with !, and runs off right; the thought box reads "...What was THAT?". | Runs upright (art). Its run ends on a blocked tile (45, 23) at the town edge (the preview warns; harmless, it's off screen). No dusk tint (not built). |
| 1.1 Abigail's room | Her real bedroom (top left). The farmer is in the doorway facing in, and Abigail at the desk with her back to the door. Normal outfit and portrait. The choice box shows the three answers. | The dimming is hard to see in the whole-house view; the close-ups look normally lit. The wall map, desk lamp and props aren't in yet (art rows 105-107). |
| 1.5 Stakeout | Night now: dark, with a lantern glow by the silo. The werewolf comes out of the trees on the left, closes in toward the ranch, and is gone after "It's gone." Abigail runs after it. | No hen is carried off (needs a prop or actor). They stand rather than crouch behind the coop (art pose). |

Kit: the picture for a question used to be named after Abigail's reply; it is now named "question: <choices>".

# Episodes 1-3 with the batch 6b art, 2026-11-30 21:40

8 scenes, 103 pictures. The only failed checks were "outfit Abigail default" on her own pose sheets, which now count
as her outfit (e40d852).

| Scene | Looks right | Off |
| --- | --- | --- |
| P.1 Bus stop | All five beats. | Nothing new. |
| 1.1 Abigail's room | Her bedroom, the pinned wall map, the books and the desk-lamp glow; she poses with the notebook. | Nothing. |
| 1.5 Stakeout | Night, the lantern by the silo, Abigail crouched (pose), the werewolf from the trees, then gone. | Still no hen carried off. |
| 2.x Wizard (lore) | Dim purple tower, the Wizard by the cauldron, the farmer facing him; the question shows its choices. | Nothing. |
| 3.x Wizard (warden) | Same staging, with the Wizard stepping left at "The thing in the forest". | Nothing. |
| 2.x Lake | Night at the mountain lake; Sam, Abigail and Sebastian all in place, with lines and portraits right. | First 7 pictures are whole-window (kit: Sam waiting at -99, -99 pulled the close-up off the map; fixed in cffdb89). One long line ("He's crouching... One, two...") was caught mid-typing (kit wait raised to 6 s). |
| 2.x Empty tent | Abigail and the farmer at Linus's tent. | **The campfire is burning** while Abigail says "His fire's cold". The torn tent flap (row 129), cold fire prop (row 130), claw marks on the tree (row 97) and blanket on the bush (row 131) are missing. "Look at the tree": no tree with marks is in the frame. Rain in the run is the save's weather, since the scene doesn't set any. |
| 3.x Linus returns | Linus, Abigail and the farmer on the path by the tent; the lines and the question are right. | Linus's bitten arm doesn't show (art?). Raining (the save's weather) again. |

Retake after the tent staging: `alchemy:keyframes-empty-tent,alchemy:keyframes-lake,alchemy:keyframes-stakeout`.

# Episodes 2-6 and the Witch, 2026-12-01

24 scenes photographed (`%LOCALAPPDATA%\StardewAlchemy\keyframes\<scene>\`). All checks pass after the kit fixes below.

| Scene | Looks right | Fixed | Still open |
| --- | --- | --- | --- |
| 2.6 Empty tent | Torn tent, cold fire, Abigail at the camp. | The cold fire, claw marks and blanket sorted behind the map's own fire and tree, so the fire still burned. | The tear is small in the close-up. |
| 3.4 Linus returns | Linus in his changing pose, the lines and the question. | Abigail stepped onto the farmer's tile; the farmer now stops a tile short. | Linus's bitten arm (art). |
| 4.3 Wizard brews / draught | Purple tower, green cauldron smoke, lines. | | |
| 4.4 Linus finds the den | Linus by his fire, lines. | Photographed in the save's rain; the kit now sets clear weather. | |
| 4.5 Promise | Graveyard at dusk, the pinky-swear lines and both questions. | | |
| 5.1 Abigail is gone | Pierre's shop, Caroline and Pierre, the question. | | |
| 5.3 Den entrance | The falls, the wolf stone, the crack opening. | Daylight in the pictures; the kit now photographs it at night, as the story plays it. | |
| 5.4 Confrontation / 5.6 Victory | Abigail, the wolf, the lines. | Near black (230 230 180 and 180 180 120); now 150 145 85, like the fight. The kit no longer restarts the confrontation for the victory, and the victory's "end newDay" no longer saves mid-run. | |
| 6.2 Linus is himself | Linus back to normal by his fire. | It used to fail: the confrontation's fight was left running in the den. | |
| 6.3 Wizard's lesson | The lesson and the cellar cauldron. | | |
| 6.4 Saloon | The whole town, every line. | | |
| 6.5 Notebook | Abigail's room, both questions. | | |
| 6.6 Epilogue | Night at the farmhouse. | Daylight before (kit). | |
| Witch (a, b) | The hut, the Witch's lines. | The farmer walked into the Witch; now stops a tile short. | |
