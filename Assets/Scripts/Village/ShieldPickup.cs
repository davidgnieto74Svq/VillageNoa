using UnityEngine;

// Escudo para coger (en el suelo o saliendo de un baúl). Flota arriba y abajo;
// al tocarlo, Noah lleva escudo: le salva de un golpe y después se pierde.
// Si ya llevaba escudo, se hace más grande y aguanta un golpe más.
[RequireComponent(typeof(Collider2D))]
public class ShieldPickup : MonoBehaviour
{
    [SerializeField] private AudioClip pickupSound;

    Vector3 startPosition;
    bool taken;

    // Crea un escudo para coger (lo usan los baúles)
    public static ShieldPickup Spawn(Sprite sprite, Vector3 position)
    {
        GameObject go = new GameObject("Escudo");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.9f;
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 15;
        CircleCollider2D trigger = go.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        return go.AddComponent<ShieldPickup>();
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

        if (player.GiveShield())
        {
            // Con más de un escudo se dice cuántos golpes aguanta
            string text = player.ShieldCharges > 1 ? "¡ESCUDO x" + player.ShieldCharges + "!" : "¡ESCUDO!";
            if (hud != null) hud.ShowMessage(text, 1.2f);
            Narrator.Say("escudo");
        }
        else
        {
            // Ya llevaba uno: puntos en su lugar
            GameSession.AddPoints(100);
            if (hud != null) hud.ShowMessage("+100", 0.8f);
        }

        if (pickupSound != null && Camera.main != null) AudioSource.PlayClipAtPoint(pickupSound, Camera.main.transform.position);
        Sparkles.Burst(transform.position, 18, 0.8f, new Color(1f, 0.75f, 0.3f));
        Destroy(gameObject);
    }
}
