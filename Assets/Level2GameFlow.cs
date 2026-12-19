using System.Collections;
using System.Collections.Generic;
using Esper.FeelSpeak.Examples;
using Esper.FeelSpeak.Overworld;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(1000)]
public sealed class Level2GameFlow : MonoBehaviour
{
    [Header("Scene objects")]
    [SerializeField] private ThirdPersonController playerController;
    [SerializeField] private Transform guideNpc;
    [SerializeField] private Transform snowman;
    [SerializeField] private Transform snowmanComputer;
    [SerializeField] private Transform christmasTree;
    [SerializeField] private Transform animatedChristmasTree;
    [SerializeField] private Transform[] treeOrnaments;
    [SerializeField] private Transform retroComputer;
    [SerializeField] private Transform environment;
    [SerializeField] private Transform christmasDecorations;
    [SerializeField] private Level2SnowPlacement snowPlacement;
    [SerializeField] private Transform home;
    [SerializeField] private Transform farmBuilding;
    [SerializeField] private Transform colonialBuilding;
    [SerializeField] private Camera gameCamera;
    [SerializeField] private Transform unusedPortal;
    [SerializeField] private Transform exitPortal;
    [SerializeField] private Transform unusedPinky;
    [Header("Dialogue font")]
    [SerializeField] private Font russianFont;
    [SerializeField] private Texture2D transitionBackground;
    [SerializeField] private Sprite[] residentFaces;

    private enum Stage { FindGuide, GuideDialogue, FindComputer, Puzzle, Restoring, FindSnowman, SnowmanDialogue, FindSnowmanComputer, OrnamentPuzzle, FindSnowmanAgain, SnowmanFinalDialogue, FindPortal, Loading }
    private Stage stage;
    private readonly List<RiftEnvironmentObject> riftObjects = new List<RiftEnvironmentObject>();
    private readonly Button[] answerButtons = new Button[3];
    private readonly Text[] answerLabels = new Text[3];
    private static readonly string[] Questions =
    {
        "Какое условие проверит, есть ли у робота семечко?",
        "Что напечатает программа, если дождя нет?",
        "Какое условие позволит поделиться яблоками?"
    };
    private static readonly string[] Code =
    {
        "has_seed = True\nif ____:\n    garden.grow()",
        "rain = False\nif rain:\n    print(\"Зонт\")\nelse:\n    print(\"Гуляем\")",
        "apples = 3\nif ____:\n    robot.share()"
    };
    private static readonly string[,] Answers =
    {
        { "has_seed", "garden", "False" },
        { "Зонт", "Гуляем", "Ничего" },
        { "apples < 0", "apples == 0", "apples > 0" }
    };
    private static readonly int[] Correct = { 0, 1, 2 };
    private static readonly string[] GuideLines =
    {
        "Ты пришёл вовремя! В этом лесу сломались условия в коде.",
        "Мой дом взлетел и улетел с места. Деревья и другие здания тоже разлетелись!",
        "Найди компьютер рядом. Когда исправишь три условия if и else, всё вернётся на место."
    };
    private static readonly string[] SnowmanLines =
    {
        "Ура, лес снова на месте! Но разлом забыл про мою ёлку: игрушки всё ещё летают рядом.",
        "В коде ёлки пропали слова. Разгадай подсказки и впиши недостающее в каждой строке.",
        "Вот компьютер, который совсем не появился из ниоткуда! Нажми E рядом с ним, чтобы дописать код."
    };
    private static readonly string[] SnowmanFinalLines =
    {
        "Спасибо! Игрушки снова на ёлке, а лес на своих местах.",
        "Но твоя помощь нужна в следующем мире. Там перевернулась целая комната!",
        "Рядом появился портал. Иди туда и помоги её жителю вернуть порядок."
    };
    private static readonly string[] OrnamentQuestions =
    {
        "Какое слово в Python начинает проверку условия?",
        "Какое слово добавляет запасную ветку, если звёзд меньше двух?",
        "Какое слово требует, чтобы оба условия были истинны?"
    };
    private static readonly string[] OrnamentCode =
    {
        "winter = True\n____ winter:\n    tree.add(\"шары\")",
        "stars = 2\nif stars >= 2:\n    tree.add(\"звёзды\")\n____:\n    print(\"Пока звёзд мало\")",
        "topper = \"звезда\"\nballs_done = True\nif topper != \"шар\" ____ balls_done:\n    tree.add(topper)"
    };
    private static readonly string[] OrnamentAnswers = { "if", "else", "and" };
    private static readonly string[] OrnamentHints =
    {
        "Подсказка: в Python слово «если» пишется двумя английскими буквами.",
        "Подсказка: это английское слово означает «иначе».",
        "Подсказка: это английское слово означает «и» — оба условия нужны вместе."
    };
    private static readonly Vector3[] OrnamentOffsets =
    {
        new Vector3(-3.1f, 2.3f, 1.4f),
        new Vector3(3.2f, 3.4f, -0.6f),
        new Vector3(0.8f, 5.2f, 2.3f)
    };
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
    private Image portraitImage;
    private GameObject snowmanPortrait;
    private Text nextText;
    private Text objectiveText;
    private Text markerText;
    private Text hintText;
    private Text feedbackText;
    private Text puzzleTitle;
    private Text puzzleQuestion;
    private Text codeText;
    private InputField codeInput;
    private GameObject codeInputPanel;
    private GameObject codeCheckButton;
    private RectTransform markerRect;
    private int challengeIndex;
    private int lineIndex;
    private int lastMarkerMeters = -1;
    private Stage lastMarkerStage;
    private bool paused;
    private bool hasFocus = true;
    private bool escapeHeld;
    private bool advanceHeld;
    private bool interactHeld;
    private float savedTimeScale = 1f;
    private float savedShadowDistance;
    private float savedLodBias;
    private bool qualityChanged;
    private int ornamentStep;
    private bool[] ornamentsPlaced;
    private Vector3 snowmanIdlePosition;
    private Quaternion snowmanIdleRotation;

