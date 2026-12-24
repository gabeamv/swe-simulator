using UnityEngine;

/// <summary>A steel roller shutter over one of the outside doors. Motors hold it down, so it opens if it loses power.</summary>
public class Shutter : Machine
{
    public Transform curtain;
    public float height = 2.1f;

    bool wanted;
    float drop;
    /// <summary>Cut open by a gunman. Stays broken until the wave is over.</summary>
    public bool CutOpen { get; private set; }
    public bool Shut => wanted && Powered && !CutOpen;
    public override bool Active => Shut;
    public override string Status => CutOpen ? "CUT OPEN" : !Powered ? "NO POWER" : ReadyIn > 0 ? "MOVING" : wanted ? "SHUT" : "OPEN";

    protected override void Run()
    {
        wanted = !wanted;
        game.sound.ShutterRoll(transform.position);
    }

    public void Cut()
    {
        CutOpen = true;
        game.sound.Slam(transform.position);
    }

    protected override void Update()
    {
        base.Update();
        drop = Mathf.MoveTowards(drop, Shut ? 1 : 0, Time.deltaTime / 0.8f);
        curtain.localScale = new Vector3(1, Mathf.Max(0.04f, drop), 1);
        curtain.localPosition = Vector3.up * height;      // the curtain mesh hangs down from this point
    }

    public override void ResetMachine() { base.ResetMachine(); CutOpen = false; }
}
