using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Pausa del runner: Escape, el botón Start del mando o el botón PAUSA de la pantalla.
// Enseña la pantalla de pausa con "Seguir" y "Menú".
public class VillagePause : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    // Botón que queda elegido al pausar (para usar el teclado o el mando)
    [SerializeField] private GameObject firstButton;

    HeroPlayer player;
    bool paused;

    void Start()
    {
        panel.SetActive(false);
        player = FindAnyObjectByType<HeroPlayer>();
    }

    void Update()
    {
        bool pressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        if (pressed) TogglePause();
    }

    // También lo llaman los botones PAUSA y SEGUIR
    public void TogglePause()
    {
        // Con la partida acabada no se pausa
        if (player != null && player.IsDead) return;

        paused = !paused;
        panel.SetActive(paused);
        Time.timeScale = paused ? 0f : 1f;
        Narrator.Say(paused ? "pausa" : "seguir");

        if (paused && EventSystem.current != null && firstButton != null) EventSystem.current.SetSelectedGameObject(firstButton);
    }

    // Botón "Menú"
    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }
}
