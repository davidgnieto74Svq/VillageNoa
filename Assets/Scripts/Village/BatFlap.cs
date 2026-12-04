using UnityEngine;

// Murciélago (nivel 2): bate las alas pasando por sus dibujos uno tras otro.
// Lleva detrás un brillo suave para que se vea bien sobre el cielo oscuro de la noche.
// Cuando lo derrotan (MonsterEnemy.IsDead) cae dando vueltas y se desvanece.
// Se pone en el objeto del dibujo, hijo del malo. Los dibujos los crea el menú Village > Generar árboles, metas y murciélagos.
[RequireComponent(typeof(SpriteRenderer))]
public class BatFlap : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    // Aleteos por segundo (dibujos por segundo = esto x número de dibujos)
    [SerializeField] private float flapsPerSecond = 3f;
    [SerializeField] private Color glowColor = new Color(0.8f, 0.7f, 1f, 0.45f);
    [SerializeField] private float glowSize = 2.4f;

    SpriteRenderer sprite;
    SpriteRenderer glow;
    MonsterEnemy enemy;
    float offset;
    float deadTime;

    void Start()
    {
        sprite = GetComponent<SpriteRenderer>();
        enemy = GetComponentInParent<MonsterEnemy>();
        // Así no aletean todos a la vez
        offset = Random.value;

        GameObject go = new GameObject("Brillo");
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one * glowSize;
        glow = go.AddComponent<SpriteRenderer>();
        glow.sprite = SoftSprites.Glow;
        glow.color = glowColor;
        glow.sortingLayerID = sprite.sortingLayerID;
        glow.sortingOrder = sprite.sortingOrder - 1;
    }

    void Update()
    {
        if (enemy != null && enemy.IsDead)
        {
            // Cae dando vueltas y se desvanece
            deadTime += Time.deltaTime;
            transform.position += Vector3.down * (2f + deadTime * 8f) * Time.deltaTime;
            transform.Rotate(0f, 0f, 540f * Time.deltaTime);
            float alpha = Mathf.Clamp01(1f - deadTime / 0.7f);
            sprite.color = new Color(1f, 1f, 1f, alpha);
            glow.color = new Color(glowColor.r, glowColor.g, glowColor.b, glowColor.a * alpha);
            return;
        }

        if (frames == null || frames.Length == 0) return;
        int index = Mathf.FloorToInt((Time.time + offset) * flapsPerSecond * frames.Length) % frames.Length;
        sprite.sprite = frames[index];
    }
}
