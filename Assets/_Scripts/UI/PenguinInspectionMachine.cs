using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Análisis y purga (17/12). Al elegir un pingüino en la mochila:
//   1. CUERPO: la mochila se desenfoca y sale el pingüino en grande; se elige qué parte mirar (ratón, flechas o mando).
//   2. MÁQUINA: la pantalla enseña esa parte en primer plano (Resources/Analise). Con < y > se cambia de parte.
//   3. PURGA (botón rojo) o volver con la X. Al purgar, la sangre tapa la pantalla (morada = impostor, roja = inocente),
//      dice qué era y la máquina se cierra sola (PenguinInspectionBlood.cs).
// Se monta sola la primera vez y aprovecha el texto y el botón de purgar que ya había en la escena (Inspecao).
public partial class PenguinInspectionUI
{
    [System.Serializable]
    public class BodyPart
    {
        [Tooltip("Nombre visible (pt-PT).")] public string displayName;
        [Tooltip("Rasgo que se mira: decide si sale el dibujo normal o el raro, y si está desbloqueado.")]
        public PenguinTrait trait;
        [Tooltip("Nombre de los dibujos: Resources/Analise/<Especie>_<nombre>_1, _2...")] public string art;
        [TextArea] public string normalText;
        [TextArea] public string anomalyText;
        [Tooltip("Zona en el dibujo del pingüino (560×580, desde arriba a la izquierda): centro x, centro y, ancho, alto.")]
        public Vector4 zone;
        [Tooltip("El nombre sale a la izquierda del pingüino.")] public bool labelLeft;
    }

    [Header("Análisis por partes")]
    public BodyPart[] bodyParts =
    {
        new BodyPart { displayName = "Olhos", trait = PenguinTrait.Eyes, art = "Olhos", zone = new Vector4(318f, 118f, 180f, 80f),
            normalText = "As pálpebras fecham na vertical.", anomalyText = "As pálpebras fecham na horizontal." },
        new BodyPart { displayName = "Respiração", trait = PenguinTrait.Breathing, art = "Respirar", zone = new Vector4(248f, 345f, 220f, 260f),
            normalText = "O peito sobe e desce. Solta vapor.", anomalyText = "O peito não se mexe. Não solta vapor." },
        new BodyPart { displayName = "Garras", trait = PenguinTrait.Claws, art = "Garras", zone = new Vector4(240f, 534f, 260f, 64f),
            normalText = "Três garras por pata.", anomalyText = "Quatro garras por pata." },
        new BodyPart { displayName = "Braços", trait = PenguinTrait.Claws, art = "Bracos", labelLeft = true, zone = new Vector4(88f, 305f, 104f, 230f),
            normalText = "Barbatanas flexíveis.", anomalyText = "Braços compridos, com mãos e dedos." },
    };
    [Tooltip("Los pingüinos con penacho tienen los ojos más abajo: cuánto baja su zona de los ojos (Macaroni, Saltador-da-rocha).")]
    public Vector2 crestEyesOffset = new Vector2(42f, 66f);
    [Tooltip("Cuánto se desenfoca la mochila detrás (más pasos = más borroso).")]
    [Range(1, 6)] public int inspectBlurSteps = 3;
    [Tooltip("Color que oscurece la mochila desenfocada.")]
    public Color inspectBlurTint = new Color(0.5f, 0.56f, 0.66f, 1f);
    public Color inspectScreenColor = new Color(0.36f, 0.52f, 0.62f, 1f);
    public Color zoneColor = new Color(0.55f, 0.95f, 1f, 1f);
    [Tooltip("Segundos con los ojos abiertos entre parpadeos.")]
    [Min(0f)] public float blinkWait = 1.1f;
    [Tooltip("Segundos de cada dibujo del parpadeo.")]
    [Min(0.02f)] public float blinkFrameTime = 0.11f;
    [Tooltip("Dibujos por segundo de la respiración.")]
    [Min(0.1f)] public float inspectBreatheFps = 6f;
    [Min(0f)] public float breatheWait = 0.6f;
    public string bodyHintText = "Escolhe a parte do corpo a analisar";
    public string machineHintText = "Setas: outra parte     X: purgar     Esc: voltar";
    [Tooltip("Los mismos avisos, con los botones del mando.")]
    public string bodyPadHelp = "Analógico: escolher a parte     {X} analisar     {O} voltar";
    public string machinePadHelp = "Analógico: outra parte     {Q} purgar     {O} voltar";
    private TMP_Text bodyHint, machineHint;

