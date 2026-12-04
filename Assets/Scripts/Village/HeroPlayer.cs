using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Jugador de la aldea (Noah o Alice, el que se elija en el menú). Es un "endless runner":
// si no se toca nada, corre solo hacia la derecha (cada vez más rápido). Controles:
//  - Flecha derecha: corre más rápido. Flecha izquierda: retrocede (se da la vuelta).
//  - Flecha abajo: agacharse (más bajo, para esquivar; va más despacio).
//  - Espacio (botón A del mando): saltar. Si se suelta pronto, salta menos.
//  - Tecla S (botón Y del mando): espadazo con su espada. No se gasta nunca.
//  - Tecla A (botón X del mando): lanzar el arma que ha cogido (tiene unos pocos usos).
//    Si no lleva ninguna, da un espadazo con su espada.
// El escudo se recoge: cada escudo aguanta un golpe; si coge otro, se hace más grande.
// La armadura (power-up) le protege de los enemigos y los pinchos unos segundos (no de los barrancos).
// Vida: tiene varios corazones y cada corazón es una barra que aguanta varios golpes.
// Al vaciarse la barra pierde un corazón (y la barra se llena otra vez). Sin corazones, fin.
// Al perder un corazón se queda caído, suena y reaparece a los 2 segundos un poco antes.
// Si cae a un barranco cuenta como un golpe y también reaparece a los 2 segundos antes del borde,
// parado un momento, para poder coger carrerilla y saltarlo.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CapsuleCollider2D))]
public class HeroPlayer : MonoBehaviour
{
    [Header("Carrera")]
    // Velocidad al empezar y velocidad máxima (sin tocar nada)
    [SerializeField] private float startSpeed = 4f;
    [SerializeField] private float maxSpeed = 6.5f;
    // Metros que tarda en llegar a la velocidad máxima
    [SerializeField] private float metersToMaxSpeed = 1500f;
    // Todas las velocidades de andar se multiplican por esto (menos de 1 = más lento y más fácil)
    [SerializeField] private float speedMultiplier = 0.8f;
    // Con la flecha derecha va esto más rápido
    [SerializeField] private float fastMultiplier = 1.5f;
    // Velocidad al retroceder con la flecha izquierda (no le afecta speedMultiplier)
    [SerializeField] private float backSpeed = 5f;
    // Agachado va a esta parte de la velocidad
    [SerializeField] private float crouchMultiplier = 0.6f;
    // Lo que puede retroceder desde lo más lejos que ha llegado
    [SerializeField] private float maxBacktrack = 30f;
    // Lo rápido que cambia de velocidad
    [SerializeField] private float acceleration = 45f;

    [Header("Salto")]
    [SerializeField] private float jumpSpeed = 15f;
    // Al soltar el salto pronto, la velocidad hacia arriba se multiplica por esto
    [SerializeField] private float jumpCutMultiplier = 0.45f;
    // Salta aunque se pulse un poco antes de tocar el suelo
    [SerializeField] private float jumpBufferTime = 0.12f;
    // Salta aunque se pulse justo después de dejar el suelo
    [SerializeField] private float coyoteTime = 0.1f;
    // Capas que cuentan como suelo (suelo y plataformas)
    [SerializeField] private LayerMask groundLayers;

    [Header("Vida")]
    [SerializeField] private int maxHearts = 3;
    // Golpes que aguanta la barra de cada corazón
    [SerializeField] private int hitsPerHeart = 3;
    // Segundos sin poder recibir otro golpe después de uno
    [SerializeField] private float invulnerableTime = 1.3f;
    // Si cae por debajo de esta altura, ha caído a un hueco
    [SerializeField] private float fallLimit = -12f;
    // Al perder un corazón o caer a un barranco vuelve esta distancia antes
    [SerializeField] private float respawnDistance = 4f;
    // Segundos que tarda en reaparecer
    [SerializeField] private float respawnDelay = 2f;

    [Header("Espada (no se gasta)")]
    [SerializeField] private float swordCooldown = 0.35f;
    // Zona del espadazo delante de Noah (centro respecto a sus pies, y tamaño)
    [SerializeField] private Vector2 swordOffset = new Vector2(1.2f, 1f);
    [SerializeField] private Vector2 swordSize = new Vector2(1.8f, 1.8f);
    [SerializeField] private int swordDamage = 1;

