using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Rendering;

/// <summary>Laboratory story and seven approachable Python repairs.</summary>
[DefaultExecutionOrder(1000)]
public sealed class Level4GameFlow : MonoBehaviour
{
    [SerializeField] private Transform environment;
    [SerializeField] private Transform player;
    [SerializeField] private Transform resident;
    [SerializeField] private Transform computer;
    [SerializeField] private Camera gameCamera;
    [SerializeField] private Font russianFont;
    [SerializeField] private Avatar playerAvatar;
    [SerializeField] private RuntimeAnimatorController playerAnimations;
    [SerializeField] private Sprite[] residentFaces;

    private enum Stage { Approach, Intro, Computer, Puzzle, FindResidentAgain, Celebration, Complete }
    private Stage stage;
    private int dialogueLine;
    private int puzzleIndex;
    private string answer = "";
    private string feedback = "";
    private bool paused;
    private float oldTimeScale = 1f;
    private bool focused = true;
    private GUIStyle titleStyle, pauseTitleStyle, dialogueTitleStyle, bodyStyle, dialogueBodyStyle, codeStyle, inputStyle, buttonStyle, panelStyle, markerStyle, markerTextStyle;
    private Texture2D panelTexture;
    private Texture2D markerTexture;
    private Texture2D buttonTexture;
    private LabPlayerMotor motor;
    private Animator residentAnimator;
    private readonly List<LabProp> riftProps = new List<LabProp>();
    private readonly Transform[] lostCommands = new Transform[7];
    private Material brokenMaterial;
    private Material repairedMaterial;

    private sealed class LabProp
    {
        public Transform Transform;
        public Renderer Renderer;
        public Vector3 Home;
        public Quaternion HomeRotation;
        public Vector3 Broken;
        public Quaternion BrokenRotation;
        public Vector3 PushOffset;
        public float Phase;
        public float Amount = 1f;
        public int Group;
        public bool Restored;
    }

    private static readonly string[] Intro = {
        "Ты добрался! В лаборатории пропали команды из программ, и приборы перестали понимать друг друга.",
        "В компьютере семь коротких задач: переменные, условия, циклы, списки и функции.",
        "Впиши только пропущенную часть кода. Если трудно — прочитай подсказку под ответом."
    };
    private static readonly string[] Thanks = {
        "Ура! Все семь команд снова в коде, а приборы заработали!",
        "Спасибо тебе! Лаборатория и все её предметы вернулись на свои места."
    };
    private static readonly string[] Questions = {
        "У батареи 4 деления. Сколько прибавить, чтобы стало 7?",
        "Нагреватель включится, только когда температура ниже нуля. Какой знак пропал?",
        "Робот должен зарядить ровно 4 датчика. Сколько повторений нужно?",
        "В списке три цвета. Какой индекс у синего, если счёт начинается с нуля?",
        "Пока заряд меньше трёх, прибавляй по одному. Какое число вставить?",
        "Функция должна вернуть удвоенное число. Какое слово пропало?",
        "Дверь откроется, когда она разблокирована И тревога выключена. Какое слово нужно?"
    };
    private static readonly string[] Code = {
        "energy = 4\nenergy = energy + ____\nprint(energy)  # 7",
        "temperature = -2\nif temperature ____ 0:\n    heater.on()",
        "for sensor in range(____):\n    sensor_charge()",
        "colors = ['red', 'green', 'blue']\nprint(colors[____])  # blue",
        "battery = 0\nwhile battery < 3:\n    battery += ____",
        "def double(number):\n    ____ number * 2",
        "if unlocked ____ not alarm:\n    door.open()"
    };
    private static readonly string[] Answers = { "3", "<", "4", "2", "1", "return", "and" };
    private static readonly string[] Hints = {
        "Подсказка: 4 + ? = 7. Впиши только число.",
        "Подсказка: нужен знак «меньше». Минус два меньше нуля.",
        "Подсказка: range(N) повторит действие N раз: 0, 1, 2, ...",
        "Подсказка: первый цвет имеет индекс 0, второй 1.",
        "Подсказка: при каждом повторении заряд растёт на одно деление.",
        "Подсказка: английское слово «вернуть» отдаёт результат функции.",
        "Подсказка: английское слово «и» соединяет два обязательных условия."
    };

