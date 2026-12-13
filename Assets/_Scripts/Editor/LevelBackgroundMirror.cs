using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Fondo de arriba en espejo hacia abajo (13/12, a petición del usuario): copia los dibujos de Fondo1 (Izquierda y
// Derecha), los voltea en vertical (flipY) y los pone justo debajo, como un reflejo, para que el fondo siga hacia
// abajo. Las copias son hijas de Fondo1: se mueven con su mismo parallax y sin junta que se desplace.
// Los PNG _suave tienen el borde de abajo difuminado (128 px): el eje del espejo se pone en medio de ese
// difuminado, así el borde difuminado del original y el de la copia se solapan y se funden.
// Se puede repetir: borra las copias anteriores. Lo llama también "Colocar fondos del Nivel 1".
// Menú: Degelo → Fondo de arriba en espejo hacia abajo
public static class LevelBackgroundMirror
{
    const string Fondo1Name = "Fondo1";
    const string Suffix = " (espejo)";
    const float FeatherPixels = 128f;   // difuminado de los bordes de los _suave (LevelBackgroundSetup)

    [MenuItem("Degelo/Fondo de arriba en espejo hacia abajo")]
    private static void Menu()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Fondo en espejo", "Sal del modo Play primero.", "OK"); return; }
        GameObject fondo1 = GameObject.Find(Fondo1Name);
        if (fondo1 == null)
        {
            EditorUtility.DisplayDialog("Fondo en espejo", "No encuentro Fondo1. Pulsa antes Degelo → Colocar fondos del Nivel 1.", "OK");
            return;
        }
        string info = Build(fondo1);
        Selection.activeGameObject = fondo1;
        EditorUtility.DisplayDialog("Fondo en espejo", info + "\n\nGuarda la escena con Ctrl+S.", "OK");
    }

    public static string Build(GameObject fondo1)
    {
        Undo.SetCurrentGroupName("Fondo de arriba en espejo");

        // Quitar copias anteriores
        var old = new List<GameObject>();
        foreach (Transform c in fondo1.transform) if (c.name.EndsWith(Suffix)) old.Add(c.gameObject);
        foreach (GameObject o in old) Undo.DestroyObjectImmediate(o);

        // Originales y eje común (media de sus bordes de abajo, subida a la mitad del difuminado)
        var originals = new List<SpriteRenderer>();
        foreach (Transform c in fondo1.transform)
        {
            SpriteRenderer sr = c.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null) originals.Add(sr);
        }
        if (originals.Count == 0) return "Fondo1 no tiene dibujos.";

        float axis = 0f;
        foreach (SpriteRenderer sr in originals)
        {
            float scaleY = Mathf.Abs(sr.transform.lossyScale.y);
            float bottom = sr.transform.position.y + sr.sprite.bounds.min.y * scaleY;
            axis += bottom + FeatherPixels * 0.5f / sr.sprite.pixelsPerUnit * scaleY;
        }
        axis /= originals.Count;

        float lowest = float.MaxValue;
        foreach (SpriteRenderer sr in originals)
        {
            GameObject copy = new GameObject(sr.name + Suffix);
            Undo.RegisterCreatedObjectUndo(copy, "Fondo en espejo");
            copy.transform.SetParent(fondo1.transform, false);
            copy.transform.localRotation = sr.transform.localRotation;
            copy.transform.localScale = sr.transform.localScale;
            // Posición reflejada respecto al eje (el sprite tiene el pivote en el centro)
            Vector3 p = sr.transform.position;
            float centerY = p.y + sr.sprite.bounds.center.y * Mathf.Abs(sr.transform.lossyScale.y);
            float mirroredCenter = 2f * axis - centerY;
            copy.transform.position = new Vector3(p.x, p.y + (mirroredCenter - centerY), p.z);

            SpriteRenderer c = copy.AddComponent<SpriteRenderer>();
            c.sprite = sr.sprite;
            c.flipX = sr.flipX;
            c.flipY = !sr.flipY;
            c.color = sr.color;
            c.sharedMaterial = sr.sharedMaterial;
            c.sortingLayerID = sr.sortingLayerID;
            c.sortingOrder = sr.sortingOrder - 2;   // debajo del original: su borde difuminado queda encima
            c.maskInteraction = sr.maskInteraction;
            lowest = Mathf.Min(lowest, c.bounds.min.y);
        }

        EditorSceneManager.MarkSceneDirty(fondo1.scene);
        return $"Hecho: {originals.Count} dibujos de Fondo1 copiados en espejo hacia abajo (eje en y = {axis:0.00}; " +
               $"ahora el Fondo1 llega hasta y = {lowest:0.00}).";
    }
}
