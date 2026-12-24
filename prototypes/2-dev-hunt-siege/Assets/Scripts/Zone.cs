using UnityEngine;

/// <summary>A room with a motion sensor in it. Machines, scripts and the tablet all ask zones who is inside.</summary>
public class Zone : MonoBehaviour
{
    public GameManager game;
    public string displayName;
    [Tooltip("Centre and size of the room, in world space.")]
    public Bounds bounds;
    [Tooltip("Where a gunman goes to look around in here.")]
    public Transform searchSpot;
    public bool basement;

    /// <summary>True while a living gunman is in this room.</summary>
    public bool Motion { get; private set; }

    void Update()
    {
        Motion = false;
        foreach (Enemy e in game.enemies)
            if (!e.Dead && bounds.Contains(e.Chest)) { Motion = true; break; }
    }

    public bool Contains(Vector3 point) => bounds.Contains(point);

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.5f);
        Gizmos.DrawWireCube(bounds.center, bounds.size);
    }
}
