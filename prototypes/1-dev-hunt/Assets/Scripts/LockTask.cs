using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// The firmware of a door lock has crashed, so the door can be opened in seconds.
/// Copy the recovery code exactly to arm the lock again. A wrong key starts the code over.
/// </summary>
public class LockTask : TaskProgram
{
    public int codeLength = 9;
    public TextMeshProUGUI title, code, note;

    readonly List<EntryKind> broken = new List<EntryKind>();
    string wanted = "";
    int typed;
    float wrongFlash;
    const string Letters = "ACDEFHJKLMNPRTUVWXY34679";           // no letters that look alike

    public override string Headline => "LOCK DEAD  " + (broken.Count > 0 && broken[0] == EntryKind.FrontDoor ? "front door" : "back door");
    /// <summary>The next key to press (the automatic test uses this).</summary>
    public char NextLetter => wanted[typed];

    public void Break(EntryKind door)
    {
        Door d = game.house.Find(door).door;
        if (d == null || broken.Contains(door)) return;
        broken.Add(door);
        d.SetLock(false);
        game.computer.messages.System("Lock firmware crashed: " + d.label + ".");
        if (!Running) Begin();
    }

    public override void Begin()
    {
        if (broken.Count == 0) { Break(EntryKind.FrontDoor); return; }
        Running = true;
        typed = 0;
        wanted = "";
        for (int i = 0; i < codeLength; i++) wanted += Letters[Random.Range(0, Letters.Length)];
        Paint();
    }

    public override void KeyTyped(char letter)
    {
        if (!Running || letter == ' ') return;
        if (letter == wanted[typed])
        {
            typed++;
            if (typed < wanted.Length) { Paint(); return; }
            Door d = game.house.Find(broken[0]).door;
            d.SetLock(true);
            game.computer.messages.System(d.label + " is armed again.");
            broken.RemoveAt(0);
            Finish();
            if (broken.Count > 0) Begin();
            return;
        }
        typed = 0;
        wrongFlash = 1;
        game.sound.Denied();
        Paint();
    }

    public override void Tick()
    {
        if (!Running) return;
        wrongFlash = Mathf.MoveTowards(wrongFlash, 0, Time.deltaTime * 2.5f);
        code.color = Color.Lerp(Palette.Text, Palette.Red, wrongFlash);
    }

    void Paint()
    {
        title.text = game.house.Find(broken[0]).door.label + ": lock controller not responding";
        string s = "<color=#77e199>" + wanted.Substring(0, typed) + "</color>";
        s += "<u>" + wanted[typed] + "</u>" + wanted.Substring(typed + 1);
        code.text = s;
        note.text = "Until this is done, anyone can open that door in " + Mathf.RoundToInt(game.night.gunmanTemplate.deadLockSeconds) + " seconds.";
    }
}
