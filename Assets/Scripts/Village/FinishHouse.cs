using System;
using UnityEngine;

// Meta del nivel: una casa (o un castillo) con el cartel "META". Cuando el héroe llega a la puerta (pisando el suelo)
// entra en la casa y se avisa al generador para pasar al nivel siguiente.
// Detrás de la puerta hay una pared que no se ve, para que no se pueda saltar por encima.
public class FinishHouse : MonoBehaviour
{
    Action onEnter;
    bool entered;

    // Crea la casa con el centro de la puerta en x, sobre el suelo normal (altura 0).
    // spritePath: dibujo en Resources (con el punto de apoyo abajo, en el centro de la puerta)
    public static FinishHouse Spawn(float x, Transform parent, string spritePath, Action onEnter)
    {
        GameObject go = new GameObject("Meta");
        go.transform.SetParent(parent);
        go.transform.position = new Vector3(x, 0f, 0f);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = Resources.Load<Sprite>(spritePath);
        if (renderer.sprite == null) renderer.sprite = Resources.Load<Sprite>("Meta/Casa");
        // Detrás del héroe y delante de los adornos
        renderer.sortingOrder = 1;

        // Zona de la puerta
        BoxCollider2D door = go.AddComponent<BoxCollider2D>();
        door.isTrigger = true;
        door.size = new Vector2(1.4f, 30f);
        door.offset = new Vector2(0f, 15f);

        // Pared invisible detrás de la puerta
        GameObject wall = new GameObject("Pared");
        wall.layer = LayerMask.NameToLayer("Floor");
        wall.transform.SetParent(go.transform, false);
        BoxCollider2D solid = wall.AddComponent<BoxCollider2D>();
        solid.size = new Vector2(1f, 60f);
        solid.offset = new Vector2(1.4f, 25f);

        FinishHouse house = go.AddComponent<FinishHouse>();
        house.onEnter = onEnter;
        return house;
    }

    void OnTriggerEnter2D(Collider2D other) => TryEnter(other);
    void OnTriggerStay2D(Collider2D other) => TryEnter(other);

    private void TryEnter(Collider2D other)
    {
        if (entered) return;
        HeroPlayer player = other.GetComponentInParent<HeroPlayer>();
        if (player == null || player.IsDead || player.IsDown || !player.IsGrounded) return;

        entered = true;
        player.Finish();
        Sparkles.Burst(transform.position + Vector3.up * 1.5f, 40, 1.2f, new Color(1f, 0.85f, 0.3f));
        onEnter?.Invoke();
    }
}
