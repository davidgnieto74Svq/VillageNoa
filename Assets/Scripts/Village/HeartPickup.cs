using UnityEngine;

// Corazón: al cogerlo Noah gana un corazón (o, si los tiene todos, llena su barra).
// Si no le faltaba nada, da puntos.
[RequireComponent(typeof(Collider2D))]
public class HeartPickup : MonoBehaviour
{
    [SerializeField] private int pointsIfFull = 100;

    Vector3 startPosition;
    bool taken;

    // Crea un corazón para coger (lo usan los baúles)
    public static HeartPickup Spawn(Sprite sprite, Vector3 position)
    {
        GameObject go = new GameObject("Corazon");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.6f;
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 15;
        CircleCollider2D trigger = go.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        return go.AddComponent<HeartPickup>();
    }

    void Start()
    {
        startPosition = transform.position;
    }

    void Update()
    {
        transform.position = startPosition + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.2f;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (taken) return;
        HeroPlayer player = other.GetComponentInParent<HeroPlayer>();
        if (player == null) return;

        taken = true;
        ScoreManager hud = FindAnyObjectByType<ScoreManager>();
        if (player.GiveHeart())
        {
            if (hud != null) hud.ShowMessage("¡CORAZÓN!", 1f);
        }
        else
        {
            GameSession.AddPoints(pointsIfFull);
            if (hud != null) hud.ShowMessage("+" + pointsIfFull, 0.8f);
        }

        Sparkles.Burst(transform.position, 16, 0.7f, new Color(1f, 0.4f, 0.45f));
        Destroy(gameObject);
    }
}