    private void Awake()
    {
        if (!environment || !player || !resident || !computer || !gameCamera || !russianFont)
        {
            Debug.LogError("Level4GameFlow: assign player, resident, computer, camera and font.", this);
            enabled = false;
            return;
        }
        foreach (PlayableDirector director in FindObjectsByType<PlayableDirector>())
            director.enabled = false;
        // The demo used many real-time area lights; URP cannot render them reliably.
        int spots = 0;
        foreach (Light light in FindObjectsByType<Light>())
        {
            if (light.type == LightType.Rectangle || light.type == LightType.Disc) light.enabled = false;
            else if (light.type == LightType.Spot && ++spots > 4) light.enabled = false;
        }
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.48f, .55f, .64f);
        gameCamera.farClipPlane = 55f;
        gameCamera.nearClipPlane = .08f;
        CharacterController capsule = player.GetComponent<CharacterController>();
        if (!capsule) capsule = player.gameObject.AddComponent<CharacterController>();
        Animator animator = player.GetComponent<Animator>();
        if (!animator) animator = player.gameObject.AddComponent<Animator>();
        animator.avatar = playerAvatar;
        animator.runtimeAnimatorController = playerAnimations;
        animator.applyRootMotion = false;
        motor = player.GetComponent<LabPlayerMotor>();
        if (!motor) motor = player.gameObject.AddComponent<LabPlayerMotor>();
        motor.FollowCamera = gameCamera;
        motor.Rift = this;
        residentAnimator = resident.GetComponentInChildren<Animator>(true);
        if (residentAnimator)
        {
            residentAnimator.applyRootMotion = false;
            residentAnimator.Play("Running", 0, 0f);
        }
        PrepareRift();
        CreateLostCommands();
        stage = Stage.Approach;
        ApplyInput();
    }

    private void CreateLostCommands()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) return;
        brokenMaterial = new Material(shader);
        brokenMaterial.SetColor("_BaseColor", new Color(.39f, .83f, 1f));
        repairedMaterial = new Material(shader);
        repairedMaterial.SetColor("_BaseColor", new Color(.55f, 1f, .58f));
        for (int i = 0; i < lostCommands.Length; i++)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Пропавшая команда " + (i + 1);
            cube.transform.SetParent(transform, true);
            cube.transform.localScale = new Vector3(.24f, .24f, .24f);
            float angle = i * Mathf.PI * 2f / lostCommands.Length;
            cube.transform.position = computer.position + new Vector3(
                Mathf.Cos(angle) * 1.18f, 1.55f, Mathf.Sin(angle) * 1.18f);
            Collider collider = cube.GetComponent<Collider>();
            if (collider) collider.enabled = false;
            cube.GetComponent<Renderer>().sharedMaterial = brokenMaterial;
            lostCommands[i] = cube.transform;
        }
    }

    private void PrepareRift()
    {
        for (int childIndex = 0; childIndex < environment.childCount; childIndex++)
        {
            Transform item = environment.GetChild(childIndex);
            if (!item.gameObject.activeInHierarchy || !CanFloat(item.name) || item.GetComponent<Light>()) continue;
            Renderer renderer = item.GetComponentInChildren<Renderer>();
            if (!renderer) continue;
            int index = riftProps.Count;
            bool large = item.name.ToLowerInvariant().Contains("shelf") ||
                item.name.ToLowerInvariant().Contains("rack") ||
                item.name.ToLowerInvariant().Contains("table") ||
                item.name.ToLowerInvariant().Contains("showcase");
            float shift = large ? .42f : 1.1f;
            float lift = large ? .65f : 1.2f + .14f * (index % 5);
            var record = new LabProp {
                Transform = item,
                Renderer = renderer,
                Home = item.localPosition,
                HomeRotation = item.localRotation,
                Broken = item.localPosition + new Vector3(
                    Mathf.Sin(index * 2.41f) * shift, lift, Mathf.Cos(index * 1.77f) * shift),
                BrokenRotation = item.localRotation * Quaternion.Euler(
                    9f * Mathf.Sin(index), 18f * Mathf.Cos(index * .7f), 7f * Mathf.Sin(index * .5f)),
                Phase = index * .83f,
                Group = index % Answers.Length
            };
            Rigidbody body = item.GetComponent<Rigidbody>();
            if (body) body.isKinematic = true;
            riftProps.Add(record);
            item.localPosition = record.Broken;
            item.localRotation = record.BrokenRotation;
        }
        Physics.SyncTransforms();
    }

    private static bool CanFloat(string name)
    {
        string lower = name.ToLowerInvariant();
        return !lower.StartsWith("roof") && !lower.StartsWith("wall") &&
            !lower.StartsWith("floor") && !lower.StartsWith("pillar") &&
            !lower.StartsWith("glass_frame") && lower != "glass" &&
            !lower.StartsWith("glass (") && !lower.StartsWith("wood");
    }

    private void AnimateRift()
    {
        if (paused) return;
        for (int i = 0; i < riftProps.Count; i++)
        {
            LabProp prop = riftProps[i];
            if (!prop.Transform || prop.Restored) continue;
            float target = prop.Group < puzzleIndex ? 0f : 1f;
            prop.Amount = Mathf.MoveTowards(prop.Amount, target, Time.deltaTime / 1.2f);
            if (prop.Amount <= 0f)
            {
                prop.Transform.localPosition = prop.Home;
                prop.Transform.localRotation = prop.HomeRotation;
                prop.Restored = true;
                continue;
            }
            float bob = .09f * Mathf.Sin(Time.time * 1.45f + prop.Phase) * prop.Amount;
            prop.Transform.localPosition = Vector3.Lerp(prop.Home, prop.Broken + prop.PushOffset,
                prop.Amount) + Vector3.up * bob;
            prop.Transform.localRotation = Quaternion.Slerp(prop.HomeRotation, prop.BrokenRotation, prop.Amount);
        }
    }

    public bool TryPushNearby(Vector3 point, Vector3 direction)
    {
        LabProp nearest = null;
        float distance = 1.2f * 1.2f;
        foreach (LabProp prop in riftProps)
        {
            if (prop.Group < puzzleIndex || !prop.Renderer) continue;
            float current = prop.Renderer.bounds.SqrDistance(point);
            if (current >= distance) continue;
            nearest = prop;
            distance = current;
        }
        if (nearest == null) return false;
        direction.y = 0f;
        if (direction.sqrMagnitude < .001f) return false;
        nearest.PushOffset = Vector3.ClampMagnitude(nearest.PushOffset +
            direction.normalized * .28f, 2.2f);
        return true;
    }

    private void Update()
    {
        AnimateLostCommands();
        AnimateRift();
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            SetPause(!paused);
            return;
        }
        if (paused) return;
        if (stage == Stage.Approach)
        {
            Vector3 difference = player.position - resident.position;
            difference.y = 0f;
            if (difference.magnitude > 2.2f)
            {
                resident.position += difference.normalized * Mathf.Min(2.7f * Time.deltaTime,
                    difference.magnitude - 2.2f);
                resident.rotation = Quaternion.LookRotation(difference.normalized);
            }
            else
            {
                stage = Stage.Intro;
                if (residentAnimator) residentAnimator.Play("Idle", 0, 0f);
                ApplyInput();
            }
        }
        else if ((stage == Stage.Intro || stage == Stage.Celebration) &&
            (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
            NextDialogue();
        else if (stage == Stage.FindResidentAgain && FlatDistance(player.position, resident.position) < 2.8f)
        {
            stage = Stage.Celebration;
            dialogueLine = 0;
            ApplyInput();
        }
        else if (stage == Stage.Computer && keyboard.eKey.wasPressedThisFrame &&
            FlatDistance(player.position, computer.position) < 3f)
        {
            stage = Stage.Puzzle;
            feedback = Hints[puzzleIndex];
            ApplyInput();
        }
    }

    private void AnimateLostCommands()
    {
        for (int i = 0; i < lostCommands.Length; i++)
        {
            Transform item = lostCommands[i];
            if (!item) continue;
            float angle = i * Mathf.PI * 2f / lostCommands.Length;
            Vector3 target = computer.position + new Vector3(Mathf.Cos(angle) * 1.18f,
                i < puzzleIndex ? .95f : 1.55f + Mathf.Sin(Time.time * 2f + i) * .2f,
                Mathf.Sin(angle) * 1.18f);
            item.position = Vector3.Lerp(item.position, target, 1f - Mathf.Exp(-7f * Time.deltaTime));
            if (i >= puzzleIndex) item.Rotate(20f * Time.deltaTime, 38f * Time.deltaTime, 16f * Time.deltaTime);
        }
    }

    private void NextDialogue()
    {
        if (stage == Stage.Celebration)
        {
            if (++dialogueLine < Thanks.Length) return;
            stage = Stage.Complete;
        }
        else
        {
            if (++dialogueLine < Intro.Length) return;
            stage = Stage.Computer;
        }
        ApplyInput();
    }

    private void CheckAnswer()
    {
        if (stage != Stage.Puzzle || paused) return;
        if (!string.Equals(answer.Trim(), Answers[puzzleIndex], System.StringComparison.OrdinalIgnoreCase))
        {
            feedback = "Пока неверно. " + Hints[puzzleIndex];
            return;
        }
        puzzleIndex++;
        if (lostCommands[puzzleIndex - 1])
            lostCommands[puzzleIndex - 1].GetComponent<Renderer>().sharedMaterial = repairedMaterial;
        answer = "";
        if (puzzleIndex == Answers.Length)
        {
            stage = Stage.FindResidentAgain;
            ApplyInput();
        }
        else feedback = "Верно! " + Hints[puzzleIndex];
    }

    private void SetPause(bool value)
    {
        paused = value;
        if (value) { oldTimeScale = Time.timeScale; Time.timeScale = 0f; }
        else Time.timeScale = oldTimeScale;
        ApplyInput();
    }

    private void ApplyInput()
    {
        bool showCursor = paused || stage == Stage.Intro || stage == Stage.Celebration || stage == Stage.Puzzle;
        if (motor) motor.ControlsLocked = showCursor;
        Cursor.lockState = showCursor ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = showCursor;
    }

    private void LateUpdate() { if (focused) ApplyInput(); }

    private void OnApplicationFocus(bool focus)
    {
        focused = focus;
        if (focus) ApplyInput();
        else { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }

    private void OnDisable()
    {
        if (paused) Time.timeScale = oldTimeScale;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (panelTexture) Destroy(panelTexture);
        if (markerTexture) Destroy(markerTexture);
        if (buttonTexture) Destroy(buttonTexture);
        if (brokenMaterial) Destroy(brokenMaterial);
        if (repairedMaterial) Destroy(repairedMaterial);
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
        string objective = stage == Stage.Approach ? "К тебе бежит житель лаборатории" :
            stage == Stage.Intro || stage == Stage.Celebration ? "Выслушай жителя лаборатории" :
            stage == Stage.Computer ? "Подойди к компьютеру и нажми E" :
            stage == Stage.Puzzle ? "Восстанови программы: " + (puzzleIndex + 1) + "/7" :
            stage == Stage.FindResidentAgain ? "Лаборатория восстановлена! Вернись к жителю" :
            "Все семь программ работают! Лаборатория спасена.";
        GUI.Box(new Rect(390, 18, 1140, 75), GUIContent.none, panelStyle);
        GUI.Label(new Rect(420, 20, 1080, 68), objective, bodyStyle);
        if (stage == Stage.Approach || stage == Stage.Computer || stage == Stage.FindResidentAgain)
        {
            Transform target = stage == Stage.Computer ? computer : resident;
            Vector3 screen = gameCamera.WorldToScreenPoint(target.position + Vector3.up * 1.6f);
            float x = screen.z > 0 ? screen.x * 1920f / Screen.width : 960f;
            float y = screen.z > 0 ? (Screen.height - screen.y) * 1080f / Screen.height : 540f;
            x = Mathf.Clamp(x, 200, 1720);
            y = Mathf.Clamp(y, 145, 900);
            GUI.Box(new Rect(x - 180, y - 35, 360, 70), GUIContent.none, markerStyle);
            GUI.Label(new Rect(x - 170, y - 27, 340, 55),
                (stage == Stage.Computer ? "◆ КОМПЬЮТЕР · " : "◆ ЖИТЕЛЬ · ") +
                Mathf.CeilToInt(FlatDistance(player.position, target.position)) + " м", markerTextStyle);
        }
        if (stage == Stage.Intro || stage == Stage.Celebration)
        {
            string[] lines = stage == Stage.Intro ? Intro : Thanks;
            GUI.Box(new Rect(285, 770, 1350, 280), GUIContent.none, panelStyle);
            GUI.Box(new Rect(285, 770, 1350, 4), GUIContent.none, markerStyle);
            int face = stage == Stage.Celebration ? 2 : (dialogueLine == 0 ? 1 : 0);
            if (residentFaces != null && face < residentFaces.Length && residentFaces[face])
                GUI.DrawTexture(new Rect(295, 800, 220, 220), residentFaces[face].texture, ScaleMode.ScaleToFit, true);
            GUI.Label(new Rect(550, 790, 1000, 55), "ЖИТЕЛЬ ЛАБОРАТОРИИ", dialogueTitleStyle);
            GUI.Label(new Rect(550, 850, 1000, 100), lines[dialogueLine], dialogueBodyStyle);
            if (GUI.Button(new Rect(1360, 970, 230, 62),
                dialogueLine == lines.Length - 1 ? "ПОНЯТНО" : "ДАЛЕЕ", buttonStyle)) NextDialogue();
        }
        if (stage == Stage.Puzzle)
        {
            GUI.Box(new Rect(280, 130, 1360, 800), GUIContent.none, panelStyle);
            GUI.Label(new Rect(420, 160, 1080, 75), "ПРОГРАММА " + (puzzleIndex + 1) + " ИЗ 7", titleStyle);
            GUI.Label(new Rect(390, 245, 1140, 105), Questions[puzzleIndex], bodyStyle);
            GUI.Label(new Rect(440, 370, 1040, 210), Code[puzzleIndex], codeStyle);
            GUI.Label(new Rect(530, 585, 860, 54), "Впиши только пропущенную часть:", bodyStyle);
            GUI.SetNextControlName("labAnswer");
            answer = GUI.TextField(new Rect(680, 650, 560, 65), answer, 14, inputStyle);
            if (GUI.Button(new Rect(770, 740, 380, 72), "ПРОВЕРИТЬ", buttonStyle)) CheckAnswer();
            GUI.Label(new Rect(410, 825, 1100, 80), feedback, bodyStyle);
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
        bodyStyle = new GUIStyle(GUI.skin.label) { font = russianFont, fontSize = 29,
            alignment = TextAnchor.MiddleCenter, wordWrap = true };
        bodyStyle.normal.textColor = Color.white;
        dialogueBodyStyle = new GUIStyle(bodyStyle) { alignment = TextAnchor.MiddleLeft };
        codeStyle = new GUIStyle(bodyStyle) { fontSize = 36 };
        codeStyle.normal.textColor = new Color(.58f, .98f, .91f);
        inputStyle = new GUIStyle(GUI.skin.textField) { font = russianFont, fontSize = 32,
            alignment = TextAnchor.MiddleCenter };
        buttonStyle = new GUIStyle(GUI.skin.button) { font = russianFont, fontSize = 27,
            alignment = TextAnchor.MiddleCenter };
        buttonStyle.normal.background = buttonTexture;
        buttonStyle.hover.background = markerTexture;
        buttonStyle.active.background = markerTexture;
        buttonStyle.focused.background = buttonTexture;
        buttonStyle.normal.textColor = new Color(.08f, .08f, .11f);
        buttonStyle.hover.textColor = buttonStyle.normal.textColor;
        buttonStyle.active.textColor = buttonStyle.normal.textColor;
        buttonStyle.focused.textColor = buttonStyle.normal.textColor;
    }
}
