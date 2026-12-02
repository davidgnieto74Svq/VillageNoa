using UnityEngine;

// Baúl de la aldea. Solo se abre dándole un golpe (con la espada o con un arma lanzada),
// y suelta lo que lleva dentro: un arma, un escudo, un corazón, una armadura o monedas.
[RequireComponent(typeof(Collider2D))]
public class TreasureChest : MonoBehaviour
{
    public enum Content { Weapon, Heart, Coins, Shield, Armor }

    [SerializeField] private Content content = Content.Weapon;
    [SerializeField] private WeaponData weapon;
    [SerializeField] private int coinPoints = 150;
    [SerializeField] private Sprite heartSprite;
    [SerializeField] private Sprite shieldSprite;
    [SerializeField] private Sprite armorSprite;
    [SerializeField] private AudioClip openSound;

    bool opened;

    // La usa el generador del nivel para decidir qué lleva dentro
    public void Setup(Content newContent, WeaponData newWeapon)
    {
        content = newContent;
        weapon = newWeapon;
    }

    // La llaman la espada y las armas del héroe al darle
    public void Open()
    {
        if (opened) return;
        opened = true;

        // Los baúles de Cainos se abren con el parámetro "IsOpened" de su Animator
        Animator animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.SetBool("IsOpened", true);

        if (openSound != null && Camera.main != null) AudioSource.PlayClipAtPoint(openSound, Camera.main.transform.position);
        Sparkles.Burst(transform.position + Vector3.up, 20, 0.8f, new Color(1f, 0.85f, 0.3f));

        Vector3 above = transform.position + Vector3.up * 1.6f;
        // El premio va en el mismo grupo que el baúl, así el generador lo borra si se queda atrás
        Transform group = transform.parent;
        switch (content)
        {
            case Content.Weapon:
                if (weapon != null) WeaponPickup.Spawn(weapon, above).transform.SetParent(group);
                break;
            case Content.Heart:
                HeartPickup.Spawn(heartSprite, above).transform.SetParent(group);
                break;
            case Content.Shield:
                ShieldPickup.Spawn(shieldSprite, above).transform.SetParent(group);
                break;
            case Content.Armor:
                ArmorPickup.Spawn(armorSprite, above).transform.SetParent(group);
                break;
            case Content.Coins:
                GameSession.AddPoints(coinPoints);
                ScoreManager hud = FindAnyObjectByType<ScoreManager>();
                if (hud != null) hud.ShowMessage("+" + coinPoints, 1f);
                break;
        }
    }
}
