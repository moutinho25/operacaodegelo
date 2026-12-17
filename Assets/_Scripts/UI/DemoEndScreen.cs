using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Final de la demo: al bajar por el pozo de la última columna del Nivel 2, el pingüino se desliza solo como en el paso
// del Nivel 1 al 2 (LevelExit con endOfDemo) y sale "FIM DA DEMO". Después salen los créditos (CreditsRoll) y se vuelve al menú principal.
// La zona de salida se crea sola junto a la pieza N2_9; si hay en la escena un LevelExit con End Of Demo, se usa ese.
public class DemoEndScreen : MonoBehaviour
{
    private const string LastLevel = "Nivel2";
    private const string ColumnPiece = "N2_9";
    // Zona de salida en unidades locales de la pieza: el pozo, desde un poco por debajo de lo alto de la columna
    private static readonly Rect ExitZone = new Rect(4f, -3f, 6.8f, 21.5f);

    [Tooltip("Segundos que hay que esperar antes de poder salir.")]
    [Min(0f)] public float minimumTime = 1.5f;
    [Tooltip("Si no se pulsa nada, los créditos salen solos a los segundos que ponga aquí.")]
    [Min(1f)] public float autoCredits = 8f;
    [Min(0.05f)] public float fadeTime = 0.9f;

    public static bool Showing { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Showing = false;

    // ---------- Zona de salida ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= AddExit;
        SceneManager.sceneLoaded += AddExit;
    }

    private static void AddExit(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != LastLevel) return;
        foreach (LevelExit e in FindObjectsByType<LevelExit>(FindObjectsSortMode.None))
            if (e.endOfDemo) return;
        GameObject piece = GameObject.Find(ColumnPiece);
        if (piece == null) { Debug.LogWarning($"DemoEndScreen: no encuentro {ColumnPiece}; no se puede poner el final de la demo."); return; }

        GameObject go = new GameObject("Final de la demo (auto)");
        go.transform.SetPositionAndRotation(piece.transform.position, piece.transform.rotation);
        go.transform.localScale = piece.transform.lossyScale;
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.offset = ExitZone.center;
        box.size = ExitZone.size;
        LevelExit exit = go.AddComponent<LevelExit>();   // se pone solo como trigger
        exit.endOfDemo = true;
        exit.slideSide = -1;   // se desliza por la última columna, que queda a la izquierda del pozo
    }

    // ---------- Pantalla ----------

    private CanvasGroup all, hintGroup;
    private PauseMenu menu;

    // La llama LevelTransition con la pantalla en negro
    public static void Show()
    {
        if (Showing) return;
        PauseMenu menu = FindAnyObjectByType<PauseMenu>();
        if (menu == null) return;
        Showing = true;
        GameObject go = new GameObject("Fim da demo (auto)", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(go);
        DemoEndScreen s = go.AddComponent<DemoEndScreen>();
        s.Build(menu);
        s.StartCoroutine(s.Run());
    }

    private void Build(PauseMenu pauseMenu)
    {
        menu = pauseMenu;
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1200;
        PauseMenu.SetupScaler(GetComponent<CanvasScaler>());

        Image black = PauseMenu.FullScreen<Image>("Negro", transform);   // siempre opaco: tapa el juego
        black.color = Color.black;
        black.raycastTarget = true;

        all = new GameObject("Contenido", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<CanvasGroup>();
        RectTransform r = (RectTransform)all.transform;
        r.SetParent(transform, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        all.alpha = 0f;

        PauseMenu.FullScreen<Image>("Fondo", r).color = new Color(0.03f, 0.06f, 0.12f);
        MenuAtmosphere.Create(r);
        menu.MakeTitle(r, 285f, 380f);
        MakeText(menu, r, "FIM DA DEMO", 130f, -35f, new Color(0.85f, 0.95f, 1f));
        MakeText(menu, r, "Obrigado por jogares!", 64f, -160f, new Color(0.98f, 0.82f, 0.5f));

        TextMeshProUGUI hint = MakeText(menu, r, "Prima qualquer botão para continuar", 34f, -400f, new Color(0.85f, 0.95f, 1f));
        hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
        hintGroup.alpha = 0f;
    }

    private static TextMeshProUGUI MakeText(PauseMenu menu, Transform parent, string content, float size, float y, Color color)
    {
        TextMeshProUGUI t = menu.MakeText("Texto", parent, content, size);
        t.fontStyle = FontStyles.Bold;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.color = color;
        t.rectTransform.anchoredPosition = new Vector2(0f, y);
        t.rectTransform.sizeDelta = new Vector2(1700f, size * 1.4f);
        return t;
    }

    private IEnumerator Run()
    {
        Time.timeScale = 0f;
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            all.alpha = t / fadeTime;
            yield return null;
        }
        all.alpha = 1f;

        float clock = 0f;
        do
        {
            yield return null;
            clock += Time.unscaledDeltaTime;
            if (clock > minimumTime) hintGroup.alpha = 0.65f - 0.35f * Mathf.Cos((clock - minimumTime) * Mathf.PI);
        }
        while (clock < minimumTime || (clock < autoCredits && !StartScreen.AnyKeyPressed()));

        for (float t = 0f; t < fadeTime * 0.5f; t += Time.unscaledDeltaTime)
        {
            all.alpha = 1f - t / (fadeTime * 0.5f);
            yield return null;
        }
        all.alpha = 0f;
        all.gameObject.SetActive(false);

        yield return CreditsRoll.Create(menu, transform).Run();
        Time.timeScale = 1f;

        // El negro se queda hasta que el nivel guardado está cargado y el menú va a abrirse
        MainMenuStartup.ReturnToMenu(() =>
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        });
    }

    private void OnDestroy() => Showing = false;
}
