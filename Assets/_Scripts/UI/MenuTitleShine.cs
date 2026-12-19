using UnityEngine;
using UnityEngine.UI;

// Vida del título dibujado: flota despacio y cada pocos segundos le cruza un destello de hielo.
// El destello es una banda de luz recortada por las propias letras (Mask).
public class MenuTitleShine : MonoBehaviour
{
    [Tooltip("Píxeles que sube y baja el título.")]
    [Min(0f)] public float floatHeight = 7f;
    [Min(0.5f)] public float floatTime = 5f;
    [Tooltip("Segundos entre destellos y lo que tarda cada uno en cruzar.")]
    [Min(1f)] public float shineEvery = 6f;
    [Min(0.1f)] public float shineTime = 1.1f;
    [Range(0f, 1f)] public float shineOpacity = 0.55f;

    private RectTransform rect, band;
    private Texture2D gradient;

    private void Awake()
    {
        rect = (RectTransform)transform;
        gameObject.AddComponent<Mask>().showMaskGraphic = true;

        gradient = new Texture2D(32, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < 32; x++)
            gradient.SetPixel(x, 0, new Color(1f, 1f, 1f, Mathf.Sin(x / 31f * Mathf.PI)));
        gradient.Apply();

        RawImage img = PauseMenu.FullScreen<RawImage>("Destello", transform);
        img.texture = gradient;
        img.color = new Color(0.9f, 0.97f, 1f, shineOpacity);
        band = img.rectTransform;
        band.anchorMin = band.anchorMax = new Vector2(0.5f, 0.5f);
        band.localRotation = Quaternion.Euler(0f, 0f, -20f);
    }

    private void OnDestroy()
    {
        if (gradient != null) Destroy(gradient);
    }

    private void Update()
    {
        float time = Time.unscaledTime;
        rect.anchoredPosition = new Vector2(0f, Mathf.Sin(time / floatTime * Mathf.PI * 2f) * floatHeight);

        Vector2 size = rect.rect.size;
        band.sizeDelta = new Vector2(size.x * 0.14f, size.y * 2f);
        float k = Mathf.Repeat(time, shineEvery) / shineTime;   // más de 1 = esperando fuera
        band.anchoredPosition = new Vector2(Mathf.Lerp(-0.85f, 0.85f, k) * size.x, 0f);
    }
}
