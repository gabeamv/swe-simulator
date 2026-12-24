using UnityEngine;

/// <summary>Moves a gunman's arms and legs with simple maths, so no animation files are needed.</summary>
public class EnemyBody : MonoBehaviour
{
    public Enemy enemy;
    public Transform hips, chest, head, armLeft, armRight, legLeft, legRight, shinLeft, shinRight, eyes;

    public Vector3 EyePoint => eyes.position;
    float cycle, kick, flinch, fall, aim;
    Vector3 hipsHome;
    bool falling;
    float fallSide;

    void Awake() { hipsHome = hips.localPosition; fallSide = Random.value < 0.5f ? -1 : 1; }

    public void Kick() => kick = 1;
    public void Flinch() => flinch = 1;
    public void Fall() => falling = true;

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        kick = Mathf.MoveTowards(kick, 0, dt * 6);
        flinch = Mathf.MoveTowards(flinch, 0, dt * 2.2f);
        if (falling)
        {
            fall = Mathf.MoveTowards(fall, 1, dt * 1.7f);
            float f = fall * fall;
            transform.localRotation = Quaternion.Euler(-86 * f, 0, fallSide * 14 * f);
            transform.localPosition = new Vector3(0, 0.16f * f, 0.35f * f);
            armLeft.localRotation = Quaternion.Slerp(armLeft.localRotation, Quaternion.Euler(-20, 0, -55), dt * 5);
            armRight.localRotation = Quaternion.Slerp(armRight.localRotation, Quaternion.Euler(-12, 0, 48), dt * 5);
            legLeft.localRotation = Quaternion.Slerp(legLeft.localRotation, Quaternion.Euler(-14, 0, -8), dt * 5);
            legRight.localRotation = Quaternion.Slerp(legRight.localRotation, Quaternion.Euler(6, 0, 10), dt * 5);
            shinLeft.localRotation = Quaternion.Slerp(shinLeft.localRotation, Quaternion.Euler(25, 0, 0), dt * 5);
            return;
        }

        float speed = enemy.agent.velocity.magnitude;
        cycle += speed * dt * 2.1f * Mathf.PI / 1.5f;
        float swing = Mathf.Sin(cycle) * Mathf.Clamp01(speed / 1.5f) * 32;
        legLeft.localRotation = Quaternion.Euler(-swing, 0, 0);
        legRight.localRotation = Quaternion.Euler(swing, 0, 0);
        shinLeft.localRotation = Quaternion.Euler(Mathf.Max(0, Mathf.Cos(cycle)) * Mathf.Abs(speed) * 22, 0, 0);
        shinRight.localRotation = Quaternion.Euler(Mathf.Max(0, -Mathf.Cos(cycle)) * Mathf.Abs(speed) * 22, 0, 0);
        hips.localPosition = hipsHome + Vector3.up * (Mathf.Abs(Mathf.Cos(cycle)) * 0.03f * Mathf.Clamp01(speed));

        // Gun low while walking, up when he sees somebody, over his eyes when he is dazzled.
        bool aiming = enemy.Now == Enemy.State.Fight;
        aim = Mathf.MoveTowards(aim, aiming ? 1 : 0, dt * 3);
        Quaternion right = Quaternion.Euler(Mathf.Lerp(-48, -88, aim) - kick * 16, Mathf.Lerp(-6, -10, aim), 0);
        Quaternion left = Quaternion.Euler(Mathf.Lerp(-60, -86, aim), Mathf.Lerp(22, 26, aim), 0);
        if (enemy.Now == Enemy.State.Breach) right = Quaternion.Euler(-80 + Mathf.Sin(Time.time * 9) * 22, 0, 0);
        if (enemy.Dazzled) { left = Quaternion.Euler(-125, 42, 0); right = Quaternion.Euler(-30, 10, 0); }
        armRight.localRotation = Quaternion.Slerp(armRight.localRotation, right, dt * 12);
        armLeft.localRotation = Quaternion.Slerp(armLeft.localRotation, left, dt * 12);
        chest.localRotation = Quaternion.Euler(6 - flinch * 24 + (enemy.Dazzled ? 14 : 0), Mathf.Sin(cycle) * 4 + flinch * 20 * fallSide, 0);
        head.localRotation = Quaternion.Euler(enemy.Dazzled ? 22 : 0, enemy.Now == Enemy.State.Search ? Mathf.Sin(Time.time * 1.3f) * 28 : 0, 0);
    }
}
