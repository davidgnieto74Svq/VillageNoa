using UnityEngine;

// Accesibilidad: dice una frase al abrir la pantalla (por ejemplo "¡Elige tu personaje!")
public class SpeakOnStart : MonoBehaviour
{
    // Nombre del audio en Assets/Resources/Voz
    [SerializeField] private string clipName = "elige";
    [SerializeField] private float delay = 0.3f;

    void Start()
    {
        Invoke(nameof(Speak), delay);
    }

    private void Speak()
    {
        Narrator.Say(clipName);
    }
}
