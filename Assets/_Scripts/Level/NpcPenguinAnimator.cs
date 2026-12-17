using UnityEngine;

// Dibujo de los pingüinos que esperan rescate (NPC): parado con un solo dibujo y, cada cierto tiempo
// (al azar entre waveIntervalMin y waveIntervalMax, distinto en cada pingüino), saluda una vez.
// Usa la especie de PenguinPickup. Los dibujos miran a la DERECHA; con facePlayer miran hacia el jugador.
// Lo monta el menú "Degelo → Montar sprites de los pingüinos NPC" (en el prefab Pinguim).
public class NpcPenguinAnimator : MonoBehaviour
{
    [System.Serializable]
    public class SpeciesFrames
    {
        public PenguinSpecies species;
        [Tooltip("Dibujos en orden: el 1 es parado y del 2 al último es saludar.")]
        public Sprite[] frames;
        [Tooltip("Alto respecto al protagonista (emperador = 1). Por defecto (orden de la tabla real, suavizado): Rei 0,90 · Papua 0,80 · Magalhães 0,76 · Macaroni 0,73 · Adélia 0,70 · Barbicha 0,67 · Saltador-da-rocha 0,64.")]
        [Min(0.05f)] public float heightVsPlayer = 0.4f;
    }

    [Tooltip("SpriteRenderer del hijo Visual (no se deforma con la Scale del pingüino).")]
    public SpriteRenderer spriteRenderer;
    public SpeciesFrames[] speciesFrames;

    [Header("Parado")]
    [Tooltip("Qué dibujo se usa parado (desde 1).")]
    [Min(1)] public int idleFrame = 1;

    [Header("Respirar")]
    [Tooltip("Dibujos por segundo al respirar (Resources/NpcRespirar/<Especie>_1..3, ida y vuelta). 0 = quieto del todo.")]
    [Min(0f)] public float breatheFps = 5f;
    private static readonly int[] BreatheOrder = { 0, 0, 1, 1, 2, 2, 2, 1, 1, 0 };
    private Sprite[] breatheFrames;
    private float breatheTimer;

    // Los dibujos van normalizados: el pingüino mide 500 px y los pies están en (200, 560) desde arriba a la izquierda
    private void LoadBreathing(PenguinSpecies species)
    {
        ResourceSprites.Release(breatheFrames);
        breatheFrames = ResourceSprites.Load("NpcRespirar/" + species, 500f, i => new Vector2(200f, 560f));
        breatheTimer = Random.Range(0f, 2f);   // cada pingüino respira a su ritmo
    }

    private void OnDestroy() => ResourceSprites.Release(breatheFrames);

    [Header("Saludar")]
    [Tooltip("Segundos mínimos entre un saludo y el siguiente.")]
    [Min(0f)] public float waveIntervalMin = 4f;
    [Tooltip("Segundos máximos entre un saludo y el siguiente.")]
    [Min(0f)] public float waveIntervalMax = 8f;
    [Tooltip("Fotogramas por segundo del saludo.")]
    [Min(0.1f)] public float waveFps = 10f;

    [Header("Tamaño")]
    [Tooltip("Multiplica el tamaño de todas las especies (1 = tamaño real respecto al protagonista). Cámbialo aquí, no en la Scale de Visual: esa se recalcula al empezar.")]
    [Min(0.05f)] public float visualSize = 1f;

    [Header("Hacia dónde mira")]
    [Tooltip("Mirar hacia el jugador (los dibujos miran a la derecha).")]
    public bool facePlayer = true;

    private Sprite[] frames;
    private float heightVsPlayer = 1f;
    private float playerHeight = 1f;   // alto del collider del protagonista (su dibujo mide lo mismo)
    private float waitTimer;
    private float waveTimer = -1f;   // < 0 = parado
    private Transform player;

    // Para PenguinPickup: saber si una especie tiene dibujos y cambiar a ella
    public bool HasFrames(PenguinSpecies s) => FramesFor(s) != null;
    public void SetSpecies(PenguinSpecies s)
    {
        SpeciesFrames c = FramesFor(s);
        if (c == null) return;
        frames = c.frames;
        heightVsPlayer = c.heightVsPlayer;
        LoadBreathing(s);
    }

    // Mientras lo meten en el saco: quieto, sin saludar (lo llama PenguinPickup)
    private bool held;
    public void SetHeld(bool value)
    {
        held = value;
        waveTimer = -1f;
        waitTimer = NextWait();
        ShowIdle();
    }