    [Header("Armas para lanzar y escudo")]
    // Arma con la que empieza (puede estar vacío: tiene que cogerla)
    [SerializeField] private WeaponData startWeapon;
    // Lanzamientos que da cada arma que se coge (si es la misma que lleva, se suman)
    [SerializeField] private int usesPerWeapon = 10;
    [SerializeField] private int maxWeaponUses = 30;
    // Golpes que puede llegar a aguantar el escudo (cada escudo que coge suma uno)
    [SerializeField] private int maxShieldCharges = 3;
    // Desde dónde sale el arma, respecto a los pies de Noah
    [SerializeField] private Vector2 throwOffset = new Vector2(0.8f, 0.9f);

    [Header("Sonidos")]
    [SerializeField] private AudioClip jumpSound;
    [SerializeField] private AudioClip throwSound;
    [SerializeField] private AudioClip swordSound;
    [SerializeField] private AudioClip hurtSound;
    [SerializeField] private AudioClip shieldBreakSound;

    // Se avisa cuando se acaba la partida (lo usa la pantalla de fin)
    public event Action GameOver;

    // ---------- Estado que leen la animación y el marcador ----------
    public int Hearts { get; private set; }
    public int MaxHearts => maxHearts;
    // Golpes que le quedan a la barra del corazón actual
    public int Energy { get; private set; }
    public int MaxEnergy => hitsPerHeart;
    public WeaponData Weapon { get; private set; }
    // Lanzamientos que le quedan al arma que lleva
    public int WeaponUses { get; private set; }
    // Golpes que aguanta el escudo (0 = no lleva escudo)
    public int ShieldCharges { get; private set; }
    public bool HasShield => ShieldCharges > 0;
    public bool IsGrounded { get; private set; }
    public bool IsCrouching { get; private set; }
    public bool IsDead { get; private set; }
    // Ha perdido un corazón (o ha caído a un barranco) y espera para reaparecer
    public bool IsDown { get; private set; }
    // Ha entrado en la casa de la meta: ya no se mueve ni le pueden golpear
    public bool IsFinished { get; private set; }
    // Mientras espera tras caer a un barranco, o dentro de la casa, no se le ve
    public bool IsHidden { get; private set; }
    public bool IsInvulnerable => Time.time < invulnerableUntil;
    // Armadura: mientras dura los enemigos y los pinchos no le hacen daño, y los malos que toca desaparecen
    public bool IsArmored => Time.time < armorUntil;
    public float ArmorTimeLeft => Mathf.Max(0f, armorUntil - Time.time);
    // 1 = mira a la derecha, -1 = a la izquierda
    public int Facing { get; private set; } = 1;
    public float HorizontalSpeed => Mathf.Abs(rb.linearVelocity.x);
    // Metros hasta lo más lejos que ha llegado
    public float Meters => Mathf.Max(0f, furthestX - startX);
    // Cambian cada vez que lanza, da un espadazo o recibe un golpe (para la animación)
    public int ThrowCount { get; private set; }
    public int SwordCount { get; private set; }
    public int HurtCount { get; private set; }

