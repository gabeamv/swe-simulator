using UnityEngine;

public enum MachineId { SlamDoor, Strobe, Television, Stairs, Sprinklers, LiveFloor, ShutterFront, ShutterBack, ShutterPatio }

/// <summary>
/// Something in the house the computer can control. Each kind of machine has its own small class below this one.
/// They all need power on their circuit, and most need time to recover after use.
/// </summary>
public abstract class Machine : MonoBehaviour
{
    public GameManager game;
    public MachineId id;
    public string displayName;
    public Circuit circuit;
    [Tooltip("Seconds before it can be used again.")]
    public float cooldown = 12;

    public float ReadyIn { get; protected set; }
    public int TimesUsed { get; private set; }
    public bool Powered => game.power.IsOn(circuit);
    /// <summary>True while it is doing its job.</summary>
    public virtual bool Active => false;

    public virtual string Status => !Powered ? "NO POWER" : Active ? "RUNNING" : ReadyIn > 0 ? Mathf.CeilToInt(ReadyIn) + "s" : "READY";

    /// <summary>Try to use the machine. Used by the computer, the tablet and the player's scripts.</summary>
    public bool Trigger(string by)
    {
        if (!Powered || ReadyIn > 0)
        {
            if (by == "you") game.sound.Denied();
            return false;
        }
        ReadyIn = cooldown;
        TimesUsed++;
        game.Log(by + ": " + displayName.ToLower());
        Run();
        return true;
    }

    protected abstract void Run();

    protected virtual void Update()
    {
        if (ReadyIn > 0) ReadyIn = Mathf.Max(0, ReadyIn - Time.deltaTime);
    }

    /// <summary>Back to normal at the start of a wave.</summary>
    public virtual void ResetMachine() => ReadyIn = 0;
}
