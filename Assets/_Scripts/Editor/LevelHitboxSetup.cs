using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de editor (no va en el juego): pone las hitboxes del Nivel 1 siguiendo el hielo dibujado.
// Cada pieza (1_0, 2_0... dentro de "Arte Escenario 3") recibe un hijo "Hitboxes" con polígonos en coordenadas
// de la propia pieza: si se mueve la pieza, sus hitboxes van con ella.
// - Hielo: sólido, capa "Escenario". Un Composite Collider 2D en "Arte Escenario 3" une todas las piezas,
//   para que el jugador no se enganche en las juntas.
// - Pinchos: trigger con SpikeHazard (matan al tocarlos). Los de la pieza 1_0 (donde empieza el jugador) no hacen nada.
// - Carámbanos que cuelgan y gotas: solo dibujo, sin hitbox.
// Se puede usar las veces que haga falta: rehace las hitboxes desde cero. Ctrl+Z lo deshace.
// Menú: Degelo → Poner hitboxes del Nivel 1
public static class LevelHitboxSetup
{
    const string RootName = "Arte Escenario 3";
    const string GroupName = "Hitboxes";
    const string ReportPath = "Logs/HitboxesNivel1.txt";

    private struct Shape
    {
        public string piece, name; public bool spikes; public float[] xy;
        public Shape(string p, string n, bool s, float[] v) { piece = p; name = n; spikes = s; xy = v; }
    }

