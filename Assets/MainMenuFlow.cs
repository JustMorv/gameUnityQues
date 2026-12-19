using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>Small animated main menu over the supplied winter illustration.</summary>
public sealed class MainMenuFlow : MonoBehaviour
{
    [SerializeField] private Texture2D menuBackground;
    [SerializeField] private Texture2D transitionBackground;
    [SerializeField] private Texture2D levelPreview;
    [Tooltip("Отдельные превью уровней 1–4. Если элемент пуст, используется Level Preview.")]
    [SerializeField] private Texture2D[] levelPreviews = new Texture2D[4];
    [SerializeField] private Font russianFont;

    private CanvasGroup panelGroup;
    private RectTransform panelRect;
    private RectTransform titleRect;
    private Button startButton;
    private Button exitButton;
    private Button loadButton;
    private GameObject levelsPanel;
    private bool leaving;
    private float introTime;

    private void Awake()
    {
        if (!menuBackground || !russianFont)
        {
            Debug.LogError("MainMenuFlow: assign menu.png and a Russian font.", this);
            enabled = false;
            return;
        }
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        BuildUI();
    }

    private void LateUpdate()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (!panelGroup) return;
        if (!leaving)
        {
            introTime += Time.unscaledDeltaTime;
            float reveal = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(introTime / .75f));
            panelGroup.alpha = reveal;
            panelRect.anchoredPosition = new Vector2(-220f, 22f - 24f * (1f - reveal));
            titleRect.anchoredPosition = new Vector2(0f, 188f + 3f * Mathf.Sin(Time.unscaledTime * 1.15f));
        }
    }

    private void BuildUI()
    {
        GameObject canvasObject = new GameObject("Главное меню", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        GameObject background = new GameObject("Зимний фон", typeof(RectTransform), typeof(RawImage));
        background.transform.SetParent(canvasObject.transform, false);
        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;
        RawImage raw = background.GetComponent<RawImage>();
        raw.texture = menuBackground;
        raw.raycastTarget = false;

        RectTransform shade = Panel("Мягкое затемнение", canvasObject.transform,
            new Color(.01f, .04f, .10f, .10f), Vector2.zero, Vector2.zero, Vector2.zero);
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.offsetMin = Vector2.zero;
        shade.offsetMax = Vector2.zero;

        panelRect = Panel("Панель меню", canvasObject.transform,
            new Color(.025f, .095f, .18f, .82f), new Vector2(.5f, .5f),
            new Vector2(-220f, -2f), new Vector2(790, 590));
        panelGroup = panelRect.gameObject.AddComponent<CanvasGroup>();
        panelGroup.alpha = 0f;
        Panel("Верхняя линия", panelRect, new Color(.83f, .68f, .43f, .87f),
            new Vector2(.5f, .5f), new Vector2(0, 268), new Vector2(690, 3));
        Panel("Нижняя линия", panelRect, new Color(.38f, .75f, .82f, .68f),
            new Vector2(.5f, .5f), new Vector2(0, -257), new Vector2(690, 2));
        titleRect = Label("Название", "ПРОПАЖА\nПЕРЕМЕННЫХ", panelRect, 58,
            new Color(1f, .91f, .73f), new Vector2(0, 188), new Vector2(720, 150));
        Label("Подзаголовок", "Новогоднее приключение по мирам кода", panelRect, 27,
            new Color(.84f, .94f, .98f), new Vector2(0, 75), new Vector2(700, 55));
        startButton = MakeButton("НАЧАТЬ", panelRect, new Vector2(0, -20), StartGame);
        loadButton = MakeButton("ЗАГРУЗИТЬ УРОВЕНЬ", panelRect, new Vector2(0, -112), ShowLevels);
        exitButton = MakeButton("ВЫХОД", panelRect, new Vector2(0, -204), ExitGame);

        BuildLevelSelection(canvasObject.transform);

        GameObject eventSystem = new GameObject("Menu EventSystem", typeof(EventSystem),
            typeof(InputSystemUIInputModule));
        eventSystem.transform.SetParent(transform, false);
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        EventSystem.current.SetSelectedGameObject(startButton.gameObject);
    }

    private RectTransform Panel(string name, Transform parent, Color color, Vector2 anchor,
        Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private RectTransform Label(string name, string words, Transform parent, int fontSize,
        Color color, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text text = go.GetComponent<Text>();
        text.text = words;
        text.font = russianFont;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = new Color(.01f, .04f, .10f, .9f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        return rect;
    }

    private Button MakeButton(string caption, Transform parent, Vector2 position,
        UnityEngine.Events.UnityAction click)
    {
        RectTransform border = Panel(caption + " рамка", parent,
            new Color(.47f, .74f, .77f, .55f), new Vector2(.5f, .5f),
            position, new Vector2(455, 84));
        RectTransform surface = Panel(caption + " кнопка", border,
            new Color(.055f, .14f, .24f, .94f), new Vector2(.5f, .5f),
            Vector2.zero, new Vector2(447, 76));
        Image image = surface.GetComponent<Image>();
        image.raycastTarget = true;
        Button button = surface.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(click);
        Label(caption + " текст", caption, surface, 35, new Color(.96f, .95f, .87f),
            Vector2.zero, new Vector2(430, 70));
        MenuHoverButton hover = surface.gameObject.AddComponent<MenuHoverButton>();
        hover.Setup(image, border.GetComponent<Image>(), surface.GetComponentInChildren<Text>());
        return button;
    }

    private void StartGame()
    {
        if (!leaving) StartCoroutine(Leave(true));
    }

    private void ShowLevels()
    {
        levelsPanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(levelsPanel.GetComponentInChildren<Button>().gameObject);
    }

    private void BuildLevelSelection(Transform canvasRoot)
    {
        levelsPanel = Panel("Выбор уровня", canvasRoot, new Color(.015f, .045f, .09f, .98f),
            new Vector2(.5f, .5f), Vector2.zero, new Vector2(1500, 800)).gameObject;
        Label("Заголовок уровней", "ВЫБЕРИ УРОВЕНЬ", levelsPanel.transform, 46,
            new Color(1f, .87f, .62f), new Vector2(0, 330), new Vector2(900, 70));

        string[] titles = { "1. ГОРОД ПЕРЕМЕННЫХ", "2. ЛЕС УСЛОВИЙ", "3. МИР ЦИКЛОВ", "4. ЛАБОРАТОРИЯ" };
        for (int i = 0; i < LevelProgress.LevelCount; i++)
        {
            int level = i + 1;
            bool unlocked = LevelProgress.IsUnlocked(level);
            RectTransform card = Panel("Уровень " + level, levelsPanel.transform,
                unlocked ? new Color(.08f, .18f, .27f, 1f) : new Color(.055f, .07f, .09f, 1f),
                new Vector2(.5f, .5f), new Vector2(-525 + i * 350, 5), new Vector2(315, 500));

            GameObject preview = new GameObject("Превью", typeof(RectTransform), typeof(RawImage));
            preview.transform.SetParent(card, false);
            RectTransform previewRect = preview.GetComponent<RectTransform>();
            previewRect.anchorMin = previewRect.anchorMax = new Vector2(.5f, .5f);
            previewRect.sizeDelta = new Vector2(285, 285);
            previewRect.anchoredPosition = new Vector2(0, 65);
            RawImage previewImage = preview.GetComponent<RawImage>();
            Texture2D selectedPreview = levelPreviews != null && i < levelPreviews.Length && levelPreviews[i]
                ? levelPreviews[i] : levelPreview;
            previewImage.texture = selectedPreview ? selectedPreview : menuBackground;
            previewImage.color = unlocked ? Color.white : new Color(.28f, .31f, .34f, 1f);
            previewImage.raycastTarget = false;

            Label("Название", titles[i], card, 24, unlocked ? Color.white : new Color(.55f, .58f, .62f),
                new Vector2(0, -120), new Vector2(285, 70));
            Label("Статус", unlocked ? "ОТКРЫТ" : "✕  ЗАМОК", card, 23,
                unlocked ? new Color(.55f, 1f, .72f) : new Color(.75f, .76f, .78f),
                new Vector2(0, -176), new Vector2(270, 42));

            Image cardImage = card.GetComponent<Image>();
            cardImage.raycastTarget = unlocked;
            if (unlocked)
            {
                Button cardButton = card.gameObject.AddComponent<Button>();
                cardButton.targetGraphic = cardImage;
                cardButton.onClick.AddListener(() => LoadLevel(level));
            }
        }

        Button close = MakeButton("НАЗАД", levelsPanel.transform, new Vector2(0, -335), () => levelsPanel.SetActive(false));
        levelsPanel.SetActive(false);
    }

    private void LoadLevel(int level)
    {
        if (leaving || !LevelProgress.IsUnlocked(level)) return;
        levelsPanel.SetActive(false);
        leaving = true;
        startButton.interactable = loadButton.interactable = exitButton.interactable = false;
        LevelTransitionScreen.Begin("level" + level, transitionBackground, russianFont, "Уровень " + level);
    }

    private void ExitGame()
    {
        if (!leaving) StartCoroutine(Leave(false));
    }

    private IEnumerator Leave(bool play)
    {
        leaving = true;
        startButton.interactable = false;
        loadButton.interactable = false;
        exitButton.interactable = false;
        float elapsed = 0f;
        float from = panelGroup.alpha;
        while (elapsed < .32f)
        {
            elapsed += Time.unscaledDeltaTime;
            panelGroup.alpha = Mathf.Lerp(from, 0f, Mathf.Clamp01(elapsed / .32f));
            yield return null;
        }
        if (play)
            LevelTransitionScreen.Begin("level1", transitionBackground, russianFont, "Мир переменных");
        else
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
