using System;
using UnityEngine;

public class MonkeyStateMachine : MonkeyStateMachineBase<MonkeyStance>
{
    public bool IsHiding { get; private set; }
    public bool IsCarryingItem { get; private set; }
    public bool IsWindingUp { get; private set; }
    public GameObject HeldItem { get; private set; }
    public ThrowableItemData ActiveItemData { get; private set; }

    public event Action<bool> OnHidingChanged;
    public event Action<bool> OnCarryingChanged;
    public event Action<bool> OnWindUpChanged;
    public event Action<ThrowableItemData> OnActiveItemDataChanged;
    public event Action<GameObject> OnItemPickedUp;
    public event Action<GameObject, Vector3> OnItemThrown;
    public event Action<IDamageable, float> OnDamageDealt;

    protected override void Awake()
    {
        base.Awake();
        SetStance(MonkeyStance.BipedalWalk);
    }

    public void SetHiding(bool hiding)
    {
        if (IsHiding == hiding) return;
        IsHiding = hiding;
        OnHidingChanged?.Invoke(IsHiding);
        RaiseEvent("HidingChanged", IsHiding);
    }

    public void SetCarryingItem(bool carrying, GameObject item = null, ThrowableItemData itemData = null)
    {
        HeldItem = carrying ? item : null;
        bool stateChanged = IsCarryingItem != carrying;
        IsCarryingItem = carrying;

        if (!carrying)
        {
            if (IsWindingUp)
                SetWindingUp(false);

            SetActiveItemData(null);
        }
        else if (itemData != null)
        {
            SetActiveItemData(itemData);
        }

        if (stateChanged)
            OnCarryingChanged?.Invoke(IsCarryingItem);

        if (carrying && item != null)
        {
            OnItemPickedUp?.Invoke(item);
            RaiseEvent("ItemPickedUp", item);
        }
    }

    public void SetActiveItemData(ThrowableItemData itemData)
    {
        if (ActiveItemData == itemData) return;
        ActiveItemData = itemData;
        OnActiveItemDataChanged?.Invoke(ActiveItemData);
        RaiseEvent("ActiveItemDataChanged", ActiveItemData);
    }

    public void SetWindingUp(bool windingUp)
    {
        if (!IsCarryingItem)
            windingUp = false;

        if (IsWindingUp == windingUp) return;
        IsWindingUp = windingUp;
        OnWindUpChanged?.Invoke(IsWindingUp);
        RaiseEvent("WindUpChanged", IsWindingUp);
    }

    public void NotifyItemThrown(GameObject item, Vector3 throwVelocity)
    {
        if (IsWindingUp)
            SetWindingUp(false);

        HeldItem = null;
        IsCarryingItem = false;
        SetActiveItemData(null);
        OnCarryingChanged?.Invoke(false);
        OnItemThrown?.Invoke(item, throwVelocity);
        RaiseEvent("ItemThrown", item);
    }

    public void NotifyDamageDealt(IDamageable target, float amount)
    {
        OnDamageDealt?.Invoke(target, amount);
        RaiseEvent("DamageDealt", amount);
    }
}