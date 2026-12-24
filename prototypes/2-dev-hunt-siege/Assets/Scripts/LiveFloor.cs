using UnityEngine;

/// <summary>Sends power through the kitchen floor. It only hurts while the floor is wet, and it hurts everybody.</summary>
public class LiveFloor : Machine
{
    public Zone zone;
    public Sprinklers water;
    public Light sparks;
    public float seconds = 3, damagePerSecond = 45, playerDamagePerSecond = 25;

    float left;
    public override bool Active => left > 0;
    public override string Status => Powered && !Active && ReadyIn <= 0 && !water.Wet ? "FLOOR IS DRY" : base.Status;

    protected override void Run()
    {
        left = seconds;
        game.sound.Zap(zone.bounds.center);
        if (!water.Wet) game.Log("live floor: floor is dry, no effect", true);
    }

    protected override void Update()
    {
        base.Update();
        sparks.intensity = 0;
        if (left <= 0) return;
        left -= Time.deltaTime;
        if (!Powered) left = 0;
        if (!water.Wet) return;
        sparks.intensity = 6 + 10 * Mathf.PerlinNoise(Time.time * 9, 0);
        foreach (Enemy e in game.EnemiesIn(zone.bounds))
        {
            e.Stun(0.6f);
            e.Damage(damagePerSecond * Time.deltaTime, true);
        }
        if (zone.Contains(game.player.Chest)) game.player.Hurt(playerDamagePerSecond * Time.deltaTime, game.player.transform.position);
    }
}
