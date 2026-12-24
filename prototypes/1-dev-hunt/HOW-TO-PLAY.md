# Dev Hunt

A small horror game about a software engineer who kept the books for the wrong people. A rival crew, the Tollmen,
killed everyone at the office and now they are at your house. Send the ledger from your computer, use the house
against them, and survive three waves. The pistol is the last resort: you start with nine rounds.

## Play it now
Double-click `Builds/Windows/DevHunt.exe`. A full night takes about 6 minutes. Headphones help a lot.

## Controls
- **E**: sit at the computer, use doors, take ammo
- **At the computer**: any letters decrypt the ledger. **F1** ledger, **F2** cameras and machines (keys **1 to 7**), **F3** opens an alert
- **Tab**: switch the screen off and stand up
- **WASD + mouse**: move and look. **Shift** runs, **C** crouches, **F** is the torch
- **Right mouse** aims, **left mouse** shoots, **R** reloads. **Esc** pauses

## Tips
- Two body shots or one head shot stop a gunman. Search him for one more round.
- Four hits from machines while he is still outside, and he gives up and leaves. Watch the battery.
- Someone inside? Switch off the lights (7), press Tab, and crouch in a dark corner.
- Ledger part 1 opens the bread tin in the kitchen: four more rounds.

## Open it in Unity
1. Open Unity Hub, choose **Add > Add project from disk**, and pick this folder (`1-dev-hunt`).
2. Open the project, then double-click `Assets/Scenes/Main` in the Project window.
3. Press the Play button at the top.

## Three easy numbers to change
- **Game** object, **Night Director > Seconds Between Waves** (24): more or less time to breathe.
- **Game** object, **House > Machines**: the battery **Cost** of each machine. Half the costs make an easy night.
- **Gunman template** object (switched off, every gunman is a copy of it), **Gunman > Damage** (34): three hits kill you. Try 20.

## Good to know
- **Prototype > Rebuild Scene** makes the scene again from code and replaces changes you made by hand in `Main.unity`.
- **Prototype > Build Windows Player** makes a new exe. The code is in `Assets/Scripts`; start with `NightDirector.cs`.
