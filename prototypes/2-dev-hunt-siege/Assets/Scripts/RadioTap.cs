using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Computer task: find the gang's radio channel and hold the dial on it while the words unscramble. The channel drifts.
/// Take too long after the first contact and they change channel, which loses half of the work.
/// </summary>
public class RadioTap : MonoBehaviour
{
    public GameManager game;
    public float lowest = 140, highest = 150;
    [Tooltip("How close the dial has to be, in MHz.")]
    public float window = 0.35f;
    public float decodeSeconds = 9, driftPerSecond = 0.10f, hopAfter = 26;

    public float Dial { get; private set; } = 141;
    public float Progress { get; private set; }
    public bool Decoded => Progress >= 1;
    public float HopLeft { get; private set; }
    public int Hops { get; private set; }
    public float Channel { get; private set; }
    /// <summary>0 is only noise, 1 is right on the channel.</summary>
    public float Signal => Mathf.Clamp01(1 - Mathf.Abs(Dial - Channel) / (window * 5));
    public bool Locked => Mathf.Abs(Dial - Channel) < window;

    string message = "";
    float drift;
    bool contact;

    static readonly Dictionary<Side, string> words = new Dictionary<Side, string>
    {
        { Side.Front, "front door, up the porch" }, { Side.Back, "back door, through the kitchen" },
        { Side.Patio, "patio door, west side" }, { Side.Hatch, "boss takes the cellar hatch, east side" }
    };

    public void NewTransmission(List<Side> sides)
    {
        var parts = new List<string>();
        foreach (Side s in sides) parts.Add(words[s]);
        message = string.Join(". Then ", parts) + ". Nobody walks out.";
        message = char.ToUpper(message[0]) + message.Substring(1);
        Progress = 0;
        contact = false;
        Hop();
    }

    void Hop()
    {
        float old = Channel;
        do Channel = Random.Range(lowest + 0.8f, highest - 0.8f); while (Mathf.Abs(Channel - old) < 2 || Mathf.Abs(Channel - Dial) < 1.5f);
        drift = Random.value < 0.5f ? -1 : 1;
        HopLeft = hopAfter;
        contact = false;
    }

    public void Turn(float frequency) => Dial = Mathf.Clamp(frequency, lowest, highest);

    void Update()
    {
        bool listening = game.Playing && !game.power.Blackout && game.taskScreen.RadioOpen && game.player.Seated;
        game.sound.RadioNoise(listening ? 1 - Signal * 0.7f : 0, listening && !Decoded ? Signal : 0);
        if (!game.Playing || game.power.Blackout || Decoded) return;

        Channel += drift * driftPerSecond * Time.deltaTime;
        if (Channel < lowest + 0.5f) drift = 1;
        if (Channel > highest - 0.5f) drift = -1;

        if (listening && Locked)
        {
            contact = true;
            Progress = Mathf.Min(1, Progress + Time.deltaTime / decodeSeconds);
            if (Decoded)
            {
                game.TasksDone++;
                game.sound.Done();
                game.Log("radio: message decoded, see the RADIO tab");
            }
        }
        if (!contact || Decoded) return;
        HopLeft -= Time.deltaTime;
        if (HopLeft > 0) return;
        Hops++;
        Progress *= 0.5f;
        game.Log("radio: they changed channel, find them again", true);
        Hop();
    }

    /// <summary>The message with the part that is not decoded yet shown as noise.</summary>
    public string Text()
    {
        const string noise = "#%&*+=?/<~";
        var text = new System.Text.StringBuilder("<noparse>");
        int tick = Mathf.FloorToInt(Time.time * 8);
        for (int i = 0; i < message.Length; i++)
        {
            float needed = Mathf.Repeat(i * 0.618f, 1);          // letters appear all over, not left to right
            text.Append(message[i] == ' ' || needed < Progress ? message[i] : noise[(i * 7 + tick * (i % 3 + 1)) % noise.Length]);
        }
        return text.Append("</noparse>").ToString();
    }
}
