using UnityEngine;

/// <summary>The living room window. Once it is smashed it stays open for the rest of the night.</summary>
public class BreakableWindow : MonoBehaviour
{
    public GameManager game;
    public GameObject glass, cracks, shards;
    public Collider paneCollider;
    public AudioSource speaker;

    public bool Broken { get; private set; }
    int hits;

    /// <summary>One blow to the glass. The third one breaks it.</summary>
    public void Hit()
    {
        if (Broken) return;
        hits++;
        cracks.SetActive(true);
        speaker.PlayOneShot(game.sound.glassHit, 0.9f);
        if (hits < 3) return;
        Broken = true;
        glass.SetActive(false);
        cracks.SetActive(false);
        shards.SetActive(true);
        paneCollider.enabled = false;
        speaker.PlayOneShot(game.sound.glassBreak, 1f);
    }
}
