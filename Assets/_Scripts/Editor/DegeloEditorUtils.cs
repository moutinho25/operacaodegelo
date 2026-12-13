using System.IO;
using UnityEditor;
using UnityEngine;

// Funciones compartidas por los menús "Degelo" del editor (no va en el juego).
public static class DegeloEditorUtils
{
    // Zoom de la cámara del juego (CameraFollow.cameraSize manda sobre el Size de la cámara)
    public static float GetCameraSize()
    {
        CameraFollow follow = Object.FindAnyObjectByType<CameraFollow>(FindObjectsInactive.Include);
        if (follow != null) return follow.cameraSize;
        if (Camera.main != null && Camera.main.orthographic) return Camera.main.orthographicSize;
        return 3f;
    }

    // Crea un hijo con un SpriteRenderer (con Undo)
    public static GameObject CreateSpriteLayer(Transform parent, string name, Sprite sprite, int order)
    {
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Crear capa");
        go.transform.SetParent(parent, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return go;
    }

    // Pone un objeto nuevo en la misma escena que otro (por si hay varias escenas abiertas)
    public static void MoveToSceneOf(GameObject go, GameObject sceneObject)
    {
        if (go.scene != sceneObject.scene)
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sceneObject.scene);
    }

    // Lee los píxeles de un PNG directamente del archivo (la fila 0 es la de ABAJO)
    public static Color32[] ReadPixels(string path, out int width, out int height)
    {
        Texture2D tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes(path));
        Color32[] pixels = tex.GetPixels32();
        width = tex.width;
        height = tex.height;
        Object.DestroyImmediate(tex);
        return pixels;
    }
}
