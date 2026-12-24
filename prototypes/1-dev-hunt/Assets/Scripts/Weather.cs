using System.Collections;
using UnityEngine;

/// <summary>Lightning: for a moment you see the whole garden, and whoever is standing in it.</summary>
public class Weather : MonoBehaviour
{
    public GameManager game;
    [Tooltip("The moon. Lightning simply makes it very bright for a moment, so walls and roof still cast shadows.")]
    public Light moon;
    public float flashBrightness = 3f;
    public float shortestGap = 24f, longestGap = 50f;

    public bool Flashing { get; private set; }

    IEnumerator Start()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(shortestGap, longestGap));
            yield return Flash();
        }
    }

    public IEnumerator Flash()
    {
        Flashing = true;
        float calm = moon.intensity;
        foreach (float level in new[] { 1f, 0.2f, 0.75f })
        {
            moon.intensity = calm + flashBrightness * level;
            yield return new WaitForSeconds(0.07f);
        }
        for (float t = 1; t > 0; t -= Time.deltaTime / 0.35f) { moon.intensity = calm + flashBrightness * 0.6f * t * t; yield return null; }
        moon.intensity = calm;
        Flashing = false;
        yield return new WaitForSeconds(Random.Range(0.6f, 2f));
        game.sound.Thunder(Random.Range(0.4f, 0.75f));
    }
}
