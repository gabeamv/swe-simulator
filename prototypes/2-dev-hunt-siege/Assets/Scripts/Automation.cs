using System;
using UnityEngine;

/// <summary>
/// The player's own little program: up to three rules of the form "when TRIGGER, do ACTION".
/// A rule only runs after it has been deployed, which takes a few seconds, and its machine still needs power.
/// </summary>
public class Automation : MonoBehaviour
{
    [Serializable]
    public class TriggerBlock { public string label; public Zone zone; [Tooltip("Instead of motion: fires while the kitchen floor is wet and someone stands on it.")] public bool wetFloor; }
    [Serializable]
    public class ActionBlock { public string label; public Machine machine; }
    public class Rule { public int trigger = -1, action = -1, runs; public bool deployed; public float upload = -1; public string note = "empty"; }

    public GameManager game;
    public Sprinklers water;
    public TriggerBlock[] triggers;
    public ActionBlock[] actions;
    public float deploySeconds = 4;

    public readonly Rule[] rules = { new Rule(), new Rule(), new Rule() };
    public int Selected { get; private set; }
    float nextCheck;

    public void Select(int rule) { Selected = rule; game.sound.Click(); }

    public void SnapTrigger(int index) => Change(r => r.trigger = index);
    public void SnapAction(int index) => Change(r => r.action = index);

    void Change(Action<Rule> edit)
    {
        Rule r = rules[Selected];
        edit(r);
        r.deployed = false;
        r.upload = -1;
        r.note = r.trigger >= 0 && r.action >= 0 ? "not deployed" : "incomplete";
        game.sound.Snap();
    }

    public void Deploy()
    {
        Rule r = rules[Selected];
        if (r.trigger < 0 || r.action < 0 || r.deployed || Array.Exists(rules, x => x.upload >= 0)) { game.sound.Denied(); return; }
        r.upload = 0;
        r.note = "uploading";
        game.sound.Click();
    }

    /// <summary>After a wave the controllers restart, so every rule has to be sent again.</summary>
    public void Undeploy()
    {
        foreach (Rule r in rules)
        {
            r.upload = -1;
            if (r.deployed) { r.deployed = false; r.note = "controller restarted, deploy again"; }
        }
    }

    bool IsTrue(TriggerBlock t) => t.zone.Motion && (!t.wetFloor || water.Wet);

    void Update()
    {
        if (!game.Playing || game.power.Blackout) return;
        for (int i = 0; i < rules.Length; i++)
        {
            Rule r = rules[i];
            if (r.upload < 0) continue;
            r.upload += Time.deltaTime / deploySeconds;
            if (r.upload < 1) continue;
            r.upload = -1;
            r.deployed = true;
            r.note = "live, waiting";
            game.TasksDone++;
            game.sound.Done();
            game.Log("rule " + (i + 1) + " deployed: when " + triggers[r.trigger].label + ", " + actions[r.action].label);
        }

        if (Time.time < nextCheck) return;
        nextCheck = Time.time + 0.15f;
        for (int i = 0; i < rules.Length; i++)
        {
            Rule r = rules[i];
            if (!r.deployed || !IsTrue(triggers[r.trigger])) continue;
            Machine m = actions[r.action].machine;
            if (m is Shutter s && s.Shut) continue;                      // already closed
            if (!m.Powered) { r.note = "<color=#ff6a55>failed: machine has no power</color>"; continue; }
            if (m.Trigger("rule " + (i + 1))) { r.runs++; r.note = "ran " + r.runs + (r.runs == 1 ? " time" : " times"); }
        }
    }
}