    // Puntos x, y en unidades locales de cada pieza
    private static readonly Shape[] Shapes =
    {
        new Shape("1_0", "Pared, techo y repisa", false, new float[] { -4.70f, 5.41f, 4.50f, 5.41f, 4.06f, 4.13f, 3.58f, 3.69f, -0.94f, 3.69f, -1.46f, 2.93f, -2.14f, 2.29f, -2.46f, 1.53f, -2.46f, 0.01f, 2.38f, 0.01f, 3.38f, -0.51f, 2.46f, -1.07f, 1.26f, -1.31f, -2.62f, -1.31f, -3.46f, -2.35f, -3.86f, -3.07f, -3.86f, -4.75f, -4.70f, -5.39f }),
        new Shape("2_0", "Pared izquierda y techo", false, new float[] { -17.07f, 6.33f, -16.50f, 6.97f, -15.55f, 7.37f, -3.59f, 7.21f, -3.39f, 8.01f, -3.35f, 8.89f, -2.75f, 9.69f, -2.83f, 10.61f, -3.23f, 11.05f, -4.07f, 11.29f, -4.22f, 11.89f, -3.27f, 12.09f, -0.27f, 12.09f, 1.41f, 11.77f, 0.93f, 11.17f, -0.07f, 10.09f, -0.59f, 9.41f, -1.07f, 8.09f, -1.31f, 6.49f, -1.23f, 5.09f, -1.55f, 3.37f, -2.59f, 1.49f, -2.71f, 0.49f, -2.71f, -8.23f, -3.03f, -8.59f, -4.51f, -8.59f, -4.82f, -8.23f, -4.82f, -2.71f, -5.14f, 0.49f, -4.95f, 2.09f, -5.46f, 2.89f, -7.46f, 3.45f, -10.06f, 3.45f, -12.19f, 2.81f, -12.82f, 2.01f, -12.91f, -3.91f, -12.86f, -5.11f, -10.22f, -5.35f, -9.46f, -6.07f, -9.46f, -11.07f, 1.69f, -11.07f, 1.69f, -1.91f, 1.93f, -1.43f, 14.62f, -1.35f, 14.62f, -1.79f, 16.97f, -1.79f, 16.97f, -3.11f, 16.45f, -3.59f, 15.02f, -3.59f, 14.65f, -2.63f, 10.33f, -2.71f, 8.54f, -3.63f, 7.25f, -5.43f, 6.81f, -6.51f, 7.05f, -8.03f, 6.89f, -8.83f, 7.05f, -9.71f, 14.65f, -9.79f, 15.94f, -10.63f, 16.02f, -12.23f, -17.07f, -12.23f }),
        new Shape("2_0", "Pinchos techo (izq)", true, new float[] { -15.46f, 7.41f, -15.30f, 8.49f, -14.66f, 8.89f, -14.27f, 10.41f, -13.86f, 9.29f, -13.43f, 10.89f, -13.07f, 8.89f, -12.66f, 9.01f, -12.11f, 7.69f, -12.11f, 7.37f }),
        new Shape("2_0", "Pinchos techo (centro)", true, new float[] { -11.95f, 7.37f, -11.62f, 8.45f, -11.35f, 7.37f }),
        new Shape("2_0", "Pinchos techo (der)", true, new float[] { -10.27f, 7.37f, -9.79f, 8.77f, -9.27f, 8.17f, -8.51f, 8.77f, -8.19f, 9.81f, -7.54f, 9.09f, -6.87f, 9.81f, -6.43f, 9.97f, -5.66f, 9.57f, -5.43f, 7.85f, -4.87f, 8.37f, -4.22f, 9.37f, -4.03f, 7.29f }),
        new Shape("3_0", "Columna con repisas", false, new float[] { -5.82f, 12.76f, 5.74f, 12.76f, 4.62f, 10.64f, 0.38f, 10.80f, -1.02f, 10.04f, -1.34f, 9.04f, -1.90f, 8.88f, -1.66f, 8.28f, -1.70f, 6.96f, -1.46f, 5.96f, 1.46f, 5.92f, 2.14f, 5.28f, 2.30f, 3.56f, 2.30f, -9.24f, 2.42f, -10.60f, 3.78f, -10.60f, 4.34f, -11.00f, 4.18f, -11.32f, 0.58f, -11.48f, 0.22f, -11.00f, 0.02f, -9.64f, 0.02f, -8.04f, 0.26f, -5.64f, 0.30f, 2.68f, 0.06f, 2.88f, -3.30f, 3.00f, -3.86f, 4.04f, -3.86f, 4.76f, -2.94f, 5.76f, -2.86f, 6.76f, -3.14f, 7.64f, -3.90f, 8.16f, -4.50f, 9.04f, -5.02f, 10.84f, -5.82f, 11.68f }),
        new Shape("4_0", "Columna y plataforma", false, new float[] { -3.34f, 10.59f, -2.42f, 10.87f, 1.38f, 10.91f, 3.38f, 10.67f, 3.10f, 9.51f, 1.78f, 8.91f, 0.38f, 8.43f, -0.58f, 8.11f, -0.82f, 7.11f, -0.86f, 4.11f, -0.74f, 2.11f, -0.50f, 0.91f, -0.50f, -3.57f, -1.18f, -4.13f, -1.18f, -7.29f, -0.58f, -8.29f, -0.02f, -8.77f, -0.02f, -10.89f, -0.38f, -11.09f, -2.98f, -11.09f, -2.98f, -8.77f, -3.54f, -7.57f, -3.34f, -6.69f, -3.34f, 7.31f, -3.18f, 10.11f }),
        new Shape("4_0", "Pinchos 1", true, new float[] { -0.82f, 7.03f, 0.30f, 6.51f, -0.82f, 5.99f }),
        new Shape("4_0", "Pinchos 2", true, new float[] { -0.86f, 5.83f, -0.10f, 5.75f, 0.70f, 5.15f, 0.46f, 4.59f, 0.90f, 3.39f, 0.38f, 2.95f, -0.74f, 2.35f }),
        new Shape("4_0", "Pinchos 3", true, new float[] { -0.62f, 1.63f, 0.46f, 1.39f, 0.46f, 0.71f, -0.42f, -0.09f, 0.22f, -1.37f, 0.90f, -2.29f, 1.38f, -2.85f, 0.78f, -3.73f, -0.50f, -3.89f }),
        new Shape("4_0", "Pinchos 4", true, new float[] { -1.18f, -5.29f, 0.34f, -5.49f, 0.78f, -6.25f, -0.10f, -6.93f, -1.18f, -7.17f }),
        new Shape("4_0", "Pinchos 5", true, new float[] { -0.18f, -8.57f, 0.90f, -8.85f, 1.42f, -9.09f, 1.90f, -9.69f, 1.38f, -10.53f, -0.02f, -10.85f }),
        new Shape("5_0", "Pared derecha (arriba)", false, new float[] { -4.81f, 20.48f, 4.71f, 20.48f, 4.55f, 17.68f, 4.47f, 16.08f, 4.47f, -15.52f, 4.63f, -17.12f, 4.23f, -18.60f, 4.23f, -20.44f, 1.59f, -20.44f, -0.29f, -19.08f, 0.67f, -18.56f, 1.79f, -17.60f, 1.91f, -16.32f, 1.91f, -4.52f, 1.19f, -2.72f, 1.19f, -1.32f, 1.79f, 0.48f, 1.79f, 11.28f, 1.91f, 13.28f, 2.07f, 15.08f, 1.55f, 17.20f, 1.07f, 17.52f, 0.71f, 17.44f, 0.47f, 16.48f, -2.13f, 16.68f, -3.85f, 16.96f, -3.85f, 18.08f, -4.33f, 19.60f }),
        new Shape("5_0", "Pinchos repisa", true, new float[] { -0.13f, -18.92f, 0.47f, -18.16f, 0.87f, -17.48f, 1.35f, -16.68f, 1.47f, -17.52f, 1.71f, -17.60f, 0.67f, -18.52f }),
        new Shape("6_0", "Pared derecha (abajo)", false, new float[] { -0.01f, 14.78f, 3.11f, 16.18f, 3.19f, 13.38f, 3.27f, 11.38f, 4.11f, 9.58f, 4.11f, -11.02f, 4.35f, -14.22f, 4.63f, -16.14f, -4.21f, -16.14f, -4.65f, -14.90f, -4.49f, -12.74f, -3.61f, -12.30f, 0.07f, -12.30f, 0.31f, -11.34f, 0.55f, -9.90f, 1.59f, -9.22f, 1.75f, -8.62f, 1.55f, -7.02f, 1.55f, 10.78f, 1.23f, 12.26f, 0.63f, 13.58f }),
        new Shape("7_1", "Techo inferior y columna", false, new float[] { -11.52f, 10.08f, 11.04f, 10.08f, 11.44f, 9.72f, 11.12f, 8.12f, 11.12f, 5.12f, 10.88f, 2.72f, 10.88f, -0.08f, 11.16f, -1.88f, 10.92f, -2.88f, 11.36f, -3.88f, 11.36f, -5.28f, 10.72f, -6.48f, 11.00f, -7.68f, 10.76f, -10.32f, 8.48f, -10.32f, 7.64f, -9.88f, 7.68f, -8.48f, 7.92f, -7.60f, 8.80f, -7.48f, 8.80f, -4.96f, 6.96f, -4.48f, 6.00f, -3.60f, 5.40f, -2.92f, 5.88f, -2.60f, 8.04f, -2.60f, 8.08f, -2.08f, 8.04f, 2.52f, 7.84f, 3.12f, 7.84f, 5.52f, 7.20f, 6.64f, 6.60f, 7.56f, 5.60f, 8.00f, 3.60f, 8.40f, 0.60f, 8.40f, -0.80f, 7.84f, -2.00f, 7.64f, -3.20f, 7.72f, -10.00f, 8.12f, -11.52f, 8.92f }),
        new Shape("8_0", "Columna y repisa final", false, new float[] { -2.62f, 9.97f, -1.70f, 10.21f, 1.10f, 10.25f, 2.82f, 10.05f, 2.70f, 9.25f, 2.10f, 8.69f, 1.30f, 8.13f, -0.26f, 7.73f, -0.54f, 6.85f, -0.50f, -1.75f, -0.42f, -2.67f, 2.30f, -2.67f, 2.94f, -3.19f, 2.94f, -7.27f, 3.22f, -10.23f, -3.18f, -10.23f, -3.34f, -8.27f, -3.34f, -5.95f, -2.90f, -4.27f, -2.74f, -1.87f, -2.74f, 5.73f, -2.58f, 7.33f, -2.50f, 9.73f }),
    };

