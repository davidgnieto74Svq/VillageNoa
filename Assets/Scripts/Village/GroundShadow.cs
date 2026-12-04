using UnityEngine;

// Sombra suave en el suelo debajo de un personaje (el héroe y los malos), para que no parezca que flotan.
// Busca el suelo justo debajo: cuanto más alto está el personaje, más pequeña y clara es la sombra.
// Se ejecuta después de que se muevan los personajes y la cámara.
[DefaultExecutionOrder(10002)]
public class GroundShadow : MonoBehaviour
{
    // Por encima del suelo (2) y por debajo de los personajes (9 y 10)
    const int SortingOrder = 3;
    const float MaxHeight = 6f;
    const float Darkness = 0.65f;

    Transform shadow;
    SpriteRenderer shadowRenderer;
    float width;
    LayerMask groundLayers;
    HeroPlayer hero;
    MonsterEnemy monster;

    // Pone una sombra de este ancho debajo del objeto
    public static GroundShadow Attach(GameObject owner, float width, LayerMask groundLayers)
    {
        GroundShadow component = owner.AddComponent<GroundShadow>();
        component.width = width;
        component.groundLayers = groundLayers;
        return component;
    }

    void Start()
    {
        hero = GetComponent<HeroPlayer>();
        monster = GetComponent<MonsterEnemy>();

        // No es hija del personaje, así no se gira ni se encoge con él
        GameObject go = new GameObject("Sombra de " + name);
        shadow = go.transform;
        shadowRenderer = go.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite = SoftSprites.Shadow;
        shadowRenderer.sortingOrder = SortingOrder;
    }

    void OnDestroy()
    {
        if (shadow != null) Destroy(shadow.gameObject);
    }

    void LateUpdate()
    {
        bool hidden = (hero != null && (hero.IsHidden || hero.IsDead)) || (monster != null && monster.IsDead);
        RaycastHit2D hit = hidden ? default : Physics2D.Raycast((Vector2)transform.position + Vector2.up * 0.3f, Vector2.down, MaxHeight + 0.3f, groundLayers);
        if (hit.collider == null)
        {
            shadowRenderer.enabled = false;
            return;
        }

        float height = Mathf.Clamp01((transform.position.y - hit.point.y) / MaxHeight);
        float size = width * Mathf.Lerp(1.15f, 0.5f, height);
        shadowRenderer.enabled = true;
        shadowRenderer.color = new Color(1f, 1f, 1f, Darkness * (1f - height * 0.8f));
        shadow.position = new Vector3(transform.position.x, hit.point.y + 0.04f, 0f);
        shadow.localScale = new Vector3(size, size * 0.32f, 1f);
    }
}
