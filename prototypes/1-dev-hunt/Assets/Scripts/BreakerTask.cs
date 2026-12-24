using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The mains power has tripped: the lamps are out and the battery drains. Press Space while the needle is in the green
/// to bring the three phases back, one after the other.
/// </summary>
public class BreakerTask : TaskProgram
{
    public float needleSpeed = 0.62f;
    [Range(0.05f, 0.5f)] public float greenWidth = 0.17f;
    public RectTransform track, green, needle;
    public Image[] phaseLights;
    public TextMeshProUGUI note;

    int phase;
    float time, greenAt;

    public override string Headline => "POWER CUT  battery draining";
    float Needle => Mathf.PingPong(time * needleSpeed * (1 + phase * 0.25f), 1f);
    /// <summary>Would Space work right now?</summary>
    public bool InGreen => Mathf.Abs(Needle - greenAt) < greenWidth / 2;

    public override void Begin()
    {
        if (Running) return;
        Running = true;
        phase = 0;
        time = 0;
        greenAt = Random.Range(0.35f, 0.8f);
        game.house.SetMains(false);
        game.computer.messages.System("Mains power lost. Running on battery.");
        Paint();
    }

    public override void Tick()
    {
        if (!Running) return;
        time += Time.deltaTime;
        float width = track.rect.width;
        needle.anchoredPosition = new Vector2(Needle * width, needle.anchoredPosition.y);
        green.anchoredPosition = new Vector2((greenAt - greenWidth / 2) * width, green.anchoredPosition.y);
        green.sizeDelta = new Vector2(greenWidth * width, green.sizeDelta.y);
    }

    public override void KeyTyped(char letter)
    {
        if (!Running || letter != ' ') return;
        if (InGreen)
        {
            phase++;
            game.sound.RelayOk(phase * 2);
            if (phase == 3)
            {
                game.house.SetMains(true);
                game.computer.messages.System("Mains power is back.");
                Paint();
                Finish();
                return;
            }
        }
        else
        {
            phase = Mathf.Max(0, phase - 1);
            game.sound.Denied();
        }
        greenAt = Random.Range(0.15f, 0.85f);
        Paint();
    }

    void Paint()
    {
        for (int i = 0; i < 3; i++) phaseLights[i].color = i < phase ? Palette.Green : new Color(0.25f, 0.30f, 0.28f);
        note.text = phase + " of 3 phases up";
    }
}