    [MenuItem("Degelo/Poner hitboxes del Nivel 1")]
    private static void Setup()
    {
        StringBuilder report = new StringBuilder();
        GameObject root = GameObject.Find(RootName);
        int solidLayer = LayerMask.NameToLayer("Escenario");
        if (EditorApplication.isPlaying || root == null || solidLayer < 0)
        {
            Finish(report.AppendLine($"NO HECHO: en Play={EditorApplication.isPlaying}, objeto={root != null}, capa Escenario={solidLayer}"));
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Poner hitboxes del Nivel 1");

        // Quitar las hitboxes de una pasada anterior
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t != null && t.name == GroupName) Undo.DestroyObjectImmediate(t.gameObject);

        // Colliders de prueba que ya hubiera dentro del arte (sólidos o DeathZone): se apagan (no se borran)
        foreach (Collider2D c in root.GetComponentsInChildren<Collider2D>(true))
        {
            if (c is CompositeCollider2D) continue;
            report.AppendLine($"Ya estaba: {PathOf(c.transform)} {c.GetType().Name} trigger={c.isTrigger} activo={c.enabled} {Describe(c.bounds)}");
            if (!c.enabled) continue;
            Undo.RecordObject(c, "Apagar collider de prueba");
            c.enabled = false;
            report.AppendLine("  -> apagado (lo sustituyen las hitboxes nuevas)");
        }

        // El composite usa la capa y el Rigidbody2D de su propio objeto
        Undo.RecordObject(root, "Capa Escenario");
        root.layer = solidLayer;
        Rigidbody2D body = root.GetComponent<Rigidbody2D>();
        if (body == null) body = Undo.AddComponent<Rigidbody2D>(root);
        Undo.RecordObject(body, "Rigidbody estático");
        body.bodyType = RigidbodyType2D.Static;
        CompositeCollider2D composite = root.GetComponent<CompositeCollider2D>();
        if (composite == null) composite = Undo.AddComponent<CompositeCollider2D>(root);
        Undo.RecordObject(composite, "Composite");
        composite.geometryType = CompositeCollider2D.GeometryType.Outlines;

        Dictionary<string, Transform> groups = new Dictionary<string, Transform>();
        foreach (Shape s in Shapes)
        {
            Transform piece = root.transform.Find(s.piece);
            if (piece == null) { report.AppendLine($"FALTA la pieza {s.piece} ({s.name})"); continue; }

            if (!groups.TryGetValue(s.piece, out Transform group))
            {
                GameObject g = new GameObject(GroupName);
                Undo.RegisterCreatedObjectUndo(g, "Hitboxes");
                g.transform.SetParent(piece, false);
                g.layer = solidLayer;
                groups[s.piece] = group = g.transform;
            }

            GameObject go = new GameObject(s.name);
            Undo.RegisterCreatedObjectUndo(go, "Hitbox");
            go.transform.SetParent(group, false);

            Vector2[] points = new Vector2[s.xy.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector2(s.xy[i * 2], s.xy[i * 2 + 1]);

            PolygonCollider2D poly = go.AddComponent<PolygonCollider2D>();
            poly.pathCount = 1;
            poly.SetPath(0, points);

            if (s.spikes)
            {
                // En Default: en la capa "Escenario" el jugador los tomaría por suelo o pared
                go.layer = 0;
                poly.isTrigger = true;
                go.AddComponent<SpikeHazard>();
            }
            else
            {
                go.layer = solidLayer;
                poly.compositeOperation = Collider2D.CompositeOperation.Merge;
            }
        }

        composite.GenerateGeometry();
        Physics2D.SyncTransforms();
        report.AppendLine($"HECHO: {Shapes.Length} hitboxes en {groups.Count} piezas. Composite: {composite.pathCount} contornos, {composite.pointCount} puntos, {Describe(composite.bounds)}");

        // Comprobaciones
        PlayerController player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        BoxCollider2D box = player != null ? player.GetComponent<BoxCollider2D>() : null;
        if (box != null) report.AppendLine($"Jugador: {Describe(box.bounds)}, solidLayers={player.solidLayers.value}");
        foreach (Collider2D c in Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude))
        {
            if (c == box || c.transform.IsChildOf(root.transform) || !c.enabled) continue;
            if (composite.bounds.Intersects(c.bounds))
            {
                SpriteRenderer sr = c.GetComponent<SpriteRenderer>();
                report.AppendLine($"Fuera del arte pero en la zona del nivel: {PathOf(c.transform)} trigger={c.isTrigger} visible={sr != null && sr.enabled} {Describe(c.bounds)}");
            }
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Finish(report);
    }

    private static void Finish(StringBuilder report)
    {
        File.WriteAllText(ReportPath, report.ToString());
        Debug.Log("Hitboxes del Nivel 1:\n" + report);
    }

    private static string Describe(Bounds b) =>
        $"x {b.min.x:0.00}..{b.max.x:0.00}, y {b.min.y:0.00}..{b.max.y:0.00}";

    private static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
}