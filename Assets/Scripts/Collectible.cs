using UnityEngine;

// Moneda: da puntos cuando Noah la toca. Gira de canto como una moneda de verdad
// y flota arriba y abajo para que se vea bien.
[RequireComponent(typeof(Collider2D))]
public class Collectible : MonoBehaviour
{
    [SerializeField] private int points = 25;
    [SerializeField] private AudioClip collectSound;
    // Grados por segundo del giro de canto
    [SerializeField] private float spinSpeed = 200f;
    [SerializeField] private float floatHeight = 0.1f;
    [SerializeField] private float floatSpeed = 3f;

    Vector3 startPosition;
    Vector3 startScale;
    float offset;
    bool collected;

    void Start()
    {
        startPosition = transform.position;
        startScale = transform.localScale;
        // Así no giran todas a la vez
        offset = Random.Range(0f, 6f);
    }

    void Update()
    {
        // Se estrecha y se ensancha, como una moneda que gira
        float width = Mathf.Cos((Time.time + offset) * spinSpeed * Mathf.Deg2Rad);
        transform.localScale = new Vector3(startScale.x * width, startScale.y, startScale.z);
        transform.position = startPosition + Vector3.up * Mathf.Sin(Time.time * floatSpeed + offset) * floatHeight;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;
        if (other.attachedRigidbody == null || !other.attachedRigidbody.CompareTag("Player")) return;

        collected = true;
        GameSession.AddPoints(points);

        ScoreManager hud = FindAnyObjectByType<ScoreManager>();
        if (hud != null) hud.ShowMessage("+" + points, 0.6f);

        if (collectSound != null && Camera.main != null)
            AudioSource.PlayClipAtPoint(collectSound, Camera.main.transform.position);

        // Destello dorado
        Sparkles.Burst(transform.position, 18, 0.7f, new Color(1f, 0.92f, 0.45f));

        Destroy(gameObject);
    }
}
