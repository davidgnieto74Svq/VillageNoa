using UnityEngine;

// Dibujos suaves hechos por código (se crean una sola vez y se reutilizan):
//  - Glow: un círculo blanco que se desvanece hacia el borde (brillos; se colorea con el color del SpriteRenderer).
//  - Shadow: lo mismo pero negro (sombras en el suelo; se aplasta para que sea un óvalo).
//  - Gradient: una franja que va de transparente (arriba) a negro (abajo), para oscurecer la tierra en lo hondo.
// Todos miden 1 unidad.
public static class SoftSprites
{
    static Sprite glow;
    static Sprite shadow;
    static Sprite gradient;

    public static Sprite Glow => glow != null ? glow : (glow = MakeRound(Color.white, 1.6f));
    public static Sprite Shadow => shadow != null ? shadow : (shadow = MakeRound(Color.black, 0.7f));

    public static Sprite Gradient
    {
        get
        {
            if (gradient != null) return gradient;
            const int height = 64;
            // Cuadrado de 1 x 1 unidad
            const int width = height;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < height; y++)
            {
                // y = 0 es abajo del todo (opaco) y arriba es transparente
                float t = 1f - y / (height - 1f);
                Color color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, t));
                for (int x = 0; x < width; x++) texture.SetPixel(x, y, color);
            }
            texture.Apply();
            gradient = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 1f), height);
            return gradient;
        }
    }

    // Círculo del color dado: opaco en el centro y transparente en el borde (power = lo rápido que se desvanece)
    static Sprite MakeRound(Color color, float power)
    {
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float r = new Vector2(x - (size - 1) / 2f, y - (size - 1) / 2f).magnitude / (size / 2f);
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - r), power);
                texture.SetPixel(x, y, new Color(color.r, color.g, color.b, alpha));
            }
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