    private void Awake()
    {
        if (!playerController || !guideNpc || !snowman || !snowmanComputer || !christmasTree || !exitPortal ||
            treeOrnaments == null || treeOrnaments.Length != 3 || !retroComputer || !environment ||
            !christmasDecorations || !gameCamera || !russianFont)
        {
            Debug.LogError("Level2GameFlow: assign player, snowman, both computers, tree, three ornaments, environment, camera and font.", this);
            enabled = false;
            return;
        }
        if (unusedPortal) unusedPortal.gameObject.SetActive(false);
        exitPortal.gameObject.SetActive(false);
        if (unusedPinky) unusedPinky.gameObject.SetActive(false);
        PrepareNpc(guideNpc);
        snowman.gameObject.SetActive(true);
        snowmanIdlePosition = snowman.localPosition;
        snowmanIdleRotation = snowman.localRotation;
        snowmanComputer.gameObject.SetActive(false);
        PrepareChristmasTree();
        savedShadowDistance = QualitySettings.shadowDistance;
        savedLodBias = QualitySettings.lodBias;
        QualitySettings.shadowDistance = Mathf.Min(savedShadowDistance, 32f);
        QualitySettings.lodBias = Mathf.Min(savedLodBias, 1f);
        qualityChanged = true;
        gameCamera.farClipPlane = Mathf.Min(gameCamera.farClipPlane, 150f);
        foreach (Renderer renderer in environment.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.bounds.size.magnitude > 3f) continue;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        playerInput = playerController.GetComponent<FSInputExample>();
        foreach (Speaker sampleSpeaker in FindObjectsByType<Speaker>())
        {
            if (sampleSpeaker.inRangeIndicator) sampleSpeaker.inRangeIndicator.SetActive(false);
            sampleSpeaker.enabled = false;
        }
        if (home) PrepareSceneBuilding(home, new Vector3(-13f, 0f, 9f), 2,
            new Vector3(-10f, 7f, -3f), 7f);
        else home = CreateFallbackHome();
        CreateFallbackVillage();
        ScenePushPhysics.AttachPlayer(playerController);
        ScenePushPhysics.PrepareSmallProps(environment, 24);
        ScenePushPhysics.PrepareSmallProps(christmasDecorations, 24);
        PrepareWorldRifts();
        BuildUI();
        stage = Stage.FindGuide;
        objectiveText.text = "Найди жителя леса: его дом улетел после разлома";
        objectivePanel.SetActive(true);
        marker.SetActive(true);
        riftBannerText.text = "ЛЕСНОЙ МИР СЛОМАН!";
        riftBanner.SetActive(true);
        StartCoroutine(HideRiftBanner());
        ApplyControlState();
        Debug.Log("Level2GameFlow started: " + riftObjects.Count + " rift objects", this);
    }

    private IEnumerator HideRiftBanner()
    {
        yield return new WaitForSeconds(3f);
        if (riftBanner) riftBanner.SetActive(false);
    }

    private void Start()
    {
        PlayerInput input = playerController.GetComponent<PlayerInput>();
        if (input != null) input.actions.FindAction("Interact")?.Disable();
        ApplyControlState();
    }

