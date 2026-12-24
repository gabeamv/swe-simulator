using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Tollmen are tracing your connection. Click the relays from the lowest ping to the highest before the bar is full.
/// If they finish, they know which room you are in and go straight there.
/// </summary>
public class TraceTask : TaskProgram
{
    public float secondsToTrace = 30f;
    [Tooltip("A wrong click costs this many seconds.")]
    public float wrongClickSeconds = 3f;
    public Button[] relays;
    public TextMeshProUGUI[] pings;
    public Image bar;
    public TextMeshProUGUI status;

    float progress;
    int next;
    readonly int[] order = new int[8];         // order[i] is the relay that has to be clicked as number i

    public override string Headline => "TRACE  " + Mathf.CeilToInt((1 - progress) * secondsToTrace) + " s";
    /// <summary>The relay to click now (the automatic test uses this).</summary>
    public Button NextRelay => relays[order[next]];

    void Start()
    {
        for (int i = 0; i < relays.Length; i++)
        {
            int index = i;
            relays[i].onClick.AddListener(() => Click(index));
        }
    }

    public override void Begin()
    {
        if (Running) return;
        Running = true;
        progress = 0;
        next = 0;
        int count = relays.Length;
        for (int i = 0; i < count; i++) order[i] = i;
        for (int i = count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
        int ping = Random.Range(8, 16);
        for (int i = 0; i < count; i++)
        {
            pings[order[i]].text = ping + " ms";
            ping += Random.Range(4, 23);
        }
        Paint();
    }

    void Click(int relay)
    {
        if (!Running) return;
        if (relay == order[next])
        {
            next++;
            game.sound.RelayOk(next);
            if (next == relays.Length)
            {
                game.computer.messages.System("Trace shaken off.");
                Finish();
                return;
            }
        }
        else
        {
            for (int i = 0; i < next; i++) if (order[i] == relay) return;       // already in the chain
            progress += wrongClickSeconds / secondsToTrace;
            game.sound.Denied();
        }
        Paint();
    }

    public override void Tick()
    {
        if (!Running) return;
        progress += Time.deltaTime / secondsToTrace;
        bar.fillAmount = progress;
        status.text = "They have you in " + Mathf.CeilToInt(Mathf.Max(0, 1 - progress) * secondsToTrace) + " s";
        if (progress < 1) return;
        Running = false;
        game.sound.TaskFailed();
        game.night.TraceFinished();
        game.computer.TaskClosed(this);
    }

    void Paint()
    {
        foreach (Button b in relays) b.image.color = new Color(0.16f, 0.24f, 0.21f);
        for (int i = 0; i < next; i++) relays[order[i]].image.color = new Color(0.25f, 0.58f, 0.38f);
    }
}
