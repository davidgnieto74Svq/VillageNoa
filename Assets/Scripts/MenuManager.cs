using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// Métodos para los botones de los menús (se asignan en el OnClick de cada botón).
// En el menú principal también se elige el personaje (Noah o Alice) y se ven los controles.
public class MenuManager : MonoBehaviour
{
    [Header("Elegir personaje (solo en el menú principal)")]
    [SerializeField] private HeroData[] heroes;
    [SerializeField] private TMP_Text heroButtonText;
    // Figura animada del personaje elegido
    [SerializeField] private SkeletonGraphic heroPreview;

    [Header("Controles (solo en el menú principal)")]
    [SerializeField] private GameObject controlsPanel;
    // Botones que quedan elegidos al abrir y cerrar el panel (para el teclado o el mando)
    [SerializeField] private GameObject controlsBackButton;
    [SerializeField] private GameObject controlsOpenButton;

    void Start()
    {
        if (heroes != null && heroes.Length > 0) ShowHero();
        if (controlsPanel != null) controlsPanel.SetActive(false);
    }

    // Botón "Jugar": empieza la carrera de la aldea con el personaje elegido
    public void PlayGame()
    {
        GameSession.StartNewGame();
        SceneManager.LoadScene("Village");
    }

    // Botón "Personaje": pasa al siguiente personaje (y vuelve al primero después del último)
    public void NextHero()
    {
        HeroData.SelectedIndex = (HeroData.SelectedIndex + 1) % heroes.Length;
        ShowHero();
        Narrator.Say(heroes[HeroData.SelectedIndex].voiceClip);
    }

    private void ShowHero()
    {
        int index = Mathf.Clamp(HeroData.SelectedIndex, 0, heroes.Length - 1);
        HeroData hero = heroes[index];
        heroButtonText.text = "PERSONAJE: " + hero.displayName;

        heroPreview.skeletonDataAsset = hero.skeletonData;
        heroPreview.Initialize(true);
        heroPreview.AnimationState.SetAnimation(0, hero.idle, true);
    }

    public void ShowControls()
    {
        controlsPanel.SetActive(true);
        Narrator.Say("controles");
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(controlsBackButton);
    }

    public void HideControls()
    {
        controlsPanel.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(controlsOpenButton);
    }

    public void GoToMenu()
    {
        SceneManager.LoadScene("Menu");
    }

    public void GoToCredits()
    {
        SceneManager.LoadScene("Credit");
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}
