using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Ventana de la mochila (sección 7 del documento de diseño).
// Se abre y se cierra con una tecla, pausa el juego y muestra a todos los pingüinos.
// Greybox: cada pingüino es un cuadrado del color de su especie; si la especie tiene sprite, se usa el sprite.
// Al pulsar un pingüino se selecciona (en el paso 5 abrirá la ventana de inspección).
public class BackpackUI : MonoBehaviour
{
    [Serializable]
    public class SpeciesVisual
    {
        public PenguinSpecies species;
        [Tooltip("Nombre visible de la especie (pt-PT).")]
        public string displayName;
        public Color color = Color.white;
        [Tooltip("Sprite opcional. Si está vacío, se usa un cuadrado del color indicado.")]
        public Sprite sprite;

        public SpeciesVisual(PenguinSpecies species, string displayName, Color color)
        {
            this.species = species;
            this.displayName = displayName;
            this.color = color;
        }
    }

    [Header("Referencias")]
    [Tooltip("Mochila del jugador.")]
    public Backpack backpack;
    [Tooltip("Panel de la mochila (se activa y desactiva). NO puede ser el objeto que lleva este script.")]
    public GameObject panel;
    [Tooltip("Contenedor donde se crean los pingüinos (con un Grid Layout Group).")]
    public RectTransform grid;
    [Tooltip("Texto con los datos del pingüino seleccionado (opcional).")]
    public TMP_Text detailsLabel;
    [Tooltip("Contador de pingüinos siempre visible en pantalla (opcional).")]
    public TMP_Text counterLabel;

    [Header("Textos (pt-PT)")]
    [Tooltip("{0} = número del pingüino.")]
    public string penguinNameFormat = "Pinguim #{0}";
    [Tooltip("{0} = número de pingüinos en la mochila.")]
    public string counterFormat = "Pinguins: {0}";
    public string emptyText = "A mochila está vazia.";
    public string selectHintText = "Seleciona um pinguim.";
    [Tooltip("{0} = nombre del pingüino, {1} = especie.")]
    public string detailsFormat = "{0}\nEspécie: {1}";

    [Header("Especies")]
    public List<SpeciesVisual> speciesVisuals = new List<SpeciesVisual>
    {
        new SpeciesVisual(PenguinSpecies.Adelie, "Adélia", new Color(0.85f, 0.85f, 0.85f)),
        new SpeciesVisual(PenguinSpecies.Chinstrap, "Barbicha", new Color(0.6f, 0.75f, 0.9f)),
        new SpeciesVisual(PenguinSpecies.Macaroni, "Macaroni", new Color(1f, 0.8f, 0.2f)),
        new SpeciesVisual(PenguinSpecies.Gentoo, "Papua", new Color(1f, 0.5f, 0.3f)),
        new SpeciesVisual(PenguinSpecies.Emperor, "Imperador", new Color(0.95f, 0.65f, 0.1f)),
    };

    [Header("Aspecto de cada pingüino")]
    public Color nameColor = Color.black;
    [Min(1f)] public float nameFontSize = 18f;
    [Tooltip("Color del borde del pingüino seleccionado.")]
    public Color selectedOutlineColor = Color.red;

    [Header("Textos de la ventana")]
    [Tooltip("Esconde el título ('Mochila') y el texto de detalles ('A mochila está vazia', 'Pinguim #1...'). Son los textos que cuelgan directamente del panel.")]
    public bool hideTitleAndDetails = true;

    [Header("Fondo desenfocado")]
    [Tooltip("Detrás de la mochila se ve el juego desenfocado y oscurecido (se captura la pantalla al abrirla). Desmarcado = fondo del panel tal cual.")]
    public bool blurBackground = true;
    [Tooltip("Cuánto se desenfoca (cada paso reduce la imagen a la mitad: más pasos = más borroso).")]
    [Range(1, 7)] public int blurSteps = 5;
    [Tooltip("Color que oscurece el fondo (más oscuro = más negro; la transparencia no se usa).")]
    public Color blurTint = new Color(0.4f, 0.45f, 0.55f, 1f);

    public bool IsOpen { get; private set; }
    public PenguinData Selected => selected;

    // Aviso al seleccionar un pingüino (lo usa PenguinInspectionUI). null = ninguno seleccionado.
    public event Action<PenguinData> OnPenguinSelected;

