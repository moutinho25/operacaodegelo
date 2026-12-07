using UnityEngine;

// Parallax de una capa del escenario: la mueve según lo que se aleje la cámara del punto en que la composición
// está "bien colocada" (el centro del dibujo). Ahí la capa está en su sitio; al alejarse, se desplaza.
//   factor 0      → no se mueve (igual que el plano jugable)
//   factor > 0    → acompaña a la cámara: parece más LEJOS (fondos)
//   factor < 0    → va al revés que la cámara: parece más CERCA (primer plano)
// Es solo visual: no lleva colliders.
[DefaultExecutionOrder(100)]   // después de CameraFollow, que mueve la cámara en su LateUpdate
public class ParallaxLayer : MonoBehaviour
{
    [Tooltip("Cuánto se mueve la capa respecto a la cámara (X horizontal, Y vertical). Negativo = primer plano (más cerca), positivo = fondo (más lejos), 0 = sin parallax.")]
    public Vector2 factor = new Vector2(-0.3f, -0.3f);

    [Tooltip("Cámara que se sigue. Si se deja vacío, se usa la Main Camera.")]
    public Camera targetCamera;

    private Vector3 startPosition;   // posición de la capa al empezar
    private Vector2 referencePoint;  // punto del mundo donde la capa está en su sitio (centro del dibujo)

    private void Start()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        startPosition = transform.position;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        referencePoint = sr != null ? (Vector2)sr.bounds.center : (Vector2)transform.position;
    }

    private void LateUpdate()
    {
        if (targetCamera == null) return;

        Vector2 cameraOffset = (Vector2)targetCamera.transform.position - referencePoint;
        transform.position = startPosition + new Vector3(cameraOffset.x * factor.x, cameraOffset.y * factor.y, 0f);
    }
}
