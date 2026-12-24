public class DeskSeat : Interactable
{
    public override string Prompt => "Sit down and work";
    public override void Interact(PlayerController player) => player.SitDown();
}
