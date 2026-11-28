using System;
using UnityEngine;

public abstract class MonkeyStateMachineBase<TStance> : MonoBehaviour where TStance : Enum
{
    [SerializeField] private TStance initialStance;

    public TStance CurrentStance { get; private set; }
    public TStance PreviousStance { get; private set; }
    public bool IsJumping { get; private set; }
    public bool IsWalkMoving { get; private set; }
    public bool IsClimbMoving { get; private set; }

    public event Action<TStance, TStance> OnStanceChanged;
    public event Action<TStance, float> OnJumped;
    public event Action<TStance> OnLanded;
    public event Action<bool> OnWalkMovementChanged;
    public event Action<bool> OnClimbMovementChanged;
    public event Action<string, object> OnCustomEvent;

    protected virtual void Awake()
    {
        CurrentStance = initialStance;
        PreviousStance = initialStance;
    }

    public bool SetStance(TStance nextStance)
    {
        if (Equals(CurrentStance, nextStance)) return false;
        if (!CanChangeStance(CurrentStance, nextStance)) return false;

        PreviousStance = CurrentStance;
        OnStanceExit(PreviousStance);

        CurrentStance = nextStance;
        OnStanceEnter(CurrentStance);

        OnStanceChanged?.Invoke(PreviousStance, CurrentStance);
        return true;
    }

    public void SetWalkMoving(bool moving)
    {
        if (IsWalkMoving == moving) return;
        IsWalkMoving = moving;
        OnWalkMovementChanged?.Invoke(IsWalkMoving);
    }

    public void SetClimbMoving(bool moving)
    {
        if (IsClimbMoving == moving) return;
        IsClimbMoving = moving;
        OnClimbMovementChanged?.Invoke(IsClimbMoving);
    }

    public virtual void NotifyJump(float jumpVelocityY)
    {
        IsJumping = true;
        OnJumped?.Invoke(CurrentStance, jumpVelocityY);
    }

    public virtual void NotifyLanded()
    {
        if (!IsJumping) return;

        IsJumping = false;
        OnLanded?.Invoke(CurrentStance);
    }

    public void RaiseEvent(string eventName, object payload = null)
    {
        OnCustomEvent?.Invoke(eventName, payload);
    }

    protected virtual bool CanChangeStance(TStance fromStance, TStance toStance) => true;
    protected virtual void OnStanceEnter(TStance stance) { }
    protected virtual void OnStanceExit(TStance stance) { }
}