    Rigidbody2D rb;
    CapsuleCollider2D body;
    AudioSource audioSource;
    Vector2 standSize;
    Vector2 standOffset;
    float startX;
    float furthestX;
    int pointsGivenForMeters;
    float moveInput;
    bool crouchInput;
    Vector3 lastSafePosition;
    float invulnerableUntil;
    float armorUntil;
    float stunnedUntil;
    float reappearAt;
    AudioClip deathSound;
    // Después de reaparecer espera parado un momento (o hasta que se pulse algo)
    float waitUntil;
    float lastGroundedTime = -10f;
    float jumpPressedTime = -10f;
    float lastThrowTime = -10f;
    float lastSwordTime = -10f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        body = GetComponent<CapsuleCollider2D>();
        audioSource = GetComponent<AudioSource>();
        deathSound = Resources.Load<AudioClip>("Sonidos/muerte");
        rb.freezeRotation = true;
        standSize = body.size;
        standOffset = body.offset;
    }

    void Start()
    {
        Hearts = maxHearts;
        Energy = hitsPerHeart;
        if (startWeapon != null) GiveWeapon(startWeapon);
        startX = transform.position.x;
        furthestX = startX;
        lastSafePosition = transform.position;
        Time.timeScale = 1f;
        GroundShadow.Attach(gameObject, standSize.x * 1.8f, groundLayers);
    }

    void Update()
    {
        if (IsDead || IsFinished || Time.timeScale == 0f) return;

        if (IsDown)
        {
            if (Time.time >= reappearAt) Reappear();
            return;
        }

        CheckGround();
        ReadInput();
        UpdateCrouch();
        TryJump();

        furthestX = Mathf.Max(furthestX, transform.position.x);
        GiveMeterPoints();

        if (transform.position.y < fallLimit) FellInPit();
    }

    void FixedUpdate()
    {
        if (IsDead || IsDown || IsFinished) return;

        // Sin tocar nada corre solo, cada vez más rápido
        float progress = Mathf.Clamp01(Meters / metersToMaxSpeed);
        float runSpeed = Mathf.Lerp(startSpeed, maxSpeed, progress);
        float target = runSpeed;
        if (moveInput > 0.1f) target = runSpeed * fastMultiplier;
        target *= speedMultiplier;
        // Retroceder va a su propia velocidad, para que se note bien
        if (moveInput < -0.1f) target = -backSpeed;
        if (IsCrouching) target *= crouchMultiplier;
        if (Time.time < stunnedUntil) target *= 0.4f;
        // Recién reaparecido: parado hasta que pase un momento o se mueva
        if (Time.time < waitUntil && moveInput == 0f) target = 0f;

        // No puede retroceder más allá del límite (lo de atrás ya no existe)
        if (rb.position.x <= furthestX - maxBacktrack && target < 0f) target = 0f;

        float newX = Mathf.MoveTowards(rb.linearVelocity.x, target, acceleration * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);

        Facing = moveInput < -0.1f ? -1 : 1;
    }

    // ---------- Controles (teclado y mando) ----------

    private void ReadInput()
    {
        Keyboard k = Keyboard.current;
        Gamepad g = Gamepad.current;

        moveInput = 0f;
        if (k != null && k.leftArrowKey.isPressed) moveInput -= 1f;
        if (k != null && k.rightArrowKey.isPressed) moveInput += 1f;
        if (g != null && Mathf.Abs(g.leftStick.x.ReadValue()) > 0.3f) moveInput = g.leftStick.x.ReadValue();
        if (g != null && g.dpad.left.isPressed) moveInput = -1f;
        if (g != null && g.dpad.right.isPressed) moveInput = 1f;

        crouchInput = (k != null && k.downArrowKey.isPressed)
            || (g != null && (g.dpad.down.isPressed || g.leftStick.y.ReadValue() < -0.5f));

        if ((k != null && k.spaceKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame)) PressJump();
        if ((k != null && k.spaceKey.wasReleasedThisFrame) || (g != null && g.buttonSouth.wasReleasedThisFrame)) ReleaseJump();
        if ((k != null && k.sKey.wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame)) PressSword();
        if ((k != null && k.aKey.wasPressedThisFrame) || (g != null && g.buttonWest.wasPressedThisFrame)) PressThrow();
    }

    // ---------- Acciones (las usan el teclado, el mando y los botones de la pantalla) ----------

    // -1 retrocede, 0 corre normal, 1 corre más rápido
    public void SetMove(float value)
    {
        moveInput = Mathf.Clamp(value, -1f, 1f);
    }

    public void SetCrouch(bool value)
    {
        crouchInput = value;
    }

    public void PressJump()
    {
        jumpPressedTime = Time.time;
        // Si estaba esperando tras reaparecer, ya puede seguir
        waitUntil = 0f;
    }

    // Salto corto si se suelta pronto
    public void ReleaseJump()
    {
        if (rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
        }
    }

    // Espadazo: golpea lo que tiene justo delante (malos, baúles y huesos que le lanzan)
    public void PressSword()
    {
        if (IsDead || Time.time - lastSwordTime < swordCooldown) return;
        lastSwordTime = Time.time;
        SwordCount++;
        PlaySound(swordSound);

        Vector2 center = (Vector2)transform.position + new Vector2(swordOffset.x * Facing, swordOffset.y);
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, swordSize, 0f))
        {
            MonsterEnemy enemy = hit.GetComponentInParent<MonsterEnemy>();
            if (enemy != null && !enemy.IsDead) enemy.TakeDamage(swordDamage, transform.position);

            TreasureChest chest = hit.GetComponentInParent<TreasureChest>();
            if (chest != null) chest.Open();

            // Rompe los huesos que le tiran
            ThrownWeapon thrown = hit.GetComponent<ThrownWeapon>();
            if (thrown != null && !thrown.FromPlayer) thrown.Break();
        }
    }

    public void PressThrow()
    {
        if (IsDead) return;

        // Sin arma para lanzar, se defiende con su espada
        if (Weapon == null)
        {
            PressSword();
            return;
        }

        if (Time.time - lastThrowTime < Weapon.cooldown) return;
        lastThrowTime = Time.time;
        ThrowCount++;

        Vector3 start = transform.position + new Vector3(throwOffset.x * Facing, throwOffset.y, 0f);
        ThrownWeapon.Launch(Weapon, start, Facing, true);
        PlaySound(throwSound);

        // Cada arma se puede lanzar unas pocas veces
        WeaponUses--;
        if (WeaponUses <= 0)
        {
            Weapon = null;
            ShowMessage("¡USA LA ESPADA!", 1f);
        }
    }

    // Salta si lo ha pedido hace muy poco y está (o acaba de estar) en el suelo
    private void TryJump()
    {
        bool wantsToJump = Time.time - jumpPressedTime <= jumpBufferTime;
        bool canJump = Time.time - lastGroundedTime <= coyoteTime;
        if (!wantsToJump || !canJump) return;

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpSpeed);
        jumpPressedTime = -10f;
        lastGroundedTime = -10f;
        PlaySound(jumpSound);
    }

    // Agachado: el cuerpo se hace más bajo (así pasan por encima los huesos y los fantasmas)
    private void UpdateCrouch()
    {
        bool crouch = crouchInput && IsGrounded;
        if (crouch == IsCrouching) return;

        IsCrouching = crouch;
        body.size = crouch ? new Vector2(standSize.x, standSize.y * 0.55f) : standSize;
        body.offset = crouch ? new Vector2(standOffset.x, standOffset.y * 0.55f) : standOffset;
    }

    // ---------- Suelo y metros ----------

    private void CheckGround()
    {
        Bounds b = body.bounds;
        Vector2 boxSize = new Vector2(b.size.x * 0.8f, 0.1f);
        Vector2 boxCenter = new Vector2(b.center.x, b.min.y);
        RaycastHit2D hit = Physics2D.BoxCast(boxCenter, boxSize, 0f, Vector2.down, 0.08f, groundLayers);

        // Subiendo a través de una plataforma no cuenta como suelo
        IsGrounded = hit.collider != null && rb.linearVelocity.y <= 0.1f;
        if (!IsGrounded) return;

        lastGroundedTime = Time.time;
        // Sitio seguro para volver si cae a un hueco
        lastSafePosition = transform.position;
    }

    // Un punto por cada metro nuevo recorrido (retroceder no da puntos)
    private void GiveMeterPoints()
    {
        int meters = Mathf.FloorToInt(Meters);
        if (meters <= pointsGivenForMeters) return;
        GameSession.AddPoints(meters - pointsGivenForMeters);
        pointsGivenForMeters = meters;
    }

    // ---------- Armas, escudo, vida y fin ----------

    // La llama un arma del suelo o un baúl. Si es la misma que lleva, se suman los lanzamientos;
    // si es otra, la cambia.
    public void GiveWeapon(WeaponData weapon)
    {
        if (weapon == Weapon) WeaponUses = Mathf.Min(maxWeaponUses, WeaponUses + usesPerWeapon);
        else WeaponUses = usesPerWeapon;
        Weapon = weapon;
    }

    // La llama el escudo del suelo o un baúl: el escudo aguanta un golpe más (y se ve más grande).
    // Devuelve false si ya tenía el escudo al máximo.
    public bool GiveShield()
    {
        if (ShieldCharges >= maxShieldCharges) return false;
        ShieldCharges++;
        return true;
    }

    // La llama un corazón: un corazón más o, si los tiene todos, llena la barra.
    // Devuelve false si no le faltaba nada.
    public bool GiveHeart()
    {
        if (Hearts < maxHearts)
        {
            Hearts++;
            return true;
        }
        if (Energy < hitsPerHeart)
        {
            Energy = hitsPerHeart;
            return true;
        }
        return false;
    }

    // La llama la armadura: unos segundos sin recibir daño de los enemigos ni los pinchos
    public void GiveArmor(float seconds)
    {
        armorUntil = Mathf.Max(armorUntil, Time.time + seconds);
    }

    // La llaman los malos, sus disparos y los pinchos.
    // Devuelve true si el golpe se ha parado (con la armadura o el escudo; el escudo pierde una carga).
    public bool TakeHit(Vector2 fromPosition)
    {
        if (IsDead || IsDown || IsFinished) return false;
        if (IsArmored) return true;
        if (IsInvulnerable) return false;

        if (HasShield)
        {
            ShieldCharges--;
            invulnerableUntil = Time.time + invulnerableTime;
            HurtCount++;
            PlaySound(shieldBreakSound);
            ShowMessage("¡EL ESCUDO TE SALVÓ!", 1.2f);
            Narrator.Say("escudosalva");
            Sparkles.Burst(transform.position + Vector3.up, 24, 0.9f, new Color(1f, 0.75f, 0.3f));
            return true;
        }

        LoseEnergy();
        if (IsDead || IsDown) return false;

        // Saltito y un momento más lento
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 6f);
        stunnedUntil = Time.time + 0.4f;
        return false;
    }

    private void FellInPit()
    {
        int heartsBefore = Hearts;
        LoseEnergy();
        if (IsDead) return;

        // Va ya antes del barranco, sin verse, para que la cámara no enseñe el vacío
        GoDown();
        IsHidden = true;
        transform.position = FindRespawnPoint();
        // Si ha perdido un corazón se queda ese mensaje; si no, se le dice que salte
        if (Hearts == heartsBefore) ShowMessage("¡SALTA EL BARRANCO!", respawnDelay);
    }

    // Se queda caído y sin control hasta que reaparece
    private void GoDown()
    {
        if (IsDown) return;
        IsDown = true;
        reappearAt = Time.time + respawnDelay;
        PlaySound(deathSound);

        moveInput = 0f;
        crouchInput = false;
        UpdateCrouch();
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
    }

    // La llama la casa de la meta: entra y desaparece
    public void Finish()
    {
        IsFinished = true;
        IsHidden = true;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
    }

    // Reaparece un poco antes, parado un momento y sin que le puedan golpear
    private void Reappear()
    {
        if (!IsHidden) transform.position = FindRespawnPoint();
        IsDown = false;
        IsHidden = false;
        Facing = 1;

        rb.simulated = true;
        rb.linearVelocity = Vector2.zero;
        jumpPressedTime = -10f;
        lastGroundedTime = -10f;
        stunnedUntil = 0f;
        waitUntil = Time.time + 0.8f;
        invulnerableUntil = waitUntil + invulnerableTime;
        Sparkles.Burst(transform.position + Vector3.up, 24, 0.9f, Color.white);
    }

    // Busca suelo firme unos metros antes del último sitio seguro
    private Vector3 FindRespawnPoint()
    {
        float backLimit = furthestX - maxBacktrack + 1f;
        for (float distance = respawnDistance; distance > 0f; distance -= 0.5f)
        {
            float x = Mathf.Max(lastSafePosition.x - distance, backLimit);
            Vector2 from = new Vector2(x, lastSafePosition.y + 4f);
            RaycastHit2D hit = Physics2D.Raycast(from, Vector2.down, 8f, groundLayers);
            if (hit.collider != null && Mathf.Abs(hit.point.y - lastSafePosition.y) < 0.6f)
            {
                return new Vector3(x, hit.point.y + 0.5f, 0f);
            }
        }
        return lastSafePosition + Vector3.up * 0.5f;
    }

    // Un golpe gasta un trozo de la barra; si se vacía, se pierde un corazón
    private void LoseEnergy()
    {
        HurtCount++;
        invulnerableUntil = Time.time + invulnerableTime;
        PlaySound(hurtSound);

        Energy--;
        if (Energy > 0) return;

        Hearts--;
        if (Hearts <= 0)
        {
            Die();
            return;
        }

        Energy = hitsPerHeart;
        ShowMessage("¡HAS PERDIDO UN CORAZÓN!", 1.5f);
        Narrator.Say("vida");
        GoDown();
    }

    private void Die()
    {
        if (IsDead) return;
        IsDead = true;
        Hearts = 0;
        Energy = 0;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        PlaySound(deathSound);

        Narrator.Say("gameover");
        GameOver?.Invoke();
    }

    private void ShowMessage(string text, float seconds)
    {
        ScoreManager hud = FindAnyObjectByType<ScoreManager>();
        if (hud != null) hud.ShowMessage(text, seconds);
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }
}
