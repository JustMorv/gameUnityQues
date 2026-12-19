using UnityEngine;

[CreateAssetMenu(fileName = "MusicLibrary", menuName = "Audio/Music Library")]
public sealed class MusicLibrary : ScriptableObject
{
    [Range(0f, 1f)] public float volume = 0.18f;
    public AudioClip menu;
    public AudioClip level1;
    public AudioClip level2;
    public AudioClip level3;
    public AudioClip level4;

    public AudioClip GetClip(string sceneName)
    {
        switch (sceneName.ToLowerInvariant())
        {
            case "menu": return menu;
            case "level1": return level1;
            case "level2": return level2;
            case "level3": return level3;
            case "level4": return level4;
            default: return null;
        }
    }
}
