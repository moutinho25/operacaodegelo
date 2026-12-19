#if UNITY_EDITOR || DEVELOPMENT_BUILD
#define PRUEBAS
#endif
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Momento de prueba del análisis y la purga: F8 durante el juego, o el menú Degelo → Probar análisis y purga.
// Abre la mochila con un pingüino de cada especie: tres sanos y cuatro infiltrados (ojos, respiración, garras y todo),
// repartidos al azar cada vez y con todos los rasgos desbloqueados. Al cerrar la mochila vuelve la de verdad.
// No existe en la build final (solo en el editor y en las builds de desarrollo).
public class InspectionTest : MonoBehaviour
{
    public const string StartKey = "degelo_probar_analisis";   // lo pone el menú del editor antes de dar a Play
    private const int FirstTestId = 9001;

    public static bool Active { get; private set; }

#if PRUEBAS
    private bool waiting;
    private Backpack backpack;
    private BackpackUI ui;
    private List<PenguinData> saved;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        Active = false;
        GameObject go = new GameObject("Prueba de análisis (F8)");
        DontDestroyOnLoad(go);
        InspectionTest test = go.AddComponent<InspectionTest>();
        test.waiting = PlayerPrefs.GetInt(StartKey, 0) == 1;
        PlayerPrefs.DeleteKey(StartKey);
    }

    private void Update()
    {
        if (Active)
        {
            if (ui == null || !ui.IsOpen) End();
            return;
        }
        if (Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame) waiting = true;
        if (waiting && TryBegin()) waiting = false;   // espera a que se cierre el menú o acabe el paso de nivel
    }

    private bool TryBegin()
    {
        if (PauseMenu.AnyOpen || LevelTransition.Busy || ScientistDialog.Busy) return false;
        ui = FindAnyObjectByType<BackpackUI>();
        if (ui == null || ui.backpack == null || ui.IsOpen) return false;
        PlayerRespawn player = ui.backpack.GetComponent<PlayerRespawn>();
        if (player != null && player.IsDead) return false;
        backpack = ui.backpack;

        saved = new List<PenguinData>(backpack.Penguins);
        foreach (PenguinData p in saved) backpack.RemovePenguin(p);

        // Casos: {ojos, respiración, garras}
        List<bool[]> cases = new List<bool[]>
        {
            null, null, null,
            new[] { true, false, false }, new[] { false, true, false }, new[] { false, false, true }, new[] { true, true, true },
        };
        PenguinSpecies[] species =
        {
            PenguinSpecies.Adelie, PenguinSpecies.Chinstrap, PenguinSpecies.Macaroni, PenguinSpecies.Gentoo,
            PenguinSpecies.King, PenguinSpecies.Magellanic, PenguinSpecies.Rockhopper,
        };
        List<PenguinData> test = new List<PenguinData>();
        for (int i = 0; i < species.Length; i++)
        {
            int pick = Random.Range(0, cases.Count);
            PenguinData penguin = new PenguinData(FirstTestId + i, species[i]);
            if (cases[pick] != null) penguin.MakeInfiltrator(cases[pick]);
            cases.RemoveAt(pick);
            test.Add(penguin);
        }
        backpack.RestoreFrom(test, backpack.NextId);

        Active = true;
        ui.Open();
        return true;
    }

    private void End()
    {
        Active = false;
        if (backpack == null) return;   // se cambió de escena: la mochila de prueba ya no existe
        foreach (PenguinData p in new List<PenguinData>(backpack.Penguins))
            if (p.Id >= FirstTestId) backpack.RemovePenguin(p);
        backpack.RestoreFrom(saved, backpack.NextId);
    }
#endif
}