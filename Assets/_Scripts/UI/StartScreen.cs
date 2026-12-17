using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Pantalla de inicio, solo la primera vez: sobre el vídeo parado (IntroVideo), la escarcha de la pausa,
// el ambiente de los menús (MenuAtmosphere), el título y el cartel de pulsar un botón (Resources/Menu/Comecar).
// La crea MainMenuStartup; al pulsar algo se retira y empieza el vídeo.
public class StartScreen : MonoBehaviour
{
    public string message = "PRIMA QUALQUER TECLA PARA COMEÇAR";
    public float messageSize = 46f;
    [Tooltip("Altura del mensaje respecto al centro de la pantalla (referencia 1920×1080).")]
    public float messageY = -300f;
    [Tooltip("Segundos de cada parpadeo suave del mensaje.")]
    [Min(0.1f)] public float blinkTime = 2f;
    [Min(0.05f)] public float enterTime = 0.8f;
    [Min(0.05f)] public float exitTime = 0.5f;
    [Tooltip("Tamaño de la escarcha al entrar (se encoge a 1) y al irse (vuelve a crecer).")]
    [Min(1f)] public float iceScale = 1.8f;

    [Tooltip("Título dibujado: altura del centro y alto.")]
    public float titleY = 140f;
    public float titleHeight = 540f;
    [Tooltip("Ancho del cartel dibujado y cuánto crece al latir.")]
    public float messageWidth = 900f;
    [Range(0f, 0.2f)] public float messagePulse = 0.03f;

    private CanvasGroup all, messageGroup;
    private RawImage ice;

    public static StartScreen Create(PauseMenu menu)
    {
        GameObject go = new GameObject("Pantalla de inicio", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        DontDestroyOnLoad(go);
        StartScreen s = go.AddComponent<StartScreen>();
        s.Build(menu);
        return s;
    }

    private void Build(PauseMenu menu)
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 950;   // encima del vídeo parado (900)
        PauseMenu.SetupScaler(GetComponent<CanvasScaler>());
        all = GetComponent<CanvasGroup>();
        all.alpha = 0f;

        ice = PauseMenu.Covering("Escarcha", transform, Resources.Load<Texture2D>("Pausa/Escarcha"));
        if (ice.texture == null) ice.enabled = false;
        MenuAtmosphere.Create(transform);   // neblina, nieve y motas, por delante de la escarcha
        menu.MakeTitle(transform, titleY, titleHeight);

        GameObject go = new GameObject("Mensaje", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(transform, false);
        ((RectTransform)go.transform).anchoredPosition = new Vector2(0f, messageY);
        messageGroup = go.GetComponent<CanvasGroup>();
        Texture2D plate = Resources.Load<Texture2D>("Menu/Comecar");
        if (plate != null)
        {
            RawImage img = PauseMenu.FullScreen<RawImage>("Cartel", go.transform);
            img.texture = plate;
            ((RectTransform)go.transform).sizeDelta = new Vector2(messageWidth, messageWidth * plate.height / plate.width);
            return;
        }
        for (int i = 0; i < 2; i++)   // sin el dibujo: sombra oscura debajo y texto claro encima
        {
            TextMeshProUGUI t = menu.MakeText(i == 0 ? "Sombra" : "Texto", go.transform, message, messageSize);
            t.fontStyle = FontStyles.Bold;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.color = i == 0 ? menu.mainTitleOutline : menu.mainTitleColor;
            t.rectTransform.sizeDelta = new Vector2(1600f, 100f);
            t.rectTransform.anchoredPosition = i == 0 ? new Vector2(3f, -3f) : Vector2.zero;
        }
    }

    // Entra, espera a que se pulse cualquier cosa y se retira
    public IEnumerator Run()
    {
        float t = 0f;
        do
        {
            yield return null;
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / enterTime);
            all.alpha = k;
            ice.rectTransform.localScale = Vector3.one * Mathf.Lerp(iceScale, 1f, k);
            float beat = Mathf.Cos(t / blinkTime * Mathf.PI * 2f);
            messageGroup.alpha = 0.85f + 0.15f * beat;
            messageGroup.transform.localScale = Vector3.one * (1f + messagePulse * beat);
        }
        while (t < enterTime || !AnyKeyPressed());

        for (t = 0f; t < exitTime; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / exitTime);
            all.alpha = 1f - k;
            ice.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, iceScale, k);
            yield return null;
        }
        Destroy(gameObject);
    }

    public static bool AnyKeyPressed()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        Mouse m = Mouse.current;
        if (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame)) return true;
        Gamepad g = Gamepad.current;
        return g != null && (g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame
            || g.buttonWest.wasPressedThisFrame || g.buttonNorth.wasPressedThisFrame
            || g.startButton.wasPressedThisFrame || g.selectButton.wasPressedThisFrame);
    }
}
