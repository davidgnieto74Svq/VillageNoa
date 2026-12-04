using UnityEngine;

// Malo de la aldea (fantasmas y esqueletos de Little Monsters). Tiene tres formas de moverse:
//  - Patrulla: anda por el suelo y se da la vuelta en los bordes y las paredes (esqueleto).
//  - Vuela: va hacia el héroe haciendo ondas, atravesando las plataformas (fantasma).
//  - Lanza: se queda en su sitio y le tira huesos al héroe cuando lo ve (esqueleto).
// Si toca al héroe le quita un trozo de vida (el escudo lo para; con armadura, el malo desaparece).
// La espada y las armas del héroe le quitan vida; al llegar a 0 desaparece y da puntos.
[RequireComponent(typeof(Collider2D))]
public class MonsterEnemy : MonoBehaviour
{
    public enum Behaviour { Patrol, Fly, Thrower }

    [SerializeField] private Behaviour behaviour = Behaviour.Patrol;
    [SerializeField] private int health = 1;
    [SerializeField] private int points = 100;
    [SerializeField] private float speed = 2f;
    // Empieza a moverse cuando Noah está a esta distancia
    [SerializeField] private float activationDistance = 16f;
    // Capas que cuentan como suelo y pared (para darse la vuelta)
    [SerializeField] private LayerMask groundLayers;

    [Header("Vuela")]
    [SerializeField] private float waveHeight = 1.2f;
    [SerializeField] private float waveSpeed = 3f;

    [Header("Lanza")]
    [SerializeField] private WeaponData projectile;
    [SerializeField] private float throwEvery = 2.2f;
    [SerializeField] private float throwRange = 11f;

    [Header("Sonidos")]
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip dieSound;

    public bool IsDead { get; private set; }

    Animator animator;
    SpriteRenderer sprite;
    Collider2D body;
    HeroPlayer player;
    int direction = -1;
    bool active;
    float baseY;
    float waveTime;
    float nextThrow;
    float hurtUntil;

    void Start()
    {
        animator = GetComponentInChildren<Animator>();
        sprite = GetComponentInChildren<SpriteRenderer>();
        body = GetComponent<Collider2D>();
        player = FindAnyObjectByType<HeroPlayer>();
        baseY = transform.position.y;
        nextThrow = Time.time + throwEvery;
        PlayAnimation("idle");
        GroundShadow.Attach(gameObject, body.bounds.size.x * 1.5f, groundLayers);
    }

    void Update()
    {
        if (IsDead || player == null) return;

        if (!active)
        {
            // Espera a que Noah se acerque, así no se escapan antes de verlos
            if (Vector2.Distance(player.transform.position, transform.position) > activationDistance) return;
            active = true;
            PlayAnimation(behaviour == Behaviour.Thrower ? "idle" : "walk");
        }

        // Un momento parado al recibir un golpe
        if (Time.time < hurtUntil) return;

        switch (behaviour)
        {
            case Behaviour.Patrol: Patrol(); break;
            case Behaviour.Fly: Fly(); break;
            case Behaviour.Thrower: Throw(); break;
        }

        // Mira hacia donde va (los dibujos miran a la derecha)
        sprite.flipX = direction < 0;
    }

    // ---------- Formas de moverse ----------

    private void Patrol()
    {
        Bounds b = body.bounds;
        Vector2 front = new Vector2(direction > 0 ? b.max.x + 0.05f : b.min.x - 0.05f, b.min.y + 0.1f);

        // Se da la vuelta si delante no hay suelo o hay una pared
        bool groundAhead = Physics2D.Raycast(front, Vector2.down, 0.6f, groundLayers);
        bool wallAhead = Physics2D.Raycast(new Vector2(b.center.x, b.center.y), Vector2.right * direction, b.extents.x + 0.1f, groundLayers);
        if (!groundAhead || wallAhead) direction = -direction;

        transform.position += Vector3.right * direction * speed * Time.deltaTime;
    }

