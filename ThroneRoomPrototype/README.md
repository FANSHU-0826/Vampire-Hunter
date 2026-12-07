# Vampire Hunter — Throne Room Prototype

A Unity 2022.3.62f3c1 prototype for Room 08. The player uses the Hooded Rogue model from the shared Vampire Hunter project. The scene also uses an imported dagger and Viking Village props.

## Open and run

Open this folder from Unity Hub with Unity 2022.3.62f3c1. After the initial asset import, open `Assets/Scenes/ThroneRoom.unity` and press Play. The shipped scene starts at the final chapter's arrival cinematic. Press **E** to advance the conversation.

If you cloned the team repository, run `git lfs pull --include="ThroneRoomPrototype/**"` from the repository root before the first Unity import to materialize the chapter's binary assets.

## Controls

- WASD: move; also takes control from click movement
- During the duel, WASD remains camera-relative and the hunter turns into the direction of movement; target lock guides strikes and deflections
- Tab: toggle boss lock; right mouse drag (or Alt + left drag): orbit the camera; wheel: adjust exploration distance
- Left click floor or carpet: move to the clicked point
- Left click the mentor: lock on and approach; attacks use J / K
- J: alternating melee strikes (also works without a target)
- K: ranged silver blade; releases after the throwing gesture
- Space: Dodge in the WASD direction; with no direction input during the duel, backstep away from the mentor
- Q: Blood Mist Dash (BP cost and pending Corruption)
- R: Blood Burst (BP cost and pending Corruption)
- E near one of the three story clues: inspect it
- E near the preparation altar: smoothly enter first person at the player eye height, looking at the altar; press E again to seal the route or Esc to return to third person and keep preparing
- 1 / 2 at the altar: lock Accept / Reject while staying in first person; E confirms the decision and returns to third person before the duel begins

## Chapter loop

Explore the throne room and optional evidence, collect the periodic Blood Reserve, review the cure-fragment count, seal the return route, and choose a stance. Fight Elias through two readable attack phases. In phase two, the source throws the hunter back behind the marked lock; Q must cross the glowing line to expose Elias for a damage window. Defeat clears pending Corruption and pauses the duel. Click Retry duel or press Enter to challenge Elias again with the sealed route and chosen stance preserved. Victory resolves to Inheritance, Humanity, or Too Late using the GDD priority rules.

## Prototype notes

