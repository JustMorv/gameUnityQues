using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Persistent New Year loading screen shared by the scene portals.</summary>
public sealed class LevelTransitionScreen : MonoBehaviour
{
    private static LevelTransitionScreen activeScreen;
    private CanvasGroup canvasGroup;
    private RectTransform progressFill;
    private Text progressText;
    private const float BarWidth = 900f;

    public static void Begin(string sceneName, Texture2D background, Font font, string destination)
    {
        if (activeScreen) return;
        GameObject root = new GameObject("Новогодний переход",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster), typeof(CanvasGroup));
        DontDestroyOnLoad(root);
        activeScreen = root.AddComponent<LevelTransitionScreen>();
        activeScreen.Build(background, font, destination);
        activeScreen.StartCoroutine(activeScreen.Load(sceneName));
    }

    private void Build(Texture2D background, Font font, string destination)
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = true;

        GameObject picture = new GameObject("Праздничный фон", typeof(RectTransform), typeof(RawImage));
        picture.transform.SetParent(transform, false);
        RectTransform pictureRect = picture.GetComponent<RectTransform>();
        pictureRect.anchorMin = Vector2.zero;
        pictureRect.anchorMax = Vector2.one;
        pictureRect.offsetMin = Vector2.zero;
        pictureRect.offsetMax = Vector2.zero;
        RawImage raw = picture.GetComponent<RawImage>();
        raw.texture = background;
        raw.color = background ? Color.white : new Color(.04f, .15f, .27f);
        raw.raycastTarget = true;
        MakeFullScreenVeil(new Color(.01f, .055f, .13f, .16f));

        RectTransform heading = MakePanel("Поздравление", new Color(.025f, .095f, .20f, .73f),
            new Vector2(.5f, 1f), new Vector2(0, -150), new Vector2(1320, 230));
        MakePanel("Золотая линия", new Color(1f, .78f, .38f, .95f),
            new Vector2(.5f, 0f), new Vector2(0, 3), new Vector2(1220, 4), heading);
        MakeText("Заголовок", "С НОВЫМ ГОДОМ!", font, 72,
            new Color(1f, .88f, .61f), heading, new Vector2(0, 43), new Vector2(1250, 100));
        MakeText("Пожелание", "Пусть новый год принесёт яркие открытия и добрые чудеса!", font, 32,
            Color.white, heading, new Vector2(0, -55), new Vector2(1210, 72));

        RectTransform loading = MakePanel("Загрузка", new Color(.025f, .095f, .20f, .88f),
            new Vector2(.5f, 0f), new Vector2(0, 115), new Vector2(1120, 185));
        MakeText("Следующий мир", "СЛЕДУЮЩИЙ МИР: " + destination.ToUpperInvariant(), font, 30,
            new Color(.77f, .95f, 1f), loading, new Vector2(0, 50), new Vector2(1010, 54));
        MakePanel("Рамка полосы", new Color(1f, .78f, .38f, .96f),
            new Vector2(.5f, .5f), new Vector2(0, -10), new Vector2(930, 32), loading);
        RectTransform track = MakePanel("Фон полосы", new Color(.045f, .15f, .25f, 1f),
            new Vector2(.5f, .5f), new Vector2(0, -10), new Vector2(BarWidth + 8f, 22), loading);
        progressFill = MakePanel("Золотой прогресс", new Color(1f, .78f, .38f, 1f),
            new Vector2(0f, .5f), new Vector2(4, 0), new Vector2(0, 14), track);
        progressFill.pivot = new Vector2(0f, .5f);
        progressText = MakeText("Процент", "Собираем следующий мир... 0%", font, 26,
            Color.white, loading, new Vector2(0, -62), new Vector2(1000, 42));
    }

    private IEnumerator Load(string sceneName)
    {
        float fadeIn = 0f;
        while (fadeIn < .35f)
        {
            fadeIn += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(fadeIn / .35f);
            yield return null;
        }
        canvasGroup.alpha = 1f;
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        if (operation == null)
        {
            Debug.LogError("Не удалось загрузить сцену: " + sceneName);
            Destroy(gameObject);
            yield break;
        }
        operation.allowSceneActivation = false;
        float elapsed = 0f;
        float shown = 0f;
        while (elapsed < 2.5f || operation.progress < .9f || shown < .99f)
        {
            float delta = Time.unscaledDeltaTime;
            elapsed += delta;
            float target = Mathf.Clamp01(operation.progress / .9f);
            shown = Mathf.MoveTowards(shown, target, delta * .65f);
            UpdateProgress(Mathf.Min(shown, .99f));
            yield return null;
        }
        operation.allowSceneActivation = true;
        while (!operation.isDone) yield return null;
        UpdateProgress(1f);
        yield return new WaitForSecondsRealtime(.35f);
        float fadeOut = 0f;
        while (fadeOut < .45f)
        {
            fadeOut += Time.unscaledDeltaTime;
            canvasGroup.alpha = 1f - Mathf.Clamp01(fadeOut / .45f);
            yield return null;
        }
        Destroy(gameObject);
    }

    private void UpdateProgress(float value)
    {
        progressFill.sizeDelta = new Vector2(BarWidth * value, progressFill.sizeDelta.y);
        progressText.text = "Собираем следующий мир... " + Mathf.RoundToInt(value * 100f) + "%";
    }

    private void MakeFullScreenVeil(Color color)
    {
        RectTransform veil = MakePanel("Мягкое затемнение", color, Vector2.zero, Vector2.zero, Vector2.zero);
        veil.anchorMin = Vector2.zero;
        veil.anchorMax = Vector2.one;
        veil.offsetMin = Vector2.zero;
        veil.offsetMax = Vector2.zero;
    }

    private RectTransform MakePanel(string name, Color color, Vector2 anchor, Vector2 position,
        Vector2 size, Transform parent = null)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent ? parent : transform, false);
        Image image = panel.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private Text MakeText(string name, string content, Font font, int size, Color color,
        Transform parent, Vector2 position, Vector2 dimensions)
    {
        GameObject label = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
        label.transform.SetParent(parent, false);
        RectTransform rect = label.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        Text text = label.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.text = content;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        Outline outline = label.GetComponent<Outline>();
        outline.effectColor = new Color(.01f, .06f, .15f, .9f);
        outline.effectDistance = new Vector2(2, -2);
        return text;
    }

    private void OnDestroy()
    {
        if (activeScreen == this) activeScreen = null;
    }
}
