using UnityEngine;

/// <summary>The generator in the utility room. When the gang cuts the power, it has to be restarted by hand.</summary>
public class Generator : Interactable
{
    public GameManager game;
    public AudioSource motor;
    public Renderer lamp;
    public Material lampOn, lampOff;
    public float restartSeconds = 3.5f;

    public override string Prompt => game.power.Blackout ? "Hold to restart the generator" : "";
    public override float HoldSeconds => restartSeconds;

    public override void Interact(PlayerController player) => game.power.RestoreGenerator();

    void Update()
    {
        bool running = !game.power.Blackout;
        lamp.sharedMaterial = running ? lampOn : lampOff;
        motor.pitch = Mathf.MoveTowards(motor.pitch, running ? 1f : 0.05f, Time.deltaTime * 0.8f);
        motor.mute = motor.pitch < 0.1f;
    }
}
