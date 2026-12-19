using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Carteles del tutorial (17/12): enseñan los controles de lo último que se ha usado, teclado o mando.
// Se crea solo si la escena tiene carteles: dibujos _Sprites/Tutorial/1..4 (teclado); los de mando son Resources/Carteles/Comando_1..4.
public class ControlSigns : MonoBehaviour
{
    private class Sign { public SpriteRenderer renderer; public Sprite keyboard, gamepad; }

    private readonly List<Sign> signs = new List<Sign>();
    private bool usingGamepad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include) != null)
            new GameObject("Carteles según el mando (auto)").AddComponent<ControlSigns>();
    }

    private void Start()
    {
        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
        {
            // Las piezas del escenario también se llaman 1, 2, 3...: los carteles se distinguen por el tamaño del dibujo
            Sprite s = sr.sprite;
            if (s == null || s.name.Length != 1 || s.name[0] < '1' || s.name[0] > '4') continue;
            if (Mathf.RoundToInt(s.rect.width) != 973 || Mathf.RoundToInt(s.rect.height) != 1080) continue;
            Texture2D tex = Resources.Load<Texture2D>("Carteles/Comando_" + s.name);
            if (tex == null) continue;
            var pivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
            signs.Add(new Sign
            {
                renderer = sr, keyboard = s,
                gamepad = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, s.pixelsPerUnit * tex.width / s.rect.width, 0, SpriteMeshType.FullRect)
            });
        }
        if (signs.Count == 0) Destroy(gameObject);
        else Show(GameInput.UsingGamepad);
    }

    private void Update()
    {
        if (usingGamepad != GameInput.UsingGamepad) Show(GameInput.UsingGamepad);
    }

    private void Show(bool gamepad)
    {
        usingGamepad = gamepad;
        foreach (Sign s in signs)
            if (s.renderer != null) s.renderer.sprite = gamepad ? s.gamepad : s.keyboard;
    }

    private void OnDestroy()
    {
        foreach (Sign s in signs) if (s.gamepad != null) Destroy(s.gamepad);
    }
}