    private void Update()
    {
        AnimateSnowmanAndOrnaments();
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
        if (stage == Stage.GuideDialogue || stage == Stage.SnowmanDialogue || stage == Stage.SnowmanFinalDialogue)
        {
            if (advancePressed) AdvanceDialogue();
        }
        else if (stage == Stage.FindGuide && FlatDistance(playerController.transform.position, guideNpc.position) < 3.2f)
        {
            stage = Stage.GuideDialogue;
            lineIndex = 0;
            ShowDialogue();
            ApplyControlState();
        }
        else if (stage == Stage.FindComputer)
        {
            bool close = FlatDistance(playerController.transform.position, retroComputer.position) < 3.2f;
            hintText.gameObject.SetActive(close);
            if (close && interactPressed)
            {
                stage = Stage.Puzzle;
                marker.SetActive(false);
                objectivePanel.SetActive(false);
                hintText.gameObject.SetActive(false);
                ShowPuzzle();
                ApplyControlState();
            }
        }
        else if (stage == Stage.FindSnowman && FlatDistance(playerController.transform.position, snowman.position) < 3.2f)
        {
            stage = Stage.SnowmanDialogue;
            lineIndex = 0;
            ShowDialogue();
            ApplyControlState();
        }
        else if (stage == Stage.FindSnowmanComputer)
        {
            bool close = FlatDistance(playerController.transform.position, snowmanComputer.position) < 3.2f;
            hintText.text = "Нажми E, чтобы вернуть игрушки на ёлку";
            hintText.gameObject.SetActive(close);
            if (close && interactPressed)
            {
                stage = Stage.OrnamentPuzzle;
                marker.SetActive(false);
                objectivePanel.SetActive(false);
                hintText.gameObject.SetActive(false);
                ShowOrnamentPuzzle();
                ApplyControlState();
            }
        }
        else if (stage == Stage.FindSnowmanAgain && FlatDistance(playerController.transform.position, snowman.position) < 3.2f)
        {
            stage = Stage.SnowmanFinalDialogue;
            lineIndex = 0;
            ShowDialogue();
            ApplyControlState();
        }
        else if (stage == Stage.FindPortal)
        {
            bool close = FlatDistance(playerController.transform.position, exitPortal.position) < 3.2f;
            hintText.text = "Нажми E, чтобы перейти в перевёрнутую комнату";
            hintText.gameObject.SetActive(close);
            if (close && interactPressed)
            {
                stage = Stage.Loading;
                LevelProgress.CompleteLevel(2);
                LevelTransitionScreen.Begin("level3", transitionBackground, russianFont,
                    "Перевёрнутая комната");
                return;
            }
        }
        UpdateMarker();
    }

