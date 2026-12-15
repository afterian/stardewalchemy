# Stardew Alchemy - Sound and music list

Every music track and sound the story script asks for ([docs/story](story/00-conventions.md)). Like the art list, each
row says what the code needs: the id, the kind, how long, whether it loops, and where it plays. How it sounds is the
audio team's call. Until a file exists, the code uses the vanilla fallback listed, so nothing is ever silent by mistake.

- Files: `audio/music/<id>.ogg` and `audio/sfx/<id>.ogg` (or `.wav`), 44.1 kHz, mono for sounds, stereo for music.
- Music loops cleanly at its end unless "once" is given. Sounds are short and dry; the game adds no reverb.
- The vanilla fallback names are a first guess: the engineer checks each against the game's sound bank and picks the nearest real cue.

## Music

| Id | Length | Loops | Plays in | Vanilla fallback |
| --- | --- | --- | --- | --- |
| `mus_episode_sting` | 3-4 s | once | Each episode's title card | `none` (silence) |
| `mus_episode_sting_dark` | 3-4 s | once | Episode 5's title card | `none` |
| `mus_hollow_sting` | 4-6 s | once | The bus stop reveal (P.1), the very end (6.6) | `none` |
| `mus_mystery_light` | 1-2 min | yes | Abigail's room (1.1), the witness talks | `springtown` |
| `mus_old_valley` | 2 min | yes | The Hollow Wolf's theme: the Wizard's vision (2.2), the warden (3.2), Linus (3.4, 4.4, 6.2), the ending (5.6). Needs three moods from one melody: gentle, fragile and full | `woodsTheme` |
| `mus_old_valley_box` | 1 min | yes | Reading Hester's pages (3.1): the same melody as a music box | `none` |
| `mus_comedy_sneak` | 30-60 s | yes | Sneaking up on Sebastian (2.5) | `none` |
| `mus_starlight` | 1-2 min | yes | The meteor shower at the lake (2.5) | `night_market` |
| `mus_dread_low` | 1 min | yes | Linus missing (2.6), Linus bitten (3.4), Abigail gone (5.1) | `none` |
| `mus_promise` | 1-2 min | yes | Abigail's theme: the promise (4.5), after the fight (5.6), the notebook (6.5) | `AbigailFlute` |
| `mus_chase` | 1-2 min | yes | The full Hollow Moon chase (5.1-5.2) | `tribal` |
| `mus_combat_sting` | 2 s | once | The shadow wolves appear (5.2) | `none` |
| `mus_hollow_choir` | 20-30 s | yes | The den before the fight (5.4) | `none` |
| `mus_boss_hollow_intro` | 8-12 s | once, leads into the next | The Hollow Wolf's reveal (5.4) | `none` |
| `mus_boss_hollow` | 2-3 min | yes | The fight (5.5), in three layers (act 1, act 2, act 3) that the code crossfades | `cowboy_boss` |
| `mus_witchcraft` | 2 min | yes | The Wizard's lesson (6.3); after that, music at the Witch's Cauldron | `WizardSong` |
| `mus_witchcraft_witch` | 1 min | yes | The optional Witch scene | `WizardSong` |
| `mus_celebration` | 1-2 min | yes | The Saloon gathering (6.4) | `Saloon1` |

## Ambience

| Id | Length | Loops | Plays in | Vanilla fallback |
| --- | --- | --- | --- | --- |
| `amb_evening_wind` | 30 s | yes | The bus stop (P.1) | wind (`wind`) |
| `amb_crickets` | 30 s | yes | The stakeout (1.5) | crickets (`cricket`) |
| `amb_forest_night` | 60 s | yes | Night in Cindersap (2.3, 5.2) | crickets |
| `amb_waterfall_close` | 30 s | yes | Behind the waterfall (5.3) | `waterfall` |
| `amb_birds_morning` | 30 s | yes | Linus after the draught (4.4) | birds (`SpringBirds`) |
| `amb_crowd_cheer` | 20 s | yes | The Saloon (6.4) | Saloon ambience |

