using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Aplana las superficies pisables de las hitboxes del Nivel 1 (13/12, a petición del usuario: "tiene varios puntos
// en diferentes niveles y eso hace que se buguee el personaje"). Trabaja sobre las hitboxes que ya hay en la escena
// (con los retoques a mano del usuario): solo cambia los tramos listados abajo, si los encuentra tal cual.
//  - Cada suelo/repisa queda como UN segmento horizontal (a la altura que ya tenía).
//  - Pieza 8 (dibujo nuevo 8c): plataforma de arriba = rectángulo (arriba plano, lado derecho vertical, fondo plano
//    por encima de los carámbanos, que son solo dibujo).
// Se puede repetir: si un tramo ya está aplanado, no lo encuentra y no hace nada.
// Menú: Degelo → Aplanar suelos de las hitboxes del Nivel 1
public static class LevelHitboxFlatten
{
    const string RootName = "Arte Escenario 3";
    const float Tolerance = 0.02f;

    private struct Fix
    {
        public string piece, hitbox, what; public float[] from, to;
        public Fix(string p, string h, string w, float[] f, float[] t) { piece = p; hitbox = h; what = w; from = f; to = t; }
    }

    private static readonly Fix[] Fixes =
    {
        new Fix("1_0", "Pared, techo y repisa", "repisa: arriba plana y lado derecho recto",
            new float[] { -2.35f, -0.39f, 2.29f, -0.37f, 3.15f, -0.39f, 3.12f, -1.24f, 1.26f, -1.31f },
            new float[] { -2.35f, -0.38f, 3.15f, -0.38f, 3.15f, -1.31f }),
        new Fix("2_0", "Pared izquierda y techo", "plataforma de arriba",
            new float[] { -3.99f, 11.77f, -3.20f, 11.76f, -0.25f, 11.74f, 1.22f, 11.71f },
            new float[] { -3.99f, 11.75f, 1.22f, 11.75f }),
        new Fix("2_0", "Pared izquierda y techo", "parte de arriba de la boca de la cueva",
            new float[] { 1.86f, -1.74f, 14.62f, -1.72f, 14.62f, -1.83f, 16.68f, -1.88f },
            new float[] { 1.86f, -1.76f, 16.68f, -1.76f }),
        new Fix("2_0", "Pared izquierda y techo", "losa de suelo de la calavera",
            new float[] { 7.08f, -10.07f, 14.70f, -10.16f },
            new float[] { 7.08f, -10.10f, 14.70f, -10.10f }),
        new Fix("3_0", "Columna con repisas", "repisa de en medio",
            new float[] { -1.35f, 5.53f, 1.23f, 5.49f, 2.06f, 5.48f },
            new float[] { -1.35f, 5.50f, 2.06f, 5.50f }),
        new Fix("3_0", "Columna con repisas", "repisa de abajo",
            new float[] { 2.08f, -10.93f, 3.86f, -10.95f, 3.96f, -10.94f, 4.26f, -10.94f },
            new float[] { 2.08f, -10.94f, 4.26f, -10.94f }),
        new Fix("4_0", "Columna y plataforma", "plataforma de arriba",
            new float[] { -3.18f, 10.54f, -2.37f, 10.53f, 1.37f, 10.50f, 3.16f, 10.51f },
            new float[] { -3.18f, 10.52f, 3.16f, 10.52f }),
        new Fix("6_0", "Pared derecha (abajo)", "pie de la columna",
            new float[] { -4.30f, -12.66f, -3.55f, -12.56f, -0.17f, -12.57f },
            new float[] { -4.30f, -12.57f, -0.17f, -12.57f }),
        new Fix("8_0", "Columna y repisa final", "plataforma de arriba (dibujo nuevo)",
            new float[] { -2.62f, 9.97f, -1.70f, 10.21f, 1.10f, 10.25f, 2.82f, 10.05f, 2.70f, 9.25f, 2.10f, 8.69f, 1.30f, 8.13f, -0.26f, 7.73f },
            new float[] { -2.62f, 10.15f, 2.82f, 10.15f, 2.82f, 9.22f, -0.45f, 9.22f }),
        new Fix("8_0", "Columna y repisa final", "repisa de abajo",
            new float[] { -0.42f, -3.15f, 2.15f, -3.18f, 2.94f, -3.19f },
            new float[] { -0.42f, -3.17f, 2.94f, -3.17f }),
        new Fix("9_0", "Columna y repisa", "repisa",
            new float[] { -3.12f, 4.16f, 0.69f, 4.25f },
            new float[] { -3.12f, 4.20f, 0.69f, 4.20f }),
    };

    // Aplica los arreglos a una lista de puntos (la usa también LevelHitboxSetup). Devuelve cuántos ha aplicado.
    public static int Apply(string piece, string hitbox, List<Vector2> pts, StringBuilder report)
    {
        int applied = 0;
        foreach (Fix f in Fixes)
        {
            if (f.piece != piece || f.hitbox != hitbox) continue;
            int n = f.from.Length / 2;
            int at = -1;
            for (int i = 0; i + n <= pts.Count && at < 0; i++)
            {
                bool ok = true;
                for (int k = 0; k < n && ok; k++)
                    ok = Mathf.Abs(pts[i + k].x - f.from[k * 2]) <= Tolerance && Mathf.Abs(pts[i + k].y - f.from[k * 2 + 1]) <= Tolerance;
                if (ok) at = i;
            }
            if (at < 0)
            {
                report?.AppendLine($"  {piece} / {hitbox}: {f.what} — no encontrado (¿ya aplanado o retocado?), sin tocar");
                continue;
            }
            pts.RemoveRange(at, n);
            var add = new List<Vector2>();
            for (int k = 0; k < f.to.Length / 2; k++) add.Add(new Vector2(f.to[k * 2], f.to[k * 2 + 1]));
            pts.InsertRange(at, add);
            applied++;
            report?.AppendLine($"  {piece} / {hitbox}: {f.what} — aplanado");
        }
        return applied;
    }

    [MenuItem("Degelo/Aplanar suelos de las hitboxes del Nivel 1")]
    private static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Hitboxes", "Sal del modo Play primero.", "OK"); return; }
        GameObject root = GameObject.Find(RootName);
        if (root == null) { EditorUtility.DisplayDialog("Hitboxes", $"No encuentro {RootName}.", "OK"); return; }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Aplanar suelos de las hitboxes");
        var report = new StringBuilder();
        int total = 0;
        var done = new HashSet<string>();
        foreach (Fix f in Fixes)
        {
            string key = f.piece + "/" + f.hitbox;
            if (!done.Add(key)) continue;
            Transform piece = root.transform.Find(f.piece);
            Transform h = piece != null ? piece.Find("Hitboxes/" + f.hitbox) : null;
            PolygonCollider2D poly = h != null ? h.GetComponent<PolygonCollider2D>() : null;
            if (poly == null) { report.AppendLine($"  {key}: no está en la escena"); continue; }
            var pts = new List<Vector2>(poly.GetPath(0));
            int n = Apply(f.piece, f.hitbox, pts, report);
            if (n == 0) continue;
            Undo.RecordObject(poly, "Aplanar hitbox");
            poly.SetPath(0, pts.ToArray());
            total += n;
        }
        CompositeCollider2D composite = root.GetComponent<CompositeCollider2D>();
        if (composite != null) composite.GenerateGeometry();
        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("Aplanar hitboxes del Nivel 1:\n" + report);
        EditorUtility.DisplayDialog("Hitboxes", $"Tramos aplanados: {total}.\n\n{report}\nGuarda la escena con Ctrl+S.", "OK");
    }
}
