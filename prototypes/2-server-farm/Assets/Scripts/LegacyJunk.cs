using UnityEngine;

/// <summary>An old sign or a dead beige box standing in the weeds. Falls over when hit and goes under with the plough.</summary>
public class LegacyJunk : MonoBehaviour
{
    [SerializeField] FieldGrid field;
    [SerializeField] TractorController tractor;
    [SerializeField] bool topples = true;

    float fall, sink;
    Vector3 axis;
    Quaternion upright;
    Vector3 home;

    void Start()
    {
        upright = transform.rotation;
        home = transform.position;
    }

    void Update()
    {
        Vector3 d = transform.position - tractor.transform.position;
        Vector3 f = tractor.transform.forward;
        float along = Vector3.Dot(d, f), across = Mathf.Abs(d.x * f.z - d.z * f.x);
        if (topples && fall == 0f && along > -1f && along < 3.9f && across < 1.3f)
        {
            fall = 0.01f;
            axis = Vector3.Cross(Vector3.up, f);
        }
        if (fall > 0f && fall < 1f)
        {
            fall = Mathf.Min(1f, fall + Time.deltaTime * 3f);
            transform.rotation = Quaternion.AngleAxis(86f * fall * fall, axis) * upright;
        }
        if (sink > 0f || field.IsPloughed(home))
        {
            sink += Time.deltaTime * 2f;
            transform.position = home + Vector3.down * sink * 0.9f;
            if (sink > 1.6f) gameObject.SetActive(false);
        }
    }
}