    private void Start()
    {
        PenguinPickup pickup = GetComponent<PenguinPickup>();
        PenguinSpecies species = pickup != null ? pickup.species : PenguinSpecies.Adelie;
        SpeciesFrames chosen = FramesFor(species);

        // Especie sin dibujos (p. ej. Imperador): si era al azar, se elige otra que sí tenga.
        // La especie del rescate cambia a la del dibujo, para que en la mochila salga el MISMO pingüino que se ve.
        if (chosen == null && speciesFrames != null && speciesFrames.Length > 0)
        {
            if (pickup != null && pickup.randomSpecies)
            {
                chosen = speciesFrames[Random.Range(0, speciesFrames.Length)];
            }
            else
            {
                Debug.LogWarning($"NpcPenguinAnimator: no hay dibujos para {species}; se usan los de {speciesFrames[0].species} (y se rescata como {speciesFrames[0].species}).", this);
                chosen = speciesFrames[0];
            }
            if (pickup != null) pickup.species = chosen.species;
        }
        if (chosen != null)
        {
            frames = chosen.frames;
            heightVsPlayer = chosen.heightVsPlayer;
            LoadBreathing(chosen.species);
        }

        PlayerController pc = FindAnyObjectByType<PlayerController>();
        if (pc != null)
        {
            player = pc.transform;
            BoxCollider2D box = pc.GetComponent<BoxCollider2D>();
            if (box != null) playerHeight = box.size.y * Mathf.Abs(pc.transform.lossyScale.y);
        }

        KeepVisualUnscaled();
        ShowIdle();
        waitTimer = NextWait();
    }

    private void OnEnable()
    {
        // Al volver a aparecer (perdido y recuperable), empieza parado
        waveTimer = -1f;
        waitTimer = NextWait();
        if (frames != null) ShowIdle();
    }

    private void Update()
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0) return;

        if (facePlayer && player != null)
            spriteRenderer.flipX = player.position.x < transform.position.x;

        if (held) return;

        if (waveTimer < 0f)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f && frames.Length > 1) waveTimer = 0f;
            else if (breatheFps > 0f && breatheFrames != null && breatheFrames.Length > 0)
            {
                breatheTimer += Time.deltaTime;
                int step = BreatheOrder[(int)(breatheTimer * breatheFps) % BreatheOrder.Length];
                spriteRenderer.sprite = breatheFrames[Mathf.Min(step, breatheFrames.Length - 1)];
            }
            return;
        }

        // Saludo: del 2 al último, una vez, y vuelve a parado
        waveTimer += Time.deltaTime;
        int index = 1 + (int)(waveTimer * waveFps);
        if (index < frames.Length)
        {
            if (frames[index] != null) spriteRenderer.sprite = frames[index];
        }
        else
        {
            waveTimer = -1f;
            waitTimer = NextWait();
            ShowIdle();
        }
    }

    private float NextWait() => Random.Range(Mathf.Min(waveIntervalMin, waveIntervalMax), Mathf.Max(waveIntervalMin, waveIntervalMax));

    private void ShowIdle()
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0) return;
        Sprite idle = frames[Mathf.Clamp(idleFrame - 1, 0, frames.Length - 1)];
        if (idle != null) spriteRenderer.sprite = idle;
    }

    private SpeciesFrames FramesFor(PenguinSpecies species)
    {
        if (speciesFrames == null) return null;
        foreach (SpeciesFrames s in speciesFrames)
            if (s != null && s.species == species && s.frames != null && s.frames.Length > 0) return s;
        return null;
    }

    // El dibujo parado mide 1 unidad (lo importa así el menú): se escala a heightVsPlayer × alto del protagonista.
    // El pingüino tiene Scale (0,6 × 0,8) del greybox: el hijo Visual la deshace para que el dibujo no se aplaste
    private void KeepVisualUnscaled()
    {
        if (spriteRenderer == null || spriteRenderer.transform == transform) return;
        Vector3 parent = transform.lossyScale;
        if (Mathf.Abs(parent.x) < 0.0001f || Mathf.Abs(parent.y) < 0.0001f) return;
        float size = visualSize * heightVsPlayer * playerHeight;
        spriteRenderer.transform.localScale = new Vector3(size / Mathf.Abs(parent.x), size / Mathf.Abs(parent.y), 1f);
    }
}
