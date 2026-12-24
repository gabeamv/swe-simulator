using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The state of the whole game: title, story, playing, paused, won or lost.
/// The night itself (waves, tasks, messages) is run by NightDirector.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum Phase { Title, Story, Playing, Won, Lost }

    [Header("Things in the scene")]
    public PlayerController player;
    public Pistol pistol;
    public House house;
    public Computer computer;
    public NightDirector night;
    public GameAudio sound;
    public Hud hud;

    public Phase Now { get; private set; } = Phase.Title;
    public bool Paused { get; private set; }
    public float SecondsPlayed { get; private set; }

    /// <summary>True while the player can move, shoot and type.</summary>
    public bool Active => Now == Phase.Playing && !Paused;

    void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void Update()
    {
        if (Active) SecondsPlayed += Time.deltaTime;
    }

    public void ShowStory()
    {
        if (Now == Phase.Title) Now = Phase.Story;
    }

    public void BeginNight()
    {
        if (Now == Phase.Playing) return;
        Now = Phase.Playing;
        night.Begin();
    }

    public void Win() => End(Phase.Won);
    public void Lose() => End(Phase.Lost);

    void End(Phase phase)
    {
        if (Now != Phase.Playing) return;
        Now = phase;
        hud.ShowResult(phase == Phase.Won);
    }

    public void SetPaused(bool paused)
    {
        if (Now != Phase.Playing) return;
        Paused = paused;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
    }

    /// <summary>Loading the scene again is the simplest way to be sure that nothing is left over.</summary>
    public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
