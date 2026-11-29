using UnityEngine;

public enum ItemGripType
{
    Standard,
    TwoHanded
}

[CreateAssetMenu(fileName = "NewThrowableItemData", menuName = "Circus/Throwable Item Data")]
public class ThrowableItemData : ScriptableObject
{
    [Header("Item Identity & Prefab")]
    [SerializeField] private string itemName = "Circus Prop";
    [SerializeField] private GameObject itemPrefab;
    [SerializeField] private ItemGripType gripType = ItemGripType.Standard;

    [Header("Grip & Bounds Alignment")]
    [SerializeField] private float gripForwardPadding = 0.04f;
    [SerializeField] private Vector3 manualGripOffset = Vector3.zero;

    [Header("Optional Pose & Throw Overrides")]
    [SerializeField] private bool useCustomPoseOffsets;
    [SerializeField] private Vector3 carryPosOffset = new Vector3(0.07f, 0.05f, 0.14f);
    [SerializeField] private Vector3 carryEuler = new Vector3(-28f, 0f, -8f);
    [SerializeField] private Vector3 windUpBackOffset = new Vector3(0.05f, 0.18f, -0.14f);
    [SerializeField] private Vector3 windUpEuler = new Vector3(-45f, 0f, 0f);
    [SerializeField] private Vector3 throwImpulsePos = new Vector3(0f, 0.06f, 0.24f);
    [SerializeField] private float throwPitchSnap = 35f;

    [Header("Combat & Throw Tuning")]
    [SerializeField] private float baseDamage = 25f;
    [SerializeField] private float minImpactSpeed = 3.5f;
    [SerializeField] private bool useCustomThrowStats;
    [SerializeField] private float throwSpeedMultiplier = 1f;
    [SerializeField] private float damageMultiplier = 1f;

    public string ItemName => itemName;
    public GameObject ItemPrefab => itemPrefab;
    public ItemGripType GripType => gripType;

    public float GripForwardPadding => gripForwardPadding;
    public Vector3 ManualGripOffset => manualGripOffset;

    public bool UseCustomPoseOffsets => useCustomPoseOffsets;
    public Vector3 CarryPosOffset => carryPosOffset;
    public Vector3 CarryEuler => carryEuler;
    public Vector3 WindUpBackOffset => windUpBackOffset;
    public Vector3 WindUpEuler => windUpEuler;
    public Vector3 ThrowImpulsePos => throwImpulsePos;
    public float ThrowPitchSnap => throwPitchSnap;

    public float BaseDamage => baseDamage;
    public float MinImpactSpeed => minImpactSpeed;
    public bool UseCustomThrowStats => useCustomThrowStats;
    public float ThrowSpeedMultiplier => throwSpeedMultiplier;
    public float DamageMultiplier => damageMultiplier;
}