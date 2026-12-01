using UnityEngine;

// Datos de un arma que Noah puede lanzar (lanza, martillo, espada...).
// Es un archivo de datos (ScriptableObject): se crea uno por arma en Assets/Weapons.
[CreateAssetMenu(menuName = "Village/Arma", fileName = "Arma")]
public class WeaponData : ScriptableObject
{
    // Nombre que se enseña y se dice al cogerla
    public string displayName = "LANZA";
    // Nombre del audio de la voz en Resources/Voz
    public string voiceClip = "lanza";
    // Dibujo del arma (en el suelo, en el marcador y al lanzarla)
    public Sprite sprite;
    // Tamaño del dibujo al lanzarla
    public float projectileScale = 1f;

    [Header("Lanzamiento")]
    // Velocidad hacia delante
    public float speed = 16f;
    // Velocidad hacia arriba al salir (el martillo hace un arco)
    public float upSpeed = 0f;
    // Cuánto le afecta la gravedad (0 = va recta)
    public float gravity = 0f;
    // Vueltas por segundo mientras vuela (0 = no gira)
    public float spinSpeed = 0f;
    // Golpes que quita a un malo
    public int damage = 1;
    // Segundos de vida antes de desaparecer (marca el alcance)
    public float lifeTime = 1.2f;
    // Tiempo mínimo entre dos lanzamientos
    public float cooldown = 0.3f;
    // Atraviesa a los malos en vez de romperse al primero
    public bool piercing = false;
}
