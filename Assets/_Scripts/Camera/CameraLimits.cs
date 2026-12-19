using UnityEngine;

// Rectángulo del que la cámara no se sale (16/12, a petición del usuario). Se ve en amarillo en la vista Scene y,
// con el objeto seleccionado, se ajusta arrastrando los puntos de sus lados.
// Puede haber varios (por ejemplo, uno por zona): manda el que contiene al jugador, y al pasar a otro la cámara se desliza.
// Si la escena tiene alguno, sustituye a los "Límites laterales" de CameraFollow.
// Se crea con Degelo → Crear límites de cámara.
public class CameraLimits : MonoBehaviour
{
    [Tooltip("Ancho y alto del rectángulo, en unidades. El centro es la posición del objeto.")]
    public Vector2 size = new Vector2(40f, 30f);

    [Header("Lados que frenan la cámara")]
    public bool left = true;
    public bool right = true;
    public bool top = true;
    public bool bottom = true;

    public Rect Area => new Rect((Vector2)transform.position - size * 0.5f, size);

    // Centro de la cámara dentro del rectángulo. half = mitad del ancho y del alto que se ven
    public Vector2 Clamp(Vector2 center, Vector2 half)
    {
        Rect r = Area;
        center.x = ClampAxis(center.x, r.xMin + half.x, r.xMax - half.x, left, right);
        center.y = ClampAxis(center.y, r.yMin + half.y, r.yMax - half.y, bottom, top);
        return center;
    }

    private static float ClampAxis(float value, float min, float max, bool useMin, bool useMax)
    {
        if (useMin && useMax && min > max) return (min + max) * 0.5f;   // rectángulo más pequeño que la pantalla: centrada
        if (useMin) value = Mathf.Max(value, min);
        if (useMax) value = Mathf.Min(value, max);
        return value;
    }

    private void OnDrawGizmos()
    {
        Rect r = Area;
        Vector3 a = new Vector3(r.xMin, r.yMin), b = new Vector3(r.xMin, r.yMax), c = new Vector3(r.xMax, r.yMax), d = new Vector3(r.xMax, r.yMin);
        Color on = Color.yellow, off = new Color(1f, 1f, 0f, 0.2f);   // los lados apagados se ven tenues
        Gizmos.color = left ? on : off; Gizmos.DrawLine(a, b);
        Gizmos.color = top ? on : off; Gizmos.DrawLine(b, c);
        Gizmos.color = right ? on : off; Gizmos.DrawLine(c, d);
        Gizmos.color = bottom ? on : off; Gizmos.DrawLine(d, a);
    }
}