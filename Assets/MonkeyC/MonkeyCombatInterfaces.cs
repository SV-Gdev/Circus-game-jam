using System;
using UnityEngine;

public interface IInteractable
{
    string InteractionPrompt { get; }
    bool CanInteract(GameObject interactor);
    void Interact(GameObject interactor);
    event Action<GameObject> OnInteracted;
}

public interface IThrowable
{
    bool IsHeld { get; }
    Rigidbody Body { get; }
    void OnPickedUp(Transform holdParent);
    void OnThrown(Vector3 velocity, GameObject thrower);
    event Action<GameObject> OnPickedUpEvent;
    event Action<Vector3, GameObject> OnThrownEvent;
}

public interface IDamageable
{
    float CurrentHealth { get; }
    bool IsDead { get; }
    void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, GameObject instigator);
    event Action<float, GameObject> OnDamaged;
    event Action<GameObject> OnDied;
}