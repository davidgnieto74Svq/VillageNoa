using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

// Dibuja por código el suelo realista de cada nivel (hierba con briznas, tierra con piedras y plataformas)
// y crea las baldosas (VariantTile) en Assets/Art/Suelo/<nivel>.
//  - Village > Generar suelo realista: vuelve a dibujar las baldosas de los dos niveles.
//  - Village > Poner suelo realista en la escena abierta: las pone en el LevelGenerator de la escena
//    y cambia también las baldosas que ya estaban puestas a mano (la zona de salida).
// El dibujo encaja consigo mismo y solo se repite cada 4 casillas (256 píxeles).
public static class GroundArtGenerator
{
    const int Px = 64;              // píxeles por casilla
    const int Period = 256;         // el dibujo se repite cada 4 casillas
    const int Cells = Period / Px;  // 4
    const int Blades = 28;          // píxeles por encima de la casilla de arriba para las briznas de hierba
    const string Root = "Assets/Art/Suelo";

    class Palette
    {
        public string scene;
        public int seed;
        public Color grassLight, grassMid, grassDark;
        public Color soilLight, soilMid, soilDark;
        public Color stoneLight, stoneDark;
        public float stoneChance;
        public bool flowers;
        public bool woodPlatforms;
    }

    static readonly Palette Village = new Palette
    {
        scene = "Village", seed = 11,
        grassLight = C(0.66f, 0.84f, 0.34f), grassMid = C(0.36f, 0.60f, 0.20f), grassDark = C(0.15f, 0.32f, 0.09f),
        soilLight = C(0.52f, 0.38f, 0.25f), soilMid = C(0.39f, 0.27f, 0.17f), soilDark = C(0.22f, 0.15f, 0.10f),
        stoneLight = C(0.60f, 0.56f, 0.50f), stoneDark = C(0.28f, 0.25f, 0.22f),
        stoneChance = 0.22f, flowers = true, woodPlatforms = true,
    };

    static readonly Palette Cemetery = new Palette
    {
        scene = "Cemetery", seed = 23,
        // Más clara de lo que sería de noche, para que el borde del suelo se vea bien sobre el fondo oscuro
        grassLight = C(0.66f, 0.82f, 0.50f), grassMid = C(0.38f, 0.56f, 0.32f), grassDark = C(0.15f, 0.27f, 0.14f),
        soilLight = C(0.52f, 0.47f, 0.43f), soilMid = C(0.38f, 0.34f, 0.31f), soilDark = C(0.19f, 0.17f, 0.16f),
        stoneLight = C(0.58f, 0.58f, 0.60f), stoneDark = C(0.24f, 0.24f, 0.26f),
        stoneChance = 0.38f, flowers = false, woodPlatforms = false,
    };

    static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

    // ---------- Menús ----------

    [MenuItem("Village/Generar suelo realista")]
    public static void GenerateAll()
    {
        Generate(Village);
        Generate(Cemetery);
        AssetDatabase.SaveAssets();
        Debug.Log("GroundArtGenerator: suelo realista generado en " + Root);
    }

    [MenuItem("Village/Poner suelo realista en la escena abierta")]
    public static void ApplyToOpenScene()
    {
        string scene = EditorSceneManager.GetActiveScene().name;
        string folder = Root + "/" + scene;
        if (!AssetDatabase.IsValidFolder(folder))
        {
            Debug.LogWarning("GroundArtGenerator: no hay suelo para la escena " + scene + ". Usa antes Village > Generar suelo realista.");
            return;
        }

        LevelGenerator generator = UnityEngine.Object.FindAnyObjectByType<LevelGenerator>();
        if (generator == null) return;

        SerializedObject so = new SerializedObject(generator);
        string[] names = { "topLeft", "top", "topRight", "left", "middle", "right", "platformLeft", "platformMiddle", "platformRight" };
        foreach (string field in names)
        {
            string file = char.ToUpper(field[0]) + field.Substring(1);
            so.FindProperty(field).objectReferenceValue = AssetDatabase.LoadAssetAtPath<VariantTile>(folder + "/" + file + ".asset");
        }
        so.ApplyModifiedProperties();

        Tilemap ground = (Tilemap)so.FindProperty("ground").objectReferenceValue;
        Tilemap platforms = (Tilemap)so.FindProperty("platforms").objectReferenceValue;
        TileBase Get(string field) => (TileBase)so.FindProperty(field).objectReferenceValue;

        // Suelo puesto a mano: misma regla que LevelGenerator.RefreshColumn
        List<Vector3Int> cells = Occupied(ground);
        foreach (Vector3Int cell in cells) ground.SetTile(cell, Get("middle"));
        foreach (Vector3Int cell in cells)
        {
            bool up = ground.HasTile(cell + Vector3Int.up);
            bool l = ground.HasTile(cell + Vector3Int.left);
            bool r = ground.HasTile(cell + Vector3Int.right);
            string field = !up ? (!l ? "topLeft" : !r ? "topRight" : "top") : (!l ? "left" : !r ? "right" : "middle");
            ground.SetTile(cell, Get(field));
        }

        // Plataformas puestas a mano
        List<Vector3Int> platformCells = Occupied(platforms);
        HashSet<Vector3Int> set = new HashSet<Vector3Int>(platformCells);
        foreach (Vector3Int cell in platformCells)
        {
            bool l = set.Contains(cell + Vector3Int.left);
            bool r = set.Contains(cell + Vector3Int.right);
            platforms.SetTile(cell, Get(!l ? "platformLeft" : !r ? "platformRight" : "platformMiddle"));
        }

        EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
        Debug.Log("GroundArtGenerator: suelo realista puesto en " + scene + " (" + cells.Count + " casillas de suelo, " + platformCells.Count + " de plataforma)");
    }

