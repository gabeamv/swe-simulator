using UnityEngine;

/// <summary>Turns slowly about its own z axis: wind pump, cooling fans.</summary>
public class Spinner : MonoBehaviour
{
    [SerializeField] float degreesPerSecond = 40f;

    void Update()
    {
        transform.Rotate(0f, 0f, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
