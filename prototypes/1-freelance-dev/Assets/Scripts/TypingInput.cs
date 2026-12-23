using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Reads the real keyboard while you sit at the desk and passes it to the game.</summary>
public class TypingInput : MonoBehaviour
{
    public GameManager game;
    public EditorScreen editor;

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !game.Playing || game.Paused || !game.player.Seated) return;

        // Any letter works: the game writes the right code for you.
        for (Key key = Key.A; key <= Key.Z; key++)
        {
            if (!keyboard[key].wasPressedThisFrame) continue;
            game.sound.KeyPress((int)key);
            game.player.Nudge();
            game.TypeKey();
        }
        if (keyboard.spaceKey.wasPressedThisFrame)
        {
            game.sound.SpaceBar();
            game.player.Nudge();
            game.TypeKey();
        }

        if (game.CurrentPage != GameManager.Page.Editor) return;
        if (keyboard.enterKey.wasPressedThisFrame) { game.sound.SpaceBar(); editor.JumpToVisibleBug(); }
        if (keyboard.f5Key.wasPressedThisFrame) game.RunTests();
        if (keyboard.f8Key.wasPressedThisFrame) game.Ship();
    }
}
