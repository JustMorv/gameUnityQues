using UnityEngine;

public sealed class PlayerBodyPush : MonoBehaviour
{
    [SerializeField] private float pushSpeed = 2.4f;
    [SerializeField] private float floatingReach = 1.4f;
    private RiftEnvironmentObject[] riftObjects;
    private Level3GameFlow roomFlow;
    private Vector3 previousPosition;
    private float nextRefresh;
    private float nextScan;

    private void Awake() => previousPosition = transform.position;

    public void SetFloatingReach(float radius) => floatingReach = Mathf.Max(.2f, radius);

    private void Update()
    {
        Vector3 movement = transform.position - previousPosition;
        previousPosition = transform.position;
        movement.y = 0f;
        if (Time.deltaTime <= 0f || movement.sqrMagnitude < .0001f) return;
        float speed = movement.magnitude / Time.deltaTime;
        if (speed < 1f || speed > 25f || Time.time < nextScan) return;
        nextScan = Time.time + .08f;
        if (riftObjects == null || Time.time >= nextRefresh)
        {
            riftObjects = FindObjectsByType<RiftEnvironmentObject>();
            roomFlow = FindAnyObjectByType<Level3GameFlow>();
            nextRefresh = Time.time + 3f;
        }
        Vector3 direction = movement.normalized;
        Vector3 contactPoint = transform.position + Vector3.up * .9f;
        RiftEnvironmentObject nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (RiftEnvironmentObject rift in riftObjects)
        {
            if (!rift) continue;
            bool close = rift.IsNear(contactPoint, floatingReach);
            if (!close && floatingReach < .8f)
                close = rift.IsNear(transform.position + Vector3.up * 1.6f, floatingReach);
            if (!close) continue;
            Vector3 towards = rift.transform.position - transform.position;
            towards.y = 0f;
            if (towards.sqrMagnitude > .1f && Vector3.Dot(direction, towards.normalized) < -.1f)
                continue;
            float distance = towards.sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearest = rift;
            nearestDistance = distance;
        }
        if (nearest) nearest.PushWhileBroken(direction, Mathf.Min(.45f, speed * .12f));
        if (roomFlow) roomFlow.TryPushNearby(contactPoint, direction);
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.moveDirection.y < -0.3f) return;
        Vector3 direction = hit.moveDirection;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f) return;
        RiftEnvironmentObject rift = hit.collider.GetComponentInParent<RiftEnvironmentObject>();
        if (rift && rift.IsAnimating)
        {
            rift.PushWhileBroken(direction, .22f);
            return;
        }
        if (!roomFlow) roomFlow = FindAnyObjectByType<Level3GameFlow>();
        if (roomFlow && roomFlow.TryPushFloating(hit.collider.transform, direction)) return;
        if (roomFlow && roomFlow.IsRestoring) return;
        Rigidbody body = hit.collider.attachedRigidbody;
        if (!body || !body.GetComponent<PushableProp>()) return;
        if (body.isKinematic)
        {
            body.isKinematic = false;
            body.WakeUp();
        }
        Vector3 velocity = body.linearVelocity;
        Vector3 push = direction.normalized * pushSpeed;
        body.linearVelocity = new Vector3(push.x, velocity.y, push.z);
    }
}
