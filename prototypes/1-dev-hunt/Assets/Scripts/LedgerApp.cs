using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The main job of the night: decrypt the gang's ledger and send it. Any letter key works.
/// Scrambled text turns into readable text behind the cursor, line by line.
/// </summary>
public class LedgerApp : MonoBehaviour
{
    [Header("Easy things to tweak")]
    [Tooltip("How many letters one key press decrypts.")]
    public float charactersPerKey = 2.4f;
    [Tooltip("The three parts. Every line is one line on the screen.")]
    [TextArea(6, 20)] public string[] parts;

    [Header("Things in the scene")]
    public GameManager game;
    public TextMeshProUGUI[] rows;
    public Image[] rowBacks;
    public TextMeshProUGUI partText, percentText, statusText;
    public Image bar;
    public Image[] partDots;
    public GameObject sealedPanel;
    public TextMeshProUGUI sealedText;

    class Line { public string clear, cipher; public float done, shown; }

    readonly List<Line> lines = new List<Line>();
    int active, unlocked;
    int openPart = -1;
    public int PartsSent { get; private set; }
    public bool AllSent => PartsSent >= parts.Length;

    const string Junk = "#%&$@*+=?/0123456789abcdefXYZKQ";
    readonly StringBuilder text = new StringBuilder();

    public float PartProgress
    {
        get
        {
            float done = 0, all = 0;
            foreach (Line l in lines) { done += Mathf.Min(l.done, l.clear.Length); all += l.clear.Length; }
            return all > 0 ? done / all : 0;
        }
    }
    public float TotalProgress => AllSent ? 1 : (PartsSent + (openPart >= 0 ? PartProgress : 0)) / parts.Length;
    public bool CanType => openPart >= 0 && !AllSent;

    void Awake() => Draw(true);

    /// <summary>The contact's key for this part has arrived (1, 2 or 3).</summary>
    public void Unlock(int part)
    {
        unlocked = Mathf.Max(unlocked, part);
        OpenNext();
    }

    void OpenNext()
    {
        if (openPart >= 0 || AllSent || PartsSent >= unlocked) { Draw(true); return; }
        openPart = PartsSent;
        active = 0;
        lines.Clear();
        foreach (string raw in parts[openPart].Replace("\r", "").Split('\n'))
        {
            var junk = new StringBuilder();
            foreach (char c in raw) junk.Append(c == ' ' ? ' ' : Junk[Random.Range(0, Junk.Length)]);
            lines.Add(new Line { clear = raw, cipher = junk.ToString() });
        }
        Draw(true);
    }

    public void TypeKey()
    {
        if (!CanType) return;
        Line l = lines[active];
        l.done += charactersPerKey;
        if (l.done < l.clear.Length) return;
        l.done = l.clear.Length;
        active++;
        game.sound.LineDone(active / (float)lines.Count);
        if (active < lines.Count) return;

        openPart = -1;
        PartsSent++;
        game.sound.PartSent();
        game.night.PartSent(PartsSent);
        OpenNext();
    }

    void Update() => Draw(false);

    void Draw(bool all)
    {
        bool open = openPart >= 0;
        sealedPanel.SetActive(!open);
        if (!open)
            sealedText.text = AllSent ? "Ledger sent.\nThere is nothing left to type. Stay alive." :
                unlocked == 0 ? "Connecting to Wren..." : "Part " + (PartsSent + 1) + " is sealed.\nThe key comes with the next wave. Use the quiet.";
        partText.text = "Part " + Mathf.Min(PartsSent + 1, parts.Length) + " of " + parts.Length;
        percentText.text = Mathf.FloorToInt(TotalProgress * 100) + "%";
        bar.fillAmount = TotalProgress;
        for (int i = 0; i < partDots.Length; i++) partDots[i].color = i < PartsSent ? Palette.Green : i == openPart ? Palette.Amber : new Color(0.25f, 0.30f, 0.28f);
        statusText.text = AllSent ? "Sent to Wren." : open ? "Type any letters to decrypt.\nGunmen in the hall can hear the keys." : "Waiting.";

        for (int i = 0; i < rows.Length; i++)
        {
            bool used = open && i < lines.Count;
            rows[i].enabled = used;
            rowBacks[i].color = used && i == active ? new Color(0.35f, 0.8f, 0.5f, 0.10f) : Color.clear;
            if (!used) continue;
            Line l = lines[i];
            float before = l.shown;
            l.shown = Mathf.MoveTowards(l.shown, l.done, Time.deltaTime * Mathf.Max(20, (l.done - l.shown) * 14));
            if (!all && Mathf.Approximately(before, l.shown) && (i != active || Time.frameCount % 5 != 0)) continue;
            DrawRow(rows[i], l, i == active);
        }
    }

    // Left of the cursor: readable. The few letters after it flicker, as if they are being tried out.
    void DrawRow(TextMeshProUGUI row, Line l, bool isActive)
    {
        int cut = Mathf.Clamp(Mathf.FloorToInt(l.shown), 0, l.clear.Length);
        text.Clear();
        text.Append(l.clear.StartsWith("#") ? "<color=#8a9c92>" : "<color=#9fe8b6>").Append(l.clear, 0, cut).Append("</color>");
        int flicker = isActive ? Mathf.Min(5, l.clear.Length - cut) : 0;
        if (flicker > 0)
        {
            text.Append("<color=#ffd27a>");
            for (int i = 0; i < flicker; i++) text.Append(l.clear[cut + i] == ' ' ? ' ' : Junk[Random.Range(0, Junk.Length)]);
            text.Append("</color>");
        }
        text.Append("<color=#4d5f57>").Append(l.cipher, cut + flicker, l.clear.Length - cut - flicker).Append("</color>");
        row.text = text.ToString();
    }
}
