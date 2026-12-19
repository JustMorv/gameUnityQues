using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Level1WinterVillageBuilder
{
    private const string ScenePath = "Assets/Scenes/level1.unity";
    private const string RootName = "SimplePoly Snow City";
    private const string DemoScenePath = "Assets/SimplePoly City - Low Poly Assets/Demo/SimplePoly City - Low Poly Assets_Demo Scene.unity";
    private const string Palmov = "Assets/Palmov Island/Low Poly Atmospheric Locations Pack/Prefabs/";
    private const string AutoBuildKey = "Level1SimplePolySnowCity.2026-12-19.v3-building-colliders";

    [InitializeOnLoadMethod]
    private static void BuildOnceInOpenEditor()
    {
        EditorApplication.update += TryAutomaticBuild;
    }

    private static void TryAutomaticBuild()
    {
        if (SessionState.GetBool(AutoBuildKey, false))
        {
            EditorApplication.update -= TryAutomaticBuild;
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        EditorApplication.update -= TryAutomaticBuild;
        SessionState.SetBool(AutoBuildKey, true);
        Build();
    }

    [MenuItem("Tools/Level 1/Rebuild SimplePoly Snow City")]
    public static void Build()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject environment = GameObject.Find("Environment");
        if (!environment) throw new InvalidOperationException("Level 1 has no Environment root.");

        PreserveStoryEssentials(environment.transform);
        for (int i = environment.transform.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(environment.transform.GetChild(i).gameObject);

        GameObject root = new GameObject(RootName);
        root.transform.SetParent(environment.transform, false);
        Transform city = Zone(root.transform, "01 Complete SimplePoly City Demo");
        ImportCompleteCity(scene, city);

        Transform square = Zone(root.transform, "02 New Year central square");
        ChristmasTree(square, new Vector3(0, 0, 10));
        Prefab("Environment/Winter environment/snowman.prefab", square, "Square snowman", new(-7, 0, 10), 25, 1.15f, 1);
        Prefab("Environment/Benchs/bench.prefab", square, "Square bench west", new(-8, 0, 5), 35, 1f, 0);
        Prefab("Environment/Benchs/bench 2.prefab", square, "Square bench east", new(8, 0, 5), -35, 1f, 1);

        Transform snow = Zone(root.transform, "03 Snow cover and drifts");
        CreateSnowMaterial();
        for (int x = -48, index = 0; x <= 48; x += 12)
            for (int z = -42; z <= 54; z += 16, index++)
                if (Mathf.Abs(x) > 10 || Mathf.Abs(z - 10) > 12)
                    Snowdrift(snow, "City snowdrift " + (index + 1), new Vector3(x, 0, z), index * 29,
                        new Vector3(4.5f + index % 3, .45f + (index % 2) * .15f, 2.2f + index % 4 * .4f), index % 3);

        PrefabAtPath("Assets/Polyart/PolyartStudio/Christmas/Prefabs/Snowfall Particle System.prefab",
            root.transform, "City snowfall", new Vector3(0, 18, 10), 0, 1.6f, 0, false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        ConfigureMenuPreview();
        AssetDatabase.SaveAssets();
        Debug.Log("Level 1 rebuilt from the complete SimplePoly City demo with snow and rift behaviour.");
    }

    private static Transform Zone(Transform parent, string name)
    {
        GameObject zone = new GameObject(name);
        zone.transform.SetParent(parent, false);
        return zone.transform;
    }

    private static void PreserveStoryEssentials(Transform environment)
    {
        Level1GameFlow flow = UnityEngine.Object.FindFirstObjectByType<Level1GameFlow>(FindObjectsInactive.Include);
        if (!flow) throw new InvalidOperationException("Level1GameFlow was not found.");

        GameObject essentials = GameObject.Find("Level 1 Story Essentials");
        if (!essentials) essentials = new GameObject("Level 1 Story Essentials");
        SerializedObject serializedFlow = new SerializedObject(flow);
        string[] properties = { "goldy", "pinky", "portal", "retroComputer" };
        Vector3[] positions = {
            new Vector3(-15, 0, -2), new Vector3(14, 0, 28),
            new Vector3(0, 0, 42), new Vector3(-10, 0, 5)
        };
        for (int i = 0; i < properties.Length; i++)
        {
            Transform item = serializedFlow.FindProperty(properties[i]).objectReferenceValue as Transform;
            if (item && item.IsChildOf(environment)) item.SetParent(essentials.transform, true);
            if (item) item.position = positions[i];
        }

        SerializedProperty playerProperty = serializedFlow.FindProperty("playerController");
        Component player = playerProperty.objectReferenceValue as Component;
        if (player)
        {
            player.transform.position = new Vector3(0, 1.2f, -16);
            if (!player.GetComponent<PlayerFallRecovery>()) player.gameObject.AddComponent<PlayerFallRecovery>();
        }
    }

    private static void ImportCompleteCity(Scene targetScene, Transform parent)
    {
        Scene demo = EditorSceneManager.OpenScene(DemoScenePath, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(targetScene);
        int index = 0;
        foreach (GameObject sourceRoot in demo.GetRootGameObjects())
        {
            if (sourceRoot.GetComponentInChildren<Camera>(true) ||
                sourceRoot.name.IndexOf("Directional Light", StringComparison.OrdinalIgnoreCase) >= 0)
                continue;

            GameObject clone = UnityEngine.Object.Instantiate(sourceRoot);
            clone.name = sourceRoot.name;
            SceneManager.MoveGameObjectToScene(clone, targetScene);
            clone.transform.SetParent(parent, true);
            EnsureMeshColliders(clone);
            bool stableGround = IsStableGround(clone.name);
            if (stableGround)
                EnsureGroundColliders(clone);
            else if (clone.GetComponentInChildren<Renderer>(true))
                AddRift(clone, index % 3, 41000 + index * 97);
            index++;
        }
        EditorSceneManager.CloseScene(demo, true);
        parent.localPosition = new Vector3(0, 0, 10);
        parent.localScale = Vector3.one * .58f;
    }

    private static bool IsStableGround(string objectName)
    {
        string lower = objectName.ToLowerInvariant();
        return lower.StartsWith("road") || lower.Contains("sidewalk") ||
               lower.Contains("grass tile") || lower.Contains("house floor") ||
               lower.Contains("ground") || lower.Contains("terrain") || lower.Contains("pavement");
    }

    private static void EnsureGroundColliders(GameObject groundRoot)
    {
        EnsureMeshColliders(groundRoot);

        foreach (RiftEnvironmentObject rift in groundRoot.GetComponentsInChildren<RiftEnvironmentObject>(true))
            UnityEngine.Object.DestroyImmediate(rift);
        foreach (Rigidbody body in groundRoot.GetComponentsInChildren<Rigidbody>(true))
            UnityEngine.Object.DestroyImmediate(body);
    }

    private static void EnsureMeshColliders(GameObject objectRoot)
    {
        foreach (MeshFilter filter in objectRoot.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!filter.sharedMesh || filter.GetComponent<Collider>()) continue;
            MeshCollider collider = filter.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
            collider.convex = false;
        }
    }

    private static void ConfigureMenuPreview()
    {
        const string menuPath = "Assets/Scenes/menu.unity";
        const string previewPath = "Assets/envoiroment/Жиһазы төңкерілген қонақ бөлме.png";
        Scene menu = EditorSceneManager.OpenScene(menuPath, OpenSceneMode.Additive);
        MainMenuFlow menuFlow = null;
        foreach (GameObject root in menu.GetRootGameObjects())
        {
            menuFlow = root.GetComponentInChildren<MainMenuFlow>(true);
            if (menuFlow) break;
        }
        if (!menuFlow) throw new InvalidOperationException("MainMenuFlow was not found in menu scene.");
        SerializedObject serializedMenu = new SerializedObject(menuFlow);
        Texture2D defaultPreview = AssetDatabase.LoadAssetAtPath<Texture2D>(previewPath);
        serializedMenu.FindProperty("levelPreview").objectReferenceValue = defaultPreview;
        SerializedProperty previews = serializedMenu.FindProperty("levelPreviews");
        previews.arraySize = LevelProgress.LevelCount;
        for (int i = 0; i < previews.arraySize; i++)
            if (!previews.GetArrayElementAtIndex(i).objectReferenceValue)
                previews.GetArrayElementAtIndex(i).objectReferenceValue = defaultPreview;
        serializedMenu.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(menu);
        EditorSceneManager.SaveScene(menu);
        EditorSceneManager.CloseScene(menu, true);
    }

    private static GameObject Prefab(string relativePath, Transform parent, string name, Vector3 position, float yaw, float scale, int group)
    {
        return PrefabAtPath(Palmov + relativePath, parent, name, position, yaw, scale, group, true);
    }

    private static GameObject PrefabAtPath(string path, Transform parent, string name, Vector3 position, float yaw, float scale, int group, bool addRift)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!asset) throw new InvalidOperationException("Missing prefab: " + path);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        instance.name = name;
        instance.transform.localPosition = position;
        instance.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        instance.transform.localScale = Vector3.one * scale;
        if (addRift) AddRift(instance, group, name.GetHashCode());
        return instance;
    }

    private static void ChristmasTree(Transform parent, Vector3 position)
    {
        const string treeRoot = "Assets/Revolving Pizza Games/Christmas Props/Prefabs/Christmas Tree/";
        GameObject assembly = new GameObject("Central Christmas Tree - Level 2 set");
        assembly.transform.SetParent(parent, false);
        assembly.transform.localPosition = position;
        assembly.transform.localScale = Vector3.one * 1.18f;

        PrefabAtPath(treeRoot + "CP_Tree.prefab", assembly.transform, "Tree", Vector3.zero, 0, 1, 0, false);
        PrefabAtPath(treeRoot + "CP_Tree_Deco_Balls.prefab", assembly.transform, "Decorative balls", Vector3.zero, 0, 1, 0, false);
        PrefabAtPath(treeRoot + "CP_Tree_Deco_Stars.prefab", assembly.transform, "Decorative stars", Vector3.zero, 0, 1, 0, false);
        PrefabAtPath(treeRoot + "CP_Tree_Deco_Top_Star_1.prefab", assembly.transform, "Top star", Vector3.zero, 0, 1, 0, false);
        AddRift(assembly, 2, 12252026);

        const string gifts = "Assets/Polyart/PolyartStudio/Christmas/Prefabs/";
        PrefabAtPath(gifts + "PF_Christmas_GiftBox_01.prefab", parent, "Gift red", position + new Vector3(-2.2f, 0, .7f), 18, 1.15f, 0, true);
        PrefabAtPath(gifts + "PF_Christmas_GiftBox_02.prefab", parent, "Gift gold", position + new Vector3(1.8f, 0, 1.1f), -20, 1.05f, 1, true);
        PrefabAtPath(gifts + "PF_Christmas_GiftBox_03.prefab", parent, "Gift blue", position + new Vector3(.5f, 0, -1.8f), 35, .95f, 2, true);
    }

    private static void Snowdrift(Transform parent, string name, Vector3 position, float yaw, Vector3 scale, int group)
    {
        GameObject drift = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        drift.name = name;
        drift.transform.SetParent(parent, false);
        drift.transform.localPosition = position + Vector3.up * scale.y * .35f;
        drift.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        drift.transform.localScale = scale;
        drift.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Level1WinterSnow.mat");
        AddRift(drift, group, name.GetHashCode());
    }

    private static void AddRift(GameObject target, int group, int seed)
    {
        System.Random random = new System.Random(seed);
        float Side() => (float)(random.NextDouble() * 2.0 - 1.0);
        Vector3 offset = new Vector3(Side() * 3.2f, 2.3f + (float)random.NextDouble() * 2.2f, Side() * 2.5f);
        Vector3 rotation = new Vector3(Side() * 16f, Side() * 38f, Side() * 24f);
        RiftEnvironmentObject rift = target.AddComponent<RiftEnvironmentObject>();
        rift.Configure(group, offset, rotation, .25f + (float)random.NextDouble() * .25f, true, false);
    }

    private static void CreateSnowMaterial()
    {
        const string path = "Assets/Level1WinterSnow.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path)) return;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material material = new Material(shader) { color = new Color(.88f, .95f, 1f) };
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .22f);
        AssetDatabase.CreateAsset(material, path);
    }
}
