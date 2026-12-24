using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>The player's only weapon. Left mouse fires, right mouse aims, R reloads.</summary>
public class Pistol : MonoBehaviour
{
    [Header("Easy things to tweak")]
    public int magazineSize = 6;
    public int spareAtStart = 3;
    public float secondsBetweenShots = 0.28f;
    public float reloadSeconds = 1.7f;
    [Tooltip("How far a bullet can stray, in degrees.")]
    public float spreadFromHip = 1.3f, spreadAiming = 0.12f, spreadMoving = 1.6f;
    public float recoilDegrees = 3.2f;
    public float hipFieldOfView = 62f, aimFieldOfView = 46f;

    [Header("Parts")]
    public GameManager game;
    public Transform model, slide, magazine;
    public Transform hipPose, aimPose, loweredPose;
    public Light muzzleLight;
    public GameObject muzzleFlash;
    public GameObject bulletHole;
    public ParticleSystem dust;

    public int Loaded { get; private set; }
    public int Spare { get; private set; }
    public bool Reloading { get; private set; }
    public float Aim { get; private set; }
    public int ShotsFired { get; private set; }
    public int ShotsHit { get; private set; }

    float nextShot, kick, slideBack, raise, dip;

    void Awake()
    {
        Loaded = magazineSize;
        Spare = spareAtStart;
        muzzleLight.enabled = false;
        muzzleFlash.SetActive(false);
    }

    public bool Ready => game.Active && !game.player.Seated && !game.player.Moving;

    public void AddRounds(int count)
    {
        Spare += count;
        game.sound.PickUp();
    }

    void Update()
    {
        Mouse mouse = Mouse.current;
        Keyboard keys = Keyboard.current;
        bool ready = Ready;
        bool aiming = ready && !Reloading && mouse != null && mouse.rightButton.isPressed;
        Aim = Mathf.MoveTowards(Aim, aiming ? 1 : 0, Time.deltaTime * 6f);
        if (ready)
        {
            game.player.view.fieldOfView = Mathf.Lerp(hipFieldOfView, aimFieldOfView, Mathf.SmoothStep(0, 1, Aim));
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !Reloading && Time.time > nextShot) PullTrigger();
            if (keys != null && keys.rKey.wasPressedThisFrame && !Reloading && Loaded < magazineSize && Spare > 0) StartCoroutine(Reload());
        }
        MoveModel(ready);
    }

    void PullTrigger()
    {
        nextShot = Time.time + secondsBetweenShots;
        if (Loaded == 0)
        {
            game.sound.EmptyClick();
            if (Spare > 0) StartCoroutine(Reload());
            return;
        }
        Loaded--;
        ShotsFired++;
        Transform eye = game.player.view.transform;
        float spread = Mathf.Lerp(spreadFromHip, spreadAiming, Aim) + (game.player.Speed > 0.5f ? spreadMoving : 0);
        Vector2 stray = Random.insideUnitCircle * spread;
        Vector3 direction = eye.rotation * Quaternion.Euler(stray.y, stray.x, 0) * Vector3.forward;

        // Layer 8 is the gunmen, 0 the house, 9 the doors.
        if (Physics.Raycast(eye.position, direction, out RaycastHit hit, 60f, 1 << 8 | Gunman.SolidLayers, QueryTriggerInteraction.Ignore))
        {
            Gunman gunman = hit.collider.GetComponentInParent<Gunman>();
            dust.transform.SetPositionAndRotation(hit.point, Quaternion.LookRotation(hit.normal));
            dust.Emit(gunman != null ? 7 : 12);
            if (gunman != null)
            {
                ShotsHit++;
                gunman.TakeHit(hit.collider);
                game.sound.BulletThud();
            }
            else Destroy(Instantiate(bulletHole, hit.point + hit.normal * 0.004f, Quaternion.LookRotation(-hit.normal), hit.collider.transform), 60f);
        }

        kick = 1;
        slideBack = 1;
        game.player.Recoil(recoilDegrees * Mathf.Lerp(1f, 0.75f, Aim));
        game.sound.PlayerShot();
        game.night.MakeNoise(transform.position, 30f);
        StartCoroutine(Flash());
    }

    IEnumerator Flash()
    {
        muzzleLight.enabled = true;
        muzzleFlash.SetActive(true);
        muzzleFlash.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360));
        yield return new WaitForSeconds(0.045f);
        muzzleLight.enabled = false;
        muzzleFlash.SetActive(false);
    }

    IEnumerator Reload()
    {
        Reloading = true;
        game.sound.Reload();
        for (float t = 0; t < 1; t += Time.deltaTime / reloadSeconds)
        {
            if (!Ready) { Reloading = false; dip = 0; magazine.localPosition = Vector3.zero; yield break; }
            dip = Mathf.Sin(t * Mathf.PI);
            // The magazine drops out and a full one goes in.
            magazine.localPosition = Vector3.down * 0.16f * Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01((t - 0.15f) / 0.6f) * Mathf.PI) * 1.4f);
            yield return null;
        }
        dip = 0;
        magazine.localPosition = Vector3.zero;
        int take = Mathf.Min(magazineSize - Loaded, Spare);
        Loaded += take;
        Spare -= take;
        slideBack = 1;
        Reloading = false;
    }

    void MoveModel(bool ready)
    {
        float dt = Time.deltaTime;
        raise = Mathf.MoveTowards(raise, ready ? 1 : 0, dt * 3.5f);
        kick = Mathf.MoveTowards(kick, 0, dt * 6);
        slideBack = Mathf.MoveTowards(slideBack, Loaded == 0 && !Reloading ? 0.9f : 0, dt * 9);
        model.gameObject.SetActive(raise > 0.01f);

        float aim = Mathf.SmoothStep(0, 1, Aim), up = Mathf.SmoothStep(0, 1, raise);
        Vector3 p = Vector3.Lerp(Vector3.Lerp(loweredPose.localPosition, hipPose.localPosition, up), aimPose.localPosition, aim);
        Quaternion r = Quaternion.Slerp(Quaternion.Slerp(loweredPose.localRotation, hipPose.localRotation, up), aimPose.localRotation, aim);
        float walk = game.player.WalkCycle * Mathf.PI, sway = game.player.Speed > 0.3f ? 1 - aim * 0.8f : 0;
        p += new Vector3(Mathf.Sin(walk) * 0.006f * sway, -Mathf.Abs(Mathf.Cos(walk)) * 0.006f * sway - dip * 0.07f, -kick * 0.045f);
        r *= Quaternion.Euler(-kick * 9 + dip * 28, 0, dip * 22);
        model.localPosition = p;
        model.localRotation = r;
        slide.localPosition = Vector3.back * 0.032f * slideBack;
    }
}
