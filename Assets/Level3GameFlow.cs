using System.Collections;
using System.Collections.Generic;
using Esper.FeelSpeak.Examples;
using Esper.FeelSpeak.Overworld;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Story and three Python loop puzzles for the upside-down room.</summary>
[DefaultExecutionOrder(1000)]
public sealed class Level3GameFlow : MonoBehaviour
{
    [SerializeField] private ThirdPersonController playerController;
    [SerializeField] private Transform resident;
    [SerializeField] private Transform computer;
    [SerializeField] private Transform fixedChair;
    [SerializeField] private Transform[] ceilingProps;
    [SerializeField] private Transform[] floatingProps;
    [SerializeField] private Camera gameCamera;
    [SerializeField] private Font russianFont;
    [SerializeField] private Sprite[] residentFaces;
    [SerializeField] private Texture2D transitionBackground;
    [SerializeField] private Transform oldGoldy;
    [SerializeField] private Transform oldPinky;
    [SerializeField] private Transform oldComputer;
    [Tooltip("Сам портал перемещается через Transform объекта Portal blue в сцене.")]
    [SerializeField] private Transform exitPortal;
    [Header("Шкафы после восстановления")]
    [SerializeField] private Transform cabinetOne;
    [SerializeField] private Vector3 cabinetOneRestoredEuler = new Vector3(180f, -90f, -180f);
    [SerializeField] private Transform cabinetTwo;
    [SerializeField] private Vector3 cabinetTwoRestoredEuler = new Vector3(180f, -90f, -180f);

    private enum Stage { Arrival, Dialogue, FindComputer, Puzzle, Restoring, FindResidentAgain, FinalDialogue, FindPortal, Loading }
    private Stage stage;
    public bool IsRestoring => stage == Stage.Restoring;
    private readonly List<RoomProp> props = new List<RoomProp>();
    private static readonly float[] CeilingHomeY = { -.56479f, .26057f, -.55172f, .92749f,
        -.010606f, .0016079f, .92749f, -.010606f, 3.1078f, .92749f };
    private static readonly float[] CeilingHomeYaw = { 0f, 0f, 0f, 0f, -91.247f,
        0f, 180f, 180f, 90f, 180f };
    private static readonly float[] CeilingHomeRoll = { 0f, 0f, 0f, 0f, 0f,
        0f, 90f, 0f, 0f, 90f };
    private static readonly float[] FloatingHomeY = { .066353f, .066353f, -.010606f,
        -.064352f, -.019157f, -.63465f, -.63465f, .052f, 2.5374f, 2.8061f };
    private static readonly string[] Intro = {
        "Наконец-то ты пришёл! Комната перевернулась, а часть вещей зависла в воздухе.",
        "Стул и компьютер остались на месте. Подойди к компьютеру и помоги исправить циклы Python.",
        "Каждый исправленный цикл вернёт часть комнаты. Нужно решить три загадки!"
    };
    private static readonly string[] Farewell = {
        "Ура! Комната снова на месте, а все три цикла работают. Спасибо тебе!",
        "Тебя уже ждут в следующем мире. В лаборатории пропали сразу семь команд!",
        "Рядом открылся портал. Иди туда — твоя помощь очень нужна."
    };
    private static readonly string[] Questions = {
        "Какое слово повторяет действие для каждого числа от 0 до 2?",
        "В комнате три лампы. Какое число нужно вставить, чтобы починить каждую ровно один раз?",
        "Какое слово повторяет действие, пока условие остаётся истинным?"
    };
    private static readonly string[] Code = {
        "____ i in range(3):\n    print(\"Снежинка\")",
        "for i in range(____):\n    lamp.repair()",
        "count = 0\n____ count < 3:\n    count += 1"
    };
    private static readonly string[] Answers = { "for", "3", "while" };
    private static readonly string[] Hints = {
        "Подсказка: английское слово «для». Цикл перебирает числа из range(3).",
        "Подсказка: range(N) делает N повторений, начиная с нуля.",
        "Подсказка: английское слово «пока». Не забудь, что count растёт внутри цикла."
    };

    private sealed class RoomProp
    {
        public Transform Transform;
        public Vector3 BrokenPosition;
        public Quaternion BrokenRotation;
        public Vector3 HomePosition;
        public Quaternion HomeRotation;
        public Rigidbody Body;
        public Renderer Renderer;
        public int Group;
        public bool Floating;
        public bool Restored;
        public Vector3 PushOffset;
    }

