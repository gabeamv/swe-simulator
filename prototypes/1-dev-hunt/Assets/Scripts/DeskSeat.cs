public class DeskSeat : Interactable
{
    public override string Prompt => "Sit down at the computer";
    public override void Interact(PlayerController player) => player.SitDown();
}
