using System.Collections;
using UnityEngine;

// Máquina de helado del checkpoint (17/12): al pasar por él, el helado cae del grifo al vaso de la bandeja.
// Lo añade solo Checkpoint. Dibujos: Resources/Helado/Helado_1..57, colocados sobre el dibujo CHECKPOINT.
public class IceCreamMachine : MonoBehaviour
{
    [Tooltip("Dibujo de la máquina. Vacío = se busca en los hijos del checkpoint.")]
    public SpriteRenderer machine;
    [Tooltip("Fotogramas por segundo.")]
    [Min(1f)] public float fps = 22f;
    [Tooltip("Segundos que se queda el helado terminado antes de desaparecer.")]
    [Min(0f)] public float holdSeconds = 2.5f;
    [Min(0.01f)] public float fadeSeconds = 0.5f;
    [Tooltip("Dónde se apoya el vaso, respecto al centro del dibujo de la máquina (unidades).")]
    public Vector2 cupPosition = new Vector2(-0.132f, -0.439f);
    [Tooltip("Tamaño del vaso (1 = el que encaja entre el grifo y la bandeja).")]
    [Min(0.1f)] public float cupScale = 1f;

    // Llegada a un checkpoint (lo escucha el sonido). No se repite mientras el helado sigue fuera
    public static event System.Action OnServed;

    private Sprite[] frames;
    private SpriteRenderer cup;
    private Coroutine routine;

    // Lo llama Checkpoint cada vez que el jugador llega
    public void Play()
    {
        if (routine == null) OnServed?.Invoke();
        if (routine != null || !isActiveAndEnabled) return;
        if (!Prepare()) return;
        routine = StartCoroutine(Pour());
    }

    private bool Prepare()
    {
        if (cup != null) return true;
        if (machine == null)
            foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>())
                if (sr.gameObject != gameObject && sr.enabled && sr.sprite != null) { machine = sr; break; }
        if (machine == null) return false;

        frames = ResourceSprites.Load("Helado/Helado", 1129f, i => new Vector2(118.5f, 365.5f));
        if (frames.Length == 0) return false;

        var go = new GameObject("Helado");
        go.transform.SetParent(machine.transform, false);
        // Un pelín más cerca de la cámara: delante de la máquina y en su misma capa
        go.transform.localPosition = new Vector3(cupPosition.x, cupPosition.y, -0.01f);
        go.transform.localScale = new Vector3(cupScale, cupScale, 1f);
        cup = go.AddComponent<SpriteRenderer>();
        cup.sharedMaterial = machine.sharedMaterial;
        cup.sortingLayerID = machine.sortingLayerID;
        cup.sortingOrder = machine.sortingOrder;
        return true;
    }

    private IEnumerator Pour()
    {
        cup.enabled = true;
        cup.color = Color.white;
        for (float t = 0f; t < frames.Length / fps; t += Time.deltaTime)
        {
            cup.sprite = frames[Mathf.Min((int)(t * fps), frames.Length - 1)];
            yield return null;
        }
        cup.sprite = frames[frames.Length - 1];
        yield return new WaitForSeconds(holdSeconds);
        for (float t = 0f; t < fadeSeconds; t += Time.deltaTime)
        {
            cup.color = new Color(1f, 1f, 1f, 1f - t / fadeSeconds);
            yield return null;
        }
        cup.enabled = false;
        routine = null;
    }

    private void OnDisable()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        if (cup != null) cup.enabled = false;
    }

    private void OnDestroy() => ResourceSprites.Release(frames);
}