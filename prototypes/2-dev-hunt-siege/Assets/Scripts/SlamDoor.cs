using UnityEngine;
using UnityEngine.AI;

/// <summary>A heavy inside door on a motor. It hits whoever stands in the doorway, then stays shut for a while.</summary>
public class SlamDoor : Machine
{
    public Transform hinge;
    public float openAngle = 100;
    public NavMeshObstacle blocker;
    public Collider leaf;
    [Tooltip("The space the door sweeps through, in world space.")]
    public Bounds doorway;
    public float damage = 100, stunSeconds = 3, shutSeconds = 6;

    float shutLeft, angle;
    public override bool Active => shutLeft > 0;

    void Start() { angle = openAngle; blocker.enabled = false; }

    protected override void Run()
    {
        shutLeft = shutSeconds;
        game.sound.Slam(doorway.center);
        foreach (Enemy e in game.EnemiesIn(doorway))
        {
            e.Shove(transform.forward);
            e.Stun(stunSeconds);
            e.Damage(damage, true);
        }
        if (doorway.Contains(game.player.Chest)) game.player.Hurt(15, doorway.center);
    }

    protected override void Update()
    {
        base.Update();
        if (shutLeft > 0) shutLeft -= Time.deltaTime;
        bool shut = shutLeft > 0;
        blocker.enabled = shut;
        angle = Mathf.MoveTowards(angle, shut ? 0 : openAngle, Time.deltaTime * (shut ? 900 : 60));
        hinge.localRotation = Quaternion.Euler(0, angle, 0);
        // The leaf only blocks the way when it is fully shut, so nobody gets squeezed.
        leaf.enabled = angle < 5 && !doorway.Contains(game.player.Chest);
    }
}
