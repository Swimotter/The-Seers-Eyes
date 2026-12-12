# The Seer's Eyes

A short, Zelda-like action-adventure for VR. Fight with a sword, shield and boomerang, and solve
puzzles built around what you can and can't see in a headset.

CSCI 379, Design and Development for XR, Fall 2026. Jackson Rubiano.

- Repo: https://github.com/Swimotter/The-Seers-Eyes
- Video: https://drive.google.com/file/d/1J2hKdIE0iMnvpyZUYvDilTEGOEmbPXra/view?usp=sharing

## What's in the game

- **Watcher statues** freeze while you look at them and creep toward you when you don't. Lure one onto a
  pressure plate, then freeze it by looking at it or through the Seer's Eye.
- **Seer's Eye** is a grabbable eye that sits on a pedestal. Gaze at it to see from its point of view,
  and pull the trigger to return. Trigger-recall brings it back to your hand.
- **Combat.** The sword only damages with a fast enough swing, the shield blocks when raised, and the
  boomerang flies out, homes in on its target and can be caught.
- **Dungeon.** A hub with three rooms and slow sliding doors. One room has a Watcher puzzle that rewards the
  boomerang, the boomerang opens a combat room, and clearing it opens a second Watcher puzzle that opens
  the exit. There are no loading screens.
- **Respawn.** Dying fades the screen and returns you to the last spawn point, and the room encounter resets.

## Requirements

- Unity 6000.3.29f1 (Unity 6.3)
- OpenXR with the Unity XR packages: XR Interaction Toolkit 3.x, OpenXR Plugin, XR Plug-in Management,
  Input System, URP
- A PC VR headset. Developed on a Quest through Quest Link.

## Run it

1. Open the project in Unity 6000.3.29f1.
2. Open `Assets/Scenes/Game.unity`.
3. Connect the headset (for Quest: Meta Horizon Link, with Meta Quest Link as the OpenXR runtime).
   Under Project Settings > XR Plug-in Management > OpenXR, enable the Oculus Touch Controller Profile.
4. Press Play.

## Controls

Controllers: grip to grab, trigger to use, thumbsticks to move and turn.

## Status

The dungeon is playable from start to exit. The overworld, NPC dialogue, save/load and the art, music and
VFX passes were cut for time, as was sword parrying. The perspective room is not built.
