using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Mochila con mando o flechas (18/12): el analógico o la cruceta pasan de un pingüino a otro, A lo abre y B cierra la mochila.
// Con el ratón, todo sigue igual. Dentro del análisis manda PenguinInspectionMachine.
public partial class BackpackUI
{
    [Header("Mando y flechas")]
    [Tooltip("Color del borde del pingüino al que apunta el mando.")]
    public Color cursorColor = new Color(0.35f, 1f, 1f, 1f);
    [Tooltip("Grosor del borde (píxeles).")]
    [Min(1f)] public float cursorWidth = 7f;
    public string padHelp = "Analógico: escolher     {X} analisar     {O} fechar";
    public string keysHint = "Setas ou rato: escolher     Enter: analisar     Tab: fechar";

    // La mochila se acaba de cerrar: la misma tecla (Esc) no abre la pausa
    public static int ClosedFrame { get; private set; } = -10;

    private PenguinData cursor;        // pingüino al que se apunta (null = se usa el ratón)
    private Vector2 lastDirection;
    private int inspectingFrame = -10;
    private TextMeshProUGUI navHint;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetNavigation() => ClosedFrame = -10;

    private void StartNavigation()
    {
        cursor = null;
        lastDirection = GameInput.PadDirection();
        inspectingFrame = Time.frameCount;
        if (navHint != null) return;
        navHint = new GameObject("Ayuda", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        RectTransform r = navHint.rectTransform;
        r.SetParent(panel.transform, false);
        r.anchorMin = new Vector2(0f, 0f);
        r.anchorMax = new Vector2(1f, 0f);
        r.pivot = new Vector2(0.5f, 0f);
        r.anchoredPosition = new Vector2(0f, 14f);
        r.sizeDelta = new Vector2(0f, 40f);
        navHint.fontSize = 26f;
        navHint.fontStyle = FontStyles.Bold;
        navHint.alignment = TextAlignmentOptions.Center;
        navHint.raycastTarget = false;
    }

    private void UpdateNavigation()
    {
        if (!IsOpen || !panel.activeInHierarchy) return;
        Vector2 direction = GameInput.PadDirection();
        Vector2 before = lastDirection;
        lastDirection = direction;

        if (PenguinInspectionUI.Showing) { inspectingFrame = Time.frameCount; return; }
        PadIcons.SetText(navHint, GameInput.UsingGamepad ? padHelp : keysHint);
        navHint.enabled = true;
        if (Time.frameCount <= inspectingFrame + 1) return;   // la tecla que cerró el análisis no cuenta aquí

        Keyboard k = Keyboard.current;
        Gamepad g = Gamepad.current;
        Mouse m = Mouse.current;
        if ((g != null && g.buttonEast.wasPressedThisFrame) || (k != null && k.escapeKey.wasPressedThisFrame))
        {
            Close();
            return;
        }

        if (cursor != null && !entries.ContainsKey(cursor)) cursor = null;   // se purgó
        bool mouse = m != null && !GameInput.UsingGamepad && m.delta.ReadValue().sqrMagnitude > 9f;
        if (mouse) cursor = null;
        else if (GameInput.UsingGamepad && cursor == null) cursor = First();

        Vector2 step = Vector2.zero;
        if (direction.magnitude > 0.5f && before.magnitude <= 0.5f) step = direction;
        if (k != null)
        {
            if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) step = Vector2.left;
            if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) step = Vector2.right;
            if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) step = Vector2.up;
            if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) step = Vector2.down;
        }
        if (step != Vector2.zero) cursor = cursor == null ? First() : Nearest(step);

        bool accept = (g != null && g.buttonSouth.wasPressedThisFrame)
            || (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame));

        // Que el botón pulsado antes con el ratón no reciba también el Enter o la A
        EventSystem es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject != null) es.SetSelectedGameObject(null);

        DrawCursor();
        if (accept && cursor != null) Select(cursor);
    }

    private void DrawCursor()
    {
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
        foreach (KeyValuePair<PenguinData, Outline> pair in entries)
        {
            bool on = pair.Key == cursor;
            pair.Value.enabled = on || pair.Key == selected;
            pair.Value.effectColor = on ? new Color(cursorColor.r, cursorColor.g, cursorColor.b, pulse) : selectedOutlineColor;
            pair.Value.effectDistance = Vector2.one * (on ? cursorWidth : 4f);
        }
    }

    // El de más arriba a la izquierda
    private PenguinData First()
    {
        PenguinData best = null;
        float bestScore = float.MaxValue;
        foreach (PenguinData p in entries.Keys)
        {
            Vector2 c = CenterOf(p);
            float score = c.x - c.y * 2f;
            if (score < bestScore) { bestScore = score; best = p; }
        }
        return best;
    }

    // El más cercano en esa dirección (cuenta más lo alineado que lo cerca). Si no hay ninguno, se queda donde está.
    private PenguinData Nearest(Vector2 direction)
    {
        direction.Normalize();
        Vector2 from = CenterOf(cursor);
        PenguinData best = cursor;
        float bestScore = float.MaxValue;
        foreach (PenguinData p in entries.Keys)
        {
            if (p == cursor) continue;
            Vector2 to = CenterOf(p) - from;
            float along = Vector2.Dot(to, direction);
            float aside = Mathf.Abs(to.x * direction.y - to.y * direction.x);
            if (along <= 0.01f || aside > along * 2.5f) continue;
            float score = along + aside * 2f;
            if (score < bestScore) { bestScore = score; best = p; }
        }
        return best;
    }

    private Vector2 CenterOf(PenguinData penguin)
    {
        RectTransform r = (RectTransform)entries[penguin].transform;
        return r.TransformPoint(r.rect.center);
    }
}