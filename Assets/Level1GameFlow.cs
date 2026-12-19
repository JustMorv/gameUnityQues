using System.Collections;
using System.Collections.Generic;
using System;
using Esper.FeelSpeak.Examples;
using Esper.FeelSpeak.Overworld;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public sealed class Level1GameFlow : MonoBehaviour
{
    [Header("Scene objects")]
    [SerializeField] private ThirdPersonController playerController;
    [SerializeField] private Transform goldy;
    [SerializeField] private Transform pinky;
    [SerializeField] private Transform portal;
    [SerializeField] private Transform retroComputer;
    [SerializeField] private Transform environment;
    [SerializeField] private Camera gameCamera;

    [Header("Dialogue art")]
    [SerializeField] private Sprite robotPortrait;
    [SerializeField] private Sprite[] robotFaces;
    [SerializeField] private Sprite[] goldyFaces;
    [SerializeField] private Sprite[] pinkyFaces;
    [SerializeField] private Font russianFont;
    [SerializeField] private Texture2D transitionBackground;

    private enum Stage { Intro, Rift, FindGoldy, GoldyDialogue, FindComputer, Puzzle, Restoring, FindPinky, PinkyDialogue, FindPortal, Transitioning }

    private readonly List<RiftEnvironmentObject> riftObjects = new List<RiftEnvironmentObject>();
    private readonly GameObject[] taskScreens = new GameObject[3];
    private readonly Text[] slotLabels = new Text[3];
    private readonly Image[] tokenImages = new Image[3];
    private readonly string[] placedVariables = new string[3];
    private static readonly string[] VariableNames = { "speed", "color", "light" };
    private static readonly string[] CodeCalls = { "robot.Move", "robot.Paint", "lamp.Set" };
    private Stage stage;
    private int challengeIndex;
    private string selectedVariable;
    private bool paused;
    private float savedTimeScale = 1f;
    private FSInputExample playerInput;
    private Canvas canvas;
    private GameObject dialoguePanel;
    private GameObject pausePanel;
    private GameObject puzzlePanel;
    private GameObject objectivePanel;
    private GameObject marker;
    private GameObject riftBanner;
    private Text riftBannerText;
    private Text speakerText;
    private Text dialogueText;
    private Text nextText;
    private Text objectiveText;
    private Text markerText;
    private Text hintText;
    private Text feedbackText;
    private Text puzzleTitle;
    private Text puzzleQuestion;
    private InputField variableInput;
    private Image portraitImage;
    private RectTransform markerRect;
    private Material shardMaterialA;
    private Material shardMaterialB;
    private int lineIndex;
    private bool hasFocus = true;
    private bool escapeHeld;
    private bool advanceHeld;
    private bool interactHeld;

    private static readonly string[] IntroLines =
    {
        "Ой! Из кода нашего мира пропали сразу три переменные!",
        "Мне тревожно: без переменных роботы и предметы ведут себя странно. Переменная хранит значение под своим именем.",
        "Посмотри вокруг: мир разламывается, а части окружения сходят со своих мест!",
        "Найди Голди. После каждого исправленного задания часть мира вернётся на место."
    };

    private static readonly string[] GoldyLines =
    {
        "Ох... Я Голди. Переменные speed, color и light исчезли. Помоги мне их вернуть!",
        "У компьютера рядом со мной будут три задания: выбрать имя, написать его и расставить имена в нужные строки кода."
    };

    private static readonly string[] PinkyLines =
    {
        "Ура! Ты вернул все три переменные, и наш мир снова целый!",
        "Но переменные пропали и в других мирах. Им тоже нужна твоя помощь!",
        "Я открыла портал рядом со мной. Войди в него, чтобы попасть в следующий мир."
    };

    private void Awake()
    {
        if (!playerController || !goldy || !pinky || !portal || !retroComputer || !environment || !gameCamera || !russianFont)
        {
            Debug.LogError("Level1GameFlow: assign the player, Goldy, retro computer, camera and font in Level1.", this);
            enabled = false;
            return;
        }

        portal.gameObject.SetActive(false);

        playerInput = playerController.GetComponent<FSInputExample>();
        // This level uses its own story UI, so the sample dialogue triggers must stay off.
        foreach (Speaker sampleSpeaker in FindObjectsByType<Speaker>())
        {
            if (sampleSpeaker.inRangeIndicator)
                sampleSpeaker.inRangeIndicator.SetActive(false);
            sampleSpeaker.enabled = false;
        }

        RegisterRiftObjects(environment);
        ScenePushPhysics.AttachPlayer(playerController);
        playerController.GetComponent<PlayerBodyPush>().SetFloatingReach(.38f);
        ScenePushPhysics.PrepareSmallProps(environment, 24);
        CreateRiftShards();
        BuildUI();
        stage = Stage.Intro;
        ShowDialogue();
        ApplyControlState();
    }

    private void Start()
    {
        PlayerInput input = playerController.GetComponent<PlayerInput>();
        if (input != null)
            input.actions.FindAction("Interact")?.Disable();

        // Another scene component can set the cursor during its Start or focus callback.
        ApplyControlState();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        bool escapeDown = keyboard != null && keyboard.escapeKey.isPressed;
        bool advanceDown = keyboard != null && (keyboard.spaceKey.isPressed || keyboard.enterKey.isPressed);
        bool interactDown = keyboard != null && keyboard.eKey.isPressed;
        bool escapePressed = escapeDown && !escapeHeld;
        bool advancePressed = advanceDown && !advanceHeld;
        bool interactPressed = interactDown && !interactHeld;
        escapeHeld = escapeDown;
        advanceHeld = advanceDown;
        interactHeld = interactDown;

        if (escapePressed)
        {
            SetPause(!paused);
            return;
        }

        if (paused) return;

        if (stage == Stage.Intro || stage == Stage.GoldyDialogue || stage == Stage.PinkyDialogue)
        {
            if (advancePressed)
                AdvanceDialogue();
        }
        else if (stage == Stage.FindGoldy)
        {
            if (FlatDistance(playerController.transform.position, goldy.position) < 3.2f)
            {
                stage = Stage.GoldyDialogue;
                lineIndex = 0;
                ShowDialogue();
                ApplyControlState();
            }
        }
        else if (stage == Stage.FindComputer)
        {
            bool close = FlatDistance(playerController.transform.position, retroComputer.position) < 3.2f;
            hintText.gameObject.SetActive(close);
            if (close && interactPressed)
            {
                stage = Stage.Puzzle;
                challengeIndex = 0;
                marker.SetActive(false);
                objectivePanel.SetActive(false);
                hintText.gameObject.SetActive(false);
                ShowPuzzle();
                ApplyControlState();
            }
        }
        else if (stage == Stage.FindPinky)
        {
            if (FlatDistance(playerController.transform.position, pinky.position) < 3.2f)
            {
                stage = Stage.PinkyDialogue;
                lineIndex = 0;
                ShowDialogue();
                ApplyControlState();
            }
        }
        else if (stage == Stage.FindPortal)
        {
            if (FlatDistance(playerController.transform.position, portal.position) < 2.4f)
            {
                LevelProgress.CompleteLevel(1);
                stage = Stage.Transitioning;
                objectiveText.text = "Переход в следующий мир...";
                ApplyControlState();
                LevelTransitionScreen.Begin("level2", transitionBackground, russianFont, "Лесной мир");
            }
        }

        UpdateMarker();
    }

    private void LateUpdate()
    {
        if (hasFocus)
            ApplyCursor();
    }

    private void OnApplicationFocus(bool focus)
    {
        hasFocus = focus;
        if (focus) ApplyCursor();
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void OnDisable()
    {
        if (paused) Time.timeScale = savedTimeScale;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (playerController) playerController.SetControlLock(false);
        if (shardMaterialA) Destroy(shardMaterialA);
        if (shardMaterialB) Destroy(shardMaterialB);
    }

    private void SetPause(bool value)
    {
        paused = value;
        if (value)
        {
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = savedTimeScale;
        }
        pausePanel.SetActive(value);
        ApplyControlState();
        if (!value && stage == Stage.Puzzle && challengeIndex == 1)
            StartCoroutine(FocusWrittenInput());
    }

    private void ApplyControlState()
    {
        bool menu = paused || stage == Stage.Intro || stage == Stage.Rift ||
                    stage == Stage.GoldyDialogue || stage == Stage.Puzzle ||
                    stage == Stage.Restoring || stage == Stage.PinkyDialogue || stage == Stage.Transitioning;
        playerController.SetControlLock(menu);
        if (playerInput)
        {
            playerInput.cursorLocked = !menu;
            if (menu)
            {
                playerInput.move = Vector2.zero;
                playerInput.look = Vector2.zero;
                playerInput.jump = false;
                playerInput.sprint = false;
            }
        }
        ApplyCursor();
    }

    private void ApplyCursor()
    {
        bool show = paused || stage == Stage.Intro || stage == Stage.GoldyDialogue ||
                    stage == Stage.Puzzle || stage == Stage.PinkyDialogue;
        CursorLockMode lockMode = show ? CursorLockMode.None : CursorLockMode.Locked;
        if (Cursor.lockState != lockMode) Cursor.lockState = lockMode;
        if (Cursor.visible != show) Cursor.visible = show;
    }

    private void ShowDialogue()
    {
        string[] lines = stage == Stage.Intro ? IntroLines :
                         stage == Stage.GoldyDialogue ? GoldyLines : PinkyLines;
        speakerText.text = stage == Stage.GoldyDialogue ? "ГОЛДИ" : stage == Stage.PinkyDialogue ? "ПИНКИ" : "РОБО";
        int mood = stage == Stage.Intro ? (lineIndex == 0 ? 2 : lineIndex < 3 ? 1 : 0) :
            stage == Stage.GoldyDialogue ? (lineIndex == 0 ? 1 : 0) :
            (lineIndex == 1 ? 1 : 3);
        Sprite[] faces = stage == Stage.Intro ? robotFaces :
            stage == Stage.GoldyDialogue ? goldyFaces : pinkyFaces;
        portraitImage.sprite = faces != null && mood < faces.Length && faces[mood] ? faces[mood] : robotPortrait;
        portraitImage.color = Color.white;
        dialogueText.text = lines[lineIndex];
        nextText.text = lineIndex == lines.Length - 1 ? "ПОНЯТНО" : "ДАЛЕЕ";
        dialoguePanel.SetActive(true);
        objectivePanel.SetActive(false);
        marker.SetActive(false);
        hintText.gameObject.SetActive(false);
    }

    private void AdvanceDialogue()
    {
        string[] lines = stage == Stage.Intro ? IntroLines :
                         stage == Stage.GoldyDialogue ? GoldyLines : PinkyLines;
        if (++lineIndex < lines.Length)
        {
            ShowDialogue();
            return;
        }

        lineIndex = 0;
        dialoguePanel.SetActive(false);
        if (stage == Stage.Intro)
        {
            stage = Stage.Rift;
            StartCoroutine(RiftSequence());
        }
        else if (stage == Stage.GoldyDialogue)
        {
            stage = Stage.FindComputer;
            objectiveText.text = "Задание: подойди к компьютеру рядом с Голди";
            objectivePanel.SetActive(true);
            marker.SetActive(true);
        }
        else if (stage == Stage.PinkyDialogue)
        {
            portal.gameObject.SetActive(true);
            stage = Stage.FindPortal;
            objectiveText.text = "Войди в портал рядом с Пинки — другие миры ждут помощи";
            objectivePanel.SetActive(true);
            marker.SetActive(true);
        }
        ApplyControlState();
    }

    private IEnumerator RiftSequence()
    {
        riftBannerText.text = "РАЗЛОМ МИРА!";
        riftBanner.SetActive(true);
        for (int i = 0; i < riftObjects.Count; i++)
        {
            if (riftObjects[i]) riftObjects[i].SetBroken(true, 1.2f);
            if (i % 12 == 0) yield return new WaitForSeconds(0.08f);
        }
        yield return new WaitForSeconds(1.25f);
        riftBanner.SetActive(false);
        stage = Stage.FindGoldy;
        objectiveText.text = "Задание: найди Голди и узнай, как исправить код";
        objectivePanel.SetActive(true);
        marker.SetActive(true);
        ApplyControlState();
    }

    private void ChooseVariable(string answer)
    {
        if (stage != Stage.Puzzle || challengeIndex != 0 || paused) return;
        if (answer != "speed")
        {
            feedbackText.color = new Color(1f, 0.53f, 0.47f);
            feedbackText.text = "Попробуй ещё раз. Какое имя хранит число 5?";
            return;
        }
        CompleteChallenge();
    }

    private void CheckWrittenVariable()
    {
        if (stage != Stage.Puzzle || challengeIndex != 1 || paused) return;
        if (!string.Equals(variableInput.text.Trim(), "color", StringComparison.Ordinal))
        {
            ShowMistake("Посмотри на объявление: какое имя у строки со значением gold?");
            return;
        }
        CompleteChallenge();
    }

    private void SelectVariable(string variable)
    {
        if (stage != Stage.Puzzle || challengeIndex != 2 || paused) return;
        selectedVariable = variable;
        for (int i = 0; i < VariableNames.Length; i++)
            tokenImages[i].color = VariableNames[i] == variable ? new Color(0.40f, 0.88f, 1f) : new Color(1f, 0.70f, 0.12f);
        feedbackText.text = "Теперь нажми на строку кода для " + variable;
        feedbackText.color = Color.white;
    }

    private void PlaceVariable(int slot)
    {
        if (stage != Stage.Puzzle || challengeIndex != 2 || paused) return;
        if (string.IsNullOrEmpty(selectedVariable))
        {
            ShowMistake("Сначала выбери переменную внизу.");
            return;
        }
        for (int i = 0; i < placedVariables.Length; i++)
            if (placedVariables[i] == selectedVariable) placedVariables[i] = null;
        placedVariables[slot] = selectedVariable;
        for (int i = 0; i < placedVariables.Length; i++)
            slotLabels[i].text = CodeCalls[i] + "( " + (placedVariables[i] ?? "?") + " );";
        feedbackText.text = "";
    }

    private void CheckVariablePlaces()
    {
        if (stage != Stage.Puzzle || challengeIndex != 2 || paused) return;
        for (int i = 0; i < VariableNames.Length; i++)
            if (placedVariables[i] != VariableNames[i])
            {
                ShowMistake("Проверь строки: Move нужна скорость, Paint нужен цвет, Set нужен свет.");
                return;
            }
        CompleteChallenge();
    }

    private void ShowMistake(string message)
    {
        feedbackText.color = new Color(1f, 0.53f, 0.47f);
        feedbackText.text = message;
    }

    private void CompleteChallenge()
    {
        puzzlePanel.SetActive(false);
        stage = Stage.Restoring;
        riftBannerText.text = "МИР ВОССТАНОВЛЕН: " + (challengeIndex + 1) + "/3";
        riftBanner.SetActive(true);
        foreach (RiftEnvironmentObject item in riftObjects)
            if (item && item.RestoreGroup == challengeIndex) item.SetBroken(false, 1.6f);
        ApplyControlState();
        StartCoroutine(AfterRestoration());
    }

    private IEnumerator AfterRestoration()
    {
        yield return new WaitForSeconds(1.9f);
        riftBanner.SetActive(false);
        if (challengeIndex < 2)
        {
            challengeIndex++;
            stage = Stage.Puzzle;
            ShowPuzzle();
        }
        else
        {
            stage = Stage.FindPinky;
            objectiveText.text = "Мир восстановлен! Подойди к Пинки, розовому роботу";
            objectivePanel.SetActive(true);
            marker.SetActive(true);
        }
        ApplyControlState();
    }

    private void ShowPuzzle()
    {
        puzzleTitle.text = "ЗАДАНИЕ " + (challengeIndex + 1) + " ИЗ 3";
        puzzleQuestion.text = challengeIndex == 0 ? "Вставь переменную со скоростью робота" :
                              challengeIndex == 1 ? "Напиши имя переменной, которая хранит цвет" :
                              "Выбери переменную, затем нажми на её строку кода";
        for (int i = 0; i < taskScreens.Length; i++) taskScreens[i].SetActive(i == challengeIndex);
        feedbackText.text = "";
        puzzlePanel.SetActive(true);
        if (challengeIndex == 1)
        {
            variableInput.text = "";
            StartCoroutine(FocusWrittenInput());
        }
        if (challengeIndex == 2)
        {
            selectedVariable = null;
            for (int i = 0; i < placedVariables.Length; i++)
            {
                placedVariables[i] = null;
                slotLabels[i].text = CodeCalls[i] + "( ? );";
                tokenImages[i].color = new Color(1f, 0.70f, 0.12f);
            }
        }
    }

    private IEnumerator FocusWrittenInput()
    {
        yield return null;
        if (stage == Stage.Puzzle && challengeIndex == 1 && !paused)
        {
            variableInput.Select();
            variableInput.ActivateInputField();
        }
    }

    private void RegisterRiftObjects(Transform root)
    {
        if (!root) return;
        foreach (RiftEnvironmentObject item in root.GetComponentsInChildren<RiftEnvironmentObject>())
            riftObjects.Add(item);
    }

    private void CreateRiftShards()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) shader = Shader.Find("Unlit/Color");
        if (!shader) return;
        shardMaterialA = MakeShardMaterial(shader, new Color(0.95f, 0.12f, 0.59f));
        shardMaterialB = MakeShardMaterial(shader, new Color(0.17f, 0.91f, 1f));

        Vector3 from = playerController.transform.position;
        Vector3 to = goldy.position;
        for (int i = 0; i < 18; i++)
        {
            GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.name = "Rift shard " + (i + 1);
            shard.transform.SetParent(transform, false);
            float t = (i + 0.5f) / 18f;
            float side = (i % 2 == 0 ? -1f : 1f) * (3.5f + i % 4);
            shard.transform.position = Vector3.Lerp(from, to, t) +
                                       new Vector3(side, 1.9f + i % 3 * 1.15f, 0f);
            shard.transform.localScale = new Vector3(0.38f + i % 3 * 0.22f, 1.8f + i % 4 * 0.5f, 0.22f);
            shard.transform.localRotation = Quaternion.Euler(16f + i * 9f, i * 23f, 24f + i * 11f);
            Collider collider = shard.GetComponent<Collider>();
            if (collider) { collider.enabled = false; Destroy(collider); }
            shard.GetComponent<Renderer>().sharedMaterial = i % 2 == 0 ? shardMaterialA : shardMaterialB;
            RiftEnvironmentObject piece = shard.AddComponent<RiftEnvironmentObject>();
            piece.Configure(i % 3, new Vector3(Mathf.Sin(i * 2f) * 1.3f, 1.2f, Mathf.Cos(i * 1.3f)),
                new Vector3(i * 9f, i * 15f, 35f), 0.45f, false, true);
            riftObjects.Add(piece);
        }
    }

    private static Material MakeShardMaterial(Shader shader, Color color)
    {
        Material material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        else if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        return material;
    }

    private void UpdateMarker()
    {
        if (stage != Stage.FindGoldy && stage != Stage.FindComputer &&
            stage != Stage.FindPinky && stage != Stage.FindPortal) return;
        Transform target = stage == Stage.FindGoldy ? goldy : stage == Stage.FindComputer ? retroComputer :
                           stage == Stage.FindPinky ? pinky : portal;
        Vector3 point = gameCamera.WorldToViewportPoint(target.position + Vector3.up * 2.4f);
        Vector2 direction = new Vector2(point.x - 0.5f, point.y - 0.5f);
        if (point.z < 0f) direction = -direction;
        Vector2 viewport = Vector2.one * 0.5f + direction;
        viewport.x = Mathf.Clamp(viewport.x, 0.12f, 0.88f);
        viewport.y = Mathf.Clamp(viewport.y, 0.16f, 0.85f);
        markerRect.anchorMin = viewport;
        markerRect.anchorMax = viewport;
        markerRect.anchoredPosition = Vector2.zero;
        int meters = Mathf.CeilToInt(FlatDistance(playerController.transform.position, target.position));
        string name = stage == Stage.FindGoldy ? "ГОЛДИ" : stage == Stage.FindComputer ? "КОМПЬЮТЕР" :
                      stage == Stage.FindPinky ? "ПИНКИ" : "ПОРТАЛ";
        markerText.text = "◆ " + name + "  ·  " + meters + " м";
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void BuildUI()
    {
        GameObject canvasObject = new GameObject("Level1 Story UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        objectivePanel = Block("Objective", canvas.transform, new Color(0.025f, 0.07f, 0.14f, 0.88f));
        Place(objectivePanel, new Vector2(0.5f, 1f), new Vector2(0, -55), new Vector2(1050, 74));
        objectiveText = Label("Objective text", objectivePanel.transform, 29, Color.white, TextAnchor.MiddleCenter);
        Place(objectiveText.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1010, 70));
        objectivePanel.SetActive(false);

        marker = Block("Target marker", canvas.transform, new Color(.98f, .78f, .30f, .96f));
        markerRect = marker.GetComponent<RectTransform>();
        Place(marker, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 64));
        markerText = Label("Marker text", marker.transform, 26, new Color(0.08f, 0.08f, 0.11f), TextAnchor.MiddleCenter);
        Place(markerText.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(310, 60));
        marker.SetActive(false);

        hintText = Label("Computer hint", canvas.transform, 29, Color.white, TextAnchor.MiddleCenter);
        hintText.text = "Нажми E, чтобы открыть код";
        Place(hintText.gameObject, new Vector2(0.5f, 0f), new Vector2(0, 175), new Vector2(650, 64));
        hintText.gameObject.SetActive(false);

        riftBanner = Block("Rift banner", canvas.transform, new Color(0.54f, 0.08f, 0.28f, 0.92f));
        Place(riftBanner, new Vector2(0.5f, 0.75f), Vector2.zero, new Vector2(680, 96));
        riftBannerText = Label("Rift text", riftBanner.transform, 35, Color.white, TextAnchor.MiddleCenter);
        riftBannerText.text = "РАЗЛОМ МИРА!";
        Place(riftBannerText.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(650, 90));
        riftBanner.SetActive(false);

        dialoguePanel = Block("Robot dialogue", canvas.transform, new Color(0.025f, 0.07f, 0.14f, 0.96f));
        Place(dialoguePanel, new Vector2(0.5f, 0f), new Vector2(0, 170), new Vector2(1350, 280));
        GameObject dialogueLine = Block("Gold dialogue line", dialoguePanel.transform, new Color(.98f, .78f, .30f, .96f));
        Place(dialogueLine, new Vector2(.5f, .5f), new Vector2(0, 138), new Vector2(1340, 4));
        GameObject portrait = new GameObject("2D robot", typeof(RectTransform), typeof(Image));
        portrait.transform.SetParent(dialoguePanel.transform, false);
        portraitImage = portrait.GetComponent<Image>();
        portraitImage.sprite = robotPortrait;
        portraitImage.preserveAspect = true;
        portraitImage.raycastTarget = false;
        Place(portrait, new Vector2(0.5f, 0.5f), new Vector2(-555, 0), new Vector2(220, 220));
        speakerText = Label("Speaker", dialoguePanel.transform, 34, new Color(.98f, .78f, .30f), TextAnchor.MiddleLeft);
        Place(speakerText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(5, 86), new Vector2(920, 50));
        dialogueText = Label("Dialogue", dialoguePanel.transform, 31, Color.white, TextAnchor.MiddleLeft);
        Place(dialogueText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(5, -3), new Vector2(920, 130));
        GameObject nextButton = MakeButton("Next", dialoguePanel.transform, new Vector2(520, -93), new Vector2(230, 62), AdvanceDialogue);
        nextText = nextButton.GetComponentInChildren<Text>();
        dialoguePanel.SetActive(false);

        puzzlePanel = Block("Code puzzle", canvas.transform, new Color(0.025f, 0.07f, 0.14f, 0.98f));
        Place(puzzlePanel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 780));
        puzzleTitle = Label("Puzzle title", puzzlePanel.transform, 38, new Color(1f, 0.77f, 0.24f), TextAnchor.MiddleCenter);
        Place(puzzleTitle.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, 310), new Vector2(1100, 68));
        puzzleQuestion = Label("Question", puzzlePanel.transform, 30, Color.white, TextAnchor.MiddleCenter);
        Place(puzzleQuestion.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, 242), new Vector2(1120, 70));

        for (int i = 0; i < taskScreens.Length; i++)
        {
            taskScreens[i] = new GameObject("Task " + (i + 1), typeof(RectTransform));
            taskScreens[i].transform.SetParent(puzzlePanel.transform, false);
            Place(taskScreens[i], new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1150, 760));
        }

        Text firstCode = Label("First code", taskScreens[0].transform, 40, new Color(0.53f, 0.95f, 0.86f), TextAnchor.MiddleCenter);
        firstCode.text = "float speed = 5;\nrobot.Move( ____ );";
        Place(firstCode.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, 75), new Vector2(1050, 160));
        MakeButton("speed", taskScreens[0].transform, new Vector2(-325, -105), new Vector2(270, 82), () => ChooseVariable("speed"));
        MakeButton("robot", taskScreens[0].transform, new Vector2(0, -105), new Vector2(270, 82), () => ChooseVariable("robot"));
        MakeButton("true", taskScreens[0].transform, new Vector2(325, -105), new Vector2(270, 82), () => ChooseVariable("true"));

        Text secondCode = Label("Second code", taskScreens[1].transform, 40, new Color(0.53f, 0.95f, 0.86f), TextAnchor.MiddleCenter);
        secondCode.text = "string color = \"gold\";\nrobot.Paint( ____ );";
        Place(secondCode.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, 92), new Vector2(1050, 150));
        GameObject inputBox = Block("Write variable here", taskScreens[1].transform, new Color(0.12f, 0.22f, 0.30f));
        Place(inputBox, new Vector2(0.5f, 0.5f), new Vector2(0, -95), new Vector2(650, 78));
        inputBox.GetComponent<Image>().raycastTarget = true;
        variableInput = inputBox.AddComponent<InputField>();
        variableInput.targetGraphic = inputBox.GetComponent<Image>();
        variableInput.characterLimit = 20;
        variableInput.lineType = InputField.LineType.SingleLine;
        Text enteredText = Label("Written name", inputBox.transform, 35, Color.white, TextAnchor.MiddleCenter);
        Place(enteredText.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 70));
        Text placeholder = Label("Placeholder", inputBox.transform, 28, new Color(0.65f, 0.73f, 0.78f), TextAnchor.MiddleCenter);
        placeholder.text = "Напиши имя переменной";
        Place(placeholder.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 70));
        variableInput.textComponent = enteredText;
        variableInput.placeholder = placeholder;
        MakeButton("ПРОВЕРИТЬ", taskScreens[1].transform, new Vector2(0, -220), new Vector2(320, 78), CheckWrittenVariable);

        Text thirdCode = Label("All variables", taskScreens[2].transform, 29, new Color(0.53f, 0.95f, 0.86f), TextAnchor.MiddleCenter);
        thirdCode.text = "float speed = 5;     string color = \"gold\";\nbool light = true;";
        Place(thirdCode.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, 155), new Vector2(1110, 92));
        for (int i = 0; i < 3; i++)
        {
            int slot = i;
            GameObject row = MakeButton(CodeCalls[i] + "( ? );", taskScreens[2].transform,
                new Vector2(0, 68 - i * 77), new Vector2(680, 67), () => PlaceVariable(slot));
            slotLabels[i] = row.GetComponentInChildren<Text>();
            GameObject token = MakeButton(VariableNames[i], taskScreens[2].transform,
                new Vector2(-325 + i * 325, -205), new Vector2(260, 70), () => SelectVariable(VariableNames[slot]));
            tokenImages[i] = token.GetComponent<Image>();
        }
        MakeButton("ПРОВЕРИТЬ", taskScreens[2].transform, new Vector2(0, -280), new Vector2(320, 64), CheckVariablePlaces);

        feedbackText = Label("Feedback", puzzlePanel.transform, 26, Color.white, TextAnchor.MiddleCenter);
        Place(feedbackText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, -350), new Vector2(1100, 58));
        puzzlePanel.SetActive(false);

        pausePanel = Block("Pause overlay", canvas.transform, new Color(.025f, .07f, .14f, .96f));
        RectTransform pauseRect = pausePanel.GetComponent<RectTransform>();
        pauseRect.anchorMin = Vector2.zero;
        pauseRect.anchorMax = Vector2.one;
        pauseRect.offsetMin = Vector2.zero;
        pauseRect.offsetMax = Vector2.zero;
        pausePanel.GetComponent<Image>().raycastTarget = true;
        Text pausedTitle = Label("Pause title", pausePanel.transform, 56, new Color(.98f, .78f, .30f), TextAnchor.MiddleCenter);
        pausedTitle.text = "ПАУЗА";
        Place(pausedTitle.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(700, 95));
        MakeButton("ПРОДОЛЖИТЬ", pausePanel.transform, new Vector2(0, 80), new Vector2(470, 82), () => SetPause(false));
        MakeButton("В ГЛАВНОЕ МЕНЮ", pausePanel.transform, new Vector2(0, -35), new Vector2(470, 82), GameMenuActions.ReturnToMainMenu);
        MakeButton("ВЫХОД ИЗ ИГРЫ", pausePanel.transform, new Vector2(0, -150), new Vector2(470, 82), GameMenuActions.ExitGame);
        Text pauseHint = Label("Pause hint", pausePanel.transform, 25, Color.white, TextAnchor.MiddleCenter);
        pauseHint.text = "Esc — вернуться в игру";
        Place(pauseHint.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, -260), new Vector2(600, 54));
        pausePanel.SetActive(false);
    }

    private GameObject Block(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return go;
    }

    private Text Label(string name, Transform parent, int size, Color color, TextAnchor alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text label = go.GetComponent<Text>();
        label.font = russianFont;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.raycastTarget = false;
        return label;
    }

    private GameObject MakeButton(string caption, Transform parent, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction click)
    {
        GameObject go = Block(caption + " button", parent, new Color(.82f, .66f, .34f));
        Place(go, new Vector2(0.5f, 0.5f), position, size);
        Image image = go.GetComponent<Image>();
        image.raycastTarget = true;
        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(click);
        Text label = Label(caption, go.transform, 27, new Color(0.08f, 0.08f, 0.11f), TextAnchor.MiddleCenter);
        label.text = caption;
        Place(label.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(16, 8));
        return go;
    }

    private static void Place(GameObject go, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
