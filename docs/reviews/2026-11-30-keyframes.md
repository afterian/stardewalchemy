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
