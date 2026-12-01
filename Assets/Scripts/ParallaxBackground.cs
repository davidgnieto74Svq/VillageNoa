using UnityEngine;

// Fondo con efecto parallax que sigue a la cámara.
// Cada capa es un objeto con 3 copias del mismo dibujo una al lado de otra (izquierda, centro, derecha),
// así se puede repetir sin fin hacia los lados.
// followX / followY: 1 = se mueve con la cámara (parece muy lejos, como el cielo)
//                    0 = se queda quieto en el mundo (como el suelo)
// Se ejecuta después de que Cinemachine mueva la cámara, para que el fondo no tiemble.
[DefaultExecutionOrder(10000)]
public class ParallaxBackground : MonoBehaviour
{
    [System.Serializable]
    public class Layer
    {
        public Transform root;
        [Range(0f, 1f)] public float followX = 0.5f;
        [Range(0f, 1f)] public float followY = 0.9f;
        [HideInInspector] public Vector3 startPosition;
        [HideInInspector] public float tileWidth;
    }

    [SerializeField] private Layer[] layers;

    Transform cameraTransform;
    Vector3 cameraStartPosition;

    void Start()
    {
        cameraTransform = Camera.main.transform;
        cameraStartPosition = cameraTransform.position;

        foreach (Layer layer in layers)
        {
            // Todas las capas empiezan centradas en la cámara
            layer.root.position = new Vector3(cameraStartPosition.x, cameraStartPosition.y, layer.root.position.z);
            layer.startPosition = layer.root.position;

            SpriteRenderer sprite = layer.root.GetComponentInChildren<SpriteRenderer>();
            layer.tileWidth = sprite != null ? sprite.bounds.size.x : 0f;
        }
    }

    void LateUpdate()
    {
        Vector3 cameraMovement = cameraTransform.position - cameraStartPosition;

        foreach (Layer layer in layers)
        {
            float x = layer.startPosition.x + cameraMovement.x * layer.followX;
            float y = layer.startPosition.y + cameraMovement.y * layer.followY;

            // Cuando la cámara se aleja, salta una copia para que las 3 copias siempre la cubran
            if (layer.tileWidth > 0f)
            {
                float distance = cameraTransform.position.x - x;
                x += Mathf.Round(distance / layer.tileWidth) * layer.tileWidth;
            }

            layer.root.position = new Vector3(x, y, layer.root.position.z);
        }
    }
}
