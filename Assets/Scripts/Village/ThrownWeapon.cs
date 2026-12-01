using UnityEngine;

// Arma que vuela después de lanzarla. La usan Noah (contra los malos) y los esqueletos
// (sus huesos, contra Noah). Se mueve sola: recta, o en arco si tiene gravedad.
// Desaparece al chocar con el suelo, al golpear o cuando se acaba su tiempo.
public class ThrownWeapon : MonoBehaviour
{
    WeaponData data;
    Vector2 velocity;
    bool fromPlayer;
    float timeLeft;

    // true si la ha lanzado Noah (false = hueso de un esqueleto)
    public bool FromPlayer => fromPlayer;

    // Crea un arma volando. fromPlayer = true si la lanza Noah.
    public static ThrownWeapon Launch(WeaponData weapon, Vector3 position, int direction, bool fromPlayer)
    {
        GameObject go = new GameObject(weapon.displayName + " lanzada");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * weapon.projectileScale;

        SpriteRenderer sprite = go.AddComponent<SpriteRenderer>();
        sprite.sprite = weapon.sprite;
        sprite.flipX = direction < 0;
        sprite.sortingOrder = 20;

        // Un cuerpo cinemático para que funcionen los choques sin que le afecte la física
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        // Así también nota los choques con los malos y con el suelo (que no usan la física normal)
        rb.useFullKinematicContacts = true;

        CircleCollider2D hitbox = go.AddComponent<CircleCollider2D>();
        hitbox.isTrigger = true;
        hitbox.radius = 0.4f / Mathf.Max(weapon.projectileScale, 0.01f);

        ThrownWeapon thrown = go.AddComponent<ThrownWeapon>();
        thrown.data = weapon;
        thrown.velocity = new Vector2(weapon.speed * direction, weapon.upSpeed);
        thrown.fromPlayer = fromPlayer;
        thrown.timeLeft = weapon.lifeTime;
        return thrown;
    }

    void Update()
    {
        velocity += Vector2.down * data.gravity * Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);

        if (data.spinSpeed != 0f)
        {
            transform.Rotate(0f, 0f, -Mathf.Sign(velocity.x) * data.spinSpeed * 360f * Time.deltaTime);
        }

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // Choca con el suelo: se rompe
        if (other.gameObject.layer == LayerMask.NameToLayer("Floor") && !other.usedByEffector)
        {
            Break();
            return;
        }

        if (fromPlayer)
        {
            MonsterEnemy enemy = other.GetComponentInParent<MonsterEnemy>();
            if (enemy != null && !enemy.IsDead)
            {
                enemy.TakeDamage(data.damage, transform.position);
                if (!data.piercing) Break();
                return;
            }

            TreasureChest chest = other.GetComponentInParent<TreasureChest>();
            if (chest != null)
            {
                chest.Open();
                Break();
            }
        }
        else
        {
            HeroPlayer player = other.GetComponentInParent<HeroPlayer>();
            if (player != null)
            {
                player.TakeHit(transform.position);
                Break();
            }
        }
    }

    // Se rompe (también la llama la espada de Noah para romper los huesos)
    public void Break()
    {
        Sparkles.Burst(transform.position, 8, 0.4f, new Color(1f, 0.9f, 0.6f));
        Destroy(gameObject);
    }
}
