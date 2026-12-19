using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Nivel 2 (16/12): apaga (SetActive false, no borra) el greybox que queda dentro del escenario dibujado
// ("Arte Nivel 2"), porque sus colliders chocarían con las hitboxes nuevas y sus cuadrados tapan el dibujo.
// Solo toca objetos llamados PlataformaAlta*, ZonaMuerte*, pared* y Square*/Cuadrado* sin scripts propios,
// cuyo rectángulo cabe entero dentro del escenario. No toca checkpoints, pingüinos, plataformas que se caen,
// cubos de aterrizaje, zonas de caída segura, entrada ni la zona de reaparición.
// Para volver a encenderlos: Degelo → Encender greybox del Nivel 2.
public static class Nivel2GreyboxOff
{
    const string RootName = "Arte Nivel 2";
    const string Marca = "[greybox N2 apagado]";

    [MenuItem("Degelo/Apagar greybox bajo el escenario del Nivel 2")]
    static void Apagar()
    {
        GameObject root = GameObject.Find(RootName);
        if (root == null) { EditorUtility.DisplayDialog("Nivel 2", "Primero: Degelo → Montar escenario del Nivel 2.", "OK"); return; }
        Bounds art = new Bounds(root.transform.position, Vector3.zero);
        bool first = true;
        foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>())
        {
            if (first) { art = sr.bounds; first = false; } else art.Encapsulate(sr.bounds);
        }
        art.Expand(new Vector3(1f, 1f, 1000f));

        var sb = new StringBuilder();
        int n = 0;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (t == null || !t.gameObject.activeInHierarchy) continue;
            string name = t.name;
            bool greybox = name.StartsWith("PlataformaAlta") || name.StartsWith("ZonaMuerte") || name.StartsWith("pared")
                           || ((name.StartsWith("Square") || name.StartsWith("Cuadrado")) && t.GetComponents<MonoBehaviour>().Length == 0);
            if (!greybox) continue;
            Bounds b;
            var r = t.GetComponent<Renderer>();
            var c = t.GetComponent<Collider2D>();
            if (r != null) b = r.bounds; else if (c != null) b = c.bounds; else continue;
            if (!art.Contains(b.min) || !art.Contains(b.max)) continue;
            Undo.RecordObject(t.gameObject, "Apagar greybox");
            t.gameObject.SetActive(false);
            sb.AppendLine(" - " + name);
            n++;
            EditorUtility.SetDirty(t.gameObject);
            // se apunta para poder encenderlos luego
            Nivel2GreyboxState.Add(t.gameObject);
        }
        EditorSceneManager.MarkSceneDirty(root.scene);
        EditorSceneManager.SaveScene(root.scene);
        Debug.Log($"Nivel 2: apagados {n} objetos de greybox dentro del escenario:\n{sb}");
    }

    [MenuItem("Degelo/Encender greybox del Nivel 2")]
    static void Encender()
    {
        int n = Nivel2GreyboxState.RestoreAll();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log($"Nivel 2: encendidos {n} objetos de greybox.");
    }
}

// Guarda en la escena (objeto oculto en el editor) la lista de lo que se apagó
public static class Nivel2GreyboxState
{
    const string HolderName = "_GreyboxApagadoN2";
    static GreyboxList Holder(bool create)
    {
        foreach (var l in Resources.FindObjectsOfTypeAll<GreyboxList>())
            if (l.gameObject.scene.IsValid() && !EditorUtility.IsPersistent(l)) return l;
        if (!create) return null;
        var go = new GameObject(HolderName);
        go.tag = "EditorOnly";
        return go.AddComponent<GreyboxList>();
    }
    public static void Add(GameObject g) { var h = Holder(true); if (!h.items.Contains(g)) h.items.Add(g); EditorUtility.SetDirty(h); }
    public static int RestoreAll()
    {
        var h = Holder(false); if (h == null) return 0;
        int n = 0;
        foreach (var g in h.items) if (g != null) { Undo.RecordObject(g, "Encender greybox"); g.SetActive(true); n++; }
        Undo.DestroyObjectImmediate(h.gameObject);
        return n;
    }
}
