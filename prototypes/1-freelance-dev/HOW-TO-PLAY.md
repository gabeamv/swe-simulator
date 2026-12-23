# Freelance Dev

A calm desk-job game. You work from home on a sunny afternoon. Three clients each send you a messy file.
Tidy the code, fix the bugs, run the tests, ship it and get paid. Spend the money on gear for your desk.

## Play it now
Double-click `Builds/Windows/FreelanceDev.exe`. One job takes 1 to 2 minutes, the whole day roughly 5 to 8.

## Controls
- **WASD + mouse**: walk and look around
- **E**: sit down, make a coffee, take the coffee, switch the radio
- **Any letter key**: write code while you sit at the desk (the game picks the right letters)
- **Click a line, or press Enter**: go to a bug (red squiggle), then type a few letters to fix it
- **F5** run the tests, **F8** ship the work (or use the buttons on the screen)
- **Mouse wheel**: scroll the file. **Tab**: stand up. **Esc**: pause

Tip: typing gets slower when Focus is below half. A coffee fills it up again, but the client's clock keeps running.

## Open it in Unity
1. Open Unity Hub, choose **Add > Add project from disk**, and pick this folder (`1-freelance-dev`).
2. Open the project, then double-click `Assets/Scenes/Main` in the Project window.
3. Press the Play button at the top.

## Three easy numbers to change
Click the **Game** object in the Hierarchy and look at **Game Manager** in the Inspector:
- **Characters Per Key** (2.5): how much code one key press writes. Try 5 for a power fantasy.
- **Focus Per Key** (0.2): how quickly you get tired. Try 0.5 to need a lot of coffee.
- **Contracts > Element 0 > Pay** (140): what the first job pays. You can rewrite the code and the texts there too.

## Good to know
- The menu **Prototype > Rebuild Scene** makes the whole scene again from code. It replaces `Main.unity`,
  so anything you changed by hand in the scene is lost.
- The menu **Prototype > Build Windows Player** makes a new exe.
- The game's code is in `Assets/Scripts`. Start with `GameManager.cs`.
