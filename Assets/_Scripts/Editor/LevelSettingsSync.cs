using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Lo que se cambia en el Nivel 1 pasa solo al Nivel 2 al guardar (Ctrl+S).
// Solo pasa lo que ha CAMBIADO desde el último guardado: las diferencias que ya había entre niveles se respetan.
// Qué pasa: ajustes del Jugador (scripts, física y sus hijos), la cámara, "Sonido" y la interfaz (valores y posiciones).
// Qué NO pasa: el escenario, la posición del Jugador, objetos nuevos o borrados, referencias a objetos de la escena
// y lo propio de cada nivel (PerLevel).
// Menús: Degelo → Pasar cambios del Nivel 1 al Nivel 2 (encender/apagar) y Copiar TODOS los ajustes del Nivel 1 al Nivel 2.
[InitializeOnLoad]
public static class LevelSettingsSync
{
    const string SourcePath = "Assets/_Scenes/Nivel1.unity";
    const string TargetPath = "Assets/_Scenes/Nivel2.unity";
    const string TogglePath = "Degelo/Pasar cambios del Nivel 1 al Nivel 2";
    const string ToggleKey = "Degelo_SyncNiveles";
    const string SnapshotKey = "Degelo_SyncNiveles_Foto";       // SessionState: valores en el último guardado
    const string PendingKey = "Degelo_SyncNiveles_Pendiente";   // SessionState: cambios que faltan por pasar
    const char Sep = '|';

    // Propio de cada nivel: "Componente.campo" (por el principio)
    static readonly string[] PerLevel =
    {
        "CameraFollow.limit", "CameraFollow.visibleMargin", "CameraFollow.min", "CameraFollow.max",
        "GameAudio.levelMusic", "GameAudio.ambienceClip", "PlayerRespawn.currentCheckpoint", "PlayerRespawn.isDead",
        "Backpack.penguins", "TraitUnlocks.unlocked",
    };

    [Serializable] class Snapshot { public List<string> keys = new List<string>(); public List<string> values = new List<string>(); }

    static bool Enabled => EditorPrefs.GetBool(ToggleKey, true);