    private FSInputExample playerInput;
    private Animator residentAnimator;
    private int dialogueLine;
    private int puzzleIndex;
    private string typedCode = "";
    private string feedback = "";
    private bool paused;
    private bool escapeHeld;
    private bool spaceHeld;
    private bool interactHeld;
    private bool hasFocus = true;
    private float oldTimeScale = 1f;
    private GUIStyle titleStyle, pauseTitleStyle, dialogueTitleStyle, bodyStyle, dialogueBodyStyle, codeStyle, buttonStyle, textStyle, panelStyle, markerStyle, markerTextStyle;
    private Texture2D panelTexture;
    private Texture2D markerTexture;
    private Texture2D buttonTexture;

    private void Awake()
    {
        if (!playerController || !resident || !computer || !fixedChair || !gameCamera ||
            !russianFont || ceilingProps == null || ceilingProps.Length != 10 ||
            floatingProps == null || floatingProps.Length != 10)
        {
            Debug.LogError("Level3GameFlow: assign player, resident, computer, chair, 10 ceiling props, 10 floating props, camera and font.", this);
            enabled = false;
            return;
        }
        if (oldGoldy) oldGoldy.gameObject.SetActive(false);
        if (oldPinky) oldPinky.gameObject.SetActive(false);
        if (oldComputer) oldComputer.gameObject.SetActive(false);
        if (exitPortal) exitPortal.gameObject.SetActive(false);
        foreach (Speaker speaker in FindObjectsByType<Speaker>())
        {
            if (speaker.inRangeIndicator) speaker.inRangeIndicator.SetActive(false);
            speaker.enabled = false;
        }
        foreach (MonoBehaviour script in resident.GetComponents<MonoBehaviour>())
            if (script && script.GetType().Name == "UniversalAnimationViewer") script.enabled = false;
        resident.localScale = Vector3.one;
        residentAnimator = resident.GetComponentInChildren<Animator>(true);
        if (residentAnimator)
        {
            residentAnimator.applyRootMotion = false;
            residentAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            residentAnimator.Rebind();
            residentAnimator.Play("Running", 0, 0f);
        }
        playerInput = playerController.GetComponent<FSInputExample>();
        ScenePushPhysics.AttachPlayer(playerController);
        Renderer chairRenderer = fixedChair.GetComponentInChildren<Renderer>();
        if (chairRenderer) ScenePushPhysics.MakePushable(fixedChair, chairRenderer.bounds);
        AddProps(ceilingProps, CeilingHomeY, false);
        AddProps(floatingProps, FloatingHomeY, true);
        gameCamera.farClipPlane = Mathf.Min(gameCamera.farClipPlane, 90f);
        stage = Stage.Arrival;
        ApplyControlState();
    }

    private void Start()
    {
        PlayerInput input = playerController.GetComponent<PlayerInput>();
        if (input) input.actions.FindAction("Interact")?.Disable();
        ApplyControlState();
    }

    private void AddProps(Transform[] source, float[] homeHeights, bool floating)
    {
        for (int i = 0; i < source.Length; i++)
        {
            Transform item = source[i];
            if (!item) continue;
            var record = new RoomProp {
                Transform = item,
                BrokenPosition = item.position,
                BrokenRotation = item.rotation,
                HomePosition = new Vector3(item.position.x, homeHeights[i], item.position.z),
                HomeRotation = floating ? item.rotation :
                    item == cabinetOne ? Quaternion.Euler(cabinetOneRestoredEuler) :
                    item == cabinetTwo ? Quaternion.Euler(cabinetTwoRestoredEuler) :
                    Quaternion.Euler(0f, CeilingHomeYaw[i], CeilingHomeRoll[i]),
                Group = i % 3,
                Floating = floating
            };
            Renderer renderer = item.GetComponentInChildren<Renderer>();
            record.Renderer = renderer;
            if (renderer)
            {
                ScenePushPhysics.MakePushable(item, renderer.bounds);
                record.Body = item.GetComponent<Rigidbody>();
                if (record.Body) record.Body.isKinematic = true;
            }
            props.Add(record);
        }
    }

