using UnityEngine;
using UnityEngine.EventSystems;

// Accesibilidad: se pone en un botón. Cuando el ratón pasa por encima del botón
// (o se selecciona con el teclado o el mando) una voz dice lo que hace el botón.
public class SpeakOnHover : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    // Nombre del audio en Assets/Resources/Voz
    [SerializeField] private string clipName = "menu";

    public void OnPointerEnter(PointerEventData eventData)
    {
        Narrator.Say(clipName);
    }

    public void OnSelect(BaseEventData eventData)
    {
        Narrator.Say(clipName);
    }
}
