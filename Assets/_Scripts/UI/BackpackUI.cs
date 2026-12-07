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

    public bool IsOpen { get; private set; }
    public PenguinData Selected => selected;

    // Aviso al seleccionar un pingüino (lo usa PenguinInspectionUI). null = ninguno seleccionado.
    public event Action<PenguinData> OnPenguinSelected;

    private InputAction toggleAction;
    private PenguinData selected;
    private readonly Dictionary<PenguinData, Outline> entries = new Dictionary<PenguinData, Outline>();
    private float timeScaleBeforeOpen = 1f;

    private void Awake()
    {
        if (panel == gameObject)
            Debug.LogError("BackpackUI: 'Panel' no puede ser el mismo objeto que lleva el script (al ocultarlo dejaría de leer la tecla).", this);

        // Tecla para abrir y cerrar la mochila
        toggleAction = new InputAction("Mochila", InputActionType.Button);
        toggleAction.AddBinding("<Keyboard>/tab");
        toggleAction.AddBinding("<Keyboard>/i");
        toggleAction.AddBinding("<Gamepad>/buttonNorth");

        if (panel != null) panel.SetActive(false);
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
        panel.SetActive(true);
        Rebuild();
        OnPenguinSelected?.Invoke(null);
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        Time.timeScale = timeScaleBeforeOpen;
        panel.SetActive(false);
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
