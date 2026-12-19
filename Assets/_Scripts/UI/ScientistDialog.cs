using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Diálogos del Cientista Maluco en los checkpoints (17/12).
// Van por ORDEN: el 1 sale al empezar la partida, en el sitio donde apareces; el primer checkpoint nuevo da el 2,
// el siguiente el 3, etc. (hay 4). Aparte, Cientista_Contagio.txt sale la primera vez que se contagia un pingüino.
// Textos: Resources/Dialogos/Cientista_1..4.txt, una intervención por línea (se pueden editar con el Bloc de notas).
//   1: enseña la mochila y el análisis, pero sin nada desbloqueado.   2: olhos.   3: respiração.   4: garras e braços.
// Mientras habla, el jugador no se mueve, el calor no baja y suena la música de la pausa (GameAudio mira Busy).
public class ScientistDialog : MonoBehaviour
{
    public const int Count = 4;
    private const string SpeakerName = "Cientista Maluco";
    private const string FirstLevel = "Nivel1";
    private const int MaxLetters = 215;          // por globo: lo más largo se reparte en varios
    private const float LettersPerSecond = 45f;

    // Cuántos diálogos se han dado ya (lo guardan SaveGame y la partida en marcha)
    public static int Progress { get; set; }
    // Ya explicó el contagio (también se guarda)
    public static bool ContagionExplained { get; set; }
    // Hablando (y un instante después, para que la misma tecla no abra la pausa ni haga saltar al jugador)
    public static bool Busy => talking || Time.frameCount <= closedFrame + 1;
    // Al pasar de globo (lo escucha el sonido)
    public static event Action OnAdvance;

    private static bool talking;
    private static int closedFrame = -10;

