using TMPro;
using UnityEngine;

public class FloatingDamagePopup : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI damageText;
    [SerializeField] private float floatSpeed = 1.4f;
    [SerializeField] private float lifetime = 0.85f;
    [SerializeField] private Vector3 randomSpread = new Vector3(0.35f, 0.25f, 0.2f);
    [SerializeField] private Color normalDamageColor = new Color(1f, 0.88f, 0.15f, 1f);
    [SerializeField] private bool enableDebugLogs = true;
    [SerializeField] private float coordLogInterval = 0.2f;

    private float timer;
    private float coordLogTimer;
    private Color baseColor;
    private Transform camTransform;
    private Camera activeCam;

    private void Awake()
    {
        if (damageText == null)
            damageText = GetComponentInChildren<TextMeshProUGUI>();

        RefreshCamera();

        if (enableDebugLogs && damageText == null)
            Debug.LogWarning($"[FloatingDamagePopup] '{name}' could not find a TextMeshProUGUI component.");
    }

    private void RefreshCamera()
    {
        activeCam = Camera.main;
        camTransform = activeCam != null ? activeCam.transform : null;
    }

    public void Initialize(float amount, Vector3 worldSpawnPos, Color? customColor = null)
    {
        if (damageText == null)
        {
            if (enableDebugLogs)
                Debug.LogWarning($"[FloatingDamagePopup] '{name}' Initialize aborted because damageText is null.");
            return;
        }

        if (camTransform == null)
            RefreshCamera();

        Vector3 offset = new Vector3(
            Random.Range(-randomSpread.x, randomSpread.x),
            Random.Range(0.2f, 0.2f + randomSpread.y),
            Random.Range(-randomSpread.z, randomSpread.z)
        );

        transform.position = worldSpawnPos + offset;
        timer = 0f;
        coordLogTimer = 0f;

        baseColor = customColor ?? normalDamageColor;
        damageText.text = Mathf.RoundToInt(amount).ToString();
        damageText.color = baseColor;

        if (enableDebugLogs)
        {
            string screenInfo = "no cam";
            if (activeCam != null)
            {
                Vector3 vp = activeCam.WorldToViewportPoint(transform.position);
                screenInfo = $"viewport=({vp.x:F2}, {vp.y:F2}, z={vp.z:F2})";
            }

            Debug.Log(
                $"[FloatingDamagePopup] '{name}' SPAWNED text='{damageText.text}' | " +
                $"worldPos={transform.position} | localPos={transform.localPosition} | " +
                $"worldScale={transform.lossyScale} | {screenInfo}"
            );
        }
    }

    private void Update()
    {
        transform.position += Vector3.up * (floatSpeed * Time.deltaTime);

        if (camTransform == null)
            RefreshCamera();

        if (camTransform != null)
        {
            Vector3 lookDir = transform.position - camTransform.position;
            if (lookDir.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(lookDir);
        }

        timer += Time.deltaTime;
        coordLogTimer += Time.deltaTime;

        if (enableDebugLogs && coordLogTimer >= coordLogInterval)
        {
            coordLogTimer = 0f;
            string vpText = "no cam";
            if (activeCam != null)
            {
                Vector3 vp = activeCam.WorldToViewportPoint(transform.position);
                vpText = $"vp=({vp.x:F2}, {vp.y:F2}, depth={vp.z:F2})";
            }

            Debug.Log(
                $"[FloatingDamagePopup] '{name}' t={timer:F2}s | worldPos={transform.position} | {vpText}"
            );
        }

        float progress = Mathf.Clamp01(timer / lifetime);

        if (damageText != null)
        {
            Color c = baseColor;
            c.a = Mathf.Lerp(1f, 0f, progress * progress);
            damageText.color = c;
        }

        if (timer >= lifetime)
        {
            if (enableDebugLogs)
                Debug.Log($"[FloatingDamagePopup] '{name}' lifetime ({lifetime}s) finished at {transform.position}; destroying.");
            Destroy(gameObject);
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, 0.15f);
    }
}