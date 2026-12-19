using UnityEngine;

public static class LevelProgress
{
    private const string UnlockedKey = "UnlockedLevel";
    public const int LevelCount = 4;

    public static int HighestUnlocked => Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, 1), 1, LevelCount);

    public static bool IsUnlocked(int level) => level >= 1 && level <= HighestUnlocked;

    public static void CompleteLevel(int level)
    {
        int next = Mathf.Clamp(level + 1, 1, LevelCount);
        if (next <= HighestUnlocked) return;
        PlayerPrefs.SetInt(UnlockedKey, next);
        PlayerPrefs.Save();
    }
}
