using UnityEngine;
using UnityEngine.UI;

// Ambiente de los menús (pausa, menú principal y pantalla de inicio): neblina morada de los impostores que se
// arrastra por abajo, nieve, motas moradas que suben y, de vez en cuando, unos ojos que miran desde la niebla.
// Usa tiempo sin escalar (el juego está parado) y no recibe clics. Lo crean PauseMenu y StartScreen.
public class MenuAtmosphere : MonoBehaviour
{
    [Header("Neblina morada")]
    public Color fogBack = new Color(0.34f, 0.12f, 0.62f, 0.75f);
    public Color fogFront = new Color(0.60f, 0.28f, 0.92f, 0.5f);
    [Tooltip("Velocidad de la capa de atrás y de la de delante (pantallas por segundo).")]
    public Vector2 fogSpeed = new Vector2(0.012f, -0.022f);
    [Tooltip("Cuánto respira la neblina (0 = nada).")]
    [Range(0f, 0.5f)] public float fogBreath = 0.18f;
    [Tooltip("Segundos de cada respiración.")]
    [Min(0.5f)] public float fogBreathTime = 7f;

    [Header("Ojos en la niebla")]
    [Tooltip("Segundos mínimo y máximo entre una aparición y la siguiente.")]
    public Vector2 eyesEvery = new Vector2(5f, 11f);
    [Tooltip("Segundos que se quedan mirando.")]
    [Min(1f)] public float eyesStay = 3.5f;
    [Tooltip("Ancho mínimo y máximo de la pareja de ojos (referencia 1920×1080).")]
    public Vector2 eyesWidth = new Vector2(110f, 190f);
    [Range(0f, 1f)] public float eyesOpacity = 0.9f;

    private CanvasGroup group;
    private RawImage back, front;
    private RectTransform eyes;
    private CanvasGroup eyesGroup;
    private readonly RectTransform[] eye = new RectTransform[2];
    private float eyesClock = -3f;   // negativo = falta para salir; positivo = lleva ese tiempo a la vista

    public float Alpha { set => group.alpha = value; }

    // Se coloca detrás de lo que se cree después en el mismo padre
    public static MenuAtmosphere Create(Transform parent)
    {
        GameObject go = new GameObject("Ambiente del menú", typeof(RectTransform), typeof(CanvasGroup));
        RectTransform r = go.GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        MenuAtmosphere a = go.AddComponent<MenuAtmosphere>();
        a.Build();
        return a;
    }

    private void Build()
    {
        group = GetComponent<CanvasGroup>();
        group.blocksRaycasts = group.interactable = false;

        Texture2D fog = Resources.Load<Texture2D>("Menu/Neblina");
        if (fog != null) fog.wrapMode = TextureWrapMode.Repeat;   // se repite de lado a lado sin costura
        back = MakeFog("Neblina de atrás", fog, 0.85f);
        MakeEyes();
        front = MakeFog("Neblina de delante", fog, 0.6f);

        SnowOverlay motes = PauseMenu.FullScreen<SnowOverlay>("Motas moradas", transform);
        motes.color = new Color(0.80f, 0.50f, 1f);
        motes.flakes = 45;
        motes.opacity = 0.85f;
        motes.size = new Vector2(5f, 15f);
        motes.fallSpeed = new Vector2(-14f, -48f);   // negativo = suben
        motes.sway = 45f;
        motes.twinkle = 0.8f;

        PauseMenu.FullScreen<SnowOverlay>("Nieve", transform);
    }

    private RawImage MakeFog(string label, Texture2D tex, float height)
    {
        RawImage img = PauseMenu.FullScreen<RawImage>(label, transform);
        img.texture = tex;
        img.enabled = tex != null;
        img.rectTransform.anchorMax = new Vector2(1f, height);   // solo la parte de abajo de la pantalla
        return img;
    }

    private void MakeEyes()
    {
        Texture2D tex = Resources.Load<Texture2D>("Menu/Olhos");
        GameObject go = new GameObject("Ojos", typeof(RectTransform), typeof(CanvasGroup));
        eyes = go.GetComponent<RectTransform>();
        eyes.SetParent(transform, false);
        eyes.sizeDelta = new Vector2(256f, 112f);
        eyesGroup = go.GetComponent<CanvasGroup>();
        eyesGroup.alpha = 0f;
        if (tex == null) return;
        for (int i = 0; i < 2; i++)   // cada ojo es media imagen, para poder cerrarlo hacia su propio centro
        {
            RawImage img = PauseMenu.FullScreen<RawImage>("Ojo", eyes);
            img.texture = tex;
            img.uvRect = new Rect(i * 0.5f, 0f, 0.5f, 1f);
            RectTransform r = eye[i] = img.rectTransform;
            r.pivot = new Vector2(i == 0 ? 0.61f : 0.39f, 0.5f);   // la pupila
            r.anchorMin = new Vector2(i * 0.5f, 0f);
            r.anchorMax = new Vector2(i * 0.5f + 0.5f, 1f);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }

    // Al volver a abrir el menú, los ojos empiezan escondidos
    private void OnDisable()
    {
        eyesClock = -Random.Range(eyesEvery.x, eyesEvery.y) * 0.6f;
        if (eyesGroup != null) eyesGroup.alpha = 0f;
    }

    private void Update()
    {
        float breath = Mathf.Sin(Time.unscaledTime / fogBreathTime * Mathf.PI * 2f) * fogBreath;
        MoveFog(back, fogBack, fogSpeed.x, 1f + breath, 0f);
        MoveFog(front, fogFront, fogSpeed.y, 1f - breath, 0.37f);
        UpdateEyes(Time.unscaledDeltaTime);
    }

    private static void MoveFog(RawImage img, Color color, float speed, float strength, float offset)
    {
        color.a = Mathf.Clamp01(color.a * strength);
        img.color = color;
        img.uvRect = new Rect(Mathf.Repeat(Time.unscaledTime * speed + offset, 1f), 0f, 1f, 1f);
    }

    private void UpdateEyes(float dt)
    {
        if (eye[0] == null) return;
        bool hidden = eyesClock < 0f;
        eyesClock += dt;
        if (eyesClock < 0f) return;
        if (hidden) PlaceEyes();
        if (eyesClock >= eyesStay)
        {
            eyesGroup.alpha = 0f;
            eyesClock = -Random.Range(eyesEvery.x, eyesEvery.y);
            return;
        }
        eyesGroup.alpha = eyesOpacity * Mathf.Clamp01(Mathf.Min(eyesClock, eyesStay - eyesClock) / 0.7f);

        // Parpadeo a mitad de la aparición: los impostores cierran los ojos en horizontal
        float open = Mathf.Clamp01(Mathf.Abs(eyesClock - eyesStay * 0.5f) / 0.14f);
        eye[0].localScale = eye[1].localScale = new Vector3(Mathf.Lerp(0.05f, 1f, open), 1f, 1f);
    }

    // A un lado u otro de la pantalla, sin tapar el título ni los botones
    private void PlaceEyes()
    {
        Rect r = ((RectTransform)transform).rect;
        float side = Random.value < 0.5f ? -1f : 1f;
        eyes.anchoredPosition = new Vector2(side * Random.Range(0.25f, 0.4f) * r.width, Random.Range(-0.3f, 0.05f) * r.height);
        eyes.localScale = Vector3.one * (Random.Range(eyesWidth.x, eyesWidth.y) / 256f);
    }
}
