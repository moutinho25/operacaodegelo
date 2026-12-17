using UnityEngine;
using UnityEngine.UI;

// Sangre al purgar (17/12): estalla dentro de la pantalla de la máquina hasta taparla, escurre, se lee qué era
// el pingüino y la máquina se cierra sola. Dibujos: Resources/Analise/Sangre_Impostor y Sangre_Inocente.
public partial class PenguinInspectionUI
{
    [Header("Sangre al purgar")]
    [Tooltip("Segundos que se queda la pantalla manchada (para leer el texto) antes de cerrarse sola.")]
    [Min(0.5f)] public float bloodSeconds = 3f;
    [Tooltip("Segundos que tarda cada mancha en estallar.")]
    [Min(0.02f)] public float bloodBurstTime = 0.16f;
    [Tooltip("Cuánto tiembla la máquina (píxeles).")]
    [Min(0f)] public float bloodShake = 16f;
    [Tooltip("Píxeles por segundo que escurre hacia abajo.")]
    [Min(0f)] public float bloodDrip = 9f;

    private const float BloodFadeTime = 0.3f;
    // Cada mancha: posición desde el centro de la pantalla, tamaño (1 = ella sola tapa casi todo), giro y retraso
    private static readonly Vector2[] BloodAt = { Vector2.zero, new Vector2(-230f, 130f), new Vector2(250f, -120f), new Vector2(235f, 150f), new Vector2(-250f, -140f) };
    private static readonly float[] BloodSize = { 1.15f, 0.7f, 0.75f, 0.65f, 0.7f };
    private static readonly float[] BloodTurn = { 0f, 140f, 205f, 75f, 300f };
    private static readonly float[] BloodDelay = { 0f, 0.07f, 0.12f, 0.18f, 0.23f };

    private bool purgedInfiltrator;
    private RectTransform bloodArea;
    private Image bloodFlash;
    private Image[] blood;
    private Sprite bloodInfiltrator, bloodInnocent;
    private float bloodStart, bloodEnd;

    private void BuildBlood()
    {
        bloodInfiltrator = LoadSprite("Analise/Sangre_Impostor", 0f);
        bloodInnocent = LoadSprite("Analise/Sangre_Inocente", 0f);

        bloodArea = new GameObject("Sangre", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        bloodArea.SetParent(machine, false);
        PlaceInMachine(bloodArea, new Vector4(740f, 547f, 800f, 555f));
        blood = new Image[BloodAt.Length];
        // La grande va la última: queda por encima de las pequeñas
        for (int i = blood.Length - 1; i >= 0; i--) blood[i] = NewImage("Mancha", bloodArea);
        bloodFlash = NewImage("Destello", bloodArea);
        bloodFlash.rectTransform.sizeDelta = new Vector2(800f, 555f);
        bloodArea.gameObject.SetActive(false);
    }

    private void StartBlood()
    {
        Sprite art = purgedInfiltrator ? bloodInfiltrator : bloodInnocent;
        bloodStart = Time.unscaledTime;
        bloodEnd = bloodStart + bloodSeconds;
        foreach (Image stain in blood)
        {
            stain.sprite = art;
            stain.enabled = art != null;
        }
        bloodArea.gameObject.SetActive(true);
        UpdateBlood();
    }

    private void UpdateBlood()
    {
        float now = Time.unscaledTime, t = now - bloodStart;
        for (int i = 0; i < blood.Length; i++)
        {
            float k = Mathf.Clamp01((t - BloodDelay[i]) / bloodBurstTime);
            // Se pasa un poco de tamaño y vuelve: parece un golpe contra el cristal
            float pop = k * (1f + 0.25f * Mathf.Sin(k * Mathf.PI));
            RectTransform r = blood[i].rectTransform;
            r.sizeDelta = new Vector2(1900f, 1070f) * BloodSize[i];
            r.localRotation = Quaternion.Euler(0f, 0f, BloodTurn[i]);
            r.localScale = Vector3.one * Mathf.Max(0.001f, pop);
            r.anchoredPosition = BloodAt[i] + Vector2.down * bloodDrip * Mathf.Max(0f, t - 0.5f);
        }
        bloodFlash.color = new Color(1f, 1f, 1f, 0.8f * Mathf.Clamp01(1f - t / 0.12f));

        // Con todo tapado ya se puede quitar el pingüino, y sale el texto
        if (t > 0.4f && closeUp.enabled) ClearCloseUp();
        infoLabel.alpha = Mathf.Clamp01((t - 0.45f) / 0.2f);
        machine.anchoredPosition = Random.insideUnitCircle * bloodShake * Mathf.Clamp01(1f - t / 0.45f);

        // Al final se desvanece y vuelve a la mochila
        CanvasGroup group = overlay.GetComponent<CanvasGroup>();
        if (group != null) group.alpha = Mathf.Clamp01((bloodEnd - now) / BloodFadeTime);
        if (now >= bloodEnd) backpackUI.Deselect();
    }

    // Enter / Espacio: no espera más (pero la explosión siempre se ve entera)
    private void SkipBlood()
    {
        if (Time.unscaledTime - bloodStart > 0.6f) bloodEnd = Mathf.Min(bloodEnd, Time.unscaledTime + BloodFadeTime);
    }

    private void ClearBlood()
    {
        if (bloodArea == null) return;
        bloodArea.gameObject.SetActive(false);
        machine.anchoredPosition = Vector2.zero;
        infoLabel.alpha = 1f;
    }

    private void ReleaseBlood()
    {
        if (bloodInfiltrator != null) Destroy(bloodInfiltrator);
        if (bloodInnocent != null) Destroy(bloodInnocent);
    }
}