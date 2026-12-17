using UnityEngine;
using UnityEngine.SceneManagement;

// Botón de mando encima del pingüino: R1 al acercarse a una pared a la que se puede agarrar
// y X cuando ya está agarrado (o colgado de un borde), para saltar. Solo con mando. Se crea solo en cada nivel.
public class PlayerPadPrompts : MonoBehaviour
{
    [Tooltip("Distancia a la pared a la que aparece R1.")]
    [Min(0.05f)] public float wallDistance = 0.7f;
    [Tooltip("En el suelo, cuánto tiene que sobresalir la pared por encima de la cabeza (en alturas del pingüino).")]
    [Min(0f)] public float wallExtraHeight = 0.5f;
    [Tooltip("Alto del dibujo, en alturas del pingüino.")]
    [Min(0.05f)] public float iconHeight = 0.5f;
    [Tooltip("Separación entre la cabeza y el dibujo, en alturas del pingüino.")]
    public float gap = 0.15f;
    [Tooltip("Segundos que tarda en aparecer y en irse.")]
    [Min(0.01f)] public float fadeTime = 0.12f;

    private PlayerController player;
    private Collider2D body;
    private SpriteRenderer icon;
    private float shown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayerController p = FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (p == null) return;
        PlayerPadPrompts prompts = new GameObject("Botones de mando del jugador (auto)").AddComponent<PlayerPadPrompts>();
        prompts.player = p;
        prompts.body = p.GetComponent<Collider2D>();
        prompts.icon = prompts.gameObject.AddComponent<SpriteRenderer>();
        prompts.icon.sortingOrder = 100;   // por delante del escenario, como el aviso de apanhar
        prompts.icon.enabled = false;
    }

    private void LateUpdate()
    {
        if (player == null || body == null) { icon.enabled = false; return; }

        Sprite wanted = Wanted();
        // Al cambiar de R1 a X se cambia el dibujo en el momento; al irse, se apaga con el último
        if (wanted != null && icon.sprite != wanted) { icon.sprite = wanted; shown = Mathf.Min(shown, 0.5f); }
        shown = Mathf.MoveTowards(shown, wanted != null ? 1f : 0f, Time.deltaTime / fadeTime);
        icon.enabled = shown > 0f && icon.sprite != null;
        if (!icon.enabled) return;

        Bounds b = body.bounds;
        float height = b.size.y * iconHeight;
        icon.color = new Color(1f, 1f, 1f, shown);
        transform.localScale = Vector3.one * (height / icon.sprite.bounds.size.y * Mathf.Lerp(0.6f, 1f, shown));
        transform.position = new Vector3(b.center.x, b.max.y + b.size.y * gap + height * 0.5f, player.transform.position.z);
    }

    private Sprite Wanted()
    {
        if (!GameInput.UsingGamepad || Time.timeScale <= 0f || !player.isActiveAndEnabled || !body.enabled) return null;
        if (LevelTransition.Busy || ScientistDialog.Busy || player.AutoSlideDirection != 0) return null;
        if (player.MovementLocked || player.IsAsleep || player.IsWeakened) return null;

        if (player.CurrentState == PlayerState.WallSlide || player.CurrentState == PlayerState.LedgeHang) return PadIcons.Get("X");
        if (player.CurrentState == PlayerState.LedgeClimb || player.CurrentState == PlayerState.WallJump) return null;
        return player.GrabAllowed && (WallAt(1) || WallAt(-1)) ? PadIcons.Get("R1") : null;
    }

    // Pared vertical a ese lado. En el suelo tiene que ser más alta que el pingüino (un escalón no cuenta)
    private bool WallAt(int side)
    {
        Bounds b = body.bounds;
        if (!HitsWall(b.center, side)) return false;
        return !player.IsGrounded || HitsWall(new Vector2(b.center.x, b.max.y + b.size.y * wallExtraHeight), side);
    }

    private bool HitsWall(Vector2 from, int side)
    {
        RaycastHit2D hit = Physics2D.Raycast(from, Vector2.right * side, body.bounds.extents.x + wallDistance, player.solidLayers);
        return hit && Mathf.Abs(hit.normal.x) > 0.7f;
    }
}