    private void LateUpdate()
    {
        if (!hasFocus) return;
        if (playerInput)
            playerInput.cursorLocked = !ShouldShowCursor();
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
        if (qualityChanged)
        {
            QualitySettings.shadowDistance = savedShadowDistance;
            QualitySettings.lodBias = savedLodBias;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (playerController) playerController.SetControlLock(false);
    }

    private void SetPause(bool value)
    {
        paused = value;
        if (value) { savedTimeScale = Time.timeScale; Time.timeScale = 0f; }
        else Time.timeScale = savedTimeScale;
        pausePanel.SetActive(value);
        ApplyControlState();
    }

    private void ApplyControlState()
    {
        bool menu = paused || stage == Stage.GuideDialogue || stage == Stage.SnowmanDialogue ||
                    stage == Stage.SnowmanFinalDialogue ||
                    stage == Stage.Puzzle || stage == Stage.OrnamentPuzzle || stage == Stage.Restoring ||
                    stage == Stage.Loading;
        playerController.SetControlLock(menu);
        if (playerInput)
        {
            playerInput.cursorLocked = !ShouldShowCursor();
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
        bool show = ShouldShowCursor();
        CursorLockMode mode = show ? CursorLockMode.None : CursorLockMode.Locked;
        if (Cursor.lockState != mode) Cursor.lockState = mode;
        if (Cursor.visible != show) Cursor.visible = show;
    }

    private bool ShouldShowCursor() => paused || stage == Stage.GuideDialogue ||
        stage == Stage.SnowmanDialogue || stage == Stage.SnowmanFinalDialogue ||
        stage == Stage.Puzzle || stage == Stage.OrnamentPuzzle;

    private void ShowDialogue()
    {
        bool isSnowman = stage == Stage.SnowmanDialogue || stage == Stage.SnowmanFinalDialogue;
        string[] lines = stage == Stage.SnowmanFinalDialogue ? SnowmanFinalLines :
            isSnowman ? SnowmanLines : GuideLines;
        speakerText.text = isSnowman ? "СНЕГОВИК" : "ЖИТЕЛЬ ЛЕСА";
        if (portraitImage)
        {
            portraitImage.gameObject.SetActive(!isSnowman);
            if (!isSnowman && residentFaces != null && residentFaces.Length >= 3)
                portraitImage.sprite = residentFaces[lineIndex < 2 ? 1 : 0];
        }
        if (snowmanPortrait) snowmanPortrait.SetActive(isSnowman);
        dialogueText.text = lines[lineIndex];
        nextText.text = lineIndex == lines.Length - 1 ? "ПОНЯТНО" : "ДАЛЕЕ";
        dialoguePanel.SetActive(true);
        objectivePanel.SetActive(false);
        marker.SetActive(false);
        hintText.gameObject.SetActive(false);
    }

    private void AdvanceDialogue()
    {
        if (paused || (stage != Stage.GuideDialogue && stage != Stage.SnowmanDialogue &&
            stage != Stage.SnowmanFinalDialogue)) return;
        bool isFinal = stage == Stage.SnowmanFinalDialogue;
        bool isSnowman = stage == Stage.SnowmanDialogue;
        string[] lines = isFinal ? SnowmanFinalLines : isSnowman ? SnowmanLines : GuideLines;
        if (++lineIndex < lines.Length) { ShowDialogue(); return; }
        lineIndex = 0;
        dialoguePanel.SetActive(false);
        stage = isFinal ? Stage.FindPortal : isSnowman ? Stage.FindSnowmanComputer : Stage.FindComputer;
        if (isFinal)
        {
            exitPortal.gameObject.SetActive(true);
            objectiveText.text = "Войди в портал рядом со снеговиком: впереди перевёрнутая комната";
        }
        else if (isSnowman)
        {
            snowmanComputer.gameObject.SetActive(true);
            objectiveText.text = "Найди появившийся компьютер рядом со снеговиком";
        }
        else objectiveText.text = "Подойди к Cosmic Retro Computer 3 рядом с жителем леса";
        objectivePanel.SetActive(true);
        marker.SetActive(true);
        ApplyControlState();
    }

    private void ChooseAnswer(int answer)
    {
        if (paused || stage != Stage.Puzzle) return;
        if (answer != Correct[challengeIndex])
        {
            feedbackText.color = new Color(1f, 0.54f, 0.48f);
            feedbackText.text = challengeIndex == 0 ? "Нужно имя переменной, в которой хранится True." :
                                challengeIndex == 1 ? "rain — это False, значит сработает else." :
                                "Яблок больше нуля: сравни 3 и 0.";
            return;
        }
        puzzlePanel.SetActive(false);
        stage = Stage.Restoring;
        riftBannerText.text = "ЛЕС ВОССТАНОВЛЕН: " + (challengeIndex + 1) + "/3";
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
            stage = Stage.FindSnowman;
            objectiveText.text = "Лес восстановлен! Подойди к снеговику у ёлки";
            objectivePanel.SetActive(true);
            marker.SetActive(true);
        }
        ApplyControlState();
    }

    private void ShowPuzzle()
    {
        codeInputPanel.SetActive(false);
        codeCheckButton.SetActive(false);
        puzzleTitle.text = "УСЛОВИЕ " + (challengeIndex + 1) + " ИЗ 3";
        puzzleQuestion.text = Questions[challengeIndex];
        codeText.text = Code[challengeIndex];
        feedbackText.text = "";
        for (int i = 0; i < 3; i++)
        {
            int choice = i;
            answerLabels[i].text = Answers[challengeIndex, i];
            answerButtons[i].gameObject.SetActive(true);
            answerButtons[i].onClick.RemoveAllListeners();
            answerButtons[i].onClick.AddListener(() => ChooseAnswer(choice));
        }
        puzzlePanel.SetActive(true);
    }

    private void ShowOrnamentPuzzle()
    {
        puzzleTitle.text = "ДОПИШИ КОД: " + (ornamentStep + 1) + " ИЗ 3";
        puzzleQuestion.text = OrnamentQuestions[ornamentStep];
        codeText.text = OrnamentCode[ornamentStep];
        feedbackText.text = OrnamentHints[ornamentStep];
        feedbackText.color = Color.white;
        foreach (Button button in answerButtons) button.gameObject.SetActive(false);
        codeInputPanel.SetActive(true);
        codeCheckButton.SetActive(true);
        codeInput.text = "";
        puzzlePanel.SetActive(true);
        codeInput.ActivateInputField();
    }

    private void CheckOrnamentCode()
    {
        if (paused || stage != Stage.OrnamentPuzzle) return;
        if (!string.Equals(codeInput.text.Trim(), OrnamentAnswers[ornamentStep],
            System.StringComparison.OrdinalIgnoreCase))
        {
            feedbackText.color = new Color(1f, 0.54f, 0.48f);
            feedbackText.text = "Пока не получилось. " + OrnamentHints[ornamentStep];
            codeInput.ActivateInputField();
            return;
        }
        ornamentsPlaced[ornamentStep] = true;
        StartCoroutine(ReturnOrnament(treeOrnaments[ornamentStep], christmasTree.position));
        ornamentStep++;
        if (ornamentStep < 3)
        {
            ShowOrnamentPuzzle();
            return;
        }
        puzzlePanel.SetActive(false);
        stage = Stage.FindSnowmanAgain;
        objectiveText.text = "Ёлка спасена! Вернись к снеговику";
        objectivePanel.SetActive(true);
        marker.SetActive(true);
        hintText.gameObject.SetActive(false);
        riftBannerText.text = "ЁЛКА ВОССТАНОВЛЕНА!";
        riftBanner.SetActive(true);
        StartCoroutine(HideRiftBanner());
        ApplyControlState();
    }

    private IEnumerator ReturnOrnament(Transform ornament, Vector3 destination)
    {
        Vector3 origin = ornament.position;
        Quaternion rotation = ornament.rotation;
        float elapsed = 0f;
        while (elapsed < 1f)
        {
            elapsed += Time.deltaTime / 1.2f;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed));
            ornament.position = Vector3.Lerp(origin, destination, t);
            ornament.rotation = Quaternion.Slerp(rotation, Quaternion.identity, t);
            yield return null;
        }
        ornament.SetParent(christmasTree, true);
        ornament.localPosition = Vector3.zero;
        ornament.localRotation = Quaternion.identity;
        ornament.localScale = Vector3.one;
    }

    private void PrepareChristmasTree()
    {
        Renderer treeRenderer = christmasTree.GetComponentInChildren<Renderer>(true);
        if (treeRenderer && treeRenderer.bounds.size.y > 0.01f)
        {
            float multiplier = Mathf.Clamp(4.5f / treeRenderer.bounds.size.y, 0.3f, 4f);
            christmasTree.localScale *= multiplier;
            foreach (Transform ornament in treeOrnaments)
                if (ornament && ornament.parent != christmasTree) ornament.localScale *= multiplier;
            christmasTree.position += Vector3.up * (christmasTree.position.y - treeRenderer.bounds.min.y);
        }
        ornamentsPlaced = new bool[treeOrnaments.Length];
        for (int i = 0; i < treeOrnaments.Length; i++)
            if (treeOrnaments[i]) treeOrnaments[i].position = christmasTree.position + OrnamentOffsets[i];

        if (!animatedChristmasTree) return;
        LODGroup lodGroup = animatedChristmasTree.GetComponent<LODGroup>();
        if (lodGroup) lodGroup.ForceLOD(1);
        foreach (Renderer renderer in animatedChristmasTree.GetComponentsInChildren<Renderer>(true))
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetFloat("_Wiggle_Wind_Intensity", 0f);
            block.SetFloat("_Sway_Wind_Intensity", 0f);
            block.SetFloat("_Wind_Intensity", 0f);
            renderer.SetPropertyBlock(block);
        }
    }

    private void AnimateSnowmanAndOrnaments()
    {
        if (snowman)
        {
            float time = Time.time;
            snowman.localPosition = snowmanIdlePosition + Vector3.up * (0.10f * Mathf.Sin(time * 1.7f));
            snowman.localRotation = snowmanIdleRotation * Quaternion.Euler(0f, 12f * Mathf.Sin(time * 0.9f), 0f);
        }
        if (treeOrnaments == null || ornamentsPlaced == null || !christmasTree) return;
        for (int i = 0; i < treeOrnaments.Length; i++)
        {
            if (!treeOrnaments[i] || ornamentsPlaced[i]) continue;
            float time = Time.time + i * 2.1f;
            treeOrnaments[i].position = christmasTree.position + OrnamentOffsets[i] +
                Vector3.up * (0.30f * Mathf.Sin(time * 1.4f));
            treeOrnaments[i].rotation = Quaternion.Euler(9f * Mathf.Sin(time), time * 18f, 7f * Mathf.Sin(time * 0.8f));
        }

    }

    private void UpdateMarker()
    {
        if (stage != Stage.FindGuide && stage != Stage.FindComputer &&
            stage != Stage.FindSnowman && stage != Stage.FindSnowmanComputer &&
            stage != Stage.FindSnowmanAgain && stage != Stage.FindPortal) return;
        Transform target = stage == Stage.FindGuide ? guideNpc :
            stage == Stage.FindComputer ? retroComputer :
            stage == Stage.FindSnowman || stage == Stage.FindSnowmanAgain ? snowman :
            stage == Stage.FindPortal ? exitPortal : snowmanComputer;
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
        if (meters != lastMarkerMeters || stage != lastMarkerStage)
        {
            markerText.text = (stage == Stage.FindGuide ? "◆ ЖИТЕЛЬ · " :
                stage == Stage.FindSnowman || stage == Stage.FindSnowmanAgain ? "◆ СНЕГОВИК · " :
                stage == Stage.FindPortal ? "◆ ПОРТАЛ · " : "◆ КОМПЬЮТЕР · ") + meters + " м";
            lastMarkerMeters = meters;
            lastMarkerStage = stage;
        }
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void PrepareWorldRifts()
    {
        AddRiftsFrom(environment);
        AddRiftsFrom(christmasDecorations);
    }

    private void AddRiftsFrom(Transform root)
    {
        foreach (Transform item in root)
        {
            string name = item.name.ToLowerInvariant();
            bool fixedObject = item == snowman || item == snowmanComputer || item == retroComputer ||
                item == exitPortal || name.Contains("rock") || name.Contains("stone") ||
                name.Contains("snowpatch") || name.Contains("snowfall") ||
                name.Contains("snowdrift") || name.Contains("snow terrain") ||
                name.Contains("barrier") || name.Contains("portal");
            RiftEnvironmentObject rift = item.GetComponent<RiftEnvironmentObject>();
            if (fixedObject)
            {
                if (rift) rift.enabled = false;
                continue;
            }
            if (!item.gameObject.activeSelf) continue;
            if (!rift)
            {
                rift = item.gameObject.AddComponent<RiftEnvironmentObject>();
                int seed = Mathf.Abs(Mathf.RoundToInt(item.position.x * 17f + item.position.z * 13f));
                int group = seed % 3;
                Vector3 offset = new Vector3((seed % 2 == 0 ? -1f : 1f) * (2.2f + seed % 4),
                    2.5f + seed % 4, (seed % 3 - 1) * 2.7f);
                rift.Configure(group, offset, new Vector3(8f, 22f, 7f), 0.24f, true);
                rift.Rebase();
            }
            riftObjects.Add(rift);
            rift.SetBroken(true, 0.15f);
        }
    }

    private static void PrepareNpc(Transform npc)
    {
        npc.gameObject.SetActive(true);
        npc.localScale = Vector3.one;
        foreach (MonoBehaviour component in npc.GetComponents<MonoBehaviour>())
            if (component && component.GetType().Name == "UniversalAnimationViewer") component.enabled = false;

        Animator animator = npc.GetComponentInChildren<Animator>(true);
        if (animator)
        {
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Play("Idle", 0, 0f);
        }
        foreach (SkinnedMeshRenderer skin in npc.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            skin.updateWhenOffscreen = true;
    }

    private Transform CreateFallbackHome()
    {
        return BuildHouse("Guide Home", new Vector3(-13f, 0f, 9f), 2,
            new Color(0.90f, 0.77f, 0.49f), new Color(0.44f, 0.20f, 0.23f),
            new Vector3(-10f, 7f, -3f));
    }

    private void CreateFallbackVillage()
    {
        if (colonialBuilding)
            PrepareSceneBuilding(colonialBuilding, new Vector3(18f, 0f, 10f), 0,
                new Vector3(7f, 5f, -5f), 12f);
        else
            BuildHouse("Forest cottage", new Vector3(18f, 0f, 10f), 0,
                new Color(0.71f, 0.79f, 0.56f), new Color(0.28f, 0.38f, 0.23f),
                new Vector3(7f, 5f, -5f));
        if (farmBuilding)
            PrepareSceneBuilding(farmBuilding, new Vector3(18f, 0f, 28f), 1,
                new Vector3(9f, 6f, 4f), 8f);
        else
            BuildHouse("Ranger house", new Vector3(18f, 0f, 28f), 1,
                new Color(0.74f, 0.63f, 0.46f), new Color(0.34f, 0.21f, 0.16f),
                new Vector3(9f, 6f, 4f));
    }

    private void PrepareSceneBuilding(Transform building, Vector3 position, int group,
        Vector3 offset, float targetSize)
    {
        FitBuilding(building, position, targetSize);
        if (snowPlacement) snowPlacement.AlignAfterFit(building);
        RiftEnvironmentObject piece = building.GetComponent<RiftEnvironmentObject>();
        if (!piece) piece = building.gameObject.AddComponent<RiftEnvironmentObject>();
        piece.Configure(group, offset, new Vector3(10f, 36f, 9f), 0.65f, true);
        piece.Rebase();
    }

    private static void FitBuilding(Transform building, Vector3 position, float targetSize)
    {
        Renderer[] parts = building.GetComponentsInChildren<Renderer>(true);
        if (parts.Length > 0)
        {
            Bounds bounds = parts[0].bounds;
            for (int i = 1; i < parts.Length; i++) bounds.Encapsulate(parts[i].bounds);
            float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (largest > 0.01f) building.localScale *= targetSize / largest;
            bounds = parts[0].bounds;
            for (int i = 1; i < parts.Length; i++) bounds.Encapsulate(parts[i].bounds);
            building.position += new Vector3(position.x - bounds.center.x,
                -bounds.min.y, position.z - bounds.center.z);
        }
        else building.localPosition = position;
    }

    private Transform BuildHouse(string name, Vector3 position, int group, Color wallColor,
        Color roofColor, Vector3 offset)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(environment, false);
        root.transform.localPosition = position;
        Material wall = MakeMaterial(wallColor);
        Material roof = MakeMaterial(roofColor);
        Material door = MakeMaterial(new Color(0.31f, 0.18f, 0.12f));
        AddCube(root.transform, "Walls", new Vector3(0, 1.5f, 0), new Vector3(5, 3, 5), wall, 0);
        AddCube(root.transform, "Roof left", new Vector3(-1.35f, 3.55f, 0), new Vector3(3.7f, 0.35f, 6), roof, -32);
        AddCube(root.transform, "Roof right", new Vector3(1.35f, 3.55f, 0), new Vector3(3.7f, 0.35f, 6), roof, 32);
        AddCube(root.transform, "Door", new Vector3(0, 1, -2.55f), new Vector3(1.2f, 2, 0.18f), door, 0);
        if (snowPlacement) snowPlacement.AlignAfterFit(root.transform);
        RiftEnvironmentObject piece = root.AddComponent<RiftEnvironmentObject>();
        piece.Configure(group, offset, new Vector3(10, 36, 9), 0.65f, true);
        return root.transform;
    }

    private static Material MakeMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        Material result = new Material(shader);
        if (result.HasProperty("_BaseColor")) result.SetColor("_BaseColor", color);
        else result.color = color;
        return result;
    }

    private static void AddCube(Transform parent, string name, Vector3 pos, Vector3 scale, Material material, float zRotation)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = pos;
        cube.transform.localScale = scale;
        cube.transform.localRotation = Quaternion.Euler(0, 0, zRotation);
        cube.GetComponent<Renderer>().sharedMaterial = material;
    }

    private void BuildUI()
    {
        GameObject canvasObject = new GameObject("Level2 Story UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        objectivePanel = Block("Objective", canvas.transform, new Color(.025f, .07f, .14f, .90f));
        Place(objectivePanel, new Vector2(0.5f, 1f), new Vector2(0, -55), new Vector2(1050, 74));
        objectiveText = Label("Objective text", objectivePanel.transform, 29, Color.white, TextAnchor.MiddleCenter);
        Place(objectiveText.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1010, 70));
        objectivePanel.SetActive(false);

        marker = Block("Target marker", canvas.transform, new Color(.98f, .78f, .30f, .96f));
        markerRect = marker.GetComponent<RectTransform>();
        Place(marker, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 64));
        markerText = Label("Marker text", marker.transform, 26, new Color(0.08f, 0.08f, 0.10f), TextAnchor.MiddleCenter);
        Place(markerText.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(310, 60));
        marker.SetActive(false);

        hintText = Label("Computer hint", canvas.transform, 29, Color.white, TextAnchor.MiddleCenter);
        hintText.text = "Нажми E, чтобы исправить условия";
        Place(hintText.gameObject, new Vector2(0.5f, 0f), new Vector2(0, 175), new Vector2(650, 64));
        hintText.gameObject.SetActive(false);

        riftBanner = Block("Rift banner", canvas.transform, new Color(0.42f, 0.12f, 0.28f, 0.93f));
        Place(riftBanner, new Vector2(0.5f, 0.75f), Vector2.zero, new Vector2(730, 96));
        riftBannerText = Label("Rift text", riftBanner.transform, 35, Color.white, TextAnchor.MiddleCenter);
        Place(riftBannerText.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 90));
        riftBanner.SetActive(false);

        dialoguePanel = Block("Guide dialogue", canvas.transform, new Color(.025f, .07f, .14f, .96f));
        Place(dialoguePanel, new Vector2(0.5f, 0f), new Vector2(0, 170), new Vector2(1350, 280));
        GameObject goldLine = Block("Gold dialogue line", dialoguePanel.transform, new Color(.98f, .78f, .30f, .96f));
        Place(goldLine, new Vector2(.5f, .5f), new Vector2(0, 138), new Vector2(1340, 4));
        GameObject portrait = new GameObject("Resident portrait", typeof(RectTransform), typeof(Image));
        portrait.transform.SetParent(dialoguePanel.transform, false);
        portraitImage = portrait.GetComponent<Image>();
        portraitImage.preserveAspect = true;
        portraitImage.raycastTarget = false;
        Place(portrait, new Vector2(.5f, .5f), new Vector2(-555, 0), new Vector2(220, 220));
        Text snowmanIcon = Label("Snowman portrait", dialoguePanel.transform, 130, Color.white, TextAnchor.MiddleCenter);
        snowmanIcon.text = "☃";
        snowmanPortrait = snowmanIcon.gameObject;
        Place(snowmanPortrait, new Vector2(.5f, .5f), new Vector2(-555, 0), new Vector2(220, 220));
        snowmanPortrait.SetActive(false);
        speakerText = Label("Speaker", dialoguePanel.transform, 34, new Color(.98f, .78f, .30f), TextAnchor.MiddleLeft);
        Place(speakerText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(5, 86), new Vector2(920, 50));
        dialogueText = Label("Dialogue", dialoguePanel.transform, 31, Color.white, TextAnchor.MiddleLeft);
        Place(dialogueText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(5, -3), new Vector2(920, 130));
        GameObject nextButton = MakeButton("ДАЛЕЕ", dialoguePanel.transform, new Vector2(520, -93), new Vector2(230, 62), AdvanceDialogue);
        nextText = nextButton.GetComponentInChildren<Text>();
        dialoguePanel.SetActive(false);

        puzzlePanel = Block("If puzzle", canvas.transform, new Color(0.025f, 0.10f, 0.09f, 0.98f));
        Place(puzzlePanel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 780));
        puzzleTitle = Label("Puzzle title", puzzlePanel.transform, 38, new Color(1f, 0.79f, 0.28f), TextAnchor.MiddleCenter);
        Place(puzzleTitle.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, 310), new Vector2(1100, 68));
        puzzleQuestion = Label("Question", puzzlePanel.transform, 30, Color.white, TextAnchor.MiddleCenter);
        Place(puzzleQuestion.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, 235), new Vector2(1120, 78));
        codeText = Label("Python code", puzzlePanel.transform, 40, new Color(0.53f, 0.95f, 0.86f), TextAnchor.MiddleCenter);
        Place(codeText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(1100, 260));
        for (int i = 0; i < 3; i++)
        {
            GameObject answer = MakeButton("", puzzlePanel.transform, new Vector2(-350 + i * 350, -175), new Vector2(310, 82), null);
            answerButtons[i] = answer.GetComponent<Button>();
            answerLabels[i] = answer.GetComponentInChildren<Text>();
        }
        codeInputPanel = Block("Missing Python word", puzzlePanel.transform, new Color(0.16f, 0.24f, 0.26f));
        Place(codeInputPanel, new Vector2(0.5f, 0.5f), new Vector2(0, -165), new Vector2(570, 68));
        codeInputPanel.GetComponent<Image>().raycastTarget = true;
        codeInput = codeInputPanel.AddComponent<InputField>();
        codeInput.characterLimit = 12;
        Text typedText = Label("Typed code", codeInputPanel.transform, 34, Color.white, TextAnchor.MiddleLeft);
        Place(typedText.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(530, 62));
        codeInput.textComponent = typedText;
        Text placeholder = Label("Input hint", codeInputPanel.transform, 28, new Color(0.7f, 0.78f, 0.77f), TextAnchor.MiddleLeft);
        placeholder.text = "Впиши пропущенное слово";
        Place(placeholder.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(530, 62));
        codeInput.placeholder = placeholder;
        codeCheckButton = MakeButton("ПРОВЕРИТЬ", puzzlePanel.transform,
            new Vector2(0, -246), new Vector2(310, 72), CheckOrnamentCode);
        codeInputPanel.SetActive(false);
        codeCheckButton.SetActive(false);
        feedbackText = Label("Feedback", puzzlePanel.transform, 26, Color.white, TextAnchor.MiddleCenter);
        Place(feedbackText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, -330), new Vector2(1100, 60));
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
        if (click != null) button.onClick.AddListener(click);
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
