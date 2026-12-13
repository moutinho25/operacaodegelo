using UnityEngine;

// Progresión automática (sección 6 del documento de diseño).
// Cada aliado que cuenta (PenguinData.CountsAsAlly) sube la estamina física máxima, hace resbalar más despacio
// por las paredes y da más alcance al salto. Al perder aliados, todo baja de inmediato.
// Los valores base son los que tengan PhysicalStamina y PlayerController en el Inspector al empezar.
[RequireComponent(typeof(Backpack))]
[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(PhysicalStamina))]
public class AllyProgression : MonoBehaviour
{
    [Header("Por cada aliado en la mochila")]
    [Tooltip("Estamina física máxima extra por aliado.")]
    [Min(0f)] public float staminaPerAlly = 10f;
    [Tooltip("Cuánto baja la velocidad de deslizamiento en la pared por aliado (resbala menos).")]
    [Min(0f)] public float slideSpeedReductionPerAlly = 0.08f;
    [Tooltip("Aumento del salto por aliado (0.01 = +1 % de jumpForce y wallJumpForce).")]
    [Min(0f)] public float jumpBonusPerAlly = 0.01f;

    [Header("Límites")]
    [Tooltip("Número máximo de aliados que cuentan para la progresión (a partir de ahí no suman más). " +
             "14 = todos los de la mochila (7 especies × 2). Con este número la barra de resistencia se ve llena del todo.")]
    // (13/12) Antes se llamaba "maxAlliesCounted" (valía 10 en la escena). Con el nombre nuevo la escena toma el 14 sin tener que recargarla.
    [Min(0)] public int maxAllies = 14;
    [Tooltip("Velocidad mínima de deslizamiento, por muchos aliados que haya.")]
    [Min(0f)] public float minWallSlideSpeed = 0.5f;

    [Header("Estado actual (solo lectura)")]
    [SerializeField] private int countedAllies;

    // Estamina máxima con todos los aliados (maxAllies). La barra de resistencia se mide contra esto,
    // así al empezar no está llena y se va llenando con cada pingüino rescatado.
    public float MaxPossibleStamina => baseMaxStamina + staminaPerAlly * maxAllies;
    // Estamina máxima sin ningún aliado
    public float BaseMaxStamina => baseMaxStamina;
    public int CountedAllies => countedAllies;

    private Backpack backpack;
    private PlayerController player;
    private PhysicalStamina stamina;

    // Valores sin ningún aliado
    private float baseMaxStamina;
    private float baseWallSlideSpeed;
    private float baseJumpForce;
    private Vector2 baseWallJumpForce;

    private void Awake()
    {
        backpack = GetComponent<Backpack>();
        player = GetComponent<PlayerController>();
        stamina = GetComponent<PhysicalStamina>();

        baseMaxStamina = stamina.MaxStamina;
        baseWallSlideSpeed = player.wallSlideSpeed;
        baseJumpForce = player.jumpForce;
        baseWallJumpForce = player.wallJumpForce;
    }

    private void OnEnable()
    {
        backpack.OnChanged += Apply;
    }

    private void OnDisable()
    {
        backpack.OnChanged -= Apply;
    }

    private void Start()
    {
        Apply();
    }

    // Permite ajustar los valores en el Inspector durante el Play y ver el efecto al momento
    private void OnValidate()
    {
        if (Application.isPlaying && backpack != null)
            Apply();
    }

    // Recalcula todo a partir del número de aliados actual.
    // Los infiltrados cuentan al rescatarlos (si no, se delatarían), pero dejan
    // de contar cuando empiezan a contagiar (PenguinData.CountsAsAlly).
    public void Apply()
    {
        int allies = 0;
        foreach (PenguinData penguin in backpack.Penguins)
            if (penguin.CountsAsAlly) allies++;

        countedAllies = Mathf.Min(allies, maxAllies);

        stamina.MaxStamina = baseMaxStamina + staminaPerAlly * countedAllies;

        float slide = baseWallSlideSpeed - slideSpeedReductionPerAlly * countedAllies;
        player.wallSlideSpeed = Mathf.Max(Mathf.Min(minWallSlideSpeed, baseWallSlideSpeed), slide);

        float jumpMultiplier = 1f + jumpBonusPerAlly * countedAllies;
        player.jumpForce = baseJumpForce * jumpMultiplier;
        player.wallJumpForce = baseWallJumpForce * jumpMultiplier;
    }
}
