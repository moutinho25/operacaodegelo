using UnityEngine;
using UnityEngine.EventSystems;

// Avisa cuando el ratón entra en este objeto (o en uno de sus hijos)
public class PointerEnterRelay : MonoBehaviour, IPointerEnterHandler
{
    public System.Action onEnter;

    public void OnPointerEnter(PointerEventData eventData) => onEnter?.Invoke();
}