    private void Fly()
    {
        direction = player.transform.position.x > transform.position.x ? 1 : -1;
        waveTime += Time.deltaTime;

        // Sigue a Noah poco a poco, subiendo y bajando
        float targetY = player.transform.position.y + 1f + Mathf.Sin(waveTime * waveSpeed) * waveHeight;
        baseY = Mathf.MoveTowards(baseY, targetY, speed * 0.6f * Time.deltaTime);
        Vector3 pos = transform.position;
        pos.x += direction * speed * Time.deltaTime;
        pos.y = baseY;
        transform.position = pos;
    }

    private void Throw()
    {
        direction = player.transform.position.x > transform.position.x ? 1 : -1;
        float distance = Mathf.Abs(player.transform.position.x - transform.position.x);

        if (projectile != null && distance <= throwRange && Time.time >= nextThrow && !player.IsDead)
        {
            nextThrow = Time.time + throwEvery;
            PlayAnimation("attack");
            ThrownWeapon.Launch(projectile, transform.position + new Vector3(direction * 0.6f, 0.9f, 0f), direction, false);
            Invoke(nameof(BackToIdle), 0.5f);
        }
    }

    private void BackToIdle()
    {
        if (!IsDead) PlayAnimation("idle");
    }

    // ---------- Golpes ----------

    void OnTriggerEnter2D(Collider2D other) => TouchPlayer(other);
    void OnTriggerStay2D(Collider2D other) => TouchPlayer(other);

    private void TouchPlayer(Collider2D other)
    {
        if (IsDead) return;
        HeroPlayer hero = other.GetComponentInParent<HeroPlayer>();
        if (hero == null) return;

        // Con la armadura puesta, el malo desaparece al tocarlo
        if (hero.IsArmored)
        {
            Die();
            return;
        }

        bool blocked = hero.TakeHit(transform.position);
        // Si el escudo lo para, el malo rebota alejándose del héroe
        if (blocked) BounceAwayFrom(hero.transform.position.x);
    }

    // Los del suelo no rebotan si chocarían con una pared o se quedarían sin suelo debajo
    private void BounceAwayFrom(float heroX)
    {
        const float distance = 0.8f;
        float away = transform.position.x >= heroX ? 1f : -1f;

        if (behaviour != Behaviour.Fly)
        {
            Bounds b = body.bounds;
            Vector2 edge = new Vector2(b.center.x + away * (b.extents.x + distance), b.min.y + 0.1f);
            bool groundThere = Physics2D.Raycast(edge, Vector2.down, 0.6f, groundLayers);
            bool wallThere = Physics2D.Raycast(b.center, Vector2.right * away, b.extents.x + distance, groundLayers);
            if (!groundThere || wallThere) return;
        }

        transform.position += Vector3.right * away * distance;
    }

    // La llaman las armas y la espada del héroe
    public void TakeDamage(int damage, Vector3 fromPosition)
    {
        if (IsDead) return;

        health -= damage;
        PlaySound(hitSound);

        if (health <= 0)
        {
            Die();
            return;
        }

        hurtUntil = Time.time + 0.3f;
        PlayAnimation("hit");
        Invoke(nameof(ResumeWalk), 0.3f);
    }

    private void ResumeWalk()
    {
        if (!IsDead) PlayAnimation(behaviour == Behaviour.Thrower ? "idle" : "walk");
    }

    private void Die()
    {
        IsDead = true;
        body.enabled = false;
        PlayAnimation("death");
        PlaySound(dieSound);

        GameSession.AddPoints(points);
        ScoreManager hud = FindAnyObjectByType<ScoreManager>();
        if (hud != null) hud.ShowMessage("+" + points, 0.6f);
        Sparkles.Burst(transform.position + Vector3.up * 0.8f, 20, 0.8f, new Color(1f, 0.85f, 0.4f));

        Destroy(gameObject, 0.8f);
    }

    private void PlayAnimation(string state)
    {
        if (animator != null) animator.Play(state, 0, 0f);
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && Camera.main != null) AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position);
    }
}
