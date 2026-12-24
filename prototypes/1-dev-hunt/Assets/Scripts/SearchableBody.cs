/// <summary>Lets the player take the last round from a gunman who is down.</summary>
public class SearchableBody : Interactable
{
    public GameManager game;
    public int rounds = 1;
    bool searched;

    public override string Prompt => searched ? "" : "Search him for ammo";

    public override void Interact(PlayerController player)
    {
        searched = true;
        game.pistol.AddRounds(rounds);
        game.hud.Toast(rounds == 1 ? "One round left in his gun." : "Took " + rounds + " rounds.");
    }
}
