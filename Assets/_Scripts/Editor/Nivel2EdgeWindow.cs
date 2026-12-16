using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

// Ventana para ajustar a mano el desvanecimiento de los bordes cortados de las piezas del Nivel 2.
// Cada pieza tiene su ancho (0 = sin desvanecer) y qué lados se desvanecen. Siempre se parte del original
// guardado en OriginalesSinSuavizar, así que se puede cambiar las veces que haga falta sin perder calidad.
// Si una pieza se sustituye por un dibujo nuevo, se nota (la imagen no es la última que hizo la ventana)
// y ese dibujo pasa a ser el original.
// Menú: Degelo → Ajustar bordes del Nivel 2
public class Nivel2EdgeWindow : EditorWindow
{
    const string Folder = "Assets/_Sprites/NIVEL 2/CAPA JUGABLE";
    const string BackupFolder = "OriginalesSinSuavizar/_Sprites/NIVEL 2/CAPA JUGABLE";
    const string SettingsFile = "OriginalesSinSuavizar/bordes_nivel2.json";
    const int MinCutLength = 150;   // píxeles en línea recta para contarlo como corte (menos da falsos cortes en la roca)
    const int DefaultWidth = 48, MaxWidth = 300;

    [Serializable]
    private class Piece
    {
        public string name;
        public int width = DefaultWidth;
        public bool top = true, bottom = true, left = true, right = true;
        public string hash;   // imagen que dejó la ventana la última vez

        public bool SameSettings(Piece o) =>
            width == o.width && top == o.top && bottom == o.bottom && left == o.left && right == o.right;
        public Piece Copy() => (Piece)MemberwiseClone();
    }
    [Serializable] private class Settings { public List<Piece> pieces = new List<Piece>(); }

    private Settings saved;                     // lo que tienen ahora las imágenes
    private readonly List<Piece> edited = new List<Piece>();   // lo que se ve en la ventana
    private int allWidth = DefaultWidth;
    private Vector2 scroll;

    [MenuItem("Degelo/Ajustar bordes del Nivel 2")]
    private static void Open() => GetWindow<Nivel2EdgeWindow>("Bordes Nivel 2").minSize = new Vector2(520f, 380f);

    private void OnEnable() { LoadSettings(); FindNewDrawings(); }
    private void OnFocus() => FindNewDrawings();

    // Piezas cuya imagen se ha cambiado por otra desde la última vez: también hay que aplicarles el desvanecimiento
    private readonly HashSet<string> newDrawings = new HashSet<string>();
    private void FindNewDrawings()
    {
        newDrawings.Clear();
        if (saved == null) return;
        foreach (Piece s in saved.pieces)
        {
            string path = $"{Folder}/{s.name}.png";
            if (File.Exists(path) && Hash(path) != s.hash) newDrawings.Add(s.name);
        }
    }

