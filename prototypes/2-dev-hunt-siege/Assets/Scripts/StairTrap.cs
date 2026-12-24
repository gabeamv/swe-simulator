using UnityEngine;

/// <summary>The cellar stairs fold flat into a slide. Anyone on them falls to the bottom.</summary>
public class StairTrap : Machine
{
    public Zone zone;
    public Transform[] treads;
    public Transform bottom;
    public float damage = 110, flatSeconds = 4;

    float flatLeft, tilt;
    public override bool Active => flatLeft > 0;

    protected override void Run()
    {
        flatLeft = flatSeconds;
        game.sound.StairsFall(zone.bounds.center);
        foreach (Enemy e in game.EnemiesIn(zone.bounds))
        {
            e.FallTo(bottom.position);
            e.Stun(4);
            e.Damage(damage, true);
        }
        if (zone.Contains(game.player.Chest)) game.player.Hurt(35, zone.bounds.center);
    }

    protected override void Update()
    {
        base.Update();
        if (flatLeft > 0) flatLeft -= Time.deltaTime;
        tilt = Mathf.MoveTowards(tilt, Active ? 38 : 0, Time.deltaTime * (Active ? 300 : 30));
        foreach (Transform t in treads) t.localRotation = Quaternion.Euler(tilt, 0, 0);
    }
}
