using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Start the game at the menu when Play is pressed from any open scene.</summary>
[InitializeOnLoad]
internal static class MenuPlayModeStart
{
    private const string MenuScenePath = "Assets/Scenes/menu.unity";

    static MenuPlayModeStart()
    {
        EditorApplication.update += SetStartScene;
    }

    private static void SetStartScene()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        SceneAsset menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath);
        if (menu == null)
            return;

        EditorSceneManager.playModeStartScene = menu;
        EditorApplication.update -= SetStartScene;
    }
}
