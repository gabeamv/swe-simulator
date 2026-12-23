using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Intro, Playing, Paused, Summary }
public enum Stage { FetchPlough, Plough, FetchSeeder, Seed, FetchHarvester, Harvest, Deliver }

/// <summary>What the end screen shows.</summary>
public struct Result
{
    public string grade, verdict;
    public float coverage, yield, straightness, seconds;
    public int racks, bugsCleared, bugsReported;
    public long requests;
    public int cropPay, straightBonus, timeBonus;
    public float score;
    public int TotalPay => cropPay + straightBonus + timeBonus;
}

/// <summary>Runs the contract: reads input, works out what the player should do next, swaps implements, pays out.</summary>
public class GameDirector : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] TractorInput input;
    [SerializeField] TractorController tractor;
    [SerializeField] FollowCamera followCamera;
    [SerializeField] FieldGrid field;
    [SerializeField] RackCrop crop;
    [SerializeField] BugSwarm bugs;
    [SerializeField] Plough plough;
    [SerializeField] Seeder seeder;
    [SerializeField] Harvester harvester;
    [SerializeField] Transform intakePit;
    [SerializeField] Transform marker;
    [SerializeField] Transform siloLevel;
    [SerializeField] Hud hud;
    [SerializeField] FarmAudio sound;

    [Header("Contract")]
    [Tooltip("Share of the field to plough and to seed before the next job is suggested.")]
    [SerializeField] float jobDoneShare = 0.93f;
    [SerializeField] int requestsPerRack = 12500;
    [SerializeField] float payPerThousandRequests = 0.5f;
    [SerializeField] int straightRowsBonus = 400;
    [SerializeField] int onTimeBonus = 500;
    [Tooltip("Finish within this many seconds for the full time bonus...")]
    [SerializeField] float parSeconds = 330f;
    [Tooltip("...and by this time it has dropped to nothing.")]
    [SerializeField] float slowSeconds = 660f;

    Implement attached;
    float raisedInFieldTimer;
    bool swapping;
    float deliveredValue;
    int deliveredRacks;

    public GameState State { get; private set; } = GameState.Intro;
    public Stage Stage { get; private set; }
    public float Seconds { get; private set; }
    public Result Result { get; private set; }
    public string Prompt { get; private set; } = "";
    public Implement Attached => attached;
    public TractorController Tractor => tractor;
    public FieldGrid Field => field;
    public RackCrop Crop => crop;
    public BugSwarm Bugs => bugs;
    public Plough Plough => plough;
    public Seeder Seeder => seeder;
    public Harvester Harvester => harvester;
    public Transform IntakePit => intakePit;
    public FollowCamera FollowCamera => followCamera;
    public int DeliveredRacks => deliveredRacks;
    public float DeliveredValue => deliveredValue;
    public float HarvestedFraction => crop.Planted == 0 ? 0f : (float)harvester.TotalHarvested / crop.Planted;
    public long EstimatedRequests => (long)((deliveredValue + harvester.LoadValue) * requestsPerRack);

    void Start()
    {
        Time.timeScale = 1f;
        ShowCursor(true);
        bugs.Landed += p => { hud.Toast("Bug reported in the field. Drive past to clear it.", true); sound.BugLanded(); };
        bugs.Squashed += p => { hud.Toast("Bug cleared.", false); sound.BugCleared(); };
        plough.CropDestroyed += n => hud.Toast("Rolled back: you ploughed up planted racks.", true);
        seeder.Dropped += sound.SeedDropped;
        harvester.Collected += n => sound.RackCollected();
        UpdateSilo();
        UpdateStage();
        hud.Bind(this);
    }

    public void StartWork()
    {
        if (State != GameState.Intro) return;
        State = GameState.Playing;
        ShowCursor(false);
    }

    public void SetPaused(bool paused)
    {
        if (State != GameState.Playing && State != GameState.Paused) return;
        State = paused ? GameState.Paused : GameState.Playing;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
        ShowCursor(paused);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Quit()
    {
        Application.Quit();
    }

    static void ShowCursor(bool show)
    {
        Cursor.visible = show;
        Cursor.lockState = show ? CursorLockMode.None : CursorLockMode.Locked;
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused && State == GameState.Playing && !AutoPlayer.Active) SetPaused(true);
    }

    void Update()
    {
        if (input.PausePressed && State == GameState.Paused) SetPaused(false);
        else if (input.PausePressed && State == GameState.Playing) SetPaused(true);
        else if (State == GameState.Intro && (input.FinishPressed || input.InteractPressed)) StartWork();

        bool driving = State == GameState.Playing && !swapping && !harvester.Unloading;
        tractor.DriveInput = driving ? input.Drive : 0f;
        tractor.SteerInput = driving ? input.Steer : 0f;
        followCamera.LookInput = State == GameState.Playing ? input.Look : Vector2.zero;
        sound.Horn(State == GameState.Playing && input.HornHeld);
        Prompt = "";
        if (State != GameState.Playing) return;

        Seconds += Time.deltaTime;
        UpdateStage();
        followCamera.ExtraDistance = Mathf.MoveTowards(followCamera.ExtraDistance, attached == harvester ? 3.5f : 0f, Time.deltaTime * 3f);
        if (input.ViewPressed) followCamera.ToggleView();
        if (input.UnstickPressed) Unstick();
        if (swapping || harvester.Unloading) return;

        if (input.LiftPressed && attached != null)
        {
            attached.ToggleLift();
            sound.Hydraulics();
        }
        Interact();
        RemindToLower();
    }

    void Interact()
    {
        bool stopped = Mathf.Abs(tractor.Speed) < 1.6f;
        if (attached == harvester && harvester.Load > 0 && !AtPit() && NearPit())
        {
            Prompt = "Pull forward until the trailer is over the grate";
            return;
        }
        if (attached == harvester && AtPit())
        {
            if (harvester.Load == 0)
            {
                if (deliveredRacks > 0)
                {
                    Prompt = "<b>Enter</b>  Finish the contract now, or go back for the rest";
                    if (input.FinishPressed) Finish();
                }
                return;
            }
            Prompt = stopped ? "<b>E</b>  Tip " + harvester.Load + " racks into the data barn" : "Stop here to unload";
            if (stopped && input.InteractPressed)
            {
                if (harvester.Lowered) harvester.ToggleLift();
                sound.Hydraulics();
                harvester.Unload(intakePit.position, Delivered, UnloadFinished);
            }
            return;
        }

        Implement near = ImplementAtBay();
        if (near == null) return;
        string action = near == attached ? "Put back the " : attached == null ? "Attach the " : "Swap to the ";
        if (near == harvester && attached == harvester && harvester.Load > 0) { Prompt = "Empty the trailer at the data barn first"; return; }
        if (attached == harvester && harvester.Load > 0) { Prompt = "Empty the trailer at the data barn first"; return; }
        Prompt = stopped ? "<b>E</b>  " + action + near.displayName.ToLower() : "Stop here for the " + near.displayName.ToLower();
        if (stopped && input.InteractPressed) StartCoroutine(Swap(near == attached ? null : near));
    }

    /// <summary>True when the back of the trailer is over the intake grate.</summary>
    public bool AtPit()
    {
        Vector3 d = harvester.TrailerRear - intakePit.position;
        return Mathf.Abs(d.x) < 2.6f && Mathf.Abs(d.z) < 2.9f;
    }

    bool NearPit() => (tractor.transform.position - intakePit.position).sqrMagnitude < 7f * 7f;

    /// <summary>The implement whose bay the tractor is standing in, if any.</summary>
    public Implement ImplementAtBay()
    {
        Vector3 p = tractor.transform.position + tractor.transform.forward * 1.2f;
        foreach (Implement i in new Implement[] { plough, seeder, harvester })
            if (Mathf.Abs(p.x - i.bay.position.x) < 3.6f && Mathf.Abs(p.z - i.bay.position.z) < 3.4f) return i;
        return null;
    }

    IEnumerator Swap(Implement next)
    {
        swapping = true;
        yield return hud.Fade(1f, 0.3f);
        if (attached != null) attached.Park();
        attached = next;
        if (next != null) next.Attach(tractor);
        sound.Clank();
        yield return new WaitForSeconds(0.25f);
        yield return hud.Fade(0f, 0.35f);
        swapping = false;
        if (next != null) hud.Toast(next.displayName + " attached. Press F to lower it in the field.", false);
    }

    void RemindToLower()
    {
        bool useful = attached != null && !attached.Lowered && Stage != Stage.Deliver && FieldGrid.Contains(tractor.transform.position, -1f) && !HeadingForBarn();
        raisedInFieldTimer = useful ? raisedInFieldTimer + Time.deltaTime : 0f;
        if (raisedInFieldTimer > 1.5f && Prompt == "") Prompt = "<b>F</b>  Lower the " + attached.displayName.ToLower();
    }

    bool HeadingForBarn() => Stage == Stage.FetchPlough || Stage == Stage.FetchSeeder || Stage == Stage.FetchHarvester;

    void Unstick()
    {
        // Back onto the lane beside the shed, in case the player wedges the tractor somewhere.
        tractor.Teleport(new Vector3(FarmLayout.LaneX, 0f, -14f), 0f);
        followCamera.Snap();
    }

    /// <summary>
    /// Works out the next job from the state of the field, so it stays right even if the player does things out of order.
    /// </summary>
    void UpdateStage()
    {
        bool allCollected = crop.Planted > 0 && harvester.TotalHarvested >= crop.Planted * 0.94f;
        if (allCollected && (harvester.Load > 0 || FieldMostlyWorked)) Stage = Stage.Deliver;
        else if (field.PloughedFraction < jobDoneShare && (crop.Planted < 200 || crop.Standing == 0)) Stage = attached == plough ? Stage.Plough : Stage.FetchPlough;
        else if (field.SeededFraction < jobDoneShare * field.PloughedFraction - 0.02f && (harvester.TotalHarvested == 0 || crop.Standing == 0) && attached != harvester)
            Stage = attached == seeder ? Stage.Seed : Stage.FetchSeeder;
        else Stage = attached == harvester ? Stage.Harvest : Stage.FetchHarvester;

        Transform goal = Stage == Stage.FetchPlough ? plough.bay
                       : Stage == Stage.FetchSeeder ? seeder.bay
                       : Stage == Stage.FetchHarvester ? harvester.bay
                       : Stage == Stage.Deliver ? intakePit : null;
        bool show = goal != null && State == GameState.Playing && !(goal == intakePit && AtPit());
        if (marker.gameObject.activeSelf != show) marker.gameObject.SetActive(show);
        if (show)
        {
            marker.position = goal.position + Vector3.up * (3.6f + Mathf.Sin(Time.time * 2f) * 0.18f);
            marker.Rotate(0f, 50f * Time.deltaTime, 0f);
        }
    }

    bool FieldMostlyWorked => field.SeededFraction > 0.8f;

    void Delivered(int racks, float value)
    {
        deliveredRacks += racks;
        deliveredValue += value;
        sound.RackDelivered();
        UpdateSilo();
    }

    void UpdateSilo()
    {
        float full = Mathf.Clamp01(deliveredValue / 650f);
        siloLevel.localScale = new Vector3(1f, Mathf.Max(0.004f, full), 1f);
    }

    void UnloadFinished()
    {
        // A part load from part of the field does not end the contract; the player can carry on or press Enter.
        if (Stage == Stage.Deliver && FieldMostlyWorked) Finish();
        else hud.Toast("Load delivered. There is still work to do in the field.", false);
    }

    /// <summary>Ends the contract with whatever has been delivered. Also on the pause menu as "Hand in early".</summary>
    public void Finish()
    {
        if (State == GameState.Summary) return;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        State = GameState.Summary;
        marker.gameObject.SetActive(false);
        ShowCursor(true);

        var r = new Result
        {
            coverage = field.SeededFraction,
            yield = crop.Planted == 0 ? 0f : Mathf.Clamp01(deliveredValue / crop.Planted),
            straightness = field.Straightness,
            seconds = Seconds,
            racks = deliveredRacks,
            bugsCleared = bugs.Cleared,
            bugsReported = bugs.Reported,
            requests = (long)(deliveredValue * requestsPerRack),
        };
        float onTime = deliveredRacks == 0 ? 0f : Mathf.InverseLerp(slowSeconds, parSeconds, Seconds);
        float neat = deliveredRacks == 0 ? 0f : r.straightness;
        // Finishing part of the field well should not earn full marks for yield, straightness or speed.
        float share = Mathf.Clamp01(r.coverage / 0.9f);
        r.cropPay = Mathf.RoundToInt(r.requests / 1000f * payPerThousandRequests);
        r.straightBonus = Mathf.RoundToInt(straightRowsBonus * Mathf.InverseLerp(0.6f, 0.95f, neat) * share);
        r.timeBonus = Mathf.RoundToInt(onTimeBonus * onTime * share);
        r.score = 35f * r.coverage + share * (40f * r.yield + 12f * neat + 13f * onTime);
        if (deliveredRacks == 0) r.score = Mathf.Min(r.score, 30f);
        r.grade = r.score >= 95f ? "A+" : r.score >= 88f ? "A" : r.score >= 76f ? "B" : r.score >= 62f ? "C" : r.score >= 45f ? "D" : "F";
        r.verdict = r.grade == "A+" ? "Five nines. The client has asked for you by name."
                  : r.grade == "A" ? "A clean release. Straight rows and a heavy crop."
                  : r.grade == "B" ? "Good harvest. A few corners left for the next sprint."
                  : r.grade == "C" ? "It shipped. The field will need another pass."
                  : r.grade == "D" ? "Below forecast. Some of the legacy code is still standing."
                  : "The contract was handed back unfinished.";
        Result = r;
        hud.ShowSummary(r);
        sound.ContractDone(r.score >= 45f);
    }
}
