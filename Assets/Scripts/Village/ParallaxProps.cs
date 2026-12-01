using System.Collections.Generic;
using UnityEngine;

// Capa del fondo hecha con objetos de la aldea (árboles, arbustos, molinos de paja...)
// tintados para que parezcan lejanos. Se mueve más despacio que la cámara (efecto parallax)
// y, cuando un objeto se queda atrás, pasa al otro lado, así la capa no se acaba nunca.
// Se ejecuta después de que Cinemachine mueva la cámara, para que no tiemble.
[DefaultExecutionOrder(10001)]
public class ParallaxProps : MonoBehaviour
{
    // Dibujos que se usan (se elige uno al azar para cada hueco)
    [SerializeField] private Sprite[] sprites;
    // 0 = se queda quieta en el mundo, 1 = se mueve con la cámara (parece muy lejos)
    [Range(0f, 1f)] [SerializeField] private float follow = 0.5f;
    [SerializeField] private float followY = 0.9f;
    // Tamaño de los dibujos y color (más oscuro y azulado = más lejos)
    [SerializeField] private float scale = 2f;
    [SerializeField] private Color tint = new Color(0.55f, 0.7f, 0.6f, 1f);
    [SerializeField] private int sortingOrder = -90;
    // Ancho que cubre la capa y separación entre objetos
    [SerializeField] private float width = 60f;
    [SerializeField] private Vector2 spacing = new Vector2(2.5f, 5f);
    // Altura de la base de los objetos respecto a la cámara
    [SerializeField] private float baseHeight = -4f;

    readonly List<Transform> props = new List<Transform>();
    Transform cameraTransform;
    Vector3 cameraStart;
    Vector3 layerStart;

    void Start()
    {
        cameraTransform = Camera.main.transform;
        cameraStart = cameraTransform.position;
        transform.position = new Vector3(cameraStart.x, cameraStart.y + baseHeight, transform.position.z);
        layerStart = transform.position;

        // Reparte los objetos a lo ancho, con separaciones al azar
        float x = -width / 2f;
        while (x < width / 2f)
        {
            GameObject go = new GameObject("Prop");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(x, 0f, 0f);
            go.transform.localScale = Vector3.one * scale * Random.Range(0.85f, 1.15f);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprites[Random.Range(0, sprites.Length)];
            renderer.color = tint;
            renderer.sortingOrder = sortingOrder;
            renderer.flipX = Random.value < 0.5f;
            props.Add(go.transform);
            x += Random.Range(spacing.x, spacing.y);
        }
    }

    void LateUpdate()
    {
        Vector3 moved = cameraTransform.position - cameraStart;
        transform.position = new Vector3(layerStart.x + moved.x * follow, layerStart.y + moved.y * followY, layerStart.z);

        // Lo que se queda muy atrás pasa delante (y al revés si se retrocede)
        float cameraX = cameraTransform.position.x;
        foreach (Transform prop in props)
        {
            float distance = prop.position.x - cameraX;
            if (distance < -width / 2f) prop.localPosition += Vector3.right * width;
            else if (distance > width / 2f) prop.localPosition -= Vector3.right * width;
        }
    }
}