    private void Update()
    {
        if (!paused) AnimateFloatingProps();
        Keyboard keyboard = Keyboard.current;
        bool esc = keyboard != null && keyboard.escapeKey.isPressed;
        bool space = keyboard != null && (keyboard.spaceKey.isPressed || keyboard.enterKey.isPressed);
        bool interact = keyboard != null && keyboard.eKey.isPressed;
        bool escPressed = esc && !escapeHeld;
        bool spacePressed = space && !spaceHeld;
        bool interactPressed = interact && !interactHeld;
        escapeHeld = esc;
        spaceHeld = space;
        interactHeld = interact;
        if (escPressed) { SetPause(!paused); return; }
        if (paused) return;
        if (stage == Stage.Arrival)
        {
            Vector3 player = playerController.transform.position;
            Vector3 difference = player - resident.position;
            difference.y = 0f;
            if (difference.magnitude > 2.4f)
            {
                resident.position += difference.normalized * Mathf.Min(2.6f * Time.deltaTime,
                    difference.magnitude - 2.4f);
                resident.rotation = Quaternion.LookRotation(difference.normalized);
            }
            else
            {
                stage = Stage.Dialogue;
                if (residentAnimator) residentAnimator.Play("Idle", 0, 0f);
                ApplyControlState();
            }
        }
        else if ((stage == Stage.Dialogue || stage == Stage.FinalDialogue) && spacePressed) NextDialogue();
        else if (stage == Stage.FindResidentAgain &&
            FlatDistance(playerController.transform.position, resident.position) < 2.8f)
        {
            stage = Stage.FinalDialogue;
            dialogueLine = 0;
            ApplyControlState();
        }
        else if (stage == Stage.FindPortal && exitPortal && interactPressed &&
            FlatDistance(playerController.transform.position, exitPortal.position) < 3.6f)
        {
            stage = Stage.Loading;
            ApplyControlState();
            LevelProgress.CompleteLevel(3);
            LevelTransitionScreen.Begin("level4", transitionBackground, russianFont, "Лаборатория");
        }
        else if (stage == Stage.FindComputer && interactPressed &&
            FlatDistance(playerController.transform.position, computer.position) < 3f)
        {
            stage = Stage.Puzzle;
            typedCode = "";
            feedback = Hints[puzzleIndex];
            ApplyControlState();
        }
    }

    private void AnimateFloatingProps()
    {
        for (int i = 0; i < props.Count; i++)
        {
            RoomProp prop = props[i];
            if (prop.Restored || !prop.Transform) continue;
            Vector3 hover = prop.Floating ? Vector3.up * (.18f * Mathf.Sin(Time.time * 1.5f + i)) : Vector3.zero;
            prop.Transform.position = prop.BrokenPosition + prop.PushOffset + hover;
            prop.Transform.rotation = prop.BrokenRotation * (prop.Floating ?
                Quaternion.Euler(0f, Mathf.Sin(Time.time * .7f + i) * 8f, 0f) : Quaternion.identity);
        }
    }

    public bool TryPushFloating(Transform touched, Vector3 direction)
    {
        if (!touched) return false;
        foreach (RoomProp prop in props)
            if (!prop.Restored && prop.Transform &&
                (touched == prop.Transform || touched.IsChildOf(prop.Transform)))
            {
                PushFloating(prop, direction);
                return true;
            }
        return false;
    }

    public bool TryPushNearby(Vector3 point, Vector3 direction)
    {
        RoomProp nearest = null;
        float distance = 1.4f * 1.4f;
        foreach (RoomProp prop in props)
        {
            if (prop.Restored || !prop.Transform) continue;
            Renderer renderer = prop.Renderer;
            if (!renderer) continue;
            float current = renderer.bounds.SqrDistance(point);
            if (current >= distance) continue;
            Vector3 to = prop.Transform.position - point;
            to.y = 0f;
            if (to.sqrMagnitude > .1f && Vector3.Dot(direction, to.normalized) < -.1f) continue;
            nearest = prop;
            distance = current;
        }
        if (nearest == null) return false;
        PushFloating(nearest, direction);
        return true;
    }

