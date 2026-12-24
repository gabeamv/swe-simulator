using UnityEngine;

/// <summary>
/// The four real cameras in and around the house. Each one films into a texture that the monitor shows.
/// They only run while the camera page is on screen, and take turns, which keeps the game fast.
/// </summary>
public class SecurityCameras : MonoBehaviour
{
    public GameManager game;
    public Camera[] cameras;
    public string[] labels;
    [Tooltip("Pictures per second for each camera. Low looks more like a cheap security camera.")]
    public float picturesPerSecond = 12f;

    [System.NonSerialized] public bool watching;
    float next;
    int turn;

    void Awake()
    {
        foreach (Camera c in cameras) c.enabled = false;
    }

    void Update()
    {
        foreach (Camera c in cameras) c.enabled = false;
        if (!watching || Time.unscaledTime < next) return;
        next = Time.unscaledTime + 1f / (picturesPerSecond * cameras.Length);
        turn = (turn + 1) % cameras.Length;
        cameras[turn].enabled = true;              // it draws once this frame, then goes back to sleep
    }

    /// <summary>Is a living gunman in this camera's picture? Used for the red motion frame.</summary>
    public bool SeesMotion(int index)
    {
        Camera c = cameras[index];
        foreach (Gunman g in game.night.Gunmen)
        {
            Vector3 chest = g.transform.position + Vector3.up * 1.2f, p = c.WorldToViewportPoint(chest);
            if (p.z < 0.3f || p.z > 16f || p.x < 0 || p.x > 1 || p.y < 0 || p.y > 1) continue;
            if (!Physics.Linecast(c.transform.position + c.transform.forward * 0.15f, chest, Gunman.SolidLayers, QueryTriggerInteraction.Ignore)) return true;
        }
        return false;
    }
}