    static List<Vector3Int> Occupied(Tilemap map)
    {
        List<Vector3Int> cells = new List<Vector3Int>();
        map.CompressBounds();
        foreach (Vector3Int cell in map.cellBounds.allPositionsWithin)
        {
            if (map.HasTile(cell)) cells.Add(cell);
        }
        return cells;
    }

    // ---------- Generar un nivel ----------

    enum Side { None, Left, Right }

    static void Generate(Palette p)
    {
        string folder = Root + "/" + p.scene;
        EnsureFolder(folder);

        // Tierra (4 x 4 casillas)
        MakeTile(folder, "Middle", Period, Period, Cells, Cells, 0.5f,
            (x, y) => Soil(p, x, Period - 1 - y));
        // Fila de arriba con hierba (4 casillas), más alta para que las briznas salgan por encima
        MakeTile(folder, "Top", Period, Px + Blades, Cells, 1, 32f / (Px + Blades),
            (x, y) => Top(p, x, Px - 1 - y, Side.None, 0));
        MakeTile(folder, "TopLeft", Period, Px + Blades, Cells, 1, 32f / (Px + Blades),
            (x, y) => Top(p, x, Px - 1 - y, Side.Left, x % Px));
        MakeTile(folder, "TopRight", Period, Px + Blades, Cells, 1, 32f / (Px + Blades),
            (x, y) => Top(p, x, Px - 1 - y, Side.Right, Px - 1 - x % Px));
        // Bordes de los lados (4 x 4 casillas)
        MakeTile(folder, "Left", Period, Period, Cells, Cells, 0.5f,
            (x, y) => Edge(p, Soil(p, x, Period - 1 - y), Period - 1 - y, x % Px, 1));
        MakeTile(folder, "Right", Period, Period, Cells, Cells, 0.5f,
            (x, y) => Edge(p, Soil(p, x, Period - 1 - y), Period - 1 - y, Px - 1 - x % Px, 2));
        // Plataformas (4 casillas cada una)
        MakeTile(folder, "PlatformLeft", Period, Px, Cells, 1, 0.5f, (x, y) => Platform(p, x, Px - 1 - y, Side.Left, x % Px));
        MakeTile(folder, "PlatformMiddle", Period, Px, Cells, 1, 0.5f, (x, y) => Platform(p, x, Px - 1 - y, Side.None, 0));
        MakeTile(folder, "PlatformRight", Period, Px, Cells, 1, 0.5f, (x, y) => Platform(p, x, Px - 1 - y, Side.Right, Px - 1 - x % Px));
    }

    // ---------- Dibujos ----------

    // Tierra: x a lo ancho, down = píxeles hacia abajo desde la superficie
    static Color Soil(Palette p, int x, int down)
    {
        int s = p.seed;
        float n = Fbm(x, down, s);
        // Capas horizontales de tierra más clara y más oscura
        float strata = Noise(x, down, 64, 8, s + 5);
        Color c = n < 0.5f ? Color.Lerp(p.soilDark, p.soilMid, n * 2f) : Color.Lerp(p.soilMid, p.soilLight, (n - 0.5f) * 2f);
        c *= 0.85f + strata * 0.3f;
        // Grano fino
        c *= 0.93f + Hash(x, down, s + 9) * 0.14f;

        // Piedras
        Color stone;
        float shadow;
        // La piedra se mezcla un poco con la tierra, para que parezca enterrada y no pegada encima
        if (Stone(p, x, down, out stone, out shadow)) return Opaque(Color.Lerp(stone, c, 0.3f));
        c *= 1f - shadow * 0.45f;
        return Opaque(c);
    }

