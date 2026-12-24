using UnityEngine;

/// <summary>A few loose bullets somewhere in the house. The game manager fills some of these before each wave.</summary>
public class AmmoPickup : Interactable
{
    public GameManager game;
    public GameObject model;
    public string place = "drawer";
    public int Bullets { get; private set; }

    public override string Prompt => Bullets > 0 ? "Take " + Bullets + (Bullets == 1 ? " bullet" : " bullets") : "";

    void Awake() => model.SetActive(false);

    public void Fill(int bullets)
    {
        Bullets = bullets;
        model.SetActive(bullets > 0);
    }

    public override void Interact(PlayerController player)
    {
        if (Bullets == 0) return;
        player.pistol.AddBullets(Bullets);
        game.sound.Pickup();
        game.Say("+" + Bullets + " from the " + place);
        game.BulletsFound += Bullets;
        Fill(0);
    }
}
