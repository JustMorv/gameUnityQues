using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Small third-person controller for the laboratory.</summary>
[RequireComponent(typeof(CharacterController))]
public sealed class LabPlayerMotor : MonoBehaviour
{
    public Camera FollowCamera { get; set; }
    public Level4GameFlow Rift { get; set; }
    public bool ControlsLocked { get; set; }
    private CharacterController capsule;
    private Animator animator;
    private float yaw;
    private float pitch = 15f;
    private float verticalSpeed;
    private float nextPushTime;

    private void Awake()
    {
        capsule = GetComponent<CharacterController>();
        capsule.height = 1.65f;
        capsule.radius = .32f;
        capsule.center = new Vector3(0f, .82f, 0f);
        capsule.stepOffset = .3f;
        capsule.skinWidth = .06f;
        animator = GetComponentInChildren<Animator>();
        if (animator) animator.applyRootMotion = false;
        yaw = transform.eulerAngles.y;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        Vector2 movement = Vector2.zero;
        if (!ControlsLocked && keyboard != null)
        {
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) movement.y++;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) movement.y--;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) movement.x++;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) movement.x--;
            movement = Vector2.ClampMagnitude(movement, 1f);
            if (mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * .12f;
                pitch = Mathf.Clamp(pitch - delta.y * .1f, -20f, 65f);
            }
        }
        Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
        Vector3 direction = forward * movement.y + right * movement.x;
        bool moving = direction.sqrMagnitude > .001f;
        if (moving) transform.rotation = Quaternion.Slerp(transform.rotation,
            Quaternion.LookRotation(direction), Time.deltaTime * 12f);
        float speed = keyboard != null && keyboard.leftShiftKey.isPressed ? 5f : 3.2f;
        if (capsule.isGrounded)
        {
            verticalSpeed = -.8f;
            if (!ControlsLocked && keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                verticalSpeed = 5.1f;
        }
        else verticalSpeed -= 17f * Time.deltaTime;
        capsule.Move((direction * speed + Vector3.up * verticalSpeed) * Time.deltaTime);
        if (moving && Rift && Time.time >= nextPushTime)
        {
            Rift.TryPushNearby(transform.position + direction.normalized * .65f + Vector3.up * .85f,
                direction);
            nextPushTime = Time.time + .18f;
        }
        if (animator)
        {
            animator.SetFloat("Speed", moving ? speed : 0f);
            animator.SetFloat("MotionSpeed", 1f);
            animator.SetBool("Grounded", capsule.isGrounded);
        }
    }

    private void LateUpdate()
    {
        if (!FollowCamera) return;
        Vector3 focus = transform.position + Vector3.up * 1.35f;
        Vector3 desired = focus - Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward * 3.6f;
        Vector3 ray = desired - focus;
        if (Physics.SphereCast(focus, .16f, ray.normalized, out RaycastHit hit,
            ray.magnitude, ~0, QueryTriggerInteraction.Ignore) &&
            hit.transform != transform && !hit.transform.IsChildOf(transform))
            desired = focus + ray.normalized * Mathf.Max(.35f, hit.distance - .18f);
        FollowCamera.transform.position = Vector3.Lerp(FollowCamera.transform.position,
            desired, 1f - Mathf.Exp(-12f * Time.deltaTime));
        FollowCamera.transform.rotation = Quaternion.LookRotation(focus - FollowCamera.transform.position);
    }
}
