using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Creates one persistent music source and selects a quiet track for each game scene.
/// </summary>
public sealed class MusicManager : MonoBehaviour
{
    private const string LibraryResourceName = "MusicLibrary";

    private static MusicManager instance;

    private AudioSource musicSource;
    private MusicLibrary library;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        if (instance != null)
            return;

        GameObject musicObject = new GameObject("Music Manager");
        instance = musicObject.AddComponent<MusicManager>();
        DontDestroyOnLoad(musicObject);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        library = Resources.Load<MusicLibrary>(LibraryResourceName);
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.volume = library != null ? library.volume : 0.18f;
        musicSource.spatialBlend = 0f;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        PlayForScene(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayForScene(scene.name);
    }

    private void PlayForScene(string sceneName)
    {
        if (library == null)
        {
            Debug.LogWarning("MusicLibrary was not found in a Resources folder.");
            return;
        }

        AudioClip nextClip = library.GetClip(sceneName);
        if (nextClip == null || musicSource.clip == nextClip)
            return;

        musicSource.Stop();
        musicSource.clip = nextClip;
        musicSource.Play();
    }
}
