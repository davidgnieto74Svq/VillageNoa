using UnityEngine;
using UnityEngine.Tilemaps;

// Baldosa con varios dibujos que encajan entre sí: según la casilla usa uno u otro, y el dibujo
// solo se repite cada "columns" casillas a lo ancho y cada "rows" casillas hacia abajo.
// Así el suelo realista no se ve igual en todas las casillas.
// Los dibujos van por filas: primero la fila de arriba (de izquierda a derecha), luego la siguiente...
// Los crea el menú Village > Generar suelo realista.
[CreateAssetMenu(menuName = "Village/Baldosa con variantes", fileName = "Baldosa")]
public class VariantTile : TileBase
{
    public Sprite[] sprites;
    public int columns = 1;
    public int rows = 1;
    // Choque: Grid = la casilla entera
    public Tile.ColliderType colliderType = Tile.ColliderType.Grid;

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        if (sprites == null || sprites.Length == 0) return;

        int column = Mod(position.x, columns);
        // La fila 0 es la casilla que está justo debajo de la superficie (y = -1) y se cuenta hacia abajo
        int row = Mod(-position.y - 1, rows);
        int index = Mathf.Min(row * columns + column, sprites.Length - 1);

        tileData.sprite = sprites[index];
        tileData.color = Color.white;
        tileData.transform = Matrix4x4.identity;
        tileData.flags = TileFlags.LockTransform | TileFlags.LockColor;
        tileData.colliderType = colliderType;
    }

    static int Mod(int value, int divisor)
    {
        if (divisor <= 1) return 0;
        int result = value % divisor;
        return result < 0 ? result + divisor : result;
    }
}
