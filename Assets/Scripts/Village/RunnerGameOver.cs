using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// Pantalla de fin de partida del runner: enseña los metros, los puntos y el récord,
// y tiene los botones "Otra vez" y "Menú". El récord se guarda con PlayerPrefs.
public class RunnerGameOver : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text resultText;
    // Botón que queda elegido al aparecer (para jugar con teclado o mando)
    [SerializeField] private GameObject firstButton;
    // Espera antes de enseñar la pantalla (para ver caer a Noah)
    [SerializeField] private float delay = 1.5f;

    const string BestKey = "VillageBestScore";

    HeroPlayer player;

    void Start()
    {
        panel.SetActive(false);
        player = FindAnyObjectByType<HeroPlayer>();
        if (player != null) player.GameOver += OnGameOver;
    }

    void OnDestroy()
    {
        if (player != null) player.GameOver -= OnGameOver;
    }

    private void OnGameOver()
    {
        Invoke(nameof(Show), delay);
    }

    private void Show()
    {
        int meters = Mathf.FloorToInt(player.Meters);
        int score = GameSession.Score;
        bool record = SaveBest(score);
        int best = PlayerPrefs.GetInt(BestKey, 0);

        resultText.text = meters + " METROS\n" + score + " PUNTOS\n" + (record ? "<color=#FFE033>¡NUEVO RÉCORD!</color>" : "RÉCORD: " + best);
        panel.SetActive(true);
        Time.timeScale = 0f;
        if (record) Narrator.Say("record");

        if (EventSystem.current != null && firstButton != null) EventSystem.current.SetSelectedGameObject(firstButton);
    }

    // Guarda los puntos como récord si son más que el récord. Devuelve true si es un récord nuevo.
    // También la usa la meta del último nivel.
    public static bool SaveBest(int score)
    {
        if (score <= PlayerPrefs.GetInt(BestKey, 0)) return false;
        PlayerPrefs.SetInt(BestKey, score);
        PlayerPrefs.Save();
        return true;
    }

    // Botón "Otra vez": partida nueva desde el principio (la aldea), también si ha perdido en el cementerio
    public void PlayAgain()
    {
        Time.timeScale = 1f;
        GameSession.StartNewGame();
        SceneManager.LoadScene("Village");
    }

    // Botón "Menú"
    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }
}
