using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Guardado de la partida (PlayerPrefs, en JSON). Se guarda al tocar un checkpoint:
//  - nivel y checkpoint,
//  - pingüinos de la mochila (especie, infiltrado, anomalías...) y el siguiente número de pingüino,
//  - rasgos desbloqueados,
//  - qué pingüinos de los niveles ya están rescatados (para que no vuelvan a salir) y checkpoints visitados.
// Lo lee MainMenuStartup al abrir el juego.
public static class SaveGame
{
    private const string Key = "degelo_save";

    [Serializable]
    private class RescuedEntry
    {
        public string pickupKey;
        public int penguinId;
    }

    [Serializable]
    private class Data
    {
        public string scene;
        public Vector2 checkpointPos;
        public List<PenguinData> penguins = new List<PenguinData>();
        public int nextId = 1;
        public List<PenguinTrait> traits = new List<PenguinTrait>();
        public List<RescuedEntry> rescued = new List<RescuedEntry>();
        public List<string> visitedCheckpoints = new List<string>();
        public int dialogues;   // diálogos del cientista ya dados
        public bool contagionExplained;
        public bool firstInfiltrator;   // ya salió el primer infiltrado
    }

    public static bool HasSave => PlayerPrefs.HasKey(Key);
    public static string SavedScene => Load()?.scene ?? "";

    // Identificador estable de un objeto del nivel: escena + posición redondeada
    public static string KeyFor(string scene, Vector3 pos) => $"{scene}@{Mathf.RoundToInt(pos.x * 10)},{Mathf.RoundToInt(pos.y * 10)}";

    private static Data Load()
    {
        if (!PlayerPrefs.HasKey(Key)) return null;
        try { return JsonUtility.FromJson<Data>(PlayerPrefs.GetString(Key)); }
        catch { return null; }
    }

    public static void Save(PlayerRespawn player, Checkpoint checkpoint)
    {
        Data old = Load();
        Data d = new Data
        {
            scene = SceneManager.GetActiveScene().name,
            checkpointPos = checkpoint.SpawnPosition,
            dialogues = ScientistDialog.Progress,
            contagionExplained = ScientistDialog.ContagionExplained,
            firstInfiltrator = InfiltratorRules.FirstInfiltratorDone
        };

        Backpack backpack = player.GetComponent<Backpack>();
        if (backpack != null)
        {
            d.penguins = new List<PenguinData>(backpack.Penguins);
            d.nextId = backpack.NextId;
        }
        TraitUnlocks traits = player.GetComponent<TraitUnlocks>();
        if (traits != null) d.traits = new List<PenguinTrait>(traits.Unlocked);

        // Rescates: los de este nivel se miran ahora; los de otros niveles se conservan si el pingüino sigue en la mochila
        HashSet<int> inBackpack = new HashSet<int>();
        foreach (PenguinData p in d.penguins) inBackpack.Add(p.Id);
        foreach (PenguinPickup pickup in UnityEngine.Object.FindObjectsByType<PenguinPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (pickup.RescuedPenguin != null && inBackpack.Contains(pickup.RescuedPenguin.Id))
                d.rescued.Add(new RescuedEntry { pickupKey = pickup.SaveKey, penguinId = pickup.RescuedPenguin.Id });
        if (old != null)
            foreach (RescuedEntry e in old.rescued)
                if (!e.pickupKey.StartsWith(d.scene + "@") && inBackpack.Contains(e.penguinId)) d.rescued.Add(e);

        // Checkpoints visitados de este nivel (y los de otros niveles que ya estaban guardados)
        foreach (Checkpoint cp in UnityEngine.Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None))
            if (cp.Visited) d.visitedCheckpoints.Add(cp.SaveKey);
        if (old != null)
            foreach (string k in old.visitedCheckpoints)
                if (!k.StartsWith(d.scene + "@")) d.visitedCheckpoints.Add(k);

        PlayerPrefs.SetString(Key, JsonUtility.ToJson(d));
        PlayerPrefs.Save();
    }

    // Aplica el guardado al nivel ya cargado: jugador en su checkpoint, mochila, rasgos y rescates
    public static void Apply()
    {
        Data d = Load();
        if (d == null || d.scene != SceneManager.GetActiveScene().name) return;

        PlayerRespawn player = UnityEngine.Object.FindAnyObjectByType<PlayerRespawn>();
        if (player == null) return;
        // Las partidas de antes de los diálogos no tienen el número: vale cuántos checkpoints se visitaron
        ScientistDialog.Progress = Mathf.Max(d.dialogues, d.visitedCheckpoints.Count);
        ScientistDialog.ContagionExplained = d.contagionExplained;
        InfiltratorRules.FirstInfiltratorDone = d.firstInfiltrator;

        HashSet<string> visited = new HashSet<string>(d.visitedCheckpoints);
        Checkpoint best = null;
        float bestDist = float.MaxValue;
        foreach (Checkpoint cp in UnityEngine.Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None))
        {
            if (visited.Contains(cp.SaveKey)) cp.MarkVisited();
            float dist = (cp.SpawnPosition - d.checkpointPos).sqrMagnitude;
            if (dist < bestDist) { bestDist = dist; best = cp; }
        }
        if (best != null)
        {
            best.MarkVisited();
            player.PlaceAtCheckpoint(best);
        }

        TraitUnlocks traits = player.GetComponent<TraitUnlocks>();
        if (traits != null) foreach (PenguinTrait t in d.traits) traits.Unlock(t);

        Backpack backpack = player.GetComponent<Backpack>();
        if (backpack == null) return;
        backpack.RestoreFrom(d.penguins, d.nextId);

        // Los pingüinos de este nivel que ya están en la mochila no vuelven a salir
        Dictionary<int, PenguinData> byId = new Dictionary<int, PenguinData>();
        foreach (PenguinData p in backpack.Penguins) byId[p.Id] = p;
        Dictionary<string, int> rescued = new Dictionary<string, int>();
        foreach (RescuedEntry e in d.rescued) rescued[e.pickupKey] = e.penguinId;
        foreach (PenguinPickup pickup in UnityEngine.Object.FindObjectsByType<PenguinPickup>(FindObjectsSortMode.None))
            if (rescued.TryGetValue(pickup.SaveKey, out int id) && byId.TryGetValue(id, out PenguinData penguin))
                pickup.RestoreRescued(backpack, penguin);
    }

    public static void Clear()
    {
        ScientistDialog.Progress = 0;
        ScientistDialog.ContagionExplained = false;
        InfiltratorRules.FirstInfiltratorDone = false;
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}
