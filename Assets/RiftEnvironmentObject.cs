using UnityEngine;

/// <summary>Moves one piece of the environment during the variable rift.</summary>
public sealed class RiftEnvironmentObject : MonoBehaviour
{
    [Header("Разлом мира")]
    [Tooltip("0 — после первого задания, 1 — после второго, 2 — после третьего")]
    [SerializeField, Range(0, 2)] private int restoreGroup;
    [Tooltip("Насколько объект уходит со своего места")]
    [SerializeField] private Vector3 riftOffset;
    [SerializeField] private Vector3 riftEuler;
    [SerializeField, Min(0f)] private float hoverAmplitude;
    [SerializeField] private bool disableColliderWhenBroken;
    [SerializeField] private bool hideWhenRestored;

    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Collider[] colliders;
    private bool[] colliderStates;
    private Renderer[] renderers;
    private Rigidbody body;
    private float phase;
    private float amount;
    private float target;
    private float transitionSeconds = 1f;
    private bool atRest;
    private Vector3 pushOffset;
    private bool colliderStatesCaptured;

    public int RestoreGroup => restoreGroup;
    public float BrokenAmount => amount;
    public bool IsAnimating => target > .001f || amount > .001f;
    public bool CanBePushedWhileBroken => target > 0.5f && amount > 0.3f;

    public bool IsNear(Vector3 point, float radius)
    {
        if (!CanBePushedWhileBroken) return false;
        float radiusSquared = radius * radius;
        if (renderers != null)
            foreach (Renderer renderer in renderers)
                if (renderer && renderer.enabled && renderer.bounds.SqrDistance(point) <= radiusSquared)
                    return true;
        return (transform.position - point).sqrMagnitude <= radiusSquared;
    }

    public void PushWhileBroken(Vector3 worldDirection, float distance)
    {
        if (!CanBePushedWhileBroken) return;
        worldDirection.y = 0f;
        if (worldDirection.sqrMagnitude < 0.01f) return;
        Vector3 localDirection = transform.parent ?
            transform.parent.InverseTransformDirection(worldDirection.normalized) : worldDirection.normalized;
        pushOffset = Vector3.ClampMagnitude(pushOffset + localDirection * distance, 3f);
    }

    public void Rebase()
    {
        originalPosition = transform.localPosition;
        originalRotation = transform.localRotation;
        amount = 0f;
        target = 0f;
        pushOffset = Vector3.zero;
        atRest = false;
        UpdateAppearance();
    }

    private void Awake()
    {
        originalPosition = transform.localPosition;
        originalRotation = transform.localRotation;
        CaptureColliderStates();
        renderers = GetComponentsInChildren<Renderer>();
        body = GetComponent<Rigidbody>();
        phase = Mathf.Abs(transform.position.x * 0.13f + transform.position.z * 0.07f);
        atRest = false;
        if (target > 0f && disableColliderWhenBroken) SetColliders(false);
        UpdateAppearance();
    }

    public void Configure(int group, Vector3 offset, Vector3 rotation, float hover,
        bool turnOffCollider = false, bool hideAtRest = false)
    {
        restoreGroup = Mathf.Clamp(group, 0, 2);
        riftOffset = offset;
        riftEuler = rotation;
        hoverAmplitude = Mathf.Max(0f, hover);
        disableColliderWhenBroken = turnOffCollider;
        hideWhenRestored = hideAtRest;
        UpdateAppearance();
    }

    public void SetBroken(bool broken, float seconds = 1.5f)
    {
        // Never capture again while broken: those colliders are intentionally disabled and
        // remembering that state would make buildings non-solid after restoration.
        if (!colliderStatesCaptured) CaptureColliderStates();
        if (!body) body = GetComponent<Rigidbody>();
        target = broken ? 1f : 0f;
        if (broken) { atRest = false; pushOffset = Vector3.zero; }
        if (body) body.isKinematic = true;
        transitionSeconds = Mathf.Max(0.01f, seconds);
        if (broken && disableColliderWhenBroken) SetColliders(false);
        if (broken && hideWhenRestored) SetRenderers(true);
    }

    private void Update()
    {
        if (amount != target)
            amount = Mathf.MoveTowards(amount, target, Time.deltaTime / transitionSeconds);

        if (amount == 0f && target == 0f)
        {
            if (!atRest)
            {
                transform.localPosition = originalPosition;
                transform.localRotation = originalRotation;
                if (disableColliderWhenBroken) RestoreColliders();
                if (body) body.isKinematic = true;
                pushOffset = Vector3.zero;
                if (hideWhenRestored) SetRenderers(false);
                atRest = true;
            }
            return;
        }

        float eased = Mathf.SmoothStep(0f, 1f, amount);
        float wobble = Mathf.Sin(Time.time * 1.9f + phase) * hoverAmplitude * amount;
        float spin = hideWhenRestored ? Time.time * 22f * amount : 0f;
        transform.localPosition = originalPosition + (riftOffset + pushOffset) * eased + Vector3.up * wobble;
        transform.localRotation = originalRotation * Quaternion.Euler(riftEuler * eased +
            new Vector3(0f, spin + Mathf.Sin(Time.time * 1.3f + phase) * amount * 2f, wobble * 2f));
    }

    private void OnDisable()
    {
        transform.localPosition = originalPosition;
        transform.localRotation = originalRotation;
        RestoreColliders();
    }

    private void UpdateAppearance()
    {
        if (hideWhenRestored && renderers != null) SetRenderers(amount > 0f);
    }

    private void SetColliders(bool enabled)
    {
        if (colliders == null) return;
        for (int i = 0; i < colliders.Length; i++)
            if (colliders[i]) colliders[i].enabled = enabled && colliderStates[i];
    }

    private void RestoreColliders() => SetColliders(true);

    private void CaptureColliderStates()
    {
        colliders = GetComponentsInChildren<Collider>(true);
        colliderStates = new bool[colliders.Length];
        for (int i = 0; i < colliders.Length; i++)
            colliderStates[i] = colliders[i] && colliders[i].enabled;
        colliderStatesCaptured = true;
    }

    private void SetRenderers(bool enabled)
    {
        if (renderers == null) return;
        foreach (Renderer renderer in renderers)
            if (renderer) renderer.enabled = enabled;
    }
}