- Fragment count, starting Corruption, and pre-boss Permanent Fallen are exposed on `ThroneRoomDirector` for isolated route setup.
- The player uses the upstream Hooded Rogue Humanoid rig and textures from [the character integration commit](https://github.com/JeremiahTaorong/Vampire-Hunter/commit/1d6f175). Elias uses the imported `vampire-rigged.fbx` Humanoid model. His original textures drive the new material, and his dagger follows a dedicated grip in the right palm.
- The scene follows the locked GDD rules for pre-fight backtracking, stance persistence, two boss phases, mandatory Blood Mist Dash through a marked blood lock, and ending priority.

## Combat presentation review

In Play mode, **Vampire Hunter → Review Combat Poses** (Cmd+Shift+T on Mac) captures windup, melee contact, recovery, ranged release, mentor swings and blood attacks to `Previews/Combat`. It also runs both combat phases and checks weapon bounds, trail cleanup, and breaking the blood seal. It changes only the temporary Play-mode session and stops Play when finished.

The imported dagger is normalized by **Vampire Hunter → Polish Combat Presentation** and stored in `Assets/Resources/Combat`. Smoke is not added by the combat effects. Dodging cancels attacks awaiting contact/release. Blood rain uses short falling streaks, and the phase-two blood seal is drawn on the floor.

## Imported environment art

The scene builder applies 2K medieval masonry and monastery paving, clustered limestone piers, and two Poly Haven sculptures in the rear-wall niches. Two brass candleholders stand on stone plinths beside the throne. The nave and aisles remain clear. The builder includes this placement in `BuildThroneRoom.ImportedArt.cs` and `BuildThroneRoom.Sanctuary.cs`. Source credits and CC0 license information are in `Assets/ThirdParty/PolyHaven/CREDITS.md`, with download checksums in `download-manifest.json`.

For a batch build with preview renders, execute `BuildThroneRoom.BuildImportedArtPreview` in Unity. It writes the standard room/throne views and `Previews/ImportedSanctuaryDetail.png`.

## Altar perspective review

In a fresh Play session, **Vampire Hunter → Review Altar Perspective** (Cmd+Shift+Y) checks first-person entry, cancel/reentry, action blocking during choices, refusing to begin before a choice, third-person restoration before combat, and renderer/FOV restoration. Screenshots including the choice UI are saved to `Previews/Altar`. The first-person view hides the player mesh while retaining its shadows; it restores every renderer's previous shadow mode on exit. Movement, attacks and camera panning are suspended during the altar interaction and return transition.

## Duel motion revision — 2026-11-16

Both duelists use full-body Humanoid clips for forward travel, retreat, and left and right strafing. The controller blends them using velocity in the character's local frame. The movement clips come from [Kay Lousberg’s Adventurers](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0), and the sword idle comes from [Quaternius’s Universal Animation Library](https://quaternius.itch.io/universal-animation-library). Both packs are CC0. Elias’s airborne chop uses the CC0 `Melee_1H_Attack_Jump_Chop` clip from [KayKit Character Animations](https://kaylousberg.itch.io/kaykit-character-animations).

The existing hunter rig now uses a layered combat pose with hip weight transfer, a leading-foot step, torso rotation before arm IK, wrist/weapon alignment, and fingers closing around the grip. Light cuts alternate sides; the mentor's heavy counter raises the blade overhead. Melee contact and presentation share timing constants (player contact at 0.26 seconds; mentor contact at 0.14 seconds after its telegraphed release). Recovery blends back to the imported animation. Additive bone transforms are restored before the next Animator evaluation, including during the short contact hold.

At close range, an idle mentor anticipates an incoming melee strike with a raised guard. A guarded strike deflects the hunter's weapon and queues a telegraphed heavy counter. Weapon swings, clashes, hits, and successful deflections have separate sound cues and contact sparks. Hit reactions follow the attack direction. Near melee reach is reduced to 1.9m to keep damage closer to the visible weapon contact.

Dodge locks its travel direction at push-off, adds a crouch/lean/landing pose, and has a short recovery before another dodge. Normal movement no longer stacks with the dodge displacement. Being hit or dodging cancels a melee/ranged attack that has not yet released. The first version still uses procedural skeletal poses over imported idle/run clips; it does not add a new character sculpt or motion-capture clips.

**Vampire Hunter → Review Duel Motion** runs a controlled Play-mode sequence and saves close-up captures to `Previews/DuelMotion`. The batch entry point is `ThroneRoomMotionReview.RunBatch` (without `-quit`; it exits after the review). It verifies anticipation/deflection, dodge protection and expiry, damage during an exposed window, both forms of pre-release cancellation, weapon attachment/scale, trail cleanup, and Animator recovery. The temporary review session does not save its combat state to the scene.

## Third-person lock and camera impact — 2026-11-16

The user approved replacing the former fixed elevated camera with a close third-person lock camera. This supersedes the original GDD F25 camera direction for this prototype. Combat automatically locks on Elias; lock movement uses the player-to-boss direction, so camera recoil cannot steer the hunter. Tab releases/reacquires lock. Right drag adjusts orbit/pitch; locked orbit is limited to preserve readable framing. The camera widens as the opponents separate, sphere-casts against arena geometry, and preserves the altar first-person sequence.

Weapon contact, guarded contact, heavy player damage, blood-lock breaks, and phase transitions trigger bounded position/roll/FOV impulses. The camera spring uses a stable base pose and returns to neutral; impulses do not change global time scale, input, damage, or collision. `impactScale` on `ThroneRoomCamera` adjusts intensity, including zero to disable combat impulses.

**Vampire Hunter → Review Lock Camera** checks close/far framing, circling, lock movement, impact and recovery, solid obstruction, unlock, and altar entry/exit. Its batch entry point is `ThroneRoomCameraReview.RunBatch`, without `-quit`. Captures are written to `Previews/LockCamera`.

## Chapter audio credits

Elias and the Hunter use separate English voices generated locally with [Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M), licensed under Apache 2.0.

- Recorded weapon swings by artisticdude. [Swishes Sound Pack, CC0](https://opengameart.org/content/swishes-sound-pack)
- Blade clashes and the source door recording by StarNinjas. [Sword attacks and clashes, CC0](https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes), [4 Door Closes, CC0](https://opengameart.org/content/4-door-closes)
- Wood and metal layers for the gate, hits, landings, and deflection by rubberduck. [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx)
- The awakening and Blood Pact adapt and layer sounds from *Fantasy SFX Pack Vol 1* by JC Sounds. [Original pack](https://opengameart.org/content/jc-sounds-fantasy-sfx-pack-vol-1), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)
- Ending ambience is a trimmed and faded excerpt of *Dark Place* by SkyleTheFrench. [Dark Place, CC0](https://opengameart.org/content/dark-place-loop)
