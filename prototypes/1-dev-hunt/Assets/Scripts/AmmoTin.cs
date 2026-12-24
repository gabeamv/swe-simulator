/// <summary>The bread tin in the kitchen. The contact unlocks it after the first ledger part.</summary>
public class AmmoTin : Interactable
{
    public GameManager game;
    public int rounds = 4;
    public UnityEngine.Transform lid;

    public bool Unlocked { get; private set; }
    bool taken;

    public void Unlock() => Unlocked = true;

    public override string Prompt => taken ? "" : Unlocked ? "Take " + rounds + " rounds from the bread tin" : "Bread tin (locked)";

    public override void Interact(PlayerController player)
    {
        if (taken) return;
        if (!Unlocked) { game.sound.Denied(); return; }
        taken = true;
        lid.localPosition += new UnityEngine.Vector3(0.12f, -0.02f, 0.05f);
        game.pistol.AddRounds(rounds);
        game.hud.Toast("Took " + rounds + " rounds.");
    }
}