    static LevelSettingsSync()
    {
        EditorSceneManager.sceneOpened += (scene, mode) => { if (scene.path == SourcePath) TakeSnapshot(scene); };
        EditorSceneManager.sceneSaved += HandleSaved;
        EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) ApplyPending(); };
        EditorApplication.delayCall += () =>
        {
            Scene s = SceneManager.GetSceneByPath(SourcePath);
            if (!EditorApplication.isPlayingOrWillChangePlaymode && s.isLoaded && SessionState.GetString(SnapshotKey, "") == "")
                TakeSnapshot(s);
            ApplyPending();
        };
    }

    [MenuItem(TogglePath)]
    static void Toggle() => EditorPrefs.SetBool(ToggleKey, !Enabled);

    [MenuItem(TogglePath, true)]
    static bool ToggleValidate() { Menu.SetChecked(TogglePath, Enabled); return true; }

    [MenuItem("Degelo/Copiar TODOS los ajustes del Nivel 1 al Nivel 2")]
    static void CopyAll()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Niveles", "Sal del modo Play primero.", "OK"); return; }
        if (!EditorUtility.DisplayDialog("Copiar ajustes",
            "El Nivel 2 quedará con los mismos ajustes de jugador, cámara, sonido e interfaz que el Nivel 1. Se pierden los que tenía distintos (estamina, agarre...).\n\nNo toca el escenario ni los límites de la cámara.",
            "Copiar", "Cancelar")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Apply(null);
    }

    // ---------- Detectar cambios ----------

    static void HandleSaved(Scene scene)
    {
        if (scene.path != SourcePath) return;
        Dictionary<string, string> now = ReadAll(scene);
        Dictionary<string, string> before = LoadSnapshot();
        SaveSnapshot(now);
        if (!Enabled || before == null) return;

        // Se suman a los que ya estuvieran esperando
        HashSet<string> changed = new HashSet<string>(SessionState.GetString(PendingKey, "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries));
        foreach (KeyValuePair<string, string> kv in now)
        {
            bool known = before.TryGetValue(kv.Key, out string old);
            // Un elemento nuevo de una lista también es un cambio; un campo nuevo del código, no
            if (known ? old != kv.Value : kv.Key.Contains(".Array.data[")) changed.Add(kv.Key);
        }
        if (changed.Count == 0) return;
        SessionState.SetString(PendingKey, string.Join("\n", changed));
        EditorApplication.delayCall += ApplyPending;   // fuera del guardado
    }

    static void ApplyPending()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;   // se hará al salir de Play
        string pending = SessionState.GetString(PendingKey, "");
        if (pending == "") return;
        SessionState.EraseString(PendingKey);
        Apply(new HashSet<string>(pending.Split('\n')));
    }

    // ---------- Pasar al Nivel 2 ----------

    // keys = null: todo
    static void Apply(HashSet<string> keys)
    {
        Scene active = SceneManager.GetActiveScene();
        Scene source = Open(SourcePath, out bool closeSource);
        Scene target = Open(TargetPath, out bool closeTarget);
        bool targetWasDirty = target.isDirty;

        Dictionary<string, Component> from = Collect(source);
        Dictionary<string, Component> to = Collect(target);
        List<string> log = new List<string>();

        foreach (KeyValuePair<string, Component> kv in from)
        {
            if (!to.TryGetValue(kv.Key, out Component dstComponent)) continue;
            SerializedObject dst = new SerializedObject(dstComponent);
            bool any = false;
            foreach (SerializedProperty p in Leaves(kv.Value))
            {
                string key = kv.Key + Sep + p.propertyPath;
                if (keys != null && !keys.Contains(key)) continue;
                SerializedProperty q = dst.FindProperty(p.propertyPath);
                if (q == null || q.propertyType != p.propertyType) continue;
                // null = referencia a un objeto de la escena: cada nivel tiene los suyos, no se toca
                string value = ValueOf(p), old = ValueOf(q);
                if (value == null || old == null || value == old) continue;

                if (p.propertyType == SerializedPropertyType.ArraySize) q.intValue = p.intValue;
                else dst.CopyFromSerializedProperty(p);
                any = true;
                if (!p.propertyPath.Contains(".Array.")) log.Add($"{dstComponent.name} · {dstComponent.GetType().Name}.{p.propertyPath} = {value}");
            }
            if (!any) continue;
            dst.ApplyModifiedPropertiesWithoutUndo();
            if (log.Count == 0 || !log[log.Count - 1].Contains(dstComponent.GetType().Name)) log.Add($"{dstComponent.name} · {dstComponent.GetType().Name} (listas)");
        }

        if (log.Count > 0)
        {
            EditorSceneManager.MarkSceneDirty(target);
            // Si el Nivel 2 ya estaba abierto con cambios sin guardar, los guarda el usuario
            if (targetWasDirty) log.Add("El Nivel 2 tenía cambios sin guardar: pulsa Ctrl+S para guardarlo.");
            else EditorSceneManager.SaveScene(target);
            Debug.Log($"Nivel 1 → Nivel 2: {log.Count} cambios pasados.\n" + string.Join("\n", log));
        }

        if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
        if (closeTarget) EditorSceneManager.CloseScene(target, true);
        if (closeSource) EditorSceneManager.CloseScene(source, true);
    }

    static Scene Open(string path, out bool close)
    {
        Scene s = SceneManager.GetSceneByPath(path);
        close = !(s.IsValid() && s.isLoaded);
        return close ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : s;
    }

    // ---------- Qué se mira ----------

    // Componentes que se sincronizan, por "ruta|tipo". Los repetidos (misma ruta y tipo) se dejan fuera: no se sabría cuál es cuál.
    static Dictionary<string, Component> Collect(Scene scene)
    {
        Dictionary<string, Component> found = new Dictionary<string, Component>();
        HashSet<string> repeated = new HashSet<string>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (PlayerController pc in root.GetComponentsInChildren<PlayerController>(true)) AddTree(pc.transform, "Jugador", found, repeated);
            foreach (CameraFollow cam in root.GetComponentsInChildren<CameraFollow>(true)) AddOwn(cam.transform, "Cámara", found, repeated);
            foreach (GameAudio audio in root.GetComponentsInChildren<GameAudio>(true)) AddOwn(audio.transform, "Sonido", found, repeated);
            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
                if (canvas.isRootCanvas) AddTree(canvas.transform, "UI/" + canvas.name, found, repeated);
        }
        foreach (string key in repeated) found.Remove(key);
        return found;
    }

    static void AddTree(Transform root, string rootName, Dictionary<string, Component> found, HashSet<string> repeated)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            string path = rootName;
            string tail = "";
            for (Transform p = t; p != root; p = p.parent) tail = "/" + p.name + tail;
            Add(t, path + tail, t != root, found, repeated);   // la posición del objeto principal es de cada nivel
        }
    }

    static void AddOwn(Transform t, string name, Dictionary<string, Component> found, HashSet<string> repeated) => Add(t, name, false, found, repeated);

    static void Add(Transform t, string path, bool withTransform, Dictionary<string, Component> found, HashSet<string> repeated)
    {
        foreach (Component c in t.GetComponents<Component>())
        {
            if (c == null || (c is Transform && !withTransform)) continue;
            string key = path + Sep + c.GetType().Name;
            if (found.ContainsKey(key)) repeated.Add(key);
            else found.Add(key, c);
        }
    }

    // Valores sueltos de un componente (números, textos, colores, imágenes...), sin lo interno de Unity ni lo propio del nivel
    static IEnumerable<SerializedProperty> Leaves(Component c)
    {
        string type = c.GetType().Name;
        SerializedProperty p = new SerializedObject(c).GetIterator();
        bool enter = true;
        while (p.Next(enter))
        {
            enter = p.propertyType == SerializedPropertyType.Generic;
            if (p.depth == 0 && Skip(type, p.name)) { enter = false; continue; }
            if (!enter) yield return p;
        }
    }

    static bool Skip(string type, string name)
    {
        switch (name)
        {
            case "m_ObjectHideFlags": case "m_CorrespondingSourceObject": case "m_PrefabInstance": case "m_PrefabAsset":
            case "m_GameObject": case "m_Script": case "m_Father": case "m_Children": case "m_RootOrder":
            case "m_EditorHideFlags": case "m_EditorClassIdentifier": case "m_LocalEulerAnglesHint":
                return true;
        }
        foreach (string s in PerLevel)
            if ((type + "." + name).StartsWith(s, StringComparison.Ordinal)) return true;
        return false;
    }

    // Valor como texto, para comparar. null = no se sincroniza (referencias a objetos de la escena, tipos raros)
    static string ValueOf(SerializedProperty p)
    {
        CultureInfo inv = CultureInfo.InvariantCulture;
        switch (p.propertyType)
        {
            case SerializedPropertyType.Integer: return p.longValue.ToString(inv);
            case SerializedPropertyType.LayerMask:
            case SerializedPropertyType.Character:
            case SerializedPropertyType.ArraySize:
            case SerializedPropertyType.Enum: return p.intValue.ToString(inv);
            case SerializedPropertyType.Boolean: return p.boolValue ? "sí" : "no";
            case SerializedPropertyType.Float: return p.doubleValue.ToString("R", inv);
            case SerializedPropertyType.String: return p.stringValue;
            case SerializedPropertyType.Color: return p.colorValue.ToString("F4", inv);
            case SerializedPropertyType.Vector2: return p.vector2Value.ToString("F5", inv);
            case SerializedPropertyType.Vector3: return p.vector3Value.ToString("F5", inv);
            case SerializedPropertyType.Vector4: return p.vector4Value.ToString("F5", inv);
            case SerializedPropertyType.Quaternion: return p.quaternionValue.ToString("F5", inv);
            case SerializedPropertyType.Rect: return p.rectValue.ToString("F5", inv);
            case SerializedPropertyType.ObjectReference:
                UnityEngine.Object o = p.objectReferenceValue;
                if (o == null) return "(vacío)";
                if (!EditorUtility.IsPersistent(o)) return null;
                return AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out string guid, out long id) ? $"{o.name} ({guid}:{id})" : null;
            default: return null;
        }
    }

    // ---------- Foto de los valores ----------

    static Dictionary<string, string> ReadAll(Scene scene)
    {
        Dictionary<string, string> all = new Dictionary<string, string>();
        foreach (KeyValuePair<string, Component> kv in Collect(scene))
            foreach (SerializedProperty p in Leaves(kv.Value))
            {
                string v = ValueOf(p);
                if (v != null) all[kv.Key + Sep + p.propertyPath] = v;
            }
        return all;
    }

    static void TakeSnapshot(Scene scene) => SaveSnapshot(ReadAll(scene));

    static void SaveSnapshot(Dictionary<string, string> values)
    {
        Snapshot s = new Snapshot();
        foreach (KeyValuePair<string, string> kv in values) { s.keys.Add(kv.Key); s.values.Add(kv.Value); }
        SessionState.SetString(SnapshotKey, JsonUtility.ToJson(s));
    }

    static Dictionary<string, string> LoadSnapshot()
    {
        string json = SessionState.GetString(SnapshotKey, "");
        if (json == "") return null;
        Snapshot s = JsonUtility.FromJson<Snapshot>(json);
        Dictionary<string, string> d = new Dictionary<string, string>();
        for (int i = 0; i < s.keys.Count; i++) d[s.keys[i]] = s.values[i];
        return d;
    }
}
