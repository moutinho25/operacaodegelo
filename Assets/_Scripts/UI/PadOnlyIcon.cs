using UnityEngine;
using UnityEngine.UI;

// Enseña su dibujo solo mientras se juega con mando (lo añade PadIcons.MakeImage).
public class PadOnlyIcon : MonoBehaviour
{
    private Image image;

    private void Awake() => image = GetComponent<Image>();
    private void OnEnable() => Refresh();
    private void Update() => Refresh();

    private void Refresh() => image.enabled = GameInput.UsingGamepad && image.sprite != null;
}
