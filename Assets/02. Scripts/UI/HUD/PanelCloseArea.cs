using UnityEngine;
using UnityEngine.EventSystems;

public class PanelCloseArea : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private GameObject panelToClose;
    [SerializeField] private RectTransform protectedArea;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (panelToClose == null)
        {
            return;
        }

        if (protectedArea != null && RectTransformUtility.RectangleContainsScreenPoint(protectedArea, eventData.position, eventData.pressEventCamera))
        {
            return;
        }

        panelToClose.SetActive(false);
    }
}
