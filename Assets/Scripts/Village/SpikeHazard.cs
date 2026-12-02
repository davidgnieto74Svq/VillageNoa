using UnityEngine;

// Pinchos: si Noah los toca, pierde un trozo de vida (o un golpe del escudo, si lo lleva).
// La armadura protege de ellos.
[RequireComponent(typeof(Collider2D))]
public class SpikeHazard : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other) => Hurt(other);
    void OnTriggerStay2D(Collider2D other) => Hurt(other);

    private void Hurt(Collider2D other)
    {
        HeroPlayer player = other.GetComponentInParent<HeroPlayer>();
        if (player != null) player.TakeHit(transform.position);
    }
}
