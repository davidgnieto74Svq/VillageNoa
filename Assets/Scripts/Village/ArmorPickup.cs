using UnityEngine;

// Power-up de armadura: al cogerla, los enemigos y los pinchos no le hacen daño unos segundos
// (brilla en dorado y los malos que toca desaparecen). Flota y late para que se vea bien.
[RequireComponent(typeof(Collider2D))]
public class ArmorPickup : MonoBehaviour
{
    [SerializeField] private float seconds = 10f;
    [SerializeField] private AudioClip pickupSound;

    Vector3 startPosition;
    Vector3 startScale;
    bool taken;

    // Crea una armadura para coger (la usan los baúles y el generador del nivel)
    public static ArmorPickup Spawn(Sprite sprite, Vector3 position)
    {
        GameObject go = new GameObject("Armadura");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 1.2f;
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 15;
        CircleCollider2D trigger = go.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        return go.AddComponent<ArmorPickup>();
    }

    void Start()
    {
        startPosition = transform.position;
        startScale = transform.localScale;
    }

    void Update()
    {
        transform.position = startPosition + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.2f;
        transform.localScale = startScale * (1f + Mathf.Sin(Time.time * 6f) * 0.08f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (taken) return;
        HeroPlayer player = other.GetComponentInParent<HeroPlayer>();
        if (player == null) return;

        taken = true;
        player.GiveArmor(seconds);

        ScoreManager hud = FindAnyObjectByType<ScoreManager>();
        if (hud != null) hud.ShowMessage("¡ARMADURA!", 1.5f);
        Narrator.Say("armadura");

        if (pickupSound != null && Camera.main != null) AudioSource.PlayClipAtPoint(pickupSound, Camera.main.transform.position);
        Sparkles.Burst(transform.position, 30, 1f, new Color(1f, 0.85f, 0.3f));
        Destroy(gameObject);
    }
}