    private static void PushFloating(RoomProp prop, Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < .01f) return;
        prop.PushOffset = Vector3.ClampMagnitude(prop.PushOffset + direction.normalized * .38f, 2.8f);
    }

    private void NextDialogue()
    {
        if (stage == Stage.FinalDialogue)
        {
            if (++dialogueLine < Farewell.Length) return;
            stage = Stage.FindPortal;
            if (exitPortal) exitPortal.gameObject.SetActive(true);
        }
        else
        {
            if (++dialogueLine < Intro.Length) return;
            stage = Stage.FindComputer;
        }
        ApplyControlState();
    }

    private void CheckCode()
    {
        if (stage != Stage.Puzzle || paused) return;
        if (!string.Equals(typedCode.Trim(), Answers[puzzleIndex],
            System.StringComparison.OrdinalIgnoreCase))
        {
            feedback = "Пока неверно. " + Hints[puzzleIndex];
            return;
        }
        int completed = puzzleIndex;
        stage = Stage.Restoring;
        ApplyControlState();
        StartCoroutine(RestoreGroup(completed));
    }

    private IEnumerator RestoreGroup(int group)
    {
        var groupProps = new List<RoomProp>();
        foreach (RoomProp prop in props)
            if (prop.Group == group && prop.Transform)
            {
                prop.Restored = true;
                groupProps.Add(prop);
            }
        Vector3[] starts = new Vector3[groupProps.Count];
        Quaternion[] rotations = new Quaternion[groupProps.Count];
        for (int i = 0; i < groupProps.Count; i++)
        {
            starts[i] = groupProps[i].Transform.position;
            rotations[i] = groupProps[i].Transform.rotation;
        }
        float elapsed = 0f;
        while (elapsed < 1.25f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 1.25f));
            for (int i = 0; i < groupProps.Count; i++)
            {
                groupProps[i].Transform.position = Vector3.Lerp(starts[i], groupProps[i].HomePosition, t);
                groupProps[i].Transform.rotation = Quaternion.Slerp(rotations[i], groupProps[i].HomeRotation, t);
            }
            yield return null;
        }
        foreach (RoomProp prop in groupProps)
        {
            prop.Transform.position = prop.HomePosition;
            prop.Transform.rotation = prop.HomeRotation;
            if (prop.Body)
                prop.Body.isKinematic = true;
        }
        Physics.SyncTransforms();
        puzzleIndex++;
        if (puzzleIndex < 3)
        {
            stage = Stage.Puzzle;
            typedCode = "";
            feedback = Hints[puzzleIndex];
        }
        else stage = Stage.FindResidentAgain;
        ApplyControlState();
    }

    private void SetPause(bool value)
    {
        paused = value;
        if (value) { oldTimeScale = Time.timeScale; Time.timeScale = 0f; }
        else Time.timeScale = oldTimeScale;
        ApplyControlState();
    }

    private void ApplyControlState()
    {
        bool menu = paused || stage == Stage.Dialogue || stage == Stage.FinalDialogue ||
            stage == Stage.Puzzle || stage == Stage.Restoring || stage == Stage.Loading;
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

    private void LateUpdate() { if (hasFocus) ApplyCursor(); }

    private void ApplyCursor()
    {
        bool show = paused || stage == Stage.Dialogue || stage == Stage.FinalDialogue || stage == Stage.Puzzle;
        Cursor.lockState = show ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = show;
        if (playerInput) playerInput.cursorLocked = !show;
    }

    private void OnApplicationFocus(bool focus)
    {
        hasFocus = focus;
        if (focus) ApplyCursor();
        else { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }

    private void OnDisable()
    {
        if (paused) Time.timeScale = oldTimeScale;
        if (playerController) playerController.SetControlLock(false);
        if (panelTexture) Destroy(panelTexture);
        if (markerTexture) Destroy(markerTexture);
        if (buttonTexture) Destroy(buttonTexture);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void OnGUI()
    {
        if (!russianFont) return;
        if (titleStyle == null) BuildStyles();
        GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f));
        if (paused)
        {
            GUI.Box(new Rect(0, 0, 1920, 1080), GUIContent.none, panelStyle);
            GUI.Label(new Rect(610, 270, 700, 95), "ПАУЗА", pauseTitleStyle);
            if (GUI.Button(new Rect(725, 419, 470, 82), "ПРОДОЛЖИТЬ", buttonStyle)) SetPause(false);
            if (GUI.Button(new Rect(725, 534, 470, 82), "В ГЛАВНОЕ МЕНЮ", buttonStyle)) GameMenuActions.ReturnToMainMenu();
            if (GUI.Button(new Rect(725, 649, 470, 82), "ВЫХОД ИЗ ИГРЫ", buttonStyle)) GameMenuActions.ExitGame();
            GUI.Label(new Rect(660, 770, 600, 54), "Esc — вернуться в игру", bodyStyle);
            return;
        }
        string objective = stage == Stage.Arrival ? "К тебе бежит житель перевёрнутой комнаты" :
            stage == Stage.Dialogue ? "Выслушай жителя" :
            stage == Stage.FindComputer ? "Подойди к Cosmic Retro Computer 14 и нажми E" :
            stage == Stage.FindResidentAgain ? "Комната восстановлена! Вернись к жителю" :
            stage == Stage.FinalDialogue ? "Выслушай жителя" :
            stage == Stage.FindPortal ? "Подойди к порталу и нажми E" :
            stage == Stage.Loading ? "Отправляемся в лабораторию..." :
            "Исправь циклы: " + (puzzleIndex + 1) + "/3";
        GUI.Box(new Rect(420, 18, 1080, 75), GUIContent.none, panelStyle);
        GUI.Label(new Rect(440, 23, 1040, 65), objective, bodyStyle);
        if (stage == Stage.Arrival || stage == Stage.FindComputer ||
            stage == Stage.FindResidentAgain || stage == Stage.FindPortal)
        {
            Transform target = stage == Stage.Arrival || stage == Stage.FindResidentAgain ? resident :
                stage == Stage.FindPortal ? exitPortal : computer;
            if (!target) return;
            Vector3 screen = gameCamera.WorldToScreenPoint(target.position + Vector3.up * 1.5f);
            float x = screen.z > 0 ? screen.x * 1920f / Screen.width : 960f;
            float y = screen.z > 0 ? (Screen.height - screen.y) * 1080f / Screen.height : 540f;
            x = Mathf.Clamp(x, 200, 1720);
            y = Mathf.Clamp(y, 145, 900);
            GUI.Box(new Rect(x - 170, y - 35, 340, 70), GUIContent.none, markerStyle);
            GUI.Label(new Rect(x - 165, y - 28, 330, 55),
                (stage == Stage.Arrival || stage == Stage.FindResidentAgain ? "◆ ЖИТЕЛЬ · " :
                 stage == Stage.FindPortal ? "◆ ПОРТАЛ · " : "◆ КОМПЬЮТЕР · ") +
                Mathf.CeilToInt(FlatDistance(playerController.transform.position, target.position)) + " м", markerTextStyle);
            if (stage == Stage.FindComputer && FlatDistance(playerController.transform.position, computer.position) < 3f)
                GUI.Label(new Rect(690, 840, 540, 60), "Нажми E, чтобы открыть компьютер", bodyStyle);
            if (stage == Stage.FindPortal && FlatDistance(playerController.transform.position, exitPortal.position) < 3.6f)
                GUI.Label(new Rect(690, 840, 540, 60), "Нажми E, чтобы войти в портал", bodyStyle);
        }
        if (stage == Stage.Dialogue || stage == Stage.FinalDialogue)
        {
            string[] lines = stage == Stage.Dialogue ? Intro : Farewell;
            GUI.Box(new Rect(285, 770, 1350, 280), GUIContent.none, panelStyle);
            GUI.Box(new Rect(285, 770, 1350, 4), GUIContent.none, markerStyle);
            int face = stage == Stage.Dialogue ? (dialogueLine == 0 ? 1 : 0) :
                (dialogueLine == 1 ? 0 : 2);
            if (residentFaces != null && face < residentFaces.Length && residentFaces[face])
                GUI.DrawTexture(new Rect(295, 800, 220, 220), residentFaces[face].texture, ScaleMode.ScaleToFit, true);
            GUI.Label(new Rect(550, 790, 1000, 50), "ЖИТЕЛЬ КОМНАТЫ", dialogueTitleStyle);
            GUI.Label(new Rect(550, 850, 1000, 105), lines[dialogueLine], dialogueBodyStyle);
            if (GUI.Button(new Rect(1360, 970, 230, 62),
                dialogueLine == lines.Length - 1 ? "ПОНЯТНО" : "ДАЛЕЕ", buttonStyle)) NextDialogue();
        }
        if (stage == Stage.Puzzle)
        {
            GUI.Box(new Rect(320, 130, 1280, 800), GUIContent.none, panelStyle);
            GUI.Label(new Rect(430, 165, 1060, 75), "ЦИКЛ " + (puzzleIndex + 1) + " ИЗ 3", titleStyle);
            GUI.Label(new Rect(430, 255, 1060, 105), Questions[puzzleIndex], bodyStyle);
            GUI.Label(new Rect(480, 370, 960, 220), Code[puzzleIndex], codeStyle);
            GUI.Label(new Rect(550, 588, 820, 55), "Впиши пропущенное в строку кода:", bodyStyle);
            GUI.SetNextControlName("loopAnswer");
            typedCode = GUI.TextField(new Rect(680, 650, 560, 62), typedCode, 12, textStyle);
            if (GUI.Button(new Rect(780, 735, 360, 72), "ПРОВЕРИТЬ", buttonStyle)) CheckCode();
            GUI.Label(new Rect(435, 825, 1050, 75), feedback, bodyStyle);
        }
        if (stage == Stage.Restoring)
        {
            GUI.Box(new Rect(550, 450, 820, 130), GUIContent.none, panelStyle);
            GUI.Label(new Rect(570, 470, 780, 90), "Комната восстанавливается...", titleStyle);
        }
    }

    private void BuildStyles()
    {
        panelTexture = new Texture2D(1, 1);
        panelTexture.SetPixel(0, 0, new Color(.025f, .07f, .14f, .96f));
        panelTexture.Apply();
        markerTexture = new Texture2D(1, 1);
        markerTexture.SetPixel(0, 0, new Color(.98f, .78f, .30f, .96f));
        markerTexture.Apply();
        buttonTexture = new Texture2D(1, 1);
        buttonTexture.SetPixel(0, 0, new Color(.82f, .66f, .34f));
        buttonTexture.Apply();
        panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = panelTexture;
        panelStyle.normal.textColor = Color.white;
        markerStyle = new GUIStyle(GUI.skin.box);
        markerStyle.normal.background = markerTexture;
        markerTextStyle = new GUIStyle(GUI.skin.label) { font = russianFont, fontSize = 28,
            alignment = TextAnchor.MiddleCenter };
        markerTextStyle.normal.textColor = new Color(.08f, .08f, .10f);
        titleStyle = new GUIStyle(GUI.skin.label) { font = russianFont, fontSize = 38,
            alignment = TextAnchor.MiddleCenter, wordWrap = true };
        titleStyle.normal.textColor = new Color(.98f, .78f, .30f);
        pauseTitleStyle = new GUIStyle(titleStyle) { fontSize = 56 };
        dialogueTitleStyle = new GUIStyle(titleStyle) { alignment = TextAnchor.MiddleLeft };
        bodyStyle = new GUIStyle(GUI.skin.label) { font = russianFont, fontSize = 30,
            alignment = TextAnchor.MiddleCenter, wordWrap = true };
        bodyStyle.normal.textColor = Color.white;
        dialogueBodyStyle = new GUIStyle(bodyStyle) { alignment = TextAnchor.MiddleLeft };
        codeStyle = new GUIStyle(bodyStyle) { fontSize = 38 };
        codeStyle.normal.textColor = new Color(.55f, .96f, .87f);
        buttonStyle = new GUIStyle(GUI.skin.button) { font = russianFont, fontSize = 27,
            alignment = TextAnchor.MiddleCenter, wordWrap = true };
        buttonStyle.normal.background = buttonTexture;
        buttonStyle.hover.background = markerTexture;
        buttonStyle.active.background = markerTexture;
        buttonStyle.focused.background = buttonTexture;
        buttonStyle.normal.textColor = new Color(.08f, .08f, .11f);
        buttonStyle.hover.textColor = buttonStyle.normal.textColor;
        buttonStyle.active.textColor = buttonStyle.normal.textColor;
        buttonStyle.focused.textColor = buttonStyle.normal.textColor;
        textStyle = new GUIStyle(GUI.skin.textField) { font = russianFont, fontSize = 32,
            alignment = TextAnchor.MiddleCenter };
    }
}
