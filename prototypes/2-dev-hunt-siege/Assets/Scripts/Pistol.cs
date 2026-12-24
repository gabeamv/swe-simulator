using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>The only weapon. Six rounds in the magazine, very few spare.</summary>
public class Pistol : MonoBehaviour
{
    [Header("Easy things to tweak")]
    public int magazineSize = 6;
    [Tooltip("Rounds in the magazine at the start of the night, and loose ones in the pocket.")]
    public int startLoaded = 4;
    public int startSpare = 0;
    public float bodyDamage = 40, headDamage = 120;
    [Tooltip("Damage on the leader's vest.")]
    public float vestDamage = 28;
    [Tooltip("How far a shot can stray, in degrees.")]
    public float hipSpread = 2.6f, aimedSpread = 0.15f;
    public float reloadSeconds = 1.7f, secondsBetweenShots = 0.32f;

    [Header("Parts")]
    public GameManager game;
    public PlayerController player;
    public Transform model, slide;
    public Transform hipPose, aimPose, loweredPose;
    public Light flash;
    public ParticleSystem smoke, wallDust, hitPuff;

    public int Loaded { get; private set; }
    public int Spare { get; private set; }
    public bool Reloading => reload > 0;
    public bool Aiming { get; private set; }
    public float Aim01 { get; private set; }
    public int Fired { get; private set; }
    public int Hits { get; private set; }
    /// <summary>Counts down after a hit, so the HUD can show a small mark.</summary>
    public float HitMark { get; private set; }
    public float Spread => Mathf.Lerp(hipSpread * (player.IsMoving ? 1.6f : 1), aimedSpread * (player.IsMoving ? 5 : 1), Aim01);

    float reload, wait, recoil;

    void Awake() { Loaded = startLoaded; Spare = startSpare; }

    public void AddBullets(int n) => Spare += n;

    void Update()
    {
        float dt = Time.deltaTime;
        wait -= dt;
        HitMark -= dt;
        recoil = Mathf.MoveTowards(recoil, 0, dt * 6);
        flash.enabled = wait > secondsBetweenShots - 0.05f;
        if (reload > 0)
        {
            reload -= dt;
            if (reload <= 0) { int n = Mathf.Min(magazineSize - Loaded, Spare); Loaded += n; Spare -= n; }
        }

        bool canUse = player.HandsFree && !player.TabletUp;
        Mouse mouse = Mouse.current;
        Keyboard keys = Keyboard.current;
        Aiming = canUse && mouse != null && mouse.rightButton.isPressed && !Reloading;
        Aim01 = Mathf.MoveTowards(Aim01, Aiming ? 1 : 0, dt * 6);
        if (canUse && mouse != null && mouse.leftButton.wasPressedThisFrame) Fire();
        if (canUse && keys != null && keys.rKey.wasPressedThisFrame) Reload();

        Pose(canUse, dt);
    }

    void Pose(bool ready, float dt)
    {
        Transform goal = !ready || Reloading ? loweredPose : hipPose;
        Vector3 p = Vector3.Lerp(goal.localPosition, aimPose.localPosition, Mathf.SmoothStep(0, 1, Aim01));
        Quaternion q = Quaternion.Slerp(goal.localRotation, aimPose.localRotation, Aim01);
        p += Vector3.back * (recoil * 0.05f) + new Vector3(Mathf.Sin(player.WalkCycle * Mathf.PI) * 0.006f, Mathf.Abs(Mathf.Cos(player.WalkCycle * Mathf.PI)) * 0.006f, 0) * (1 - Aim01);
        q *= Quaternion.Euler(-recoil * 9, 0, 0);
        model.localPosition = Vector3.Lerp(model.localPosition, p, 1 - Mathf.Exp(-18 * dt));
        model.localRotation = Quaternion.Slerp(model.localRotation, q, 1 - Mathf.Exp(-18 * dt));
        slide.localPosition = new Vector3(0, 0, wait > secondsBetweenShots - 0.09f || Loaded == 0 ? -0.03f : 0);
        model.gameObject.SetActive(!player.Seated);
    }

    public void Reload()
    {
        if (Reloading || Spare == 0 || Loaded == magazineSize) return;
        reload = reloadSeconds;
        game.sound.Reload();
    }

    void Fire()
    {
        if (Reloading || wait > 0) return;
        if (Loaded == 0) { game.sound.EmptyClick(); if (Spare > 0) Reload(); return; }
        Loaded--;
        Fired++;
        wait = secondsBetweenShots;
        game.sound.PlayerShot();
        smoke.Emit(6);
        game.Noise(player.transform.position, 60);
        player.MarkFired();

        Transform eye = player.view.transform;
        Vector2 stray = Random.insideUnitCircle * Spread;
        Vector3 dir = eye.rotation * Quaternion.Euler(stray.y, stray.x, 0) * Vector3.forward;
        recoil = 1;
        player.Recoil(Random.Range(1.6f, 2.3f), Random.Range(-0.6f, 0.6f));

        if (!Physics.Raycast(eye.position, dir, out RaycastHit hit, 80, game.bulletTargets, QueryTriggerInteraction.Ignore)) return;
        EnemyPart part = hit.collider.GetComponent<EnemyPart>();
        ParticleSystem puff = part != null ? hitPuff : wallDust;
        puff.transform.SetPositionAndRotation(hit.point, Quaternion.LookRotation(hit.normal));
        puff.Emit(12);
        if (part == null) { game.sound.Ricochet(hit.point); return; }
        Hits++;
        HitMark = 0.18f;
        game.sound.BulletHit(hit.point);
        part.enemy.Damage(part.head ? headDamage : part.enemy.leader ? vestDamage : bodyDamage, false);
    }
}