    // Busca si en (x, down) hay una piedra (cada 32 píxeles puede haber una, de tamaño y forma al azar)
    static bool Stone(Palette p, int x, int down, out Color color, out float shadow)
    {
        const int cell = 32;
        int cx = Mathf.FloorToInt(x / (float)cell), cy = Mathf.FloorToInt(down / (float)cell);
        color = default;
        shadow = 0f;
        for (int oy = -1; oy <= 1; oy++)
        {
            for (int ox = -1; ox <= 1; ox++)
            {
                int gx = cx + ox, gy = cy + oy;
                int hx = Mod(gx, Period / cell), hy = Mod(gy, Period / cell);
                if (Hash(hx, hy, p.seed + 21) > p.stoneChance) continue;
                float centerX = gx * cell + 6 + Hash(hx, hy, p.seed + 22) * (cell - 12);
                float centerY = gy * cell + 6 + Hash(hx, hy, p.seed + 23) * (cell - 12);
                float radius = 3f + Hash(hx, hy, p.seed + 24) * 6f;
                float squash = 0.55f + Hash(hx, hy, p.seed + 25) * 0.35f;
                float dx = (x - centerX) / radius, dy = (down - centerY) / (radius * squash);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d <= 1f)
                {
                    // Luz desde arriba a la izquierda
                    float light = Mathf.Clamp01(0.55f - dx * 0.35f - dy * 0.45f);
                    float tint = 0.85f + Hash(hx, hy, p.seed + 26) * 0.3f;
                    color = Color.Lerp(p.stoneDark, p.stoneLight, light) * tint;
                    color *= 0.94f + Hash(x, down, p.seed + 27) * 0.12f;
                    if (d > 0.85f) color *= 0.75f;
                    return true;
                }
                // Sombra debajo y a la derecha de la piedra
                float sx = (x - centerX - 1.5f) / radius, sy = (down - centerY - 2f) / (radius * squash);
                float sd = Mathf.Sqrt(sx * sx + sy * sy);
                if (sd < 1.15f) shadow = Mathf.Max(shadow, 1f - sd / 1.15f);
            }
        }
        return false;
    }

    // Grosor de la capa de hierba en cada x
    static float GrassDepth(Palette p, int x) => 13f + Noise(x, 0, 16, 16, p.seed + 31) * 8f + Noise(x, 0, 4, 4, p.seed + 32) * 4f;

    // Borde irregular de los lados (píxeles desde el lado)
    static float EdgeDepth(Palette p, int down, int salt) => 4f + Noise(0, down, 16, 16, p.seed + 40 + salt) * 6f + Noise(0, down, 4, 4, p.seed + 50 + salt) * 2f;

    // Casilla de arriba: hierba y tierra; por encima de la superficie (down < 0), briznas de hierba
    static Color Top(Palette p, int x, int down, Side side, int fromSide)
    {
        int salt = side == Side.Right ? 2 : 1;
        float edge = side == Side.None ? -100f : EdgeDepth(p, Mathf.Max(down, 0), salt) - 3f;
        if (side != Side.None && fromSide < edge - 2f) return Clear;

        // Briznas
        Color blade;
        if (Blade(p, x, down, side, fromSide, edge, out blade)) return blade;
        if (down < 0) return Clear;

        float depth = GrassDepth(p, x);
        Color c;
        if (down < depth)
        {
            // Capa de hierba: más clara arriba y más oscura abajo, con vetas verticales
            float t = down / depth;
            c = Color.Lerp(p.grassMid, p.grassDark, t * t);
            if (down < 3) c = Color.Lerp(p.grassLight, c, down / 3f);
            float streak = Noise(x, down, 2, 8, p.seed + 33);
            c *= 0.8f + streak * 0.4f;
            c *= 0.92f + Hash(x, down, p.seed + 34) * 0.16f;
        }
        else
        {
            // Tierra, en sombra justo debajo de la hierba
            c = Soil(p, x, down);
            c *= Mathf.Lerp(0.5f, 1f, Mathf.SmoothStep(0f, 1f, (down - depth) / 12f));
        }

        if (side != Side.None) c = Edge(p, Opaque(c), down, fromSide, salt);
        return c;
    }

    // Brizna de hierba que pasa por (x, down), si hay alguna. Cada x puede tener una brizna, de altura e inclinación al azar.
    static bool Blade(Palette p, int x, int down, Side side, int fromSide, float edge, out Color color)
    {
        color = Clear;
        if (down > 3 || down < -Blades) return false;
        float best = -1f;
        for (int bx = x - 6; bx <= x + 6; bx++)
        {
            int hx = Mod(bx, Period);
            float pick = Hash(hx, 0, p.seed + 60);
            if (pick > 0.7f) continue;
            // En los bordes no salen briznas fuera de la tierra
            if (side != Side.None)
            {
                int bFromSide = fromSide + (side == Side.Left ? bx - x : x - bx);
                if (bFromSide < edge + 2f) continue;
            }

            float height = 5f + Hash(hx, 1, p.seed + 61) * (Blades - 7) * (0.5f + Noise(bx, 0, 32, 32, p.seed + 62) * 0.7f);
            float lean = (Hash(hx, 2, p.seed + 63) - 0.5f) * 0.9f;
            const float baseDown = 3f;
            float t = (baseDown - down) / (height + baseDown);
            if (t < 0f || t > 1f) continue;
            float centerX = bx + lean * t * t * height * 0.6f;
            float width = 1.7f * (1f - t) + 0.5f;
            if (Mathf.Abs(x + 0.5f - centerX) > width * 0.5f) continue;
            if (pick <= best) continue;

            best = pick;
            float shade = Hash(hx, 3, p.seed + 64);
            color = Color.Lerp(p.grassDark, p.grassLight, 0.25f + t * 0.6f + shade * 0.15f);
            // Florecillas en algunas puntas
            if (p.flowers && t > 0.85f && Hash(hx, 4, p.seed + 65) < 0.05f)
            {
                color = Hash(hx, 5, p.seed + 66) < 0.5f ? C(1f, 0.95f, 0.85f) : C(1f, 0.85f, 0.25f);
            }
            color = Opaque(color);
        }
        return best >= 0f;
    }

    // Lado de la tierra: recorta el borde irregular y lo oscurece (la tierra se curva hacia dentro)
    static Color Edge(Palette p, Color c, int down, int fromSide, int salt)
    {
        float edge = EdgeDepth(p, Mathf.Max(down, 0), salt);
        if (fromSide < edge) return Clear;
        float light = Mathf.SmoothStep(0f, 1f, (fromSide - edge) / 14f);
        c *= Mathf.Lerp(0.45f, 1f, light);
        if (fromSide < edge + 1.5f) c *= 0.7f;
        return Opaque(c);
    }

    // Plataforma: tablón de madera (aldea) o losa de piedra con musgo (cementerio), con sombra suave debajo
    static Color Platform(Palette p, int x, int down, Side side, int fromSide)
    {
        int thickness = p.woodPlatforms ? 20 : 22;
        // Esquinas redondeadas en los extremos
        if (side != Side.None)
        {
            const float radius = 7f;
            float cx = Mathf.Max(0f, radius - fromSide);
            float cyTop = Mathf.Max(0f, radius - down), cyBottom = Mathf.Max(0f, down - (thickness - 1 - radius));
            float cy = Mathf.Max(cyTop, cyBottom);
            if (cx * cx + cy * cy > radius * radius) return Clear;
        }

        if (down >= thickness)
        {
            // Sombra debajo
            float shadow = 1f - (down - thickness) / 10f;
            if (shadow <= 0f || (side != Side.None && fromSide < 6)) return Clear;
            return new Color(0f, 0f, 0f, 0.35f * shadow * shadow);
        }

        Color c;
        if (p.woodPlatforms)
        {
            Color woodLight = C(0.66f, 0.46f, 0.27f), woodDark = C(0.33f, 0.21f, 0.12f);
            float grain = Noise(x, down, 48, 3, p.seed + 70) * 0.6f + Noise(x, down, 12, 2, p.seed + 71) * 0.4f;
            c = Color.Lerp(woodDark, woodLight, grain);
            // Juntas entre tablones cada 2 casillas, con clavos
            int seam = Mod(x, Px * 2);
            if (seam < 2) c *= 0.45f;
            if ((seam >= 4 && seam <= 6 || seam >= Px * 2 - 5 && seam <= Px * 2 - 3) && (down >= 4 && down <= 6 || down >= thickness - 7 && down <= thickness - 5)) c = C(0.25f, 0.24f, 0.24f);
            // Una raya en medio del tablón
            if (down == thickness / 2) c *= 0.75f;
        }
        else
        {
            float n = Fbm(x, down, p.seed + 72);
            c = Color.Lerp(p.stoneDark, p.stoneLight, 0.3f + n * 0.6f);
            // Grietas
            float crack = Mathf.Abs(Noise(x, down, 16, 16, p.seed + 73) - 0.5f);
            if (crack < 0.025f) c *= 0.55f;
            int seam = Mod(x, Px * 2);
            if (seam < 2) c *= 0.5f;
            // Musgo arriba
            if (down < 6 && Noise(x, down, 8, 8, p.seed + 74) > 0.5f - down * 0.04f) c = Color.Lerp(c, p.grassMid, 0.75f);
        }

        // Luz arriba, sombra abajo
        if (down < 2) c = Color.Lerp(c, Color.white, 0.25f);
        if (down >= thickness - 3) c *= 0.6f;
        if (side != Side.None && fromSide < 9) c *= Mathf.Lerp(0.6f, 1f, fromSide / 9f);
        c *= 0.94f + Hash(x, down, p.seed + 75) * 0.12f;
        return Opaque(c);
    }

    // ---------- Ruido (se repite cada 256 píxeles, así el dibujo encaja consigo mismo) ----------

    static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

    static Color Opaque(Color c) => new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);

    static int Mod(int value, int divisor)
    {
        int r = value % divisor;
        return r < 0 ? r + divisor : r;
    }

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(Mod(x, Period) * 374761393 + Mod(y, Period) * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0xFFFFFF;
        }
    }

    // Ruido suave con celdas de cellX x cellY píxeles
    static float Noise(int x, int y, int cellX, int cellY, int seed)
    {
        int nx = Mathf.Max(1, Period / cellX), ny = Mathf.Max(1, Period / cellY);
        float fx = x / (float)cellX, fy = y / (float)cellY;
        int ix = Mathf.FloorToInt(fx), iy = Mathf.FloorToInt(fy);
        float tx = fx - ix, ty = fy - iy;
        tx = tx * tx * (3f - 2f * tx);
        ty = ty * ty * (3f - 2f * ty);
        float a = Hash(Mod(ix, nx), Mod(iy, ny), seed), b = Hash(Mod(ix + 1, nx), Mod(iy, ny), seed);
        float c = Hash(Mod(ix, nx), Mod(iy + 1, ny), seed), d = Hash(Mod(ix + 1, nx), Mod(iy + 1, ny), seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
    }

    static float Fbm(int x, int y, int seed) =>
        Noise(x, y, 64, 64, seed) * 0.45f + Noise(x, y, 32, 32, seed + 1) * 0.25f +
        Noise(x, y, 16, 16, seed + 2) * 0.17f + Noise(x, y, 8, 8, seed + 3) * 0.13f;

    // ---------- Guardar ----------

    // Dibuja la imagen (x desde la izquierda, y desde abajo), la corta en columns x rows dibujos
    // y crea la baldosa con ellos (pivotY = altura de la casilla dentro de cada dibujo)
    static void MakeTile(string folder, string name, int width, int height, int columns, int rows, float pivotY, Func<int, int, Color> pixel)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] colors = new Color[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                colors[y * width + x] = pixel(x, y);
        texture.SetPixels(colors);
        texture.Apply();

        string path = folder + "/" + name + ".png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = Px;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;

        int cellWidth = width / columns, cellHeight = height / rows;
        SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
        factories.Init();
        ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        List<SpriteRect> rects = new List<SpriteRect>();
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                rects.Add(new SpriteRect
                {
                    name = name + "_" + row + "_" + column,
                    rect = new Rect(column * cellWidth, height - (row + 1) * cellHeight, cellWidth, cellHeight),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, pivotY),
                    spriteID = GUID.Generate(),
                });
            }
        }
        provider.SetSpriteRects(rects.ToArray());
        ISpriteNameFileIdDataProvider names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (names != null) names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();

        // Dibujos en orden: fila de arriba primero
        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
        Sprite[] sprites = new Sprite[columns * rows];
        for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
                sprites[row * columns + column] = byName[name + "_" + row + "_" + column];

        string tilePath = folder + "/" + name + ".asset";
        VariantTile tile = AssetDatabase.LoadAssetAtPath<VariantTile>(tilePath);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<VariantTile>();
            AssetDatabase.CreateAsset(tile, tilePath);
        }
        tile.sprites = sprites;
        tile.columns = columns;
        tile.rows = rows;
        tile.colliderType = Tile.ColliderType.Grid;
        EditorUtility.SetDirty(tile);
    }

    static void EnsureFolder(string folder)
    {
        string[] parts = folder.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
