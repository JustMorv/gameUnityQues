using UnityEngine;

/// <summary>Keeps the player recoverable if a city mesh ever misses a physics collision.</summary>
public sealed class PlayerFallRecovery : MonoBehaviour
{
    [SerializeField] private float recoveryHeight = -6f;
    private Vector3 lastSafePosition;
    private CharacterController characterController;

    private void Awake()
    {
        lastSafePosition = transform.position;
        characterController = GetComponent<CharacterController>();
    }

    private void FixedUpdate()
    {
        if (Physics.Raycast(transform.position + Vector3.up * .25f, Vector3.down, out _, 2.2f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            lastSafePosition = transform.position;

        if (transform.position.y >= recoveryHeight) return;
        if (characterController) characterController.enabled = false;
        transform.position = lastSafePosition + Vector3.up * 1.2f;
        if (characterController) characterController.enabled = true;
    }
}
