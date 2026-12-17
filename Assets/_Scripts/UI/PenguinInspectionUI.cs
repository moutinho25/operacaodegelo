using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ventana de inspección de la mochila (secciones 7 y 8 del documento de diseño).
// Al seleccionar un pingüino en BackpackUI se activan dos botones:
//   - "Observar detalhes": describe sus rasgos (los no desbloqueados salen como bloqueados).
//     Con los dibujos de la máquina se sustituye por el análisis parte por parte (PenguinInspectionMachine.cs).
//   - "Purgar com picador de gelo": lo expulsa de la mochila (Backpack.Purge).
// Greybox: los rasgos se describen con texto. Más adelante se pueden añadir sprites o animaciones
// leyendo los mismos datos (PenguinData.HasAnomaly) sin tocar la lógica.
public partial class PenguinInspectionUI : MonoBehaviour
{
    [Serializable]
    public class TraitText
    {
        public PenguinTrait trait;
        [Tooltip("Nombre visible del rasgo (pt-PT).")]
        public string displayName;
        [TextArea] public string normalText;
        [TextArea] public string anomalyText;

        public TraitText(PenguinTrait trait, string displayName, string normalText, string anomalyText)
        {
            this.trait = trait;
            this.displayName = displayName;
            this.normalText = normalText;
            this.anomalyText = anomalyText;
        }
    }

    [Header("Referencias")]
    public BackpackUI backpackUI;
    [Tooltip("Mochila del jugador.")]
    public Backpack backpack;
    [Tooltip("Rasgos desbloqueados (en el Jugador).")]
    public TraitUnlocks traitUnlocks;
    [Tooltip("Texto donde se escriben los rasgos y el resultado de la purga.")]
    public TMP_Text infoLabel;
    public Button observeButton;
    public Button purgeButton;

    [Header("Mostrar solo con un pingüino seleccionado")]
    [Tooltip("El recuadro de inspección (texto y botones) solo se ve con un pingüino seleccionado (o para enseñar el resultado de una purga).")]
    public bool hideWhenNothingSelected = true;
    [Tooltip("Objeto que se esconde. Vacío = el padre del texto de información (Inspecao).")]
    public RectTransform hideRoot;

    [Header("Textos (pt-PT)")]
    public string noSelectionText = "Seleciona um pinguim para o inspecionar.";
    public string observeHintText = "Carrega em \"Observar detalhes\" para o examinar.";
    [Tooltip("{0} = nombre del rasgo, {1} = descripción.")]
    public string traitLineFormat = "{0}: {1}";
    public string lockedText = "??? (bloqueado)";
    [TextArea] public string purgedInfiltratorText = "Era um infiltrado! A criatura revela-se e desfaz-se em gosma.";
    [TextArea] public string purgedHealthyText = "Era um pinguim saudável... Perdeste um aliado. O infiltrado continua escondido.";

    [Header("Rasgos")]
    public List<TraitText> traitTexts = new List<TraitText>
    {
        new TraitText(PenguinTrait.Eyes, "Olhos",
            "Negros e redondos. Pisca na vertical.",
            "Pisca na horizontal. Pupila dilatada, sem reflexo."),
        new TraitText(PenguinTrait.Breathing, "Respiração",
            "O peito sobe e desce. Solta vapor.",
            "O peito não se mexe. Não solta vapor."),
        new TraitText(PenguinTrait.Claws, "Garras",
            "Três garras por pata. Barbatanas flexíveis.",
            "Quatro garras assimétricas. Cotovelo virado ao contrário."),
    };

    private PenguinData current;
    // Resultado de la purga, que se muestra cuando la mochila deselecciona al pingüino purgado
    private string pendingMessage;

    private void OnEnable()
    {
        if (backpackUI != null) backpackUI.OnPenguinSelected += Show;
        if (observeButton != null) observeButton.onClick.AddListener(Observe);
        if (purgeButton != null) purgeButton.onClick.AddListener(Purge);
        Show(null);
    }

    private void OnDisable()
    {
        Showing = false;
        if (backpackUI != null) backpackUI.OnPenguinSelected -= Show;
        if (observeButton != null) observeButton.onClick.RemoveListener(Observe);
        if (purgeButton != null) purgeButton.onClick.RemoveListener(Purge);
    }

    private void Show(PenguinData penguin)
    {
        current = penguin;
        if (penguin != null) BuildMachine();
        if (machine != null) { ShowStages(penguin); return; }   // análisis por partes (PenguinInspectionMachine.cs)

        bool hasPenguin = penguin != null;
        if (observeButton != null) observeButton.interactable = hasPenguin;
        if (purgeButton != null) purgeButton.interactable = hasPenguin;

        bool visible = hasPenguin || pendingMessage != null;

        if (hasPenguin)
        {
            SetText(observeHintText);
        }
        else
        {
            SetText(pendingMessage ?? noSelectionText);
            pendingMessage = null;
        }

        SetVisible(!hideWhenNothingSelected || visible);
    }

    // Se esconde con un CanvasGroup (no desactivando el objeto: este script podría estar en él y dejaría de escuchar)
    private void SetVisible(bool visible)
    {
        Transform root = hideRoot != null ? hideRoot : (infoLabel != null ? infoLabel.transform.parent : null);
        if (root == null) return;
        if (backpackUI != null && backpackUI.panel != null && root == backpackUI.panel.transform) return;   // nunca esconder la mochila entera

        CanvasGroup group = root.GetComponent<CanvasGroup>();
        if (group == null) group = root.gameObject.AddComponent<CanvasGroup>();
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    // "Observar detalhes": una línea por rasgo
    public void Observe()
    {
        if (current == null) return;

        StringBuilder text = new StringBuilder();
        foreach (PenguinTrait trait in Enum.GetValues(typeof(PenguinTrait)))
        {
            TraitText info = GetTraitText(trait);
            string name = info != null ? info.displayName : trait.ToString();

            string description;
            if (traitUnlocks == null || !traitUnlocks.IsUnlocked(trait))
                description = lockedText;
            else if (info == null)
                description = "";
            else
                description = current.HasAnomaly(trait) ? info.anomalyText : info.normalText;

            text.AppendLine(string.Format(traitLineFormat, name, description));
        }

        SetText(text.ToString().TrimEnd());
    }

    // "Purgar com picador de gelo"
    public void Purge()
    {
        if (current == null || backpack == null) return;

        // El mensaje se prepara antes: al purgar, la mochila deselecciona al pingüino y llama a Show(null)
        pendingMessage = current.IsInfiltrator ? purgedInfiltratorText : purgedHealthyText;
        purgedInfiltrator = current.IsInfiltrator;   // color de la sangre
        backpack.Purge(current);
    }

    private void SetText(string text)
    {
        if (infoLabel != null) infoLabel.text = text;
    }

    private TraitText GetTraitText(PenguinTrait trait)
    {
        foreach (TraitText info in traitTexts)
            if (info.trait == trait) return info;
        return null;
    }
}