    // Zonas de la máquina, en píxeles de 1920×1080 desde arriba a la izquierda: (centro x, centro y, ancho, alto)
    private static readonly Vector4 ViewArea = new Vector4(740f, 490f, 800f, 440f);
    private static readonly Vector4 TextBand = new Vector4(740f, 762f, 800f, 104f);
    private static readonly Vector4 TextArea = new Vector4(740f, 750f, 640f, 70f);
    private static readonly Vector4 ResultArea = new Vector4(740f, 540f, 600f, 380f);
    private static readonly Vector4 PurgeArea = new Vector4(1350f, 732f, 150f, 150f);
    private static readonly Vector4 CloseArea = new Vector4(1671f, 198f, 108f, 108f);
    private const float BodyScale = 1.75f;
    private static readonly int[] BlinkNormal = { 0, 3, 4, 4, 3 };    // dibujos v: sano
    private static readonly int[] BlinkAnomaly = { 0, 1, 2, 2, 1 };   // dibujos h: infiltrado

    private enum Stage { Closed, Body, Machine, Result }

    public Button CloseButton { get; private set; }
    // El análisis está en pantalla: la mochila de detrás no lee el mando ni las flechas
    public static bool Showing { get; private set; }

    private Stage stage;
    private int stageFrame, part;
    private float animStart, partStart;
    private Vector2 lastStick;
    private RectTransform overlay, machine, bodyView;
    private RawImage blurred;
    private RenderTexture blurredTexture;
    private Image bodyPenguin, closeUp, textBand;
    private Image[] zoneRings, zonePlates;
    private Button previousButton, nextButton;
    private Sprite ringSprite, plateSprite;
    private Sprite[] bodySprites, closeUpSprites;
    private readonly Sprite[] machineSprites = new Sprite[3];

    // ---------- Pasos ----------

    // El análisis llega con el primer diálogo del cientista, pero con todas las partes bloqueadas y sin poder purgar.
    // Los siguientes diálogos desbloquean las partes (y con la primera, la purga).
    // Antes del primer checkpoint, elegir un pingüino en la mochila solo lo marca.
    private bool CanPurge => InspectionTest.Active || (traitUnlocks != null && traitUnlocks.Unlocked.Count > 0);
    private bool CanAnalyse => CanPurge || ScientistDialog.Progress > 0;

    private void ShowStages(PenguinData penguin)
    {
        if (penguin != null && !CanAnalyse)
        {
            SetStage(Stage.Closed);
            SetVisible(false);
        }
        else if (penguin != null)
        {
            SetVisible(false);
            backpackUI.StartCoroutine(OpenBody(penguin));
        }
        else if (pendingMessage != null)
        {
            SetStage(Stage.Result);
            SetText(pendingMessage);
            StartBlood();
            pendingMessage = null;
        }
        else
        {
            SetStage(Stage.Closed);
            SetVisible(false);
        }
    }

    // Se fotografía la mochila (todavía sin nada encima), se desenfoca y se enseña el pingüino
    private IEnumerator OpenBody(PenguinData penguin)
    {
        yield return new WaitForEndOfFrame();
        if (current != penguin || !backpackUI.IsOpen || overlay == null) yield break;

        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        ReleaseBlurred();
        blurredTexture = ScreenBlur.Make(shot, inspectBlurSteps);
        Destroy(shot);
        blurred.texture = blurredTexture;
        blurred.color = inspectBlurTint;

        ResourceSprites.Release(bodySprites);
        bodySprites = ResourceSprites.Load("NpcRespirar/" + penguin.Species, 100f, i => Vector2.zero);
        Image inBackpack = backpackUI.ImageOf(penguin);
        bodyPenguin.sprite = bodySprites.Length > 0 ? bodySprites[0] : inBackpack != null ? inBackpack.sprite : null;

        Vector3 scale = Vector3.one * Mathf.Min(overlay.rect.width / 1920f, overlay.rect.height / 1080f);
        machine.localScale = bodyView.localScale = scale;

        float eyesDown = penguin.Species == PenguinSpecies.Macaroni ? crestEyesOffset.x
            : penguin.Species == PenguinSpecies.Rockhopper ? crestEyesOffset.y : 0f;
        for (int i = 0; i < bodyParts.Length; i++)
        {
            Vector4 zone = bodyParts[i].zone;
            if (bodyParts[i].trait == PenguinTrait.Eyes) zone.y += eyesDown;
            PlaceInMachine(zoneRings[i].rectTransform, FromPenguin(zone));
        }

        part = 0;
        lastStick = GameInput.PadDirection();
        SetStage(Stage.Body);
        SetVisible(true);
    }

