using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

/// <summary>Places level two props on the uneven Christmas snow mesh before the rift starts.</summary>
[DefaultExecutionOrder(-2000)]
public sealed class Level2SnowPlacement : MonoBehaviour
{
    [SerializeField] private Transform snowTerrain;
    [SerializeField] private Transform riftEnvironment;
    [SerializeField] private Transform christmasDecorations;
    [SerializeField] private Transform player;
    [SerializeField] private Transform guide;
    [SerializeField] private Transform guideComputer;
    [SerializeField] private Terrain backgroundTerrain;
    [SerializeField] private Transform[] bakedObjects;
    [SerializeField] private float[] originalY;

    private MeshCollider snowCollider;
    private Dictionary<Transform, float> baseHeights;

    private void Awake()
    {
        if (!snowTerrain || !riftEnvironment || !christmasDecorations)
        {
            Debug.LogError("Level2SnowPlacement: assign snow, environment and decorations.", this);
            enabled = false;
            return;
        }

        MeshFilter mesh = snowTerrain.GetComponentInChildren<MeshFilter>(true);
        if (!mesh || !mesh.sharedMesh)
        {
            Debug.LogError("Level2SnowPlacement: snow prefab has no mesh.", snowTerrain);
            enabled = false;
            return;
        }

        // The asset's box collider has a flat top, which makes the player float above the waves.
        foreach (BoxCollider box in snowTerrain.GetComponentsInChildren<BoxCollider>(true))
            box.enabled = false;
        snowCollider = mesh.GetComponent<MeshCollider>();
        if (!snowCollider) snowCollider = mesh.gameObject.AddComponent<MeshCollider>();
        snowCollider.sharedMesh = mesh.sharedMesh;
        snowCollider.convex = false;
        snowCollider.enabled = true;
        Renderer snowRenderer = mesh.GetComponent<Renderer>();
        if (snowRenderer) snowRenderer.shadowCastingMode = ShadowCastingMode.Off;
        Physics.SyncTransforms();

        baseHeights = new Dictionary<Transform, float>();
        if (bakedObjects != null && originalY != null && bakedObjects.Length == originalY.Length)
            for (int i = 0; i < bakedObjects.Length; i++)
                if (bakedObjects[i]) baseHeights[bakedObjects[i]] = originalY[i];

        foreach (Transform piece in riftEnvironment)
            Align(piece);
        foreach (Transform piece in christmasDecorations)
            Align(piece);
        Align(player);
        Align(guide);
        Align(guideComputer);

        foreach (Renderer renderer in christmasDecorations.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is ParticleSystemRenderer || renderer.bounds.size.magnitude < 4f)
                renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        foreach (ParticleSystem system in christmasDecorations.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = system.main;
            main.maxParticles = Mathf.Min(main.maxParticles, 300);
        }

        // The old terrain remains as a distant backdrop. Its detail objects are hidden below the snow.
        if (backgroundTerrain)
        {
            backgroundTerrain.drawTreesAndFoliage = false;
            backgroundTerrain.detailObjectDistance = 0f;
            backgroundTerrain.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    public void Align(Transform item) => AlignInternal(item, true);

    public void AlignAfterFit(Transform item) => AlignInternal(item, false);

    private void AlignInternal(Transform item, bool useBakedHeight)
    {
        if (!item || !snowCollider || item == snowTerrain) return;
        Vector3 position = item.position;
        Bounds bounds = snowCollider.bounds;
        if (position.x < bounds.min.x || position.x > bounds.max.x ||
            position.z < bounds.min.z || position.z > bounds.max.z) return;

        Ray ray = new Ray(new Vector3(position.x, bounds.max.y + 20f, position.z), Vector3.down);
        if (!snowCollider.Raycast(ray, out RaycastHit hit, bounds.size.y + 50f)) return;
        // Preserve each prefab's original vertical offset (tree roots, hanging lights, snow patches).
        if (useBakedHeight && baseHeights != null && baseHeights.TryGetValue(item, out float original))
            position.y = original + hit.point.y + 0.08f;
        else position.y += hit.point.y + 0.08f;
        item.position = position;
    }
}
