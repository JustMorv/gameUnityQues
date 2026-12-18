using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Shared actions for pause menus in every playable level.</summary>
public static class GameMenuActions
{
    public static void ReturnToMainMenu()
    {
        PrepareToLeave();
        SceneManager.LoadSceneAsync("menu");
    }

    public static void ExitGame()
    {
        PrepareToLeave();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void PrepareToLeave()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
