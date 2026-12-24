# Dev Hunt Siege

A dark first-person horror game. You wrote software for a crime office. A rival gang killed everyone else
and followed you to your lodge in the woods. Survive three waves with a wired-up house and very few bullets.

## Play it now
Double-click `Builds/Windows/DevHuntSiege.exe`. Surviving the whole night takes about 6 minutes.

## How a round goes
1. **Prepare.** At the cellar computer, choose which machines get power (6 kW in total), write small
   "when this, do that" scripts, repair cameras and listen to the gang's radio to learn where they will hit.
   Then search the house for bullets.
2. **Assault.** Watch the cameras and fire the machines, or take the tablet and pistol and move.
   In the last wave they cut the power. Run upstairs and restart the generator.

## Controls
- **WASD + mouse** move and look, **Shift** run (loud), **C** crouch (quiet)
- **E** sit at the computer, pick up bullets, hold to restart the generator
- **At the computer**: mouse to click, **1 to 9** start machines, **A / D** tune the radio, **Tab** stand up
- **Right mouse** aim, **left mouse** shoot, **R** reload. One hit on the mask kills a normal gunman
- **Q** tablet (keys **1 to 4**), **F** torch, **Esc** pause

You get 10 bullets in the whole night if you find them all, for 11 enemies. Let the machines do most of the work.
Tip: a shutter only sends them to another door. Leave one way in, and put your machines there.

## Open it in Unity
1. In Unity Hub choose **Add > Add project from disk** and pick this folder (`2-dev-hunt-siege`).
2. Open it, then double-click `Assets/Scenes/Main` in the Project window.
3. Press the Play button at the top.

## Three easy numbers to change
Click **Game** (first two) or **Player** (third) in the Hierarchy and look in the Inspector:
- **Game Manager > Waves > Prepare Seconds** (85, 70, 75): time before each attack.
- **Game Manager > Waves > Bullets Hidden** (2, 2, 2): loose bullets in the house each wave.
- **Pistol > Start Loaded** (4): bullets in the pistol at the start.

The menu **Prototype > Rebuild Scene** makes the scene again from code and replaces changes made by hand.
