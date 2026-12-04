using Spine.Unity;
using UnityEngine;

// Pone el dibujo del personaje elegido en el menú (Noah o Alice) y lo anima según lo que hace
// el jugador: quieto, correr, saltar, agacharse, espadazo, lanzar, recibir un golpe y caer.
// Si lleva escudo usa las animaciones "con escudo" y el escudo crece con cada golpe extra.
// También lo gira hacia donde mira, lo hace parpadear mientras no le pueden golpear
// y brilla en dorado mientras lleva la armadura.
// Se pone en el objeto del dibujo, hijo del jugador.
[RequireComponent(typeof(SkeletonAnimation))]
public class HeroAnimator : MonoBehaviour
{
    // Personajes que se pueden elegir (en el mismo orden que en el menú)
    [SerializeField] private HeroData[] heroes;
    // Lo que dura la animación de lanzar, espadazo o golpe antes de volver a la normal
    [SerializeField] private float actionTime = 0.3f;
    // El espadazo y el lanzamiento se ven más rápidos que en la animación original
    [SerializeField] private float actionSpeed = 2f;
    // Hueso del escudo y cuánto crece por cada golpe extra que aguanta
    [SerializeField] private string shieldBone = "shield";
    [SerializeField] private float growPerExtraCharge = 0.3f;
    // No hay animación de agacharse: el dibujo se encoge de alto mientras está agachado
    [SerializeField] private float crouchHeight = 0.6f;
    [SerializeField] private Color armorColor = new Color(1f, 0.85f, 0.3f);

    SkeletonAnimation skeleton;
    HeroPlayer player;
    MeshRenderer meshRenderer;
    HeroData hero;
    Spine.Bone shield;
    string current;
    int lastThrow;
    int lastSword;
    int lastHurt;
    float actionUntil;
    Vector3 normalScale;

    void Awake()
    {
        // Pone el dibujo del personaje elegido antes de que empiece nada
        skeleton = GetComponent<SkeletonAnimation>();
        int index = Mathf.Clamp(HeroData.SelectedIndex, 0, heroes.Length - 1);
        hero = heroes[index];
        skeleton.skeletonDataAsset = hero.skeletonData;
        skeleton.Initialize(true);
        transform.localScale = Vector3.one * hero.scale;
    }

    void Start()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        player = GetComponentInParent<HeroPlayer>();
        shield = skeleton.Skeleton.FindBone(shieldBone);
        normalScale = transform.localScale;
        // Después de cada animación, agranda el escudo según los golpes que aguanta
        skeleton.UpdateLocal += GrowShield;
        Play(hero.idle, true);
    }

    void OnDestroy()
    {
        if (skeleton != null) skeleton.UpdateLocal -= GrowShield;
    }

    void Update()
    {
        bool withShield = player.HasShield;

        // Mira hacia donde va
        skeleton.Skeleton.ScaleX = player.Facing;

        // Agachado: más bajito (poco a poco, para que no dé un salto brusco)
        Vector3 target = player.IsCrouching ? new Vector3(normalScale.x, normalScale.y * crouchHeight, normalScale.z) : normalScale;
        transform.localScale = Vector3.MoveTowards(transform.localScale, target, Time.deltaTime * 4f);

        // Armadura: brilla en dorado (latiendo). Golpe reciente: parpadea.
        bool armored = player.IsArmored;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 10f);
        skeleton.Skeleton.SetColor(armored ? Color.Lerp(Color.white, armorColor, pulse) : Color.white);
        meshRenderer.enabled = !player.IsHidden && (armored || player.IsDead || player.IsDown || !player.IsInvulnerable || Mathf.Repeat(Time.time * 12f, 1f) > 0.35f);

        if (player.IsDead || player.IsDown)
        {
            // Al reaparecer no repite la animación del golpe
            lastHurt = player.HurtCount;
            actionUntil = 0f;
            skeleton.timeScale = 1f;
            Play(withShield ? hero.deadShield : hero.dead, false);
            return;
        }

        // Lanzar, espadazo o recibir un golpe: se ve un momento y luego vuelve a la normal
        if (player.HurtCount != lastHurt)
        {
            lastHurt = player.HurtCount;
            StartAction(withShield ? hero.hurtShield : hero.hurt, 1f);
        }
        if (player.ThrowCount != lastThrow)
        {
            lastThrow = player.ThrowCount;
            StartAction(withShield ? hero.throwingShield : hero.throwing, actionSpeed);
        }
        if (player.SwordCount != lastSword)
        {
            lastSword = player.SwordCount;
            StartAction(withShield ? hero.swordShield : hero.sword, actionSpeed);
        }
        if (Time.time < actionUntil) return;

        skeleton.timeScale = 1f;
        if (!player.IsGrounded) Play(withShield ? hero.jumpShield : hero.jump, false);
        else if (player.HorizontalSpeed > 0.5f) Play(withShield ? hero.runShield : hero.run, true);
        else Play(withShield ? hero.idleShield : hero.idle, true);
    }

    private void GrowShield(ISkeletonAnimation animated)
    {
        if (shield == null) return;
        // Siempre desde su tamaño original (las animaciones no lo tocan, así no se acumula
        // cada fotograma y vuelve a su tamaño al perder escudos)
        float scale = 1f + growPerExtraCharge * Mathf.Max(0, player.ShieldCharges - 1);
        shield.ScaleX = shield.Data.ScaleX * scale;
        shield.ScaleY = shield.Data.ScaleY * scale;
    }

    private void StartAction(string animationName, float speed)
    {
        actionUntil = Time.time + actionTime;
        skeleton.timeScale = speed;
        // Empieza desde el principio aunque ya estuviera puesta
        current = null;
        Play(animationName, false);
    }

    // Cambia de animación solo si es distinta de la que ya está puesta
    private void Play(string animationName, bool loop)
    {
        if (current == animationName) return;
        current = animationName;
        skeleton.AnimationState.SetAnimation(0, animationName, loop);
    }
}
