using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Marcador de la aldea: los corazones del héroe y la barra del corazón actual,
// su escudo (y los golpes que aguanta), la armadura, los metros recorridos y el arma que lleva
// con los lanzamientos que le quedan. Los puntos y los mensajes los enseña ScoreManager.
public class VillageHUD : MonoBehaviour
{
    // Un dibujo por corazón
    [SerializeField] private Image[] heartIcons;
    // Un trozo de barra por cada golpe que aguanta el corazón actual
    [SerializeField] private Image[] energySegments;
    [SerializeField] private Color lostColor = new Color(0.15f, 0.15f, 0.2f, 0.6f);
    // Color de la barra: llena, a medias y casi vacía
    [SerializeField] private Color fullColor = new Color(0.3f, 0.9f, 0.35f);
    [SerializeField] private Color halfColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color lowColor = new Color(1f, 0.3f, 0.25f);
    // Se ve solo mientras lleva escudo; crece con cada golpe extra que aguanta
    [SerializeField] private Image shieldIcon;
    [SerializeField] private TMP_Text shieldText;
    // Cuenta atrás de la armadura (vacío si no la lleva)
    [SerializeField] private TMP_Text armorText;
    [SerializeField] private TMP_Text metersText;
    [SerializeField] private Image weaponIcon;
    [SerializeField] private TMP_Text weaponText;

    HeroPlayer player;
    Vector3 shieldScale;

    void Start()
    {
        player = FindAnyObjectByType<HeroPlayer>();
        if (shieldIcon != null) shieldScale = shieldIcon.transform.localScale;
    }

    void Update()
    {
        if (player == null) return;

        for (int i = 0; i < heartIcons.Length; i++)
        {
            heartIcons[i].color = i < player.Hearts ? Color.white : lostColor;
        }

        // La barra cambia de color según lo que queda
        float left = player.MaxEnergy > 0 ? (float)player.Energy / player.MaxEnergy : 0f;
        Color barColor = left > 0.67f ? fullColor : left > 0.34f ? halfColor : lowColor;
        for (int i = 0; i < energySegments.Length; i++)
        {
            energySegments[i].color = i < player.Energy ? barColor : lostColor;
        }

        int charges = player.ShieldCharges;
        shieldIcon.enabled = charges > 0;
        shieldIcon.transform.localScale = shieldScale * (1f + 0.15f * Mathf.Max(0, charges - 1));
        shieldText.text = charges > 1 ? "x" + charges : "";

        armorText.text = player.IsArmored ? "ARMADURA " + Mathf.CeilToInt(player.ArmorTimeLeft) : "";

        metersText.text = Mathf.FloorToInt(player.Meters) + " M";

        bool hasWeapon = player.Weapon != null;
        weaponIcon.enabled = hasWeapon;
        if (hasWeapon) weaponIcon.sprite = player.Weapon.sprite;
        weaponText.text = hasWeapon ? player.Weapon.displayName + " x" + player.WeaponUses : "SOLO ESPADA";
    }
}
