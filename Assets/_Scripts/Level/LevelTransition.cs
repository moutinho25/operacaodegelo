using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Cambio de nivel (13/12): lo lanza LevelExit. Se crea solo y sobrevive al cambio de escena (DontDestroyOnLoad).
// 1. Guarda la mochila (pingüinos, con su estado de infiltrado/contagio) y los rasgos desbloqueados.
// 2. El jugador pierde el control y se desliza solo por la pared (PlayerController.AutoSlideDirection); la cámara lo
//    sigue un momento y luego baja sola cada vez más rápido con desenfoque vertical; al final se funde a negro.
// 3. Carga la escena siguiente, le pasa la mochila y los rasgos. El jugador aparece deslizándose por la pared (al
//    final del recorrido) y la cámara baja desde arriba hasta él quitando el negro y el desenfoque. Al tocar suelo
//    (la repisa del checkpoint) recupera el control.
// El calor y la estamina empiezan llenos en el nivel nuevo. Mientras desliza no cuenta la caída mortal.
// Desenfoque: la cámara dibuja en una textura y varias copias de ella, desplazadas, se mezclan en pantalla.
public class LevelTransition : MonoBehaviour
{
    public static bool Busy { get; private set; }

    // Lo que pasa de un nivel a otro
    private static List<PenguinData> carriedPenguins;
    private static int carriedNextId;
    private static List<PenguinTrait> carriedTraits;

    private RenderTexture texture;
    private Camera cam;
    private RawImage[] copies;
    private Image black;

    // Segundos máximos deslizando en el nivel nuevo antes de devolver el control aunque no toque suelo
    private const float MaxArrivalSlide = 8f;

