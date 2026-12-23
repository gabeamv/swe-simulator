using UnityEngine;

/// <summary>Drops one seedling rack per row at a steady spacing, wherever the soil has been ploughed.</summary>
public class Seeder : Implement
{
    [Header("Planting")]
    [SerializeField] int rows = 4;
    [SerializeField] float rowSpacing = 1.1f;
    [SerializeField] float plantSpacing = 1.0f;

    float sinceLast = 99f;

    /// <summary>Raised for each drop, for the clicking sound.</summary>
    public event System.Action Dropped;

    protected override void DoWork(Vector3 centre, Vector3 forward)
    {
        field.Work(FieldWork.Seed, centre, forward, width, 0.35f);
        sinceLast += tractor.Speed * Time.fixedDeltaTime;
        if (sinceLast < plantSpacing) return;
        sinceLast = 0f;

        Vector3 right = Vector3.Cross(Vector3.up, forward);
        float heading = Quaternion.LookRotation(forward).eulerAngles.y;   // lights face along the row, toward the driver
        bool any = false;
        for (int i = 0; i < rows; i++)
        {
            Vector3 p = centre + right * (i - (rows - 1) * 0.5f) * rowSpacing;
            if (field.IsSeeded(p)) any |= crop.Plant(p, heading);
        }
        if (any) Dropped?.Invoke();
    }
}
