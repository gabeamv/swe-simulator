using UnityEngine;
using UnityEngine.AI;

public enum Side { Front, Back, Patio, Hatch }

/// <summary>A way into the house. Gunmen have to break it open, and cut the shutter first if that is down.</summary>
public class Entry : MonoBehaviour
{
    public GameManager game;
    public Side side;
    public string displayName;
    public Transform outsideSpot, insideSpot;
    public Transform leafA, leafB;
    public Vector3 openTurnA, openTurnB;
    public NavMeshObstacle blocker;
    public Collider doorCollider, shutterCollider;
    public Shutter shutter;
    [Tooltip("Seconds one gunman needs to break the door.")]
    public float doorSeconds = 5;
    [Tooltip("Extra seconds to cut through the shutter.")]
    public float shutterSeconds = 20;

    public bool DoorBroken { get; private set; }
    public bool ShutterShut => shutter != null && shutter.Shut;
    public bool Blocked => !DoorBroken || ShutterShut;
    public bool UnderAttack => Time.time - lastWork < 0.5f;

    float doorWork, shutterWork, lastWork = -10, nextBang, swing;

    /// <summary>How long it would take to get through right now, used by gunmen to choose a way in.</summary>
    public float TimeToBreak => (DoorBroken ? 0 : doorSeconds - doorWork) + (ShutterShut ? shutterSeconds - shutterWork : 0);

    public void Work(float seconds)
    {
        if (!UnderAttack) game.Log("ALERT " + displayName + " is being forced", true);
        lastWork = Time.time;
        if (Time.time > nextBang)
        {
            nextBang = Time.time + Random.Range(0.7f, 1.2f);
            if (ShutterShut) game.sound.Metal(transform.position); else game.sound.DoorBang(transform.position);
            if (!ShutterShut) swing = 0.05f;
        }
        if (ShutterShut)
        {
            shutterWork += seconds;
            if (shutterWork >= shutterSeconds) shutter.Cut();
            return;
        }
        doorWork += seconds;
        if (doorWork < doorSeconds) return;
        DoorBroken = true;
        game.sound.DoorBreak(transform.position);
        game.Log("BREACH " + displayName + " is open", true);
        game.EntryBroken(this);
    }

    /// <summary>Between waves the smart locks pull the doors shut again.</summary>
    public void Repair()
    {
        DoorBroken = false;
        doorWork = shutterWork = 0;
    }

    void Update()
    {
        blocker.enabled = Blocked;
        doorCollider.enabled = !DoorBroken;
        if (shutterCollider != null) shutterCollider.enabled = ShutterShut;
        swing = Mathf.MoveTowards(swing, DoorBroken ? 1 : 0, Time.deltaTime * (DoorBroken ? 5 : 0.4f));
        leafA.localRotation = Quaternion.Euler(openTurnA * swing);
        if (leafB != null) leafB.localRotation = Quaternion.Euler(openTurnB * swing);
    }
}
