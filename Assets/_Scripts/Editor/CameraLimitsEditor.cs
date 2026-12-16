using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tiradores para ajustar CameraLimits en la vista Scene, y el menú que lo crea con el tamaño del nivel.
[CustomEditor(typeof(CameraLimits)), CanEditMultipleObjects]
public class CameraLimitsEditor : Editor
{
    private readonly BoxBoundsHandle handle = new BoxBoundsHandle
        { axes = PrimitiveBoundsHandle.Axes.X | PrimitiveBoundsHandle.Axes.Y, handleColor = Color.yellow, wireframeColor = Color.clear };

    private void OnSceneGUI()
    {
        var limits = (CameraLimits)target;
        handle.center = limits.transform.position;
        handle.size = limits.size;
        EditorGUI.BeginChangeCheck();
        handle.DrawHandle();
        if (!EditorGUI.EndChangeCheck()) return;

        Undo.RecordObjects(new Object[] { limits, limits.transform }, "Ajustar límites de cámara");
        limits.transform.position = new Vector3(handle.center.x, handle.center.y, limits.transform.position.z);
        limits.size = new Vector2(Mathf.Max(1f, handle.size.x), Mathf.Max(1f, handle.size.y));
    }

    [MenuItem("Degelo/Crear límites de cámara")]
    private static void Create()
    {
        const string title = "Límites de cámara";
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog(title, "Sal del modo Play primero.", "OK"); return; }

        var go = new GameObject(title);
        var limits = go.AddComponent<CameraLimits>();
        if (Object.FindObjectsByType<CameraLimits>(FindObjectsInactive.Exclude).Length == 1)
        {
            // El primero cubre todas las piezas del nivel (en el Nivel 2, también el pozo por el que se entra)
            bool any = false;
            Bounds all = new Bounds();
            foreach (string rootName in new[] { "Arte Escenario 3", "Arte Nivel 2" })
            {
                GameObject root = GameObject.Find(rootName);
                if (root == null) continue;
                foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (!sr.enabled || sr.sprite == null) continue;
                    if (!any) { all = sr.bounds; any = true; }
                    else all.Encapsulate(sr.bounds);
                }
            }
            if (any)
            {
                go.transform.position = new Vector3(all.center.x, all.center.y, 0f);
                limits.size = all.size;
            }
        }
        else if (SceneView.lastActiveSceneView != null)
        {
            Vector3 p = SceneView.lastActiveSceneView.pivot;   // los siguientes, en el centro de la vista
            go.transform.position = new Vector3(p.x, p.y, 0f);
        }

        Undo.RegisterCreatedObjectUndo(go, title);
        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        if (SceneView.lastActiveSceneView != null)
            SceneView.lastActiveSceneView.Frame(new Bounds(go.transform.position, limits.size), false);
    }
}