    private void LoadSettings()
    {
        saved = File.Exists(SettingsFile) ? JsonUtility.FromJson<Settings>(File.ReadAllText(SettingsFile)) : new Settings();
        edited.Clear();
        if (!Directory.Exists(Folder)) return;
        foreach (string file in Directory.GetFiles(Folder, "*.png"))
        {
            string name = Path.GetFileNameWithoutExtension(file);
            Piece s = saved.pieces.Find(x => x.name == name);
            edited.Add(s != null ? s.Copy() : new Piece { name = name });
        }
        edited.Sort((a, b) => EditorUtility.NaturalCompare(a.name, b.name));
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox("Ancho = cuánto se desvanece el corte, en píxeles del dibujo. 0 = borde duro, 48 = como el Nivel 1.\n" +
                                "Las casillas eligen qué lados de la pieza se desvanecen. No cambia nada hasta pulsar Aplicar.", MessageType.Info);

        using (new EditorGUILayout.HorizontalScope())
        {
            allWidth = EditorGUILayout.IntSlider("Todas las piezas", allWidth, 0, MaxWidth);
            if (GUILayout.Button("Poner a todas", GUILayout.Width(100f)))
                foreach (Piece p in edited) p.width = allWidth;
        }
        EditorGUILayout.Space();

        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (Piece p in edited)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(p.name + (IsChanged(p) ? " *" : ""), EditorStyles.boldLabel, GUILayout.Width(60f));
                p.width = EditorGUILayout.IntSlider(p.width, 0, MaxWidth);
                if (GUILayout.Button("Ver", GUILayout.Width(40f))) Show(p.name);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(64f);
                p.top = GUILayout.Toggle(p.top, "Arriba", GUILayout.Width(75f));
                p.bottom = GUILayout.Toggle(p.bottom, "Abajo", GUILayout.Width(75f));
                p.left = GUILayout.Toggle(p.left, "Izquierda", GUILayout.Width(85f));
                p.right = GUILayout.Toggle(p.right, "Derecha", GUILayout.Width(75f));
            }
            EditorGUILayout.Space(4f);
        }
        EditorGUILayout.EndScrollView();

        List<Piece> changed = edited.FindAll(IsChanged);
        using (new EditorGUI.DisabledScope(changed.Count == 0 || EditorApplication.isPlaying))
            if (GUILayout.Button(EditorApplication.isPlaying ? "Sal del modo Play para aplicar" : $"Aplicar ({changed.Count} piezas cambiadas)", GUILayout.Height(32f)))
            {
                Apply(changed);
                GUIUtility.ExitGUI();
            }
    }

    private bool IsChanged(Piece p)
    {
        Piece s = saved.pieces.Find(x => x.name == p.name);
        return s == null || newDrawings.Contains(p.name) || !s.SameSettings(p);
    }

    // Selecciona la pieza en la escena y la encuadra
    private static void Show(string name)
    {
        GameObject go = GameObject.Find(name);
        if (go == null) { Debug.LogWarning($"Bordes Nivel 2: \"{name}\" no está en la escena abierta."); return; }
        Selection.activeGameObject = go;
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
    }

    private void Apply(List<Piece> pieces)
    {
        try
        {
            for (int i = 0; i < pieces.Count; i++)
            {
                Piece p = pieces[i];
                EditorUtility.DisplayProgressBar("Bordes del Nivel 2", p.name, (float)i / pieces.Count);
                Process(p);

                // Se guarda pieza a pieza: si algo falla a medias, lo ya hecho queda bien apuntado
                saved.pieces.RemoveAll(x => x.name == p.name);
                saved.pieces.Add(p.Copy());
                newDrawings.Remove(p.name);
                File.WriteAllText(SettingsFile, JsonUtility.ToJson(saved, true));
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
        Debug.Log($"Bordes del Nivel 2: {pieces.Count} piezas actualizadas.");
    }

    private static void Process(Piece p)
    {
        string path = $"{Folder}/{p.name}.png", backup = $"{BackupFolder}/{p.name}.png";
        Directory.CreateDirectory(BackupFolder);

        // Sin copia, o la imagen no es la que dejó la ventana: es un dibujo nuevo y pasa a ser el original
        bool isNew = !File.Exists(backup) || (!string.IsNullOrEmpty(p.hash) && Hash(path) != p.hash);
        if (isNew)
        {
            File.Copy(path, backup, true);
            Debug.Log($"Bordes del Nivel 2: {p.name} es un dibujo nuevo; se usa como original.");
        }

        if (p.width <= 0) File.Copy(backup, path, true);
        else
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                tex.LoadImage(File.ReadAllBytes(backup));
                Color32[] px = tex.GetPixels32();
                int w = tex.width, h = tex.height;
                List<LevelSeamBlender.Cut> cuts = LevelSeamBlender.DetectCuts(px, w, h, MinCutLength);
                // En Unity la fila 0 es la de abajo: lado 0 = abajo, 1 = arriba, 2 = izquierda, 3 = derecha
                cuts.RemoveAll(c => !(c.side == 0 ? p.bottom : c.side == 1 ? p.top : c.side == 2 ? p.left : p.right));
                LevelSeamBlender.Feather(px, w, h, cuts, p.width);
                tex.SetPixels32(px);
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
            finally
            {
                DestroyImmediate(tex);
            }
        }
        p.hash = Hash(path);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
    }

    private static string Hash(string path)
    {
        using (MD5 md5 = MD5.Create())
            return BitConverter.ToString(md5.ComputeHash(File.ReadAllBytes(path))).Replace("-", "");
    }
}