## Sounds

| Id | Length | Plays in | Vanilla fallback |
| --- | --- | --- | --- |
| `sfx_howl_far` | 2-3 s | Far off: the fur (P.0), the epilogue (6.6) | `dog_bark` pitched down |
| `sfx_howl_far_alt` | 2-3 s | A second, different far voice (6.6) | `dog_bark` |
| `sfx_howl_near` | 2-3 s | Close: the river (2.3), the den (5.3) | `dog_bark` |
| `sfx_wolf_growl_low` | 1-2 s | The bus stop (P.1), Linus's growl (3.4) | `dog_bark` pitched down |
| `sfx_spirit_voice` | 1 s | The echo after each Hollow Wolf line (5.4, 5.6) | `ghost` |
| `sfx_spirit_howl` | 3-4 s | The Hollow Wolf answers its pack (5.6) | `dog_bark` |
| `sfx_shadow_rise` | 1 s | Shadow wolves rising (5.2) | `shadowpeep` |
| `sfx_hit_heavy` | 0.3 s | A hit on the wolf in moonlight (5.5) | `hitEnemy` |
| `sfx_hit_shadow` | 0.3 s | A hit on the wolf in the dark (5.5) | `slimeHit` |
| `sfx_clue_found` | 1 s | Every clue found or talk finished | `discoverMineral` |
| `sfx_moon_unlock` | 1.5 s | The Hollow Moon appears (2.2), a map marker added (4.4) | `yoba` |
| `sfx_letter_creak` | 1 s | Opening a story letter | `newArtifact` |
| `sfx_heartbeat_slow` | 1 s | The stakeout (1.5) | `none` |
| `sfx_floor_creak` | 0.5 s | Abigail's room (1.1) | `woodyStep` |
| `sfx_door_bang` | 0.5 s | The coop door (1.5) | `doorClose` |
| `sfx_hens_panic` | 2 s | The coop (1.5) | `cluck` |
| `sfx_paper` | 0.5 s | The Wizard reading (3.2) | `shwip` |
| `sfx_cough` | 1 s | The Wizard's smoke (4.3) | `none` |
| `sfx_cauldron_bubble` | 2 s, loops | The Wizard brewing (4.3) | `bubbles` |
| `sfx_cauldron_land` | 1 s | The cauldron rising from the cellar (6.3) | `boulderBreak` |
| `sfx_anvil_ring` | 1 s | Clint's silver shot (4.1) | `clank` |
| `sfx_ping` | 0.3 s | A slingshot miss (4.5) | `hitEnemy` |
| `sfx_can_hit` | 0.3 s | A tin can knocked off (4.5) | `clank` |
| `sfx_plop` | 0.3 s | A pebble in the lake (2.5) | `dropItemInWater` |
| `sfx_sparkle_soft` | 1 s | The pinky swear (4.5) | `yoba` |
| `sfx_crowd_cheers` | 2 s | "Cheers!" in the Saloon (6.4) | `reward` |
| `sfx_wolf_levelup` | 1-2 s | The wolf reaches a new level (docs/wolf-levels.md); a bark follows in wolf form | `achievement`, then `dog_bark` |
| `sfx_wolf_moonfang` | 1 s | Moonfang's shockwave landing (wolf level 10) | `thunder_small` |
| `sfx_fur_shed` | 0.3 s | A werewolf sheds a tuft of wolf fur | `leafrustle` |
| `sfx_fart` | 0.4-0.8 s | Every Super Fart Bomb fart, all day; a few takes would be nice (the code varies the pitch) | `slimeHit`, pitched down at random |
| `sfx_stink_flies` | 1-2 s | Now and then over someone pranked with Ultra Smelling | `flybuzzing` (none if the game lacks it) |
| `sfx_stink_splash` | 0.5 s | Ultra Smelling poured on someone | `slosh` |
