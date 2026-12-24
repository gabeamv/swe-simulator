using System.Collections;
using UnityEngine;

/// <summary>Moves the gunman's body parts: walking, forcing a door, aiming, stumbling and falling.</summary>
public class GunmanLook : MonoBehaviour
{
    public Transform root, torso, head, leftThigh, rightThigh, leftShin, rightShin, leftArm, rightArm;
    public Light muzzleLight;
    public GameObject muzzleFlash;

    [System.NonSerialized] public float Speed;
    [System.NonSerialized] public bool Aiming, Working, Climbing;

    float cycle, stride, aim, lie, recoil, flinch;
    bool dead, troubled;
    Gunman.Trouble trouble;

    void Awake() { muzzleLight.enabled = false; muzzleFlash.SetActive(false); }

    public void SetTrouble(Gunman.Trouble t) { trouble = t; troubled = true; flinch = 1; }
    public void ClearTrouble() => troubled = false;
    public void Die() { dead = true; Aiming = Working = Climbing = false; }
    public void Fire() { recoil = 1; StartCoroutine(Flash()); }

    IEnumerator Flash()
    {
        muzzleLight.enabled = true;
        muzzleFlash.SetActive(true);
        yield return new WaitForSeconds(0.06f);
        muzzleLight.enabled = false;
        muzzleFlash.SetActive(false);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        cycle += Speed * dt * 4.4f;
        stride = Mathf.MoveTowards(stride, dead || troubled ? 0 : Mathf.Clamp01(Speed / 1.6f), dt * 4);
        aim = Mathf.MoveTowards(aim, Aiming ? 1 : 0, dt * 4);
        recoil = Mathf.MoveTowards(recoil, 0, dt * 5);
        flinch = Mathf.MoveTowards(flinch, 0, dt * 2.5f);
        bool down = dead || troubled && trouble == Gunman.Trouble.Tripped;
        lie = Mathf.MoveTowards(lie, down ? 1 : 0, dt * (down ? 2.4f : 1.2f));

        float swing = Mathf.Sin(cycle) * 32 * stride;
        leftThigh.localRotation = Quaternion.Euler(-swing + (Climbing ? -70 : 0), 0, 0);
        rightThigh.localRotation = Quaternion.Euler(swing + lie * -18, 0, 0);
        leftShin.localRotation = Quaternion.Euler(Mathf.Max(0, Mathf.Sin(cycle - 1.9f)) * 46 * stride + (Climbing ? 80 : 0), 0, 0);
        rightShin.localRotation = Quaternion.Euler(Mathf.Max(0, Mathf.Sin(cycle + 1.24f)) * 46 * stride + lie * 30, 0, 0);

        // Falling is a tilt around the feet with a little bounce at the end.
        float fall = lie * lie * (3 - 2 * lie);
        root.localRotation = Quaternion.Euler(-84 * fall, 0, 7 * fall);
        root.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(cycle)) * 0.03f * stride + 0.13f * fall, 0);

        bool covering = troubled && !down && trouble != Gunman.Trouble.Hit;
        float hunch = covering ? 24 : 6;
        float pound = Working ? Mathf.Max(0, Mathf.Sin(Time.time * 9f)) * 14 : 0;
        torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.Euler(hunch * (1 - aim) + pound * 0.5f - flinch * 20, flinch * 18, 0), dt * 9);
        head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(covering ? 24 : 0, Mathf.Sin(Time.time * 0.9f) * 14 * (1 - aim), 0), dt * 6);

        float raised = covering ? -140 : Mathf.Lerp(-52, -88, aim) - recoil * 22 - pound;
        rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(raised - hunch * (1 - aim) * 0.5f, covering ? -25 : -6, 0), dt * 12);
        leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(covering ? -140 : -84 - pound, covering ? 25 : 3, 0), dt * 12);
    }
}
