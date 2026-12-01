using TMPro;
using UnityEngine;

// Marcador: enseña los puntos y mensajes grandes en el centro de la pantalla
// ("+25", "¡ESCUDO!"...). Lo usan las monedas, los malos, las armas y Noah.
public class ScoreManager : MonoBehaviour
{
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text messageText;

    float messageTimer;

    void Start()
    {
        messageText.gameObject.SetActive(false);
    }

    void Update()
    {
        scoreText.text = "PUNTOS: " + GameSession.Score;

        // Oculta el mensaje pasado un rato (tiempo real, así también funciona con la pausa)
        if (messageText.gameObject.activeSelf)
        {
            messageTimer -= Time.unscaledDeltaTime;
            if (messageTimer <= 0f) messageText.gameObject.SetActive(false);
        }
    }

    public void ShowMessage(string text, float seconds)
    {
        messageText.text = text;
        messageText.gameObject.SetActive(true);
        messageTimer = seconds;
    }
}
