using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de editor (no va en el juego): ajusta los colliders al arte dibujado.
// - Jugador: el ancho de su Box Collider 2D pasa a ser el del cuerpo del pingüino (Andar_1) y el dibujo se centra en él.
// - Escenario 2: crea colliders rectangulares que siguen el hielo dibujado (plataforma flotante, techo, pilar,
//   repisa, suelo y paredes) y apaga los colliders de las plataformas grises que tenía debajo.
// Las medidas se tomaron del PNG en píxeles (desde arriba a la izquierda), así que si se mueve o escala
// "Arte Escenario 2", basta con volver a usar el menú.
// Menú: Degelo → Ajustar colliders al arte
public static class ColliderArtSetup
{
    // ---------- Jugador ----------
    // Parte visible del pingüino en Andar_1.png (lienzo 1920x1080), en píxeles
    const float BodyLeftPixels = 714f;
    const float BodyRightPixels = 1122f;
    const float WalkPixelsPerUnit = 470f;   // igual que en PlayerSpriteSetup: el alto del pingüino = alto del collider
    // Ancho del collider respecto al cuerpo dibujado (algo menos que 1 para que las aletas puedan rozar sin chocar)
    const float BodyWidthFactor = 0.9f;

    // ---------- Escenario 2 ----------
    const string Scenario2Name = "Arte Escenario 2";
    const string PlayableLayerName = "Plano jogável";
    const string CollidersName = "Colliders (hielo)";

    // Rectángulos del hielo en el dibujo Escenario2_Jugable.png (1920x2160): nombre, x izq., y arriba, x der., y abajo.
    // Los pinchos de encima del techo y las estalactitas no son sólidos (solo dibujo).
    static readonly (string name, float x0, float y0, float x1, float y1)[] Scenario2Boxes =
    {
        ("Plataforma flotante", 1290, 46, 1825, 125),
        ("Cuello de la plataforma", 1390, 125, 1640, 510),
        ("Techo de la cueva", 40, 505, 1600, 930),
        ("Bulto derecho", 1590, 690, 1745, 945),
        ("Bulto derecho (bajo)", 1590, 945, 1660, 1010),
        ("Pared izquierda", 0, 560, 425, 1480),
        ("Repisa", 0, 1478, 760, 2160),
        ("Unión techo-pilar", 1210, 930, 1540, 1060),
        ("Pilar", 1215, 1060, 1440, 1860),
        ("Suelo", 0, 2046, 1920, 2160),
        ("Pared derecha (borde)", 1876, 1084, 1920, 2160),
    };

    [MenuItem("Degelo/Ajustar colliders al arte")]
    private static void Setup()
    {
        List<string> report = new List<string>();

        FitPlayer(report);
        FitScenario2(report);

        EditorSceneManager.MarkAllScenesDirty();
        string text = string.Join("\n", report);
        Debug.Log("Ajustar colliders al arte:\n" + text);
        EditorUtility.DisplayDialog("Colliders", text +
            "\n\nMira las líneas verdes en la Scene. Si te gusta, guarda con Ctrl+S (si no, Ctrl+Z).", "OK");
    }

    // ---------- Jugador ----------
    private static void FitPlayer(List<string> report)
    {
        PlayerController controller = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        BoxCollider2D box = controller != null ? controller.GetComponent<BoxCollider2D>() : null;
        if (box == null)
        {
            report.Add("Jugador: no encontrado (o no tiene Box Collider 2D).");
            return;
        }

        Transform player = box.transform;
        Vector3 scale = player.localScale;

        // El dibujo de caminar mide lo mismo de alto que el collider (lo pone así "Montar sprites del pingüino")
        float heightWorld = box.size.y * Mathf.Abs(scale.y);
        float bodyWidthWorld = (BodyRightPixels - BodyLeftPixels) / WalkPixelsPerUnit * heightWorld * BodyWidthFactor;

        Undo.RecordObject(box, "Ajustar collider del Jugador");
        Vector2 oldSize = box.size;
        box.size = new Vector2(bodyWidthWorld / Mathf.Abs(scale.x), box.size.y);
        box.offset = new Vector2(0f, box.offset.y);

        // El dibujo, centrado encima del collider (el 03/12 estaba desplazado en X)
        Transform visual = player.Find("Visual");
        if (visual != null && Mathf.Abs(visual.localPosition.x) > 0.001f)
        {
            Undo.RecordObject(visual, "Centrar Visual");
            visual.localPosition = new Vector3(0f, visual.localPosition.y, visual.localPosition.z);
        }

        report.Add($"Jugador: ancho del collider {oldSize.x:0.###} → {box.size.x:0.###} (alto sin cambiar, {box.size.y:0.###}).");

        // Vuelve a montar los sprites para que el piolet toque el nuevo borde del collider en la pared
        if (EditorApplication.ExecuteMenuItem("Degelo/Montar sprites del pingüino"))
            report.Add("Sprites del pingüino montados otra vez (pivote de la pared recalculado).");
    }

