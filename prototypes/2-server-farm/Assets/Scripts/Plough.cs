using UnityEngine;

/// <summary>Turns legacy code under and leaves clean furrows.</summary>
public class Plough : Implement
{
    /// <summary>Raised when the player ploughs up racks that were already planted.</summary>
    public event System.Action<int> CropDestroyed;

    protected override void DoWork(Vector3 centre, Vector3 forward)
    {
        field.Work(FieldWork.Plough, centre, forward, width, 0.35f);
        int lost = crop.Destroy(centre, forward, width, 0.35f);
        if (lost > 0) CropDestroyed?.Invoke(lost);
    }
}
