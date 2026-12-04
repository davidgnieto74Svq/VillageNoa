using UnityEngine;

// Arma que sale de un baúl. Se ve grande, con un círculo amarillo que late detrás, y flota
// arriba y abajo; al tocarla, Noah cambia su arma por esta.
[RequireComponent(typeof(Collider2D))]
public class WeaponPickup : MonoBehaviour
{
    [SerializeField] private WeaponData weapon;
    [SerializeField] private AudioClip pickupSound;

    // Tamaño mínimo del dibujo y lo que mide como poco su lado más largo
    const float MinScale = 1.8f;
    const float MinLength = 2f;
    // Distancia a la que se coge (no depende del tamaño del dibujo)
    const float PickupRadius = 0.8f;

    static Sprite haloSprite;

    // Arma que da al cogerla
    public WeaponData Weapon => weapon;

    Vector3 startPosition;
    Transform halo;
    Vector3 haloScale;
    bool taken;

    // Crea un arma para coger (la usan los baúles)
    public static WeaponPickup Spawn(WeaponData weapon, Vector3 position)
    {
        GameObject go = new GameObject("Arma " + weapon.displayName);
        go.transform.position = position;
        // Bastante más grande que el dibujo original, para que se vea bien
        Vector2 size = weapon.sprite.bounds.size;
        float scale = Mathf.Max(MinScale, MinLength / Mathf.Max(size.x, size.y));
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sprite = go.AddComponent<SpriteRenderer>();
        sprite.sprite = weapon.sprite;
        sprite.sortingOrder = 15;
        CircleCollider2D trigger = go.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = PickupRadius / scale;
        WeaponPickup pickup = go.AddComponent<WeaponPickup>();
        pickup.weapon = weapon;
        return pickup;
    }

    void Start()
    {
        startPosition = transform.position;
        // Si no tiene dibujo propio, usa el del arma
        SpriteRenderer sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite != null && sprite.sprite == null && weapon != null) sprite.sprite = weapon.sprite;
        if (sprite != null && sprite.sprite != null) AddHalo(sprite);
    }

    // Círculo amarillo detrás del arma, para que destaque sobre el fondo
    private void AddHalo(SpriteRenderer weaponSprite)
    {
        halo = new GameObject("Halo").transform;
        halo.SetParent(weaponSprite.transform, false);
        Bounds b = weaponSprite.sprite.bounds;
        halo.localPosition = b.center;
        haloScale = Vector3.one * Mathf.Max(b.size.x, b.size.y) * 1.4f;
        halo.localScale = haloScale;

        SpriteRenderer renderer = halo.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = HaloSprite();
        renderer.sortingLayerID = weaponSprite.sortingLayerID;
        renderer.sortingOrder = weaponSprite.sortingOrder - 1;
    }

    // Dibuja el círculo una sola vez: amarillo, más transparente por dentro y con el borde marcado. Mide 1 unidad
    // También la usa el baúl con arma, para la señal que lleva encima
    public static Sprite HaloSprite()
    {
        if (haloSprite != null) return haloSprite;

        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float r = new Vector2(x - (size - 1) / 2f, y - (size - 1) / 2f).magnitude / (size / 2f);
                float alpha = r > 0.97f ? 0f : r > 0.86f ? 1f : 0.45f;
                texture.SetPixel(x, y, new Color(1f, 0.9f, 0.1f, alpha));
            }
        }
        texture.Apply();
        haloSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return haloSprite;
    }

    void Update()
    {
        transform.position = startPosition + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.2f;
        if (halo != null) halo.localScale = haloScale * (1f + Mathf.Sin(Time.time * 6f) * 0.1f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (taken || weapon == null) return;
        HeroPlayer player = other.GetComponentInParent<HeroPlayer>();
        if (player == null) return;

        taken = true;
        player.GiveWeapon(weapon);

        // Dice cuántas veces se puede lanzar (si ya la llevaba, se han sumado)
        ScoreManager hud = FindAnyObjectByType<ScoreManager>();
        if (hud != null) hud.ShowMessage("¡" + weapon.displayName + " x" + player.WeaponUses + "!", 1.2f);
        Narrator.Say(weapon.voiceClip);
        if (pickupSound != null && Camera.main != null) AudioSource.PlayClipAtPoint(pickupSound, Camera.main.transform.position);
        Sparkles.Burst(transform.position, 16, 0.7f, Color.white);

        Destroy(gameObject);
    }
}
