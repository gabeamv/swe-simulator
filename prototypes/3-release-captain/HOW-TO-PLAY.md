# Release Captain

You ship a new version of some software the way a pilot flies an airliner. Your altitude is how many
users have the new version. Errors show up as cloud and rough air. One flight takes about 4 to 5 minutes.

## How a flight goes

1. Look up and flip the five checklist switches, left to right. You can skip them, but it will cost you.
2. Hold the white ROLLOUT lever and ease it forward. Keep the CHANGE RATE dial in the green.
3. At 100%, two or three things go wrong. Find the dial that is far from normal, then use the matching
   control. The clipboard on your left lists them.
4. Pull the amber OLD VERSION lever back gently to land, and ease it forward again near the ground.
5. Stuck? Lift the red cover and pull ROLLBACK. It is safe, but it pays less.

## Controls

- Mouse: look around
- Left button: use a switch, or hold and move the mouse to drag a lever
- Right button: lean in to read
- W / S: rollout lever forward and back. Mouse wheel: fine steps on the lever you look at
- Enter: start, or fly again. Esc: pause

## Run it

- Without Unity: open `Builds/Windows/ReleaseCaptain.exe`, if it has been built on this PC.
- In Unity Hub: Add > Add project from disk, pick this folder, and open it.
  Then open `Assets/Scenes/Main` and press Play.

## Three easy numbers to change

Click the object in the Hierarchy, change the number in the Inspector, and press Play.

- `Flight director` > Service > **Safe Climb Rate** (2.6): raise it for a faster, easier climb.
- `Flight director` > **Gap Between Incidents** (8): seconds of calm between problems.
- `Pilot camera` > **Shake Amount** (1): 0 turns camera shake off.

The menu Prototype > Rebuild Scene makes the scene again from code and resets numbers you changed there.
