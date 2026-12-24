using UnityEngine;

/// <summary>One of the small repair programs. Something breaks, an alert appears, and the player has to fix it.</summary>
public abstract class TaskProgram : MonoBehaviour
{
    public GameManager game;

    public bool Running { get; protected set; }
    public int Solved { get; protected set; }
    /// <summary>The text on the red alert button at the bottom of the screen.</summary>
    public abstract string Headline { get; }

    public abstract void Begin();
    /// <summary>Called every frame while the night runs, also when the page is not on screen.</summary>
    public virtual void Tick() { }
    public virtual void KeyTyped(char letter) { }

    protected void Finish()
    {
        Running = false;
        Solved++;
        game.sound.TaskSolved();
        game.computer.TaskClosed(this);
    }
}
