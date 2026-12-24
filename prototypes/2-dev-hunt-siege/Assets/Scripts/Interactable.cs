using UnityEngine;

/// <summary>Anything in the house the player can use with E.</summary>
public abstract class Interactable : MonoBehaviour
{
    [Tooltip("The spot the player has to look at.")]
    public Transform focusPoint;
    /// <summary>Text for the hint, or empty if there is nothing to do right now.</summary>
    public abstract string Prompt { get; }
    /// <summary>Seconds the player has to hold E. Zero means one press is enough.</summary>
    public virtual float HoldSeconds => 0;
    public abstract void Interact(PlayerController player);
}
