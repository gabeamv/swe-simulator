using System;
using UnityEngine;

/// <summary>
/// The real cameras around the house. The selected one draws often, the others take turns,
/// which looks like cheap security video and keeps the game fast.
/// </summary>
public class SecurityCameras : MonoBehaviour
{
    [Serializable]
    public class Feed
    {
        public string name;
        public Camera camera;
        [NonSerialized] public RenderTexture picture;
        [NonSerialized] public bool broken, lockedOut;
    }

    public GameManager game;
    public Feed[] feeds;
    public int Selected { get; private set; }

    int next;
    float mainTimer, otherTimer;

    void Awake()
    {
        foreach (Feed f in feeds)
        {
            f.picture = new RenderTexture(960, 460, 24) { name = f.name };
            f.camera.targetTexture = f.picture;
            f.camera.enabled = false;
        }
    }

    void OnDestroy() { foreach (Feed f in feeds) if (f.picture != null) f.picture.Release(); }

    public void Select(int index) { Selected = index; game.sound.Click(); }
    public bool HasPicture(Feed f) => game.power.IsOn(Circuit.Cameras) && !f.broken;

    void LateUpdate()
    {
        foreach (Feed f in feeds) f.camera.enabled = false;
        // Nobody is looking at the monitors from upstairs, so save the work.
        if (!game.power.IsOn(Circuit.Cameras) || game.player.transform.position.y > -1.5f) return;
        mainTimer -= Time.unscaledDeltaTime;
        otherTimer -= Time.unscaledDeltaTime;
        if (mainTimer <= 0) { mainTimer = 1 / 15f; feeds[Selected].camera.enabled = !feeds[Selected].broken; }
        else if (otherTimer <= 0)
        {
            otherTimer = 1 / 12f;
            next = (next + 1) % feeds.Length;
            if (next != Selected) feeds[next].camera.enabled = !feeds[next].broken;
        }
    }
}
