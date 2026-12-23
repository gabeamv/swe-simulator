using UnityEngine;

/// <summary>Chase camera with mouse orbit that settles back behind the tractor, plus a cab view.</summary>
[RequireComponent(typeof(Camera))]
public class FollowCamera : MonoBehaviour
{
    [SerializeField] TractorController tractor;
    [SerializeField] Transform cabSeat;

    [Header("Chase view")]
    [SerializeField] float distance = 9.5f;
    [SerializeField] float pivotHeight = 1.9f;
    [SerializeField] float pitch = 17f;
    [SerializeField] float turnSmoothing = 3.2f;
    [SerializeField] float fieldOfView = 55f;

    [Header("Mouse")]
    [SerializeField] float mouseSensitivity = 0.10f;
    [SerializeField] float recentreDelay = 2.5f;
    [SerializeField] float cabFieldOfView = 72f;

    Camera cam;
    float yaw, orbitYaw, orbitPitch, idle, currentDistance;
    Vector3 pivot;

    public bool InCab { get; private set; }
    /// <summary>Extra room for a long rig such as the trailer.</summary>
    public float ExtraDistance { get; set; }
    public Vector2 LookInput { get; set; }

    void Start()
    {
        cam = GetComponent<Camera>();
        Snap();
    }

    public void ToggleView()
    {
        InCab = !InCab;
        orbitYaw = orbitPitch = 0f;
    }

    public void Snap()
    {
        yaw = tractor.transform.eulerAngles.y;
        pivot = tractor.transform.position;
        currentDistance = distance;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        orbitYaw += LookInput.x * mouseSensitivity;
        orbitPitch -= LookInput.y * mouseSensitivity;
        idle = LookInput.sqrMagnitude > 0.5f ? 0f : idle + dt;
        if (idle > recentreDelay && Mathf.Abs(tractor.Speed) > 0.8f)
        {
            float k = 1f - Mathf.Exp(-dt * 1.8f);
            orbitYaw = Mathf.LerpAngle(orbitYaw, 0f, k);
            orbitPitch = Mathf.Lerp(orbitPitch, 0f, k);
        }

        if (InCab)
        {
            orbitYaw = Mathf.Clamp(orbitYaw, -160f, 160f);
            orbitPitch = Mathf.Clamp(orbitPitch, -40f, 50f);
            transform.SetPositionAndRotation(cabSeat.position, cabSeat.rotation * Quaternion.Euler(orbitPitch, orbitYaw + tractor.SteerAngle * 0.25f, 0f));
            cam.fieldOfView = cabFieldOfView;
            cam.nearClipPlane = 0.08f;
            return;
        }

        orbitYaw = Mathf.Repeat(orbitYaw + 180f, 360f) - 180f;
        orbitPitch = Mathf.Clamp(orbitPitch, -14f, 55f);
        yaw = Mathf.LerpAngle(yaw, tractor.transform.eulerAngles.y, 1f - Mathf.Exp(-dt * turnSmoothing));
        // The pivot trails very slightly, which gives a sense of the tractor's pull.
        pivot = Vector3.Lerp(pivot, tractor.transform.position, 1f - Mathf.Exp(-dt * 14f));

        Quaternion rotation = Quaternion.Euler(pitch + orbitPitch, yaw + orbitYaw, 0f);
        Vector3 centre = pivot + Vector3.up * pivotHeight;
        float wanted = distance + ExtraDistance;
        // Do not let buildings come between the camera and the tractor.
        if (Physics.SphereCast(centre, 0.35f, rotation * Vector3.back, out RaycastHit hit, wanted, 1, QueryTriggerInteraction.Ignore))
            wanted = Mathf.Max(3f, hit.distance);
        currentDistance = Mathf.Lerp(currentDistance, wanted, 1f - Mathf.Exp(-dt * (wanted < currentDistance ? 12f : 2.5f)));
        Vector3 position = centre + rotation * Vector3.back * currentDistance;
        position.y = Mathf.Max(position.y, 0.6f);
        transform.SetPositionAndRotation(position, rotation);
        cam.fieldOfView = fieldOfView + Mathf.Clamp01(tractor.Speed / 8.5f) * 4f;
        cam.nearClipPlane = 0.25f;
    }
}
