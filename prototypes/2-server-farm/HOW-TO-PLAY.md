# Server Farm

A small farming simulator where the crop is servers. Plough a field of legacy code,
deploy a crop of server racks, harvest them when their lights turn green, and tip the
load into the data barn. One field, one contract, about five minutes, then a grade and pay.

## Play it

Run `Builds/Windows/ServerFarm.exe`, or open it in Unity:

1. Unity Hub > Projects > Add > Add project from disk, and pick this folder.
2. Open it, then open `Assets/Scenes/Main`.
3. Press Play. Click the Game view if the keys do nothing.

## Controls

| Key | Does |
| --- | --- |
| W / S | drive / brake and reverse |
| A / D | steer |
| F | lower or raise the implement |
| E | attach at the shed, unload at the data barn |
| C | cab view |
| Mouse | look around |
| H, R, Esc | horn, back to the lane if stuck, pause |

A gamepad has bindings too, but they have not been tried.

## Three easy numbers to change

Select the object in the Hierarchy, change the number in the Inspector, press Play.

- **Tractor** > Tractor Controller > **Work Speed**: how fast you can plough (metres per second).
- **Crop** > Rack Crop > **Grow Seconds**: how long a rack takes to ripen.
- **Bugs** > Bug Swarm > **Seconds Between Bugs**: lower means more bugs.

The menu **Prototype > Rebuild Scene** regenerates the whole scene and overwrites changes made
in it by hand. Leave it alone once you start editing.
