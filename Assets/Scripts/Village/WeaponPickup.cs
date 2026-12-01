using UnityEngine;

// Arma en el suelo (o que sale de un baúl). Flota arriba y abajo; al tocarla,
// Noah cambia su arma por esta.
[RequireComponent(typeof(Collider2D))]
public class WeaponPickup : MonoBehaviour
{
    [SerializeField] private WeaponData weapon;
    [SerializeField] private AudioClip pickupSound;

    Vector3 startPosition;
    bool taken;

    // Crea un arma para coger (la usan los baúles)
    public static WeaponPickup Spawn(WeaponData weapon, Vector3 position)
    {
        GameObject go = new GameObject("Arma " + weapon.displayName);
        go.transform.position = position;
        // Un poco más grande que el dibujo original, para que se vea bien
        go.transform.localScale = Vector3.one * 1.3f;
        SpriteRenderer sprite = go.AddComponent<SpriteRenderer>();
        sprite.sprite = weapon.sprite;
        sprite.sortingOrder = 15;
        CircleCollider2D trigger = go.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = 0.6f;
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
    }

    void Update()
    {
        transform.position = startPosition + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.2f;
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
