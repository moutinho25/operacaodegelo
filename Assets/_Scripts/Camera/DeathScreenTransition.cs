using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Transición al morir (13/12, a petición del usuario), sea cual sea la causa:
// 1. La cámara se acerca al pingüino (zoom).
// 2. Una "aguja de reloj" negra da una vuelta en el sentido de las agujas y tapa la pantalla.
// 3. Con la pantalla negra, PlayerRespawn lo hace reaparecer en el checkpoint.
// 4. La aguja da otra vuelta (sigue en el mismo sentido) y destapa la pantalla con el jugador ya reaparecido.
// Va en la Main Camera (si no está, PlayerRespawn la añade sola). Crea su propio Canvas al empezar.
[RequireComponent(typeof(Camera))]
public class DeathScreenTransition : MonoBehaviour
{
    [Header("Zoom al morir")]
    [Tooltip("Segundos que tarda la cámara en acercarse al pingüino.")]
    [Min(0.01f)] public float zoomTime = 0.6f;
    [Tooltip("Tamaño de la vista al acercarse, comparado con el normal (0,55 = se ve un 45 % más cerca).")]
    [Range(0.2f, 1f)] public float zoomSize = 0.55f;
    [Tooltip("Altura del pingüino a la que apunta la cámara (unidades por encima de su posición).")]
    public float focusHeight = 0.4f;

    [Header("Reloj")]
    [Tooltip("Segundos de la vuelta que tapa la pantalla.")]
    [Min(0.05f)] public float closeTime = 0.8f;
    [Tooltip("Segundos con la pantalla negra (aquí reaparece).")]
    [Min(0f)] public float blackHold = 0.3f;
    [Tooltip("Segundos de la vuelta que destapa la pantalla.")]
    [Min(0.05f)] public float openTime = 0.8f;
    public Color color = Color.black;

    private CameraFollow follow;
    private Image clock;
    private Coroutine zoomRoutine;

    private void Awake()
    {
        follow = GetComponent<CameraFollow>();
        CreateOverlay();
    }

    // Canvas propio por encima del HUD: una imagen negra que se rellena en forma de reloj
    private void CreateOverlay()
    {
        var canvasObject = new GameObject("Transicion Muerte (auto)");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        var go = new GameObject("Reloj", typeof(RectTransform));
        go.transform.SetParent(canvasObject.transform, false);
        var rect = (RectTransform)go.transform;
        // Más grande que la pantalla para que las esquinas también se tapen con la aguja
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        float side = Mathf.Max(Screen.width, Screen.height) * 1.5f;
        rect.sizeDelta = new Vector2(side, side);

        var tex = new Texture2D(4, 4) { name = "Blanco Reloj" };
        var px = new Color32[16];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply();

        clock = go.AddComponent<Image>();
        clock.sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        clock.type = Image.Type.Filled;
        clock.fillMethod = Image.FillMethod.Radial360;
        clock.fillOrigin = (int)Image.Origin360.Top;   // empieza a las 12
        clock.raycastTarget = false;
        clock.color = color;
        clock.fillAmount = 0f;
        clock.enabled = false;
    }

    private void LateUpdate()
    {
        // Si cambia el tamaño de la ventana, la imagen sigue tapando toda la pantalla
        if (clock != null && clock.enabled)
        {
            float side = Mathf.Max(Screen.width, Screen.height) * 1.5f;
            clock.rectTransform.sizeDelta = new Vector2(side, side);
        }
    }

    // Empieza a acercarse al pingüino (en paralelo con la animación de muerte)
    public void BeginZoom(Transform target)
    {
        if (zoomRoutine != null) StopCoroutine(zoomRoutine);
        zoomRoutine = StartCoroutine(Zoom(target));
    }

    private IEnumerator Zoom(Transform target)
    {
        float t = 0f;
        while (true)   // se queda acercada hasta que la cámara se recoloque al reaparecer
        {
            t += Time.deltaTime;
            float amount = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / zoomTime));
            if (follow != null && target != null)
                follow.SetDeathZoom(amount, (Vector2)target.position + Vector2.up * focusHeight, follow.cameraSize * zoomSize);
            yield return null;
        }
    }

    // Una vuelta de la aguja hasta tapar la pantalla
    public IEnumerator Close()
    {
        clock.color = color;
        clock.fillClockwise = true;
        clock.fillAmount = 0f;
        clock.enabled = true;
        for (float t = 0f; t < closeTime; t += Time.deltaTime)
        {
            clock.fillAmount = Mathf.Clamp01(t / closeTime);
            yield return null;
        }
        clock.fillAmount = 1f;
        if (blackHold > 0f) yield return new WaitForSeconds(blackHold);
    }

    // Quita el zoom (la cámara ya está en el punto de reaparición)
    public void StopZoom()
    {
        if (zoomRoutine != null) StopCoroutine(zoomRoutine);
        zoomRoutine = null;
        if (follow != null) follow.ClearDeathZoom();
    }

    // Otra vuelta en el mismo sentido que destapa la pantalla
    // (relleno en sentido contrario que va menguando: la parte descubierta crece en el sentido de las agujas)
    public IEnumerator Open()
    {
        clock.fillClockwise = false;
        for (float t = 0f; t < openTime; t += Time.deltaTime)
        {
            clock.fillAmount = 1f - Mathf.Clamp01(t / openTime);
            yield return null;
        }
        clock.fillAmount = 0f;
        clock.enabled = false;
    }
}
