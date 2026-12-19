using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pantalla de profundidad entre niveles: "NÍVEL 1", los metros contando (0 → -350) y un carril de puntitos que baja.
// La usan PauseMenu (al empezar partida: 0 a -350) y LevelTransition (Nivel 1 al 2: -350 a -600).
// Mientras sale, el juego está parado. Pulsar un botón la acelera.
public class DepthScreen : MonoBehaviour
{
    [Min(0.05f)] public float fadeIn = 0.35f;
    [Tooltip("Segundos que tarda en contar los metros.")]
    [Min(0.1f)] public float countTime = 3f;
    [Tooltip("Segundos que se queda quieta al llegar.")]
    [Min(0f)] public float holdTime = 0.9f;
    [Min(0.05f)] public float fadeOut = 0.5f;
    [Tooltip("Cuántas veces más rápido va después de pulsar un botón.")]
    [Min(1f)] public float skipSpeed = 6f;

    public static bool Busy { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Busy = false;

    private static readonly Color Ice = new Color(0.85f, 0.95f, 1f);
    private static readonly Color Deep = new Color(0.80f, 0.55f, 1f);

    private CanvasGroup group;
    private TextMeshProUGUI meters;
    private DepthDots dots;
    private MenuAtmosphere fog;

    // covered: se llama con la pantalla ya tapada (cerrar el menú, cargar el nivel...)
    public static DepthScreen Play(PauseMenu menu, string title, float from, float to, Action covered)
    {
        Busy = true;
        GameObject go = new GameObject("Pantalla de profundidad (auto)", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        DontDestroyOnLoad(go);
        DepthScreen s = go.AddComponent<DepthScreen>();
        s.Build(menu, title, from, to);
        s.StartCoroutine(s.Run(from, to, covered));
        return s;
    }

    private void Build(PauseMenu menu, string title, float from, float to)
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1200;   // encima de los menús (1000) y del cambio de nivel (1100)
        PauseMenu.SetupScaler(GetComponent<CanvasScaler>());
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;

        Image back = PauseMenu.FullScreen<Image>("Fondo", transform);
        back.color = new Color(0.02f, 0.05f, 0.1f);
        back.raycastTarget = true;   // los botones del menú de debajo ya no se pueden pulsar
        fog = MenuAtmosphere.Create(transform);

        dots = new GameObject("Puntitos", typeof(RectTransform)).AddComponent<DepthDots>();
        dots.transform.SetParent(transform, false);
        dots.rectTransform.anchoredPosition = new Vector2(-330f, -40f);
        dots.rectTransform.sizeDelta = new Vector2(60f, 640f);

        MakeText(menu, title, 70f, new Vector2(170f, 190f), Ice);
        meters = MakeText(menu, "", 190f, new Vector2(170f, 0f), Ice);
        // Marcas de salida y llegada, a la izquierda del carril
        MakeText(menu, Label(from), 40f, new Vector2(-490f, 280f), new Color(Ice.r, Ice.g, Ice.b, 0.75f));
        MakeText(menu, Label(to), 40f, new Vector2(-490f, -360f), Deep);
        Show(from, 0f);
    }

    private TextMeshProUGUI MakeText(PauseMenu menu, string content, float size, Vector2 position, Color color)
    {
        TextMeshProUGUI t = menu.MakeText("Texto", transform, content, size);
        t.fontStyle = FontStyles.Bold;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.color = color;
        t.rectTransform.anchoredPosition = position;
        t.rectTransform.sizeDelta = new Vector2(900f, size * 1.4f);
        return t;
    }

    // Los metros se dan en positivo; hacia abajo se escriben con el menos delante
    private static string Label(float depth)
    {
        int m = Mathf.RoundToInt(depth);
        return m == 0 ? "0 m" : $"-{m} m";
    }

    private void Show(float depth, float progress)
    {
        meters.text = Label(depth);
        meters.color = Color.Lerp(Ice, Deep, depth / 600f);   // más hondo, más morado
        dots.Progress = progress;
        fog.Alpha = Mathf.Lerp(0.15f, 1f, depth / 600f);      // y más neblina
    }

    private IEnumerator Run(float from, float to, Action covered)
    {
        for (float t = 0f; t < fadeIn; t += Time.unscaledDeltaTime)
        {
            group.alpha = t / fadeIn;
            yield return null;
        }
        group.alpha = 1f;
        covered?.Invoke();
        yield return null;   // si se ha cargado un nivel, que haga su Awake/Start
        yield return null;
        Time.timeScale = 0f;

        float speed = 1f;
        for (float t = 0f; t < countTime; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f) * speed)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / countTime);
            Show(Mathf.Lerp(from, to, k), k);
            if (t > 0.3f && ScientistDialog.AcceptPressed()) speed = skipSpeed;
            yield return null;
        }
        Show(to, 1f);

        // Al llegar, el número da un pequeño golpe
        for (float t = 0f; t < holdTime; t += Time.unscaledDeltaTime * speed)
        {
            meters.transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Exp(-t * 9f));
            yield return null;
        }

        Time.timeScale = 1f;
        for (float t = 0f; t < fadeOut; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / fadeOut;
            yield return null;
        }
        Destroy(gameObject);
    }

    private void OnDestroy() => Busy = false;
}
