using System.Collections;
using UnityEngine;

/// <summary>Brew a cup, take it, feel better. The mug then travels with you to the desk.</summary>
public class CoffeeMachine : Interactable
{
    public GameManager game;
    public GameAudio sound;
    public float brewSeconds = 4f;
    [Tooltip("Focus you get back from one cup (out of 100).")]
    public float focusPerCup = 100f;

    [Header("Parts")]
    public GameObject machineMug;
    public Transform coffeeSurface;
    public GameObject stream;
    public GameObject handMug;
    public GameObject deskMug;
    public Renderer lightRenderer;
    public Material lightIdle, lightBusy, lightReady;

    public enum State { Idle, Brewing, Ready }
    public State Now { get; private set; }

    void Awake()
    {
        machineMug.SetActive(false);
        stream.SetActive(false);
        handMug.SetActive(false);
        deskMug.SetActive(false);
    }

    public override string Prompt => Now switch
    {
        State.Idle => "Make a coffee",
        State.Ready => "Take the coffee",
        _ => ""
    };

    public override void Interact(PlayerController player)
    {
        if (Now == State.Idle) StartCoroutine(Brew());
        else if (Now == State.Ready) StartCoroutine(Drink());
    }

    IEnumerator Brew()
    {
        Now = State.Brewing;
        handMug.SetActive(false);
        machineMug.SetActive(true);
        lightRenderer.sharedMaterial = lightBusy;
        sound.StartBrewing();
        yield return new WaitForSeconds(0.6f);
        stream.SetActive(true);
        for (float t = 0; t < 1; t += Time.deltaTime / brewSeconds)
        {
            coffeeSurface.localPosition = new Vector3(0, Mathf.Lerp(0.012f, 0.078f, t), 0);
            yield return null;
        }
        stream.SetActive(false);
        sound.StopBrewing();
        lightRenderer.sharedMaterial = lightReady;
        Now = State.Ready;
    }

    IEnumerator Drink()
    {
        Now = State.Idle;
        machineMug.SetActive(false);
        deskMug.SetActive(false);
        handMug.SetActive(true);
        lightRenderer.sharedMaterial = lightIdle;
        sound.Sip();

        // Lift the mug, sip, lower it again while focus fills up.
        Transform mug = handMug.transform;
        Vector3 rest = mug.localPosition;
        Quaternion restTurn = mug.localRotation;
        float given = 0;
        for (float t = 0; t < 1; t += Time.deltaTime / 1.6f)
        {
            float lift = Mathf.Sin(t * Mathf.PI);
            mug.localPosition = rest + new Vector3(-0.1f, 0.09f, -0.03f) * lift;
            mug.localRotation = restTurn * Quaternion.Euler(-35f * lift, 0, 0);
            float give = focusPerCup * t - given;
            game.RestoreFocus(give);
            given += give;
            yield return null;
        }
        game.RestoreFocus(focusPerCup - given);
        mug.localPosition = rest;
        mug.localRotation = restTurn;
    }

    /// <summary>Called when the player sits down: the mug in the hand goes on the desk.</summary>
    public void PutMugOnDesk()
    {
        if (!handMug.activeSelf) return;
        handMug.SetActive(false);
        deskMug.SetActive(true);
        sound.MugDown();
    }
}
