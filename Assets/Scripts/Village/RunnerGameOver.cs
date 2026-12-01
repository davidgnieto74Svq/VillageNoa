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
        int best = PlayerPrefs.GetInt(BestKey, 0);
        bool record = score > best;
        if (record)
        {
            PlayerPrefs.SetInt(BestKey, score);
            PlayerPrefs.Save();
            best = score;
        }

        resultText.text = meters + " METROS\n" + score + " PUNTOS\n" + (record ? "<color=#FFE033>¡NUEVO RÉCORD!</color>" : "RÉCORD: " + best);
        panel.SetActive(true);
        Time.timeScale = 0f;
        if (record) Narrator.Say("record");

        if (EventSystem.current != null && firstButton != null) EventSystem.current.SetSelectedGameObject(firstButton);
    }

    // Botón "Otra vez"
    public void PlayAgain()
    {
        Time.timeScale = 1f;
        GameSession.StartNewGame();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Botón "Menú"
    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }
}