    // El proyecto no recarga el dominio al darle a Play: lo estático se limpia aquí en cada partida
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Busy = false;
        carriedPenguins = null;
        carriedTraits = null;
        carriedNextId = 0;
    }

    public static void Go(LevelExit exit, PlayerController player)
    {
        Busy = true;
        var go = new GameObject("Transicion Nivel (auto)");
        DontDestroyOnLoad(go);
        var t = go.AddComponent<LevelTransition>();
        t.StartCoroutine(t.Run(player, exit));
    }

    private IEnumerator Run(PlayerController player, LevelExit exit)
    {
        // Copia de los ajustes (la salida desaparece al cambiar de escena)
        string nextScene = exit.nextScene;
        bool endOfDemo = exit.endOfDemo;
        string depthTitle = exit.depthTitle;
        float depthFrom = exit.depthFrom, depthTo = exit.depthTo;
        int side = exit.slideSide == 0 ? 1 : (int)Mathf.Sign(exit.slideSide);
        int nextSide = exit.nextSlideSide == 0 ? 1 : (int)Mathf.Sign(exit.nextSlideSide);
        float slideSpeed = exit.slideSpeed, slideBeforeDrop = exit.slideBeforeDrop;
        float dropTime = exit.dropTime, dropSpeed = exit.dropSpeed;
        float arriveTime = exit.arriveTime, arriveDistance = exit.arriveDistance;
        float blurLength = exit.blurLength, blackFraction = exit.blackFraction;

        Save(player);
        CreateOverlay(exit.blurSamples);
        StartAutoSlide(player, side, slideSpeed);

        // ---- Desliza un momento con la cámara siguiéndolo ----
        yield return new WaitForSeconds(slideBeforeDrop);

        // ---- Salida: la cámara baja sola cada vez más rápido ----
        CameraFollow follow;
        cam = GetCamera(out follow);
        if (follow != null) follow.enabled = false;
        StartCapture();
        for (float t = 0f; t < dropTime; t += Time.unscaledDeltaTime)
        {
            float k = t / dropTime;
            if (cam != null) cam.transform.position += Vector3.down * dropSpeed * k * k * Time.unscaledDeltaTime * 2f;
            SetBlur(k, blurLength);
            black.color = new Color(0f, 0f, 0f, Mathf.InverseLerp(1f - blackFraction, 1f, k));
            yield return null;
        }
        black.color = Color.black;
        StopCapture();
        if (player != null) Freeze(player, true);

        // ---- Final de la demo: no hay más niveles ----
        if (endOfDemo)
        {
            DemoEndScreen.Show();   // su fondo es negro: esta transición ya se puede quitar
            if (!DemoEndScreen.Showing && player != null)   // no se pudo enseñar: sigue el juego
            {
                player.AutoSlideDirection = 0;
                Freeze(player, false);
                if (follow != null) follow.enabled = true;
            }
            Destroy(gameObject);
            yield break;
        }

        // ---- Cambio de escena ----
        AsyncOperation load = SceneManager.LoadSceneAsync(nextScene);
        if (load == null)
        {
            Debug.LogError($"LevelTransition: no puedo cargar la escena \"{nextScene}\". ¿Está en Build Settings?");
            Destroy(gameObject);
            yield break;
        }
        // Mientras carga, la pantalla de profundidad; el nivel nuevo no arranca hasta que termina
        PauseMenu menu = FindAnyObjectByType<PauseMenu>();
        if (menu != null && !Mathf.Approximately(depthFrom, depthTo))
        {
            load.allowSceneActivation = false;
            DepthScreen.Play(menu, depthTitle, depthFrom, depthTo, null);
            while (DepthScreen.Busy) yield return null;
            load.allowSceneActivation = true;
        }
        while (!load.isDone) yield return null;
        yield return null;

        // ---- Llegada: aparece deslizándose y la cámara baja desde arriba hasta él ----
        player = FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            Restore(player);
            StartAutoSlide(player, nextSide, slideSpeed);
        }
        cam = GetCamera(out follow);
        Vector3 offset = Vector3.zero;
        if (follow != null && player != null)
        {
            follow.enabled = true;
            follow.SnapToTarget();
            offset = follow.transform.position - player.transform.position;
            follow.enabled = false;
        }
        StartCapture();
        for (float t = 0f; t < arriveTime; t += Time.unscaledDeltaTime)
        {
            float k = t / arriveTime;
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            if (cam != null && player != null)
                cam.transform.position = player.transform.position + offset + Vector3.up * arriveDistance * (1f - ease);
            SetBlur(1f - k, blurLength);
            black.color = new Color(0f, 0f, 0f, 1f - Mathf.InverseLerp(0f, blackFraction, k));
            yield return null;
        }
        StopCapture();
        black.color = new Color(0f, 0f, 0f, 0f);
        if (follow != null) { follow.enabled = true; follow.SnapToTarget(); }

        // ---- Sigue deslizando hasta tocar suelo; entonces recupera el control ----
        if (player != null)
        {
            for (float t = 0f; t < MaxArrivalSlide && !player.IsGrounded; t += Time.deltaTime)
            {
                PlayerRespawn r = player.GetComponent<PlayerRespawn>();
                if (r != null) r.ResetFall();
                yield return null;
            }
            player.AutoSlideDirection = 0;
            PlayerRespawn respawn = player.GetComponent<PlayerRespawn>();
            if (respawn != null) respawn.ResetFall();
        }

        Destroy(gameObject);
    }

    private static void StartAutoSlide(PlayerController player, int side, float speed)
    {
        player.enabled = true;
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.simulated = true;
        player.AutoSlideSpeed = speed;
        player.AutoSlideDirection = side;
        PlayerRespawn respawn = player.GetComponent<PlayerRespawn>();
        if (respawn != null) respawn.ResetFall();
    }
    // ---------- Mochila y rasgos ----------

    private static void Save(PlayerController player)
    {
        Backpack backpack = player.GetComponent<Backpack>();
        carriedPenguins = backpack != null ? new List<PenguinData>(backpack.Penguins) : null;
        carriedNextId = backpack != null ? backpack.NextId : 1;
        TraitUnlocks traits = player.GetComponent<TraitUnlocks>();
        carriedTraits = traits != null ? new List<PenguinTrait>(traits.Unlocked) : null;
    }

    private static void Restore(PlayerController player)
    {
        Backpack backpack = player.GetComponent<Backpack>();
        if (backpack != null && carriedPenguins != null) backpack.RestoreFrom(carriedPenguins, carriedNextId);
        TraitUnlocks traits = player.GetComponent<TraitUnlocks>();
        if (traits != null && carriedTraits != null)
            foreach (PenguinTrait trait in carriedTraits) traits.Unlock(trait);
        carriedPenguins = null;
        carriedTraits = null;
    }

    private static void Freeze(PlayerController player, bool frozen)
    {
        player.enabled = !frozen;
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = !frozen;
        }
    }

    private static Camera GetCamera(out CameraFollow follow)
    {
        follow = FindAnyObjectByType<CameraFollow>();
        if (follow != null && follow.GetComponent<Camera>() != null) return follow.GetComponent<Camera>();
        return Camera.main;
    }

    // ---------- Imagen ----------

    private void CreateOverlay(int samples)
    {
        var canvasObject = new GameObject("Canvas", typeof(RectTransform));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1100;   // encima del HUD y del reloj de la muerte

        // Fondo negro (por si las copias desplazadas dejan hueco arriba)
        var back = FullScreen<Image>(canvasObject.transform, "Fondo");
        back.color = Color.black;
        copies = new RawImage[Mathf.Max(2, samples)];
        for (int i = 0; i < copies.Length; i++)
        {
            copies[i] = FullScreen<RawImage>(canvasObject.transform, "Copia " + i);
            // Cada copia con 1/(i+1) de opacidad: el resultado es la media de todas
            copies[i].color = new Color(1f, 1f, 1f, 1f / (i + 1));
        }
        black = FullScreen<Image>(canvasObject.transform, "Negro");
        black.color = new Color(0f, 0f, 0f, 0f);
        SetCopiesVisible(false);
    }

    private static T FullScreen<T>(Transform parent, string name) where T : Graphic
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        T g = go.AddComponent<T>();
        g.raycastTarget = false;
        return g;
    }

    private void StartCapture()
    {
        if (cam == null) return;
        int w = Mathf.Max(1, Screen.width / 2), h = Mathf.Max(1, Screen.height / 2);
        texture = new RenderTexture(w, h, 24) { name = "Transicion Nivel", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        cam.targetTexture = texture;
        foreach (RawImage c in copies) c.texture = texture;
        SetCopiesVisible(true);
    }

    private void StopCapture()
    {
        SetCopiesVisible(false);
        if (cam != null && cam.targetTexture == texture) cam.targetTexture = null;
        if (texture != null) { texture.Release(); Destroy(texture); texture = null; }
    }

    private void SetCopiesVisible(bool visible)
    {
        if (copies == null) return;
        foreach (RawImage c in copies) c.enabled = visible;
        if (copies.Length > 0) copies[0].transform.parent.GetChild(0).gameObject.SetActive(visible);
    }

    // amount 0 = nítido, 1 = desenfoque máximo. Las copias se desplazan hacia abajo (el rastro de lo que sube en pantalla al bajar)
    private void SetBlur(float amount, float length)
    {
        if (copies == null) return;
        for (int i = 0; i < copies.Length; i++)
        {
            float offset = (float)i / (copies.Length - 1) * length * Mathf.Clamp01(amount);
            copies[i].uvRect = new Rect(0f, offset, 1f, 1f);
        }
    }

    private void OnDestroy()
    {
        StopCapture();
        Busy = false;
    }
}