    private void SetStage(Stage next)
    {
        stage = next;
        Showing = next != Stage.Closed;
        stageFrame = Time.frameCount;
        bodyView.gameObject.SetActive(next == Stage.Body);
        bool machineOn = next == Stage.Machine || next == Stage.Result;
        machine.gameObject.SetActive(machineOn);
        bool analysing = next == Stage.Machine;
        purgeButton.interactable = analysing && CanPurge;
        textBand.enabled = analysing;
        previousButton.gameObject.SetActive(analysing);
        nextButton.gameObject.SetActive(analysing);
        if (!analysing && next != Stage.Result) ClearCloseUp();   // al purgar se ve hasta que lo tapa la sangre
        if (next != Stage.Result) ClearBlood();
        PlaceInMachine(infoLabel.rectTransform, next == Stage.Result ? ResultArea : TextArea);
        infoLabel.fontSizeMax = next == Stage.Result ? 44f : 32f;
        infoLabel.fontStyle = next == Stage.Result ? FontStyles.Bold : FontStyles.Normal;   // se lee mejor sobre la sangre
        if (next == Stage.Closed) ReleaseBlurred();
    }

    private void OpenPart(int index)
    {
        if (current == null) return;
        part = (index + bodyParts.Length) % bodyParts.Length;
        if (stage != Stage.Machine) SetStage(Stage.Machine);
        ClearCloseUp();

        BodyPart p = bodyParts[part];
        bool unlocked = InspectionTest.Active || (traitUnlocks != null && traitUnlocks.IsUnlocked(p.trait));
        SetText($"<b>{p.displayName}</b>\n" + (!unlocked ? lockedText : current.HasAnomaly(p.trait) ? p.anomalyText : p.normalText));
        if (!unlocked) return;   // no se enseña el dibujo: sería una pista que aún no toca

        closeUpSprites = ResourceSprites.Load($"Analise/{current.Species}_{p.art}", 100f, i => Vector2.zero);
        if (closeUpSprites.Length == 0) return;
        animStart = partStart = Time.unscaledTime;
        closeUp.enabled = true;
        UpdateCloseUp();
        FitCloseUp(p.art);
    }

    // Los dibujos están cortados por algún lado: ese lado se pega al borde de la pantalla para que no se vea el corte
    private void FitCloseUp(string art)
    {
        Vector2 size = closeUp.sprite.rect.size;
        bool wide = art == "Olhos" || art == "Garras";   // llenan el ancho; los demás, el alto
        float scale = wide ? ViewArea.z / size.x : ViewArea.w / size.y;
        Vector2 edge = new Vector2(0.5f, art == "Garras" ? 1f : 0f);
        RectTransform r = closeUp.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = edge;
        r.sizeDelta = size * scale;
        r.anchoredPosition = Vector2.zero;
    }

