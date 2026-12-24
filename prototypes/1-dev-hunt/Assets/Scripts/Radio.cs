/// <summary>The little radio on the bookshelf turns the music on and off.</summary>
public class Radio : Interactable
{
    public GameAudio sound;
    public override string Prompt => sound.MusicOn ? "Turn the radio off" : "Turn the radio on";
    public override void Interact(PlayerController player) => sound.ToggleMusic();
}