    // ---------- Escenario 2 ----------
    private static void FitScenario2(List<string> report)
    {
        GameObject root = GameObject.Find(Scenario2Name);
        Transform playable = root != null ? root.transform.Find(PlayableLayerName) : null;
        SpriteRenderer art = playable != null ? playable.GetComponent<SpriteRenderer>() : null;
        if (art == null || art.sprite == null)
        {
            report.Add($"Escenario 2: no hay \"{Scenario2Name}\" con su \"{PlayableLayerName}\" en la escena.");
            return;
        }

        int layer = FindSolidLayer();

        // Rehacer desde cero si ya existían
        Transform old = playable.Find(CollidersName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        GameObject group = new GameObject(CollidersName);
        Undo.RegisterCreatedObjectUndo(group, "Colliders del Escenario 2");
        group.transform.SetParent(playable, false);
        group.layer = layer;

        // De píxeles del dibujo a unidades locales del sprite (pivote en el centro)
        Sprite sprite = art.sprite;
        float ppu = sprite.pixelsPerUnit;
        Vector2 pivot = sprite.pivot;                 // en píxeles, desde abajo a la izquierda
        float height = sprite.rect.height;

        foreach (var b in Scenario2Boxes)
        {
            GameObject go = new GameObject(b.name);
            Undo.RegisterCreatedObjectUndo(go, "Collider");
            go.transform.SetParent(group.transform, false);
            go.layer = layer;

            float left = (b.x0 - pivot.x) / ppu;
            float right = (b.x1 - pivot.x) / ppu;
            float top = (height - b.y0 - pivot.y) / ppu;
            float bottom = (height - b.y1 - pivot.y) / ppu;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(right - left, top - bottom);
            col.offset = new Vector2((left + right) * 0.5f, (top + bottom) * 0.5f);
        }

        // Apagar los colliders de las plataformas grises escondidas que quedan debajo del dibujo
        Bounds artBounds = art.bounds;
        List<string> disabled = new List<string>();
        foreach (Collider2D c in Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!c.enabled || c.isTrigger || c.transform.IsChildOf(root.transform)) continue;
            SpriteRenderer sr = c.GetComponent<SpriteRenderer>();
            if (sr == null || sr.enabled) continue;   // solo las grises que ya escondió el menú del Escenario 2
            if (!artBounds.Intersects(c.bounds)) continue;
            Undo.RecordObject(c, "Apagar collider gris");
            c.enabled = false;
            disabled.Add(c.name);
        }

        report.Add($"Escenario 2: {Scenario2Boxes.Length} colliders creados en \"{CollidersName}\" (capa {LayerMask.LayerToName(layer)}).");
        report.Add(disabled.Count > 0
            ? $"Colliders grises apagados: {string.Join(", ", disabled)}."
            : "No había colliders grises que apagar.");
    }

    // Primera capa de PlayerController.solidLayers (donde el jugador detecta suelo y paredes)
    private static int FindSolidLayer()
    {
        PlayerController controller = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        int mask = controller != null ? controller.solidLayers.value : 0;
        for (int i = 0; i < 32; i++)
            if ((mask & (1 << i)) != 0) return i;
        return 0;
    }
}
