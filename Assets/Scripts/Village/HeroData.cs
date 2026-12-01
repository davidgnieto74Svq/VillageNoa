using Spine.Unity;
using UnityEngine;

// Ficha de un personaje que se puede elegir (Noah, Alice...): su dibujo de Spine,
// su tamaño y el nombre de cada animación (sin escudo y con escudo).
// Es un archivo de datos: se crea uno por personaje en Assets/Heroes.
[CreateAssetMenu(menuName = "Village/Personaje", fileName = "Personaje")]
public class HeroData : ScriptableObject
{
    public string displayName = "NOAH";
    // Nombre del audio de la voz en Resources/Voz
    public string voiceClip = "noah";
    public SkeletonDataAsset skeletonData;
    // Tamaño del dibujo en el juego
    public float scale = 0.65f;

    [Header("Animaciones (normal / con escudo)")]
    public string idle = "idle_Simple";
    public string idleShield = "idle_Shield";
    public string run = "run";
    public string runShield = "run_shield";
    public string jump = "jump";
    public string jumpShield = "jump-shield";
    public string sword = "sword_attack";
    public string swordShield = "sword_attack_shield";
    public string throwing = "Axe_attack2";
    public string throwingShield = "Axe_attack2_shield";
    public string hurt = "hit";
    public string hurtShield = "hit-shield";
    public string dead = "dead";
    public string deadShield = "dead-shield";

    // Personaje elegido en el menú (se guarda para la próxima vez)
    public static int SelectedIndex
    {
        get => PlayerPrefs.GetInt("SelectedHero", 0);
        set { PlayerPrefs.SetInt("SelectedHero", value); PlayerPrefs.Save(); }
    }
}
