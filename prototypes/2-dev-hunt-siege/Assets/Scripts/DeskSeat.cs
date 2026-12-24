/// <summary>The chair in the control room.</summary>
public class DeskSeat : Interactable
{
    public override string Prompt => "Sit at the computer";
    public override void Interact(PlayerController player) => player.SitDown();
}