    private PlayerRespawn player;
    private PlayerController controller;
    private List<string> pages;
    private CanvasGroup group;
    private RectTransform scientistRect;
    private TextMeshProUGUI text, hint;
    private Sprite scientist, balloon;
    private bool usingPad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Progress = 0;
        ContagionExplained = false;
        talking = false;
        closedFrame = -10;
        OnAdvance = null;
    }

    // ---------- El primero: al aparecer por primera vez en el Nivel 1 ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != FirstLevel || Progress > 0) return;
        ScientistDialog waiter = new GameObject("Primer diálogo (auto)").AddComponent<ScientistDialog>();
        waiter.StartCoroutine(waiter.WaitForStart());
    }

    // Espera a que acaben el vídeo y el menú. Si se continúa una partida guardada, Progress ya no es 0 y no sale.
    private IEnumerator WaitForStart()
    {
        do yield return null;
        while (MainMenuStartup.Busy || PauseMenu.AnyOpen || IntroVideo.Current != null || LevelTransition.Busy || Time.timeScale == 0f);
        PlayerRespawn who = FindAnyObjectByType<PlayerRespawn>();
        if (Progress == 0 && who != null) TryStart(who);
        Destroy(gameObject);
    }

    // Lo llama Contagion con cada contagio: solo habla la primera vez de la partida
    public static void ExplainContagion(PlayerRespawn player)
    {
        if (ContagionExplained || player == null) return;
        TextAsset file = Resources.Load<TextAsset>("Dialogos/Cientista_Contagio");
        if (file == null) return;
        ContagionExplained = true;
        Begin(player, file.text);
    }

    // Lo llama Checkpoint la primera vez que se llega. Devuelve false si ya no quedan diálogos.
    public static bool TryStart(PlayerRespawn player)
    {
        // Empezando directamente en el Nivel 2 (pruebas), el diálogo 1 ya se da por visto
        int index = Mathf.Max(Progress, SceneManager.GetActiveScene().name == FirstLevel ? 0 : 1);
        if (index >= Count) return false;
        TextAsset file = Resources.Load<TextAsset>("Dialogos/Cientista_" + (index + 1));
        if (file == null) return false;

        Progress = index + 1;
        TraitUnlocks traits = player.GetComponent<TraitUnlocks>();
        if (traits != null)
            for (int i = 0; i < index && i < PenguinData.TraitCount; i++) traits.Unlock((PenguinTrait)i);

        Begin(player, file.text);
        return true;
    }

    // Un mensaje suelto del cientista (MessagePopup)
    public static void Say(string message)
    {
        PlayerRespawn player = FindAnyObjectByType<PlayerRespawn>();
        if (player != null) Begin(player, message);
    }

    private static void Begin(PlayerRespawn player, string content)
    {
        ScientistDialog d = new GameObject("Diálogo do Cientista (auto)").AddComponent<ScientistDialog>();
        d.player = player;
        d.controller = player.GetComponent<PlayerController>();
        d.pages = SplitPages(content);
        d.StartCoroutine(d.Run());
    }

    // Una página por línea; las largas se parten al final de una frase
    private static List<string> SplitPages(string content)
    {
        var pages = new List<string>();
        foreach (string raw in content.Split('\n'))
        {
            string line = raw.Trim();
            while (line.Length > MaxLetters)
            {
                int cut = -1;
                for (int i = 1; i < MaxLetters; i++)
                    if (line[i] == ' ' && ".!?;".IndexOf(line[i - 1]) >= 0) cut = i;
                if (cut < 0) cut = line.LastIndexOf(' ', MaxLetters);
                if (cut <= 0) break;
                pages.Add(line.Substring(0, cut).Trim());
                line = line.Substring(cut).Trim();
            }
            if (line.Length > 0) pages.Add(line);
        }
        return pages;
    }

    private IEnumerator Run()
    {
        // Espera a que el jugador pise el suelo y no haya otra cosa en pantalla
        float still = 0f;
        while (still < 0.35f)
        {
            yield return null;
            bool ready = !Busy && !MainMenuStartup.Busy && !LevelTransition.Busy && !PauseMenu.AnyOpen && IntroVideo.Current == null && Time.timeScale > 0f
                         && player != null && !player.IsDead && (controller == null || controller.IsGrounded);
            if (!ready) { still = 0f; continue; }
            if (controller != null) controller.LockMovement(0.1f);
            still += Time.deltaTime;
        }

        talking = true;
        Build();
        for (int i = 0; i < pages.Count; i++)
        {
            if (i > 0) OnAdvance?.Invoke();
            text.text = pages[i];
            text.maxVisibleCharacters = 0;
            float shown = 0f;
            bool next = false;
            while (!next)
            {
                yield return null;   // así la tecla que pasó la página anterior no cuenta otra vez
                if (Keep()) { Close(); yield break; }
                bool typing = shown < pages[i].Length;
                if (typing)
                {
                    // En los puntos y comas habla más despacio
                    char last = shown >= 1f ? pages[i][Mathf.Min((int)shown, pages[i].Length) - 1] : 'a';
                    float speed = ".!?…—".IndexOf(last) >= 0 ? 0.18f : ",;:".IndexOf(last) >= 0 ? 0.35f : 1f;
                    shown += LettersPerSecond * speed * Time.unscaledDeltaTime;
                    text.maxVisibleCharacters = (int)shown;
                }
                // El cientista se mueve un poco mientras habla
                float bounce = typing ? Mathf.Abs(Mathf.Sin(Time.unscaledTime * 11f)) : 0f;
                scientistRect.localScale = new Vector3(1f - 0.012f * bounce, 1f + 0.022f * bounce, 1f);
                hint.alpha = typing ? 0.45f : 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f);

                if (!AcceptPressed()) continue;
                if (typing)
                {
                    shown = pages[i].Length;
                    text.maxVisibleCharacters = int.MaxValue;
                }
                else next = true;
            }
        }
        Close();
    }

    // Cada fotograma mientras habla: jugador quieto (el calor y el contagio se paran solos al ver Busy). Devuelve true si hay que terminar ya.
    private bool Keep()
    {
        if (player == null || player.IsDead) return true;
        if (controller != null) controller.LockMovement(0.1f);
        group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime * 5f);

        Keyboard k = Keyboard.current;
        Gamepad g = Gamepad.current;
        ShowHint(GameInput.UsingGamepad);
        return (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame);
    }

    public static bool AcceptPressed()
    {
        Keyboard k = Keyboard.current;
        Gamepad g = Gamepad.current;
        Mouse m = Mouse.current;
        return (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame))
            || (g != null && g.buttonSouth.wasPressedThisFrame)
            || (m != null && m.leftButton.wasPressedThisFrame);
    }

    private void ShowHint(bool pad)
    {
        if (usingPad == pad && hint.text.Length > 0) return;
        usingPad = pad;
        PadIcons.SetText(hint, pad ? "{X} continuar     {O} saltar conversa" : "Espaço: continuar     Esc: saltar conversa");
    }

    private void Close()
    {
        if (controller != null) controller.LockMovement(0.15f);
        talking = false;
        closedFrame = Time.frameCount;
        Destroy(gameObject);
    }

    // ---------- Dibujo: cientista abajo a la izquierda y su globo (Resources/Cientista) ----------

    private void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;   // encima del HUD y debajo de la pausa
        PauseMenu.SetupScaler(gameObject.AddComponent<CanvasScaler>());
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        Image shade = PauseMenu.FullScreen<Image>("Sombra", transform);
        shade.color = new Color(0.02f, 0.06f, 0.1f, 0.35f);

        scientist = Load("Cientista/Cientista");
        balloon = Load("Cientista/Globo");
        scientistRect = Picture("Cientista", scientist, new Rect(40f, 30f, 358f, 550f));
        Picture("Globo", balloon, new Rect(285f, 10f, 800f, 530f));

        TextMeshProUGUI speaker = Text("Nome", 30f, new Rect(420f, 372f, 540f, 44f));
        speaker.text = SpeakerName;
        speaker.fontStyle = FontStyles.Bold;
        speaker.color = new Color(0.78f, 0.36f, 0.08f);

        text = Text("Texto", 32f, new Rect(405f, 152f, 560f, 218f));
        text.enableAutoSizing = true;
        text.fontSizeMin = 20f;
        text.fontSizeMax = 32f;

        hint = Text("Ayuda", 20f, new Rect(405f, 112f, 560f, 32f));
        hint.text = "";
        ShowHint(GameInput.UsingGamepad);
    }

    private static Sprite Load(string path)
    {
        Texture2D tex = Resources.Load<Texture2D>(path);
        return tex == null ? null : Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.zero, 100f, 0, SpriteMeshType.FullRect);
    }

    private RectTransform Picture(string name, Sprite sprite, Rect area)
    {
        Image image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return Corner(image.rectTransform, area);
    }

    private TextMeshProUGUI Text(string name, float size, Rect area)
    {
        TextMeshProUGUI t = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.color = new Color(0.1f, 0.2f, 0.3f);
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        Corner(t.rectTransform, area);
        return t;
    }

    // Posición y tamaño desde la esquina de abajo a la izquierda (referencia 1920×1080)
    private RectTransform Corner(RectTransform r, Rect area)
    {
        r.SetParent(transform, false);
        r.anchorMin = r.anchorMax = r.pivot = Vector2.zero;
        r.anchoredPosition = area.position;
        r.sizeDelta = area.size;
        return r;
    }

    private void OnDestroy()
    {
        if (group != null) talking = false;   // por si se cambia de escena a mitad
        if (scientist != null) Destroy(scientist);
        if (balloon != null) Destroy(balloon);
    }
}