    private InputAction toggleAction;
    private PenguinData selected;
    private readonly Dictionary<PenguinData, Outline> entries = new Dictionary<PenguinData, Outline>();
    private float timeScaleBeforeOpen = 1f;
    private RawImage blurImage;
    private RenderTexture blurTexture;
    private Coroutine openRoutine;

    private void Awake()
    {
        if (panel == gameObject)
            Debug.LogError("BackpackUI: 'Panel' no puede ser el mismo objeto que lleva el script (al ocultarlo dejaría de leer la tecla).", this);

        // Tecla para abrir y cerrar la mochila
        toggleAction = new InputAction("Mochila", InputActionType.Button);
        toggleAction.AddBinding("<Keyboard>/tab");
        toggleAction.AddBinding("<Keyboard>/i");
        toggleAction.AddBinding("<Gamepad>/buttonNorth");

        if (panel != null)
        {
            if (hideTitleAndDetails)
                foreach (Transform child in panel.transform)
                    if (child.GetComponent<TMP_Text>() != null) child.gameObject.SetActive(false);
            panel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        toggleAction.Enable();
        if (backpack != null) backpack.OnChanged += HandleBackpackChanged;
        UpdateCounter();
    }

    private void OnDisable()
    {
        toggleAction.Disable();
        if (backpack != null) backpack.OnChanged -= HandleBackpackChanged;
        if (IsOpen) Close();
    }

    private void OnDestroy()
    {
        toggleAction.Dispose();
        ReleaseBlurTexture();
    }

    private void Update()
    {
        if (toggleAction.WasPressedThisFrame())
        {
            if (IsOpen) Close();
            else Open();
        }
    }

    public void Open()
    {
        if (IsOpen || panel == null || backpack == null) return;

        IsOpen = true;
        timeScaleBeforeOpen = Time.timeScale;
        Time.timeScale = 0f;   // pausa el juego

        selected = null;
        if (blurBackground) openRoutine = StartCoroutine(OpenWithBlur());
        else ShowPanel();
    }

    private void ShowPanel()
    {
        panel.SetActive(true);
        Rebuild();
        OnPenguinSelected?.Invoke(null);
    }

    // Captura la pantalla (todavía sin la mochila) al final del fotograma, la desenfoca y la pone detrás
    private System.Collections.IEnumerator OpenWithBlur()
    {
        yield return new WaitForEndOfFrame();   // funciona aunque el juego esté en pausa
        openRoutine = null;
        if (!IsOpen) yield break;

        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        BuildBlur(shot);
        Destroy(shot);
        ShowPanel();
    }

    // Desenfoque sin shaders: se reduce la imagen a la mitad varias veces (con filtrado bilineal)
    // y se vuelve a ampliar un paso; al estirarla a pantalla completa queda borrosa.
    private void BuildBlur(Texture2D source)
    {
        EnsureBlurImage();
        ReleaseBlurTexture();

        int w = source.width, h = source.height;
        RenderTexture current = RenderTexture.GetTemporary(w, h, 0);
        current.filterMode = FilterMode.Bilinear;
        Graphics.Blit(source, current);

        for (int i = 0; i < blurSteps; i++)
        {
            w = Mathf.Max(1, w / 2);
            h = Mathf.Max(1, h / 2);
            RenderTexture next = RenderTexture.GetTemporary(w, h, 0);
            next.filterMode = FilterMode.Bilinear;
            Graphics.Blit(current, next);
            RenderTexture.ReleaseTemporary(current);
            current = next;
        }

        // Un paso hacia arriba suaviza los cuadros que deja la reducción
        blurTexture = new RenderTexture(w * 2, h * 2, 0) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        Graphics.Blit(current, blurTexture);
        RenderTexture.ReleaseTemporary(current);

        blurImage.texture = blurTexture;
        blurImage.color = new Color(blurTint.r, blurTint.g, blurTint.b, 1f);
    }

    // Crea (una vez) la imagen del fondo desenfocado: primer hijo del panel, a pantalla completa.
    // El fondo propio del panel se vuelve transparente para que no tape el desenfoque.
    private void EnsureBlurImage()
    {
        if (blurImage != null) return;

        Image panelImage = panel.GetComponent<Image>();
        if (panelImage != null) panelImage.color = Color.clear;   // sigue bloqueando clics, pero no se ve

        GameObject go = new GameObject("FondoDesenfocado", typeof(RectTransform), typeof(RawImage));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(panel.transform, false);
        rect.SetAsFirstSibling();   // detrás del dibujo de la mochila
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        blurImage = go.GetComponent<RawImage>();
        blurImage.raycastTarget = false;
    }

    private void ReleaseBlurTexture()
    {
        if (blurTexture == null) return;
        if (blurImage != null) blurImage.texture = null;
        blurTexture.Release();
        Destroy(blurTexture);
        blurTexture = null;
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        if (openRoutine != null)
        {
            StopCoroutine(openRoutine);
            openRoutine = null;
        }
        Time.timeScale = timeScaleBeforeOpen;
        panel.SetActive(false);
        ReleaseBlurTexture();
    }

    private void HandleBackpackChanged()
    {
        UpdateCounter();

        if (!IsOpen) return;

        bool selectedRemoved = selected != null && !Contains(selected);
        if (selectedRemoved) selected = null;
        Rebuild();
        if (selectedRemoved) OnPenguinSelected?.Invoke(null);
    }

    private bool Contains(PenguinData penguin)
    {
        foreach (PenguinData p in backpack.Penguins)
            if (p == penguin) return true;
        return false;
    }

    private void UpdateCounter()
    {
        if (counterLabel != null && backpack != null)
            counterLabel.text = string.Format(counterFormat, backpack.Count);
    }

    // Borra los pingüinos dibujados y los vuelve a crear desde los datos de la mochila
    private void Rebuild()
    {
        foreach (Outline outline in entries.Values)
            Destroy(outline.gameObject);
        entries.Clear();

        if (grid != null)
            foreach (PenguinData penguin in backpack.Penguins)
                CreateEntry(penguin);

        RefreshSelection();
    }

    // Crea por código un cuadrado (botón) con el nombre del pingüino encima
    private void CreateEntry(PenguinData penguin)
    {
        SpeciesVisual visual = GetVisual(penguin.Species);

        GameObject entry = new GameObject($"Pinguim_{penguin.Id}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        entry.transform.SetParent(grid, false);

        Image image = entry.GetComponent<Image>();
        if (visual != null && visual.sprite != null)
        {
            image.sprite = visual.sprite;
            image.preserveAspect = true;
            image.color = Color.white;
        }
        else
        {
            image.color = visual != null ? visual.color : Color.white;
        }

        entry.GetComponent<Button>().onClick.AddListener(() => Select(penguin));

        Outline outline = entry.GetComponent<Outline>();
        outline.effectColor = selectedOutlineColor;
        outline.effectDistance = new Vector2(4f, 4f);
        outline.enabled = false;

        GameObject nameObject = new GameObject("Nome", typeof(RectTransform), typeof(TextMeshProUGUI));
        nameObject.transform.SetParent(entry.transform, false);

        TextMeshProUGUI nameText = nameObject.GetComponent<TextMeshProUGUI>();
        nameText.text = string.Format(penguinNameFormat, penguin.Id);
        nameText.fontSize = nameFontSize;
        nameText.color = nameColor;
        nameText.alignment = TextAlignmentOptions.Center;
        nameText.raycastTarget = false;

        RectTransform nameRect = nameText.rectTransform;
        nameRect.anchorMin = Vector2.zero;
        nameRect.anchorMax = Vector2.one;
        nameRect.offsetMin = Vector2.zero;
        nameRect.offsetMax = Vector2.zero;

        entries.Add(penguin, outline);
    }

    private void Select(PenguinData penguin)
    {
        selected = penguin;
        RefreshSelection();
        OnPenguinSelected?.Invoke(penguin);
    }

    // Marca con un borde el pingüino seleccionado y escribe sus datos
    private void RefreshSelection()
    {
        foreach (KeyValuePair<PenguinData, Outline> pair in entries)
            pair.Value.enabled = pair.Key == selected;

        if (detailsLabel == null) return;

        if (backpack.Count == 0)
            detailsLabel.text = emptyText;
        else if (selected == null)
            detailsLabel.text = selectHintText;
        else
            detailsLabel.text = string.Format(detailsFormat, GetPenguinName(selected), GetSpeciesName(selected.Species));
    }

    public string GetPenguinName(PenguinData penguin)
    {
        return string.Format(penguinNameFormat, penguin.Id);
    }

    public string GetSpeciesName(PenguinSpecies species)
    {
        SpeciesVisual visual = GetVisual(species);
        return visual != null && !string.IsNullOrEmpty(visual.displayName) ? visual.displayName : species.ToString();
    }

    private SpeciesVisual GetVisual(PenguinSpecies species)
    {
        foreach (SpeciesVisual visual in speciesVisuals)
            if (visual.species == species) return visual;
        return null;
    }
}
