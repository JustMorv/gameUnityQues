using Esper.FeelSpeak.Examples;
using UnityEngine;

/// <summary>Adds light, pushable props without enabling physics on whole buildings or terrain.</summary>
public static class ScenePushPhysics
{
    public static void AttachPlayer(ThirdPersonController player)
    {
        if (player && !player.GetComponent<PlayerBodyPush>())
            player.gameObject.AddComponent<PlayerBodyPush>();
    }

    public static void PrepareSmallProps(Transform root, int limit)
    {
        if (!root) return;
        int count = 0;
        foreach (Transform child in root)
        {
            if (count >= limit) break;
            string name = child.name.ToLowerInvariant();
            if (name.Contains("snow") || name.Contains("rock") || name.Contains("stone") ||
                name.Contains("computer") || name.Contains("portal") || name.Contains("barrier")) continue;
            if (!child.GetComponent<RiftEnvironmentObject>() &&
                child.GetComponentInChildren<RiftEnvironmentObject>()) continue;
            Renderer[] renderers = child.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) continue;
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            if (bounds.size.x > 2.5f || bounds.size.y > 2.5f || bounds.size.z > 2.5f ||
                bounds.size.magnitude < 0.15f) continue;
            MakePushable(child, bounds);
            count++;
        }
    }

    public static void MakePushable(Transform item, Bounds bounds)
    {
        if (!item) return;
        BoxCollider box = item.GetComponent<BoxCollider>();
        if (!box)
        {
            box = item.gameObject.AddComponent<BoxCollider>();
            Bounds localBounds = new Bounds();
            bool foundMesh = false;
            foreach (Renderer renderer in item.GetComponentsInChildren<Renderer>(true))
            {
                Bounds meshBounds;
                if (renderer is SkinnedMeshRenderer skin) meshBounds = skin.localBounds;
                else
                {
                    MeshFilter filter = renderer.GetComponent<MeshFilter>();
                    if (!filter || !filter.sharedMesh) continue;
                    meshBounds = filter.sharedMesh.bounds;
                }
                Matrix4x4 toRoot = item.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                Vector3 min = meshBounds.min;
                Vector3 max = meshBounds.max;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = toRoot.MultiplyPoint3x4(new Vector3(
                        (corner & 1) == 0 ? min.x : max.x,
                        (corner & 2) == 0 ? min.y : max.y,
                        (corner & 4) == 0 ? min.z : max.z));
                    if (!foundMesh) { localBounds = new Bounds(point, Vector3.zero); foundMesh = true; }
                    else localBounds.Encapsulate(point);
                }
            }
            if (foundMesh)
            {
                box.center = localBounds.center;
                box.size = localBounds.size;
            }
            else
            {
                box.center = item.InverseTransformPoint(bounds.center);
                Vector3 scale = item.lossyScale;
                box.size = new Vector3(bounds.size.x / Mathf.Max(Mathf.Abs(scale.x), .01f),
                    bounds.size.y / Mathf.Max(Mathf.Abs(scale.y), .01f),
                    bounds.size.z / Mathf.Max(Mathf.Abs(scale.z), .01f));
            }
        }
        Rigidbody body = item.GetComponent<Rigidbody>();
        if (!body) body = item.gameObject.AddComponent<Rigidbody>();
        if (!item.GetComponent<PushableProp>()) item.gameObject.AddComponent<PushableProp>();
        body.mass = 1.4f;
        body.linearDamping = 1.2f;
        body.angularDamping = 2f;
        body.useGravity = true;
        body.isKinematic = true;
    }
}