    private void UpdateCloseUp()
    {
        if (closeUpSprites == null || closeUpSprites.Length == 0) return;
        BodyPart p = bodyParts[part];
        bool strange = current != null && current.HasAnomaly(p.trait);
        float t = Time.unscaledTime - animStart;
        int frame = 0;

        if (p.art == "Olhos")
        {
            int[] order = strange ? BlinkAnomaly : BlinkNormal;
            float cycle = blinkWait + (order.Length - 1) * blinkFrameTime;
            t %= cycle;
            frame = t < blinkWait ? 0 : order[Mathf.Min(order.Length - 1, 1 + (int)((t - blinkWait) / blinkFrameTime))];
        }
        else if (p.art == "Respirar")
        {
            int count = closeUpSprites.Length;
            if (!strange) frame = Mathf.Min(count, (int)(t % (count / inspectBreatheFps + breatheWait) * inspectBreatheFps)) % count;
        }
        else if (strange) frame = 1;

        closeUp.sprite = closeUpSprites[Mathf.Min(frame, closeUpSprites.Length - 1)];
        // Entrada: se acerca un poco, como una lupa
        closeUp.transform.localScale = Vector3.one * Mathf.Lerp(1.15f, 1f, Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - partStart) / 0.25f));
    }

    // X, Esc o B: de la máquina al cuerpo, y del cuerpo (o del resultado) a la mochila
    private void Back()
    {
        if (stage == Stage.Machine) SetStage(Stage.Body);
        else backpackUI.Deselect();
    }

    private void Update()
    {
        if (overlay == null || stage == Stage.Closed || !overlay.gameObject.activeInHierarchy) return;

        // Que Enter o Espacio no repitan el último botón pulsado con el ratón
        EventSystem es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject != null) es.SetSelectedGameObject(null);

        PadIcons.SetText(bodyHint, GameInput.UsingGamepad ? bodyPadHelp : bodyHintText);
        PadIcons.SetText(machineHint, GameInput.UsingGamepad ? machinePadHelp : machineHintText);

        if (stage == Stage.Body) UpdateZones();
        else if (stage == Stage.Machine) UpdateCloseUp();
        else if (stage == Stage.Result) UpdateBlood();

        if (Time.frameCount > stageFrame) ReadInput();
    }

    private void ReadInput()
    {
        Keyboard k = Keyboard.current;
        Gamepad g = Gamepad.current;

        Vector2 stick = GameInput.PadDirection();
        bool Pushed(float now, float before) => now > 0.5f && before <= 0.5f;
        bool right = Pushed(stick.x, lastStick.x) || (k != null && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame));
        bool left = Pushed(-stick.x, -lastStick.x) || (k != null && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame));
        bool up = Pushed(stick.y, lastStick.y) || (k != null && (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame));
        bool down = Pushed(-stick.y, -lastStick.y) || (k != null && (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame));
        lastStick = stick;

        bool accept = (g != null && g.buttonSouth.wasPressedThisFrame)
            || (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame));
        bool back = (g != null && g.buttonEast.wasPressedThisFrame)
            || (k != null && (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame));
        bool purge = (g != null && g.buttonWest.wasPressedThisFrame) || (k != null && k.xKey.wasPressedThisFrame);

        if (back) { Back(); return; }
        if (stage == Stage.Result) { if (accept) SkipBlood(); return; }
        if (stage == Stage.Machine)
        {
            if (g != null && g.rightShoulder.wasPressedThisFrame) right = true;
            if (g != null && g.leftShoulder.wasPressedThisFrame) left = true;
            if (purge) { if (CanPurge) Purge(); }
            else if (right || down) OpenPart(part + 1);
            else if (left || up) OpenPart(part - 1);
            return;
        }

        if (accept) OpenPart(part);
        else if (left || right) MoveTo(left);
        else if (down) part = (part + 1) % bodyParts.Length;
        else if (up) part = (part + bodyParts.Length - 1) % bodyParts.Length;
    }

    // Izquierda / derecha: salta a la parte más cercana en altura de ese lado del cuerpo
    private void MoveTo(bool toLeft)
    {
        int best = -1;
        for (int i = 0; i < bodyParts.Length; i++)
        {
            if (bodyParts[i].labelLeft != toLeft || i == part || bodyParts[part].labelLeft == toLeft) continue;
            if (best < 0 || Mathf.Abs(bodyParts[i].zone.y - bodyParts[part].zone.y) < Mathf.Abs(bodyParts[best].zone.y - bodyParts[part].zone.y)) best = i;
        }
        if (best >= 0) part = best;
    }

    private void UpdateZones()
    {
        float pulse = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 5f);
        for (int i = 0; i < zoneRings.Length; i++)
        {
            bool on = i == part;
            Color c = zoneColor;
            c.a = on ? pulse : 0.25f;
            zoneRings[i].color = c;
            zonePlates[i].color = on ? new Color(0.16f, 0.42f, 0.56f, 0.97f) : new Color(0.05f, 0.14f, 0.23f, 0.85f);
        }
    }

    // ---------- Montaje ----------

    private void BuildMachine()
    {
        if (machine != null || backpackUI == null || backpackUI.panel == null || infoLabel == null || purgeButton == null) return;
        string[] names = { "Normal", "Purga", "Cerrar" };
        for (int i = 0; i < 3; i++)
        {
            machineSprites[i] = LoadSprite("Mochila/Maquina_" + names[i], 0f);
            if (machineSprites[i] == null) return;   // sin dibujos: se queda el recuadro de siempre
        }
        ringSprite = LoadSprite("Analise/Zona", 30f);
        plateSprite = LoadSprite("Analise/Placa", 30f);

        Transform oldBox = infoLabel.transform.parent;   // el recuadro antiguo deja de verse; sus piezas pasan a la máquina

        blurred = PauseMenu.FullScreen<RawImage>("Analise e purga", backpackUI.panel.transform);
        blurred.raycastTarget = true;   // no se puede pulsar la mochila de detrás
        overlay = blurred.rectTransform;

        BuildBody();

        machine = NewCanvasArea("Maquina");
        Image screen = NewImage("Pantalla", machine);
        screen.color = inspectScreenColor;
        PlaceInMachine(screen.rectTransform, new Vector4(740f, 547f, 800f, 555f));

        RectTransform view = new GameObject("Vista", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        view.SetParent(machine, false);
        PlaceInMachine(view, ViewArea);
        closeUp = NewImage("Primer plano", view);
        closeUp.enabled = false;

        textBand = NewImage("Banda del texto", machine);
        textBand.color = new Color(0.03f, 0.085f, 0.13f, 0.95f);
        PlaceInMachine(textBand.rectTransform, TextBand);
        BuildBlood();   // detrás del dibujo de la máquina: solo mancha la pantalla

        Image art = NewImage("Dibujo", machine);
        art.sprite = machineSprites[0];
        PlaceInMachine(art.rectTransform, new Vector4(960f, 540f, 1920f, 1080f));

        infoLabel.transform.SetParent(machine, false);
        infoLabel.enableAutoSizing = true;
        infoLabel.fontSizeMin = 14f;
        infoLabel.alignment = TextAlignmentOptions.Center;
        infoLabel.color = Color.white;
        infoLabel.raycastTarget = false;
        if (observeButton != null) observeButton.gameObject.SetActive(false);   // ahora se observa parte por parte

        previousButton = MakeArrow("<", 405f, () => OpenPart(part - 1));
        nextButton = MakeArrow(">", 1075f, () => OpenPart(part + 1));
        machineHint = NewText("Ayuda", machine, machineHintText, 24f, new Vector4(560f, 1056f, 900f, 40f));

        // PURGA: el botón de siempre, invisible, encima del dibujado
        foreach (TMP_Text label in purgeButton.GetComponentsInChildren<TMP_Text>(true)) label.gameObject.SetActive(false);
        purgeButton.transform.SetParent(machine, false);
        PlaceInMachine((RectTransform)purgeButton.transform, PurgeArea);
        MakeHotspot(purgeButton, art, machineSprites[1]);

        Image closeImage = NewImage("Fechar", machine);
        closeImage.raycastTarget = true;
        PlaceInMachine(closeImage.rectTransform, CloseArea);
        CloseButton = closeImage.gameObject.AddComponent<Button>();
        MakeHotspot(CloseButton, art, machineSprites[2]);
        CloseButton.onClick.AddListener(Back);

        if (oldBox != null && oldBox != backpackUI.panel.transform) oldBox.gameObject.SetActive(false);
        hideRoot = overlay;   // ahora se enseña y se esconde todo esto
        SetStage(Stage.Closed);
    }

    // El pingüino en grande, con sus zonas y los nombres a los lados
    private void BuildBody()
    {
        bodyView = NewCanvasArea("Corpo");
        bodyPenguin = NewImage("Pinguim", bodyView);
        bodyPenguin.preserveAspect = true;
        PlaceInMachine(bodyPenguin.rectTransform, FromPenguin(new Vector4(280f, 290f, 560f, 580f)));

        zoneRings = new Image[bodyParts.Length];
        zonePlates = new Image[bodyParts.Length];
        for (int i = 0; i < bodyParts.Length; i++)
        {
            int index = i;
            BodyPart p = bodyParts[i];
            Vector4 area = FromPenguin(p.zone);
            Image ring = NewImage("Zona " + p.displayName, bodyView);
            ring.sprite = ringSprite;
            ring.type = Image.Type.Sliced;
            ring.raycastTarget = true;
            PlaceInMachine(ring.rectTransform, area);

            float labelX = p.labelLeft ? 390f : 1530f;
            float edge = area.x + (p.labelLeft ? -0.5f : 0.5f) * area.z;
            float plateEdge = labelX + (p.labelLeft ? 140f : -140f);
            Image line = NewImage("Línea", ring.transform);
            line.color = new Color(zoneColor.r, zoneColor.g, zoneColor.b, 0.5f);
            line.rectTransform.sizeDelta = new Vector2(Mathf.Abs(plateEdge - edge), 3f);
            line.rectTransform.anchoredPosition = new Vector2((plateEdge + edge) * 0.5f - area.x, 0f);

            Image plate = NewImage("Nombre", ring.transform);
            plate.sprite = plateSprite;
            plate.type = Image.Type.Sliced;
            plate.raycastTarget = true;
            plate.rectTransform.sizeDelta = new Vector2(280f, 78f);
            plate.rectTransform.anchoredPosition = new Vector2(labelX - area.x, 0f);
            TMP_Text name = NewText("Texto", plate.transform, p.displayName, 36f, new Vector4(960f, 540f, 270f, 70f));
            name.fontStyle = FontStyles.Bold;

            Button button = ring.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => OpenPart(index));
            ring.gameObject.AddComponent<PointerEnterRelay>().onEnter = () => part = index;

            zoneRings[i] = ring;
            zonePlates[i] = plate;
        }
        bodyHint = NewText("Ayuda", bodyView, bodyHintText, 32f, new Vector4(960f, 1035f, 1200f, 50f));
    }

    // De píxeles del dibujo del pingüino (560×580) a píxeles de la pantalla (1920×1080)
    private static Vector4 FromPenguin(Vector4 a) =>
        new Vector4(960f + (a.x - 228f) * BodyScale, 525f + (a.y - 310f) * BodyScale, a.z * BodyScale, a.w * BodyScale);

    private Button MakeArrow(string text, float x, UnityEngine.Events.UnityAction onClick)
    {
        Image plate = NewImage("Flecha " + text, machine);
        plate.sprite = plateSprite;
        plate.type = Image.Type.Sliced;
        plate.color = new Color(0.1f, 0.28f, 0.4f, 0.9f);
        plate.raycastTarget = true;
        PlaceInMachine(plate.rectTransform, new Vector4(x, 490f, 62f, 90f));
        NewText("Texto", plate.transform, text, 48f, new Vector4(960f, 540f, 62f, 90f));
        Button button = plate.gameObject.AddComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(onClick);
        return button;
    }

    // Zona invisible que, al pulsarla, cambia el dibujo de toda la máquina por el del botón hundido
    private static void MakeHotspot(Button button, Image art, Sprite pressed)
    {
        Image own = button.GetComponent<Image>();
        if (own != null)
        {
            own.sprite = null;
            own.color = Color.clear;
            own.canvasRenderer.SetColor(Color.white);
        }
        button.targetGraphic = art;
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState { pressedSprite = pressed };
        button.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    private RectTransform NewCanvasArea(string name)
    {
        RectTransform r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(overlay, false);
        r.sizeDelta = new Vector2(1920f, 1080f);
        return r;
    }

    private static Image NewImage(string name, Transform parent)
    {
        Image image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.raycastTarget = false;
        return image;
    }

    private TMP_Text NewText(string name, Transform parent, string content, float size, Vector4 area)
    {
        TextMeshProUGUI t = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(parent, false);
        t.font = infoLabel.font;
        t.text = content;
        t.fontSize = size;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        PlaceInMachine(t.rectTransform, area);
        return t;
    }

    // border > 0: los bordes no se estiran al cambiar el tamaño
    private static Sprite LoadSprite(string path, float border)
    {
        Texture2D tex = Resources.Load<Texture2D>(path);
        if (tex == null) return null;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
    }

    private static void PlaceInMachine(RectTransform rect, Vector4 area)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(area.z, area.w);
        rect.anchoredPosition = new Vector2(area.x - 960f, 540f - area.y);
        rect.localScale = Vector3.one;
    }

    private void ClearCloseUp()
    {
        closeUp.enabled = false;
        closeUp.sprite = null;
        if (closeUpSprites != null)
            foreach (Sprite s in closeUpSprites) if (s != null) Resources.UnloadAsset(s.texture);
        ResourceSprites.Release(closeUpSprites);
        closeUpSprites = null;
    }

    private void ReleaseBlurred()
    {
        if (blurredTexture == null) return;
        if (blurred != null) blurred.texture = null;
        blurredTexture.Release();
        Destroy(blurredTexture);
        blurredTexture = null;
    }

    private void OnDestroy()
    {
        ReleaseBlurred();
        ReleaseBlood();
        ResourceSprites.Release(machineSprites);
        ResourceSprites.Release(bodySprites);
        ResourceSprites.Release(closeUpSprites);
        if (ringSprite != null) Destroy(ringSprite);
        if (plateSprite != null) Destroy(plateSprite);
    }
}