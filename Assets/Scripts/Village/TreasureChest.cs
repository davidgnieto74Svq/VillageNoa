using UnityEngine;

// Baúl de la aldea. Solo se abre dándole un golpe (con la espada o con un arma lanzada),
// y suelta lo que lleva dentro: un arma, un escudo, un corazón, una armadura o monedas.
// Los baúles con arma se ven desde lejos: son más grandes, brillan en dorado por detrás
// y llevan encima el arma que tienen dentro, flotando en un círculo amarillo.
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
    // Dibujo del baúl abierto (si no hay, se usa el Animator con el parámetro "IsOpened")
    [SerializeField] private Sprite openSprite;

    // Los baúles con arma son así de grandes
    const float WeaponChestScale = 1.4f;
    // Lado más largo del dibujo del arma que flota encima
    const float MarkerSize = 1.7f;

    bool opened;
    Transform marker;
    Vector3 markerPosition;
    Transform glow;
    Vector3 glowScale;

    // La usa el generador del nivel para decidir qué lleva dentro
    public void Setup(Content newContent, WeaponData newWeapon)
    {
        content = newContent;
        weapon = newWeapon;
    }

    void Start()
    {
        if (content == Content.Weapon && weapon != null && weapon.sprite != null) AddWeaponSignal();
    }

    void Update()
    {
        if (marker == null) return;
        // El arma de encima sube y baja, y el brillo late
        marker.localPosition = markerPosition + Vector3.up * Mathf.Sin(Time.time * 4f) * 0.2f;
        glow.localScale = glowScale * (1f + Mathf.Sin(Time.time * 5f) * 0.12f);
    }

    // Brillo dorado detrás del baúl y el arma flotando encima, para que se vea bien desde lejos
    private void AddWeaponSignal()
    {
        transform.localScale *= WeaponChestScale;
        SpriteRenderer chestSprite = GetComponentInChildren<SpriteRenderer>();
        int order = chestSprite != null ? chestSprite.sortingOrder : 0;
        Vector3 center = chestSprite != null ? chestSprite.bounds.center : transform.position + Vector3.up * 0.5f;

        // Brillo (no es hijo de nada que se escale, así se controla su tamaño en el mundo)
        glow = new GameObject("Brillo").transform;
        glow.SetParent(transform, false);
        glow.position = center;
        glowScale = Vector3.one * 3.2f / transform.lossyScale.x;
        glow.localScale = glowScale;
        SpriteRenderer glowRenderer = glow.gameObject.AddComponent<SpriteRenderer>();
        glowRenderer.sprite = SoftSprites.Glow;
        glowRenderer.color = new Color(1f, 0.82f, 0.2f, 0.9f);
        glowRenderer.sortingOrder = order - 1;

        // Señal: círculo amarillo con el arma dentro
        marker = new GameObject("Señal arma").transform;
        marker.SetParent(transform, false);
        markerPosition = new Vector3(0f, 2.8f / transform.lossyScale.y, 0f);
        marker.localPosition = markerPosition;
        marker.localScale = Vector3.one / transform.lossyScale.x;

        Vector2 size = weapon.sprite.bounds.size;
        float scale = MarkerSize / Mathf.Max(size.x, size.y, 0.01f);
        GameObject weaponIcon = new GameObject("Arma");
        weaponIcon.transform.SetParent(marker, false);
        weaponIcon.transform.localScale = Vector3.one * scale;
        weaponIcon.transform.localPosition = -(Vector3)weapon.sprite.bounds.center * scale;
        SpriteRenderer iconRenderer = weaponIcon.AddComponent<SpriteRenderer>();
        iconRenderer.sprite = weapon.sprite;
        iconRenderer.sortingOrder = 16;

        GameObject halo = new GameObject("Halo");
        halo.transform.SetParent(marker, false);
        halo.transform.localScale = Vector3.one * MarkerSize * 1.35f;
        SpriteRenderer haloRenderer = halo.AddComponent<SpriteRenderer>();
        haloRenderer.sprite = WeaponPickup.HaloSprite();
        haloRenderer.sortingOrder = 15;
    }

    // La llaman la espada y las armas del héroe al darle
    public void Open()
    {
        if (opened) return;
        opened = true;

        // Ya no hace falta la señal: el arma sale del baúl
        if (marker != null) Destroy(marker.gameObject);
        if (glow != null) Destroy(glow.gameObject);
        marker = null;

        // Cambia al dibujo del baúl abierto o, si no lo hay, usa el Animator (baúles de Cainos)
        SpriteRenderer chestSprite = GetComponentInChildren<SpriteRenderer>();
        Animator animator = GetComponentInChildren<Animator>();
        if (openSprite != null && chestSprite != null)
        {
            if (animator != null) animator.enabled = false;
            chestSprite.sprite = openSprite;
        }
        else if (animator != null) animator.SetBool("IsOpened", true);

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
