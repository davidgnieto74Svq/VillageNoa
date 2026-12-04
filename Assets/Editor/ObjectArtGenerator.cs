using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Objetos realistas (segunda parte de PropArtGenerator, comparte el lienzo y el ruido):
//  - Aldea: vallas, barril, caja, saco, paja, calabazas, farola, cartel, rocas, tocón, girasoles, trigo,
//    flores, antorcha, armero, pozo, estandarte, hoguera y la hierba de delante.
//  - Cementerio: lápidas, verja, farol y panteón.
//  - Los dos niveles: baúl (cerrado y abierto), pinchos y moneda.
// Todos a 128 píxeles por unidad, con el punto de apoyo abajo en el centro (la moneda, en el centro).
// Menú: Village > Generar objetos realistas.
public static partial class PropArtGenerator
{
    const string ObjFolder = "Assets/Sprites/Village/Objetos";
    const string CemObjFolder = "Assets/Sprites/Cemetery/Objetos";
    const float ObjPpu = 128f;

    // Dónde queda la luz de la farola y el fuego de la antorcha (en unidades, desde el punto de apoyo)
    public static readonly Vector2 LampLightOffset = new Vector2((130f - 85f) / ObjPpu, 262f / ObjPpu);
    public static readonly Vector2 TorchFireOffset = new Vector2(0f, 92f / ObjPpu);

    static readonly Vector3 Light3 = new Vector3(-0.5f, 0.6f, 0.62f).normalized;
    static readonly Color WoodDark = C(0.24f, 0.15f, 0.09f), WoodLight = C(0.64f, 0.46f, 0.28f);
    static readonly Color OldWoodDark = C(0.22f, 0.19f, 0.16f), OldWoodLight = C(0.62f, 0.56f, 0.47f);
    static readonly Color IronDark = C(0.08f, 0.08f, 0.10f), IronLight = C(0.55f, 0.56f, 0.60f);
    static readonly Color StrawDark = C(0.55f, 0.40f, 0.14f), StrawLight = C(0.98f, 0.86f, 0.45f);

    [MenuItem("Village/Generar objetos realistas")]
    public static void GenerateObjects()
    {
        EnsureFolder(ObjFolder);
        EnsureFolder(CemObjFolder);

        Obj("Valla A", FenceA());
        Obj("Valla B", FenceB());
        Obj("Barril", Barrel());
        Obj("Caja", Crate());
        Obj("Saco", Sack());
        Obj("Paca de paja", HayBale());
        Obj("Montón de paja", HayPile());
        Obj("Calabaza A", Pumpkin(120, 130, 1));
        Obj("Calabaza B", Pumpkin(92, 92, 2));
        Obj("Farola", RoadLamp());
        Obj("Cartel", RoadSign());
        Obj("Roca 1", Rock(128, 78, 3));
        Obj("Roca 2", Rock(180, 104, 4));
        Obj("Tocón", Stump());
        for (int i = 0; i < 3; i++) Obj("Girasol " + (i + 1), Sunflower(10 + i, 0.9f + i * 0.08f));
        for (int i = 0; i < 3; i++) Obj("Trigo " + (i + 1), Wheat(20 + i, 0.85f + i * 0.1f));
        Obj("Flores 1", Flowers(30, C(0.95f, 0.95f, 1f), C(1f, 0.85f, 0.2f)));
        Obj("Flores 2", Flowers(31, C(0.92f, 0.2f, 0.3f), C(1f, 0.55f, 0.75f)));
        Obj("Antorcha", Torch());
        Obj("Armero", WeaponRack());
        Obj("Pozo", Well());
        Obj("Estandarte", Banner());
        Obj("Hoguera", Campfire());
        for (int i = 0; i < 6; i++) Obj("Hierba " + (i + 1), GrassTuft(40 + i, 70 + i * 8, 46 + (i % 3) * 8));
        Obj("Baúl cerrado", Chest(false));
        Obj("Baúl abierto", Chest(true));
        Obj("Pinchos", Spikes());
        SaveSprite(Coin(), ObjFolder + "/Moneda.png", ObjPpu, new Vector2(0.5f, 0.5f));

        CemObj("Tumba 1", TombRound());
        CemObj("Tumba 2", TombCross());
        CemObj("Tumba 3", TombGothic());
        CemObj("Verja", IronFence());
        CemObj("Farol", CemeteryLamp());
        CemObj("Panteon", Mausoleum());

        AssetDatabase.SaveAssets();
        Debug.Log("PropArtGenerator: objetos realistas generados");
    }

    static void Obj(string name, Canvas cv) => SaveSprite(cv, ObjFolder + "/" + name + ".png", ObjPpu, new Vector2(0.5f, 0f));
    static void CemObj(string name, Canvas cv) => SaveSprite(cv, CemObjFolder + "/" + name + ".png", ObjPpu, new Vector2(0.5f, 0f));

    // ======================================================================
    // Ayudas de pintura
    // ======================================================================

    // Rellena una forma opaca: contorno oscuro, borde de arriba e izquierda con luz, abajo y derecha en sombra
    static void PaintSolid(Canvas cv, int x0, int y0, int x1, int y1, Func<int, int, bool> inside, Func<int, int, Color> material, float bevel = 1f)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                if (!inside(x, y)) continue;
                Color c = material(x, y);
                bool outline = !inside(x - 1, y) || !inside(x + 1, y) || !inside(x, y - 1) || !inside(x, y + 1);
                if (outline) c = Mul(c, 0.5f);
                else
                {
                    if (!inside(x - 3, y) || !inside(x, y + 3)) c = Mul(c, 1f + 0.2f * bevel);
                    if (!inside(x + 3, y) || !inside(x, y - 3)) c = Mul(c, 1f - 0.25f * bevel);
                }
                cv.Set(x, y, WithAlpha(c, 1f));
            }
    }

    static Color Wood(int x, int y, bool vertical, int seed, Color dark, Color light)
    {
        float across = vertical ? x : y, along = vertical ? y : x;
        float grain = Noise(across * 0.35f, along * 0.02f, seed) * 0.6f + Noise(across * 1.3f, along * 0.08f, seed + 1) * 0.4f;
        Color c = Color.Lerp(dark, light, 0.2f + 0.7f * grain);
        return Mul(c, 0.93f + 0.12f * Hash(x, y, seed + 2));
    }

    static Color Stone(int x, int y, int seed, Color dark, Color light)
    {
        float n = Fbm(x * 0.04f, y * 0.04f, seed);
        Color c = Color.Lerp(dark, light, 0.25f + 0.6f * n);
        // Motas del granito
        float speck = Hash(x, y, seed + 1);
        if (speck > 0.96f) c = Mul(c, 1.25f);
        else if (speck < 0.04f) c = Mul(c, 0.7f);
        return c;
    }

    // Sombreado de cilindro (u = 0 izquierda, 1 derecha; luz a la izquierda)
    static float Cyl(float u) => Mathf.Clamp(0.42f + 0.68f * Mathf.Cos((u - 0.3f) * Mathf.PI * 0.95f), 0.3f, 1.12f);

    // Óvalo con luz de esfera (relieve)
    static void PaintBall(Canvas cv, Vector2 c, float rx, float ry, Color dark, Color light, Func<int, int, float> texture = null)
    {
        int x0 = Mathf.FloorToInt(c.x - rx - 1), x1 = Mathf.CeilToInt(c.x + rx + 1);
        int y0 = Mathf.FloorToInt(c.y - ry - 1), y1 = Mathf.CeilToInt(c.y + ry + 1);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float u = (x + 0.5f - c.x) / rx, v = (y + 0.5f - c.y) / ry;
                float d = u * u + v * v;
                if (d > 1f) continue;
                Vector3 n = new Vector3(u, v, Mathf.Sqrt(1f - d));
                float lit = Mathf.Clamp01(0.2f + 0.85f * Vector3.Dot(n, Light3));
                Color col = Color.Lerp(dark, light, lit);
                if (texture != null) col = Mul(col, texture(x, y));
                float alpha = Mathf.Clamp01((1f - Mathf.Sqrt(d)) * Mathf.Min(rx, ry) * 1.5f);
                cv.Over(x, y, WithAlpha(col, alpha));
            }
    }

    static TreeStyle LogStyle(Color dark, Color light, int seed) => new TreeStyle { seed = seed, barkDark = dark, barkLight = light };

    static void PaintLog(Canvas cv, Vector2 a, Vector2 b, float wa, float wb, Color dark, Color light, int seed) =>
        PaintBranch(cv, new Segment { a = a, b = b, wa = wa, wb = wb }, LogStyle(dark, light, seed));

    // Brizna o tallo curvado que se afina hacia la punta
    static void PaintBlade(Canvas cv, Vector2 basePoint, float height, float lean, float width, Color dark, Color light)
    {
        const int steps = 8;
        Vector2 prev = basePoint;
        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            Vector2 p = basePoint + new Vector2(lean * t * t * height, t * height);
            float w = Mathf.Max(0.8f, width * (1f - t * 0.85f));
            PaintLine(cv, prev, p, w, Color.Lerp(dark, light, t));
            prev = p;
        }
    }

    // Oscurece la parte de abajo (contacto con el suelo)
    static void GroundShade(Canvas cv, int height, float strength = 0.45f)
    {
        for (int y = 0; y < height; y++)
            for (int x = 0; x < cv.W; x++)
                if (cv.Get(x, y).a > 0f) cv.Darken(x, y, Mathf.Lerp(1f - strength, 1f, y / (float)height));
    }

    static void Rivet(Canvas cv, int x, int y, float r = 2.6f) => PaintDiscSoft(cv, new Vector2(x, y), r, C(0.75f, 0.75f, 0.78f), C(0.12f, 0.12f, 0.14f));

    // ======================================================================
    // Aldea
    // ======================================================================

    static Canvas FenceA()
    {
        Canvas cv = new Canvas(400, 160);
        int[] posts = { 22, 140, 260, 378 };
        // Travesaños por detrás de los postes
        foreach (int ry in new[] { 42, 100 })
            PaintSolid(cv, 4, ry, 396, ry + 16, (x, y) => x >= 4 && x <= 396 && y >= ry && y <= ry + 16 - (x % 97 == 0 ? 1 : 0),
                (x, y) => Wood(x, y, false, ry, OldWoodDark, OldWoodLight));
        foreach (int px in posts)
        {
            int p = px;
            PaintSolid(cv, p - 13, 0, p + 13, 152, (x, y) => Mathf.Abs(x - p) <= 12 && y >= 0 && y <= 140 + (12 - Mathf.Abs(x - p)),
                (x, y) => Mul(Wood(x, y, true, p, OldWoodDark, OldWoodLight), Cyl((x - p + 12) / 24f) * 0.9f + 0.1f));
            Rivet(cv, p, 50); Rivet(cv, p, 108);
        }
        GroundShade(cv, 18);
        return cv;
    }

    static Canvas FenceB()
    {
        Canvas cv = new Canvas(300, 132);
        // Valla de troncos: dos postes redondos y dos palos cruzados
        PaintLog(cv, new Vector2(8, 44), new Vector2(292, 52), 15, 13, C(0.20f, 0.14f, 0.10f), C(0.62f, 0.48f, 0.34f), 1);
        PaintLog(cv, new Vector2(8, 88), new Vector2(292, 82), 14, 13, C(0.20f, 0.14f, 0.10f), C(0.62f, 0.48f, 0.34f), 2);
        foreach (int px in new[] { 34, 266 })
        {
            PaintLog(cv, new Vector2(px, 0), new Vector2(px, 118), 22, 19, C(0.18f, 0.12f, 0.08f), C(0.58f, 0.44f, 0.30f), px);
            PaintBall(cv, new Vector2(px, 119), 9.5f, 4f, C(0.35f, 0.25f, 0.15f), C(0.80f, 0.66f, 0.45f));
        }
        GroundShade(cv, 16);
        return cv;
    }

    static Canvas Barrel()
    {
        const int W = 104, H = 140, cx = 52;
        Canvas cv = new Canvas(W, H);
        float Half(int y) => 40f + 9f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(y / (float)(H - 4)));
        PaintSolid(cv, 0, 0, W - 1, H - 4, (x, y) => y >= 0 && y <= H - 4 && Mathf.Abs(x + 0.5f - cx) <= Half(y),
            (x, y) =>
            {
                float u = (x + 0.5f - cx) / Half(y);
                float stave = (Mathf.Asin(Mathf.Clamp(u, -1f, 1f)) + Mathf.PI / 2f) / (Mathf.PI / 9f);
                Color c = Wood(x, y, true, Mathf.FloorToInt(stave) * 7, WoodDark, WoodLight);
                if (Mathf.Repeat(stave, 1f) < 0.1f) c = Mul(c, 0.55f);
                bool hoop = (y > 14 && y < 24) || (y > H - 30 && y < H - 20) || (y > 62 && y < 68);
                if (hoop) c = Color.Lerp(IronDark, IronLight, 0.35f + 0.3f * Noise(x * 0.3f, y * 0.3f, 5));
                return Mul(c, Cyl((u + 1f) / 2f));
            });
        // Tapa
        PaintBall(cv, new Vector2(cx, H - 6), 40f, 5f, WoodDark, Mul(WoodLight, 0.9f));
        GroundShade(cv, 14);
        return cv;
    }

    static Canvas Crate()
    {
        const int S = 140;
        Canvas cv = new Canvas(S, S);
        PaintSolid(cv, 0, 0, S - 1, S - 1, (x, y) => x >= 2 && x < S - 2 && y >= 0 && y < S - 4,
            (x, y) =>
            {
                bool frame = x < 18 || x >= S - 20 || y < 16 || y >= S - 22;
                float diag = Mathf.Abs((x - 18) - (y - 16) * (S - 38f) / (S - 38f));
                bool brace = !frame && diag < 11f;
                Color c = Wood(x, y, frame && (x < 18 || x >= S - 20), frame ? 3 : brace ? 4 : (y / 26) * 9, WoodDark, WoodLight);
                if (!frame && !brace && y % 26 < 2) c = Mul(c, 0.45f);
                if (frame || brace) c = Mul(c, 1.08f);
                if (!frame && !brace) c = Mul(c, 0.85f);
                if (brace && diag > 9f) c = Mul(c, 0.6f);
                if (frame && (x == 18 || x == S - 21 || y == 16 || y == S - 23)) c = Mul(c, 0.5f);
                return c;
            });
        foreach (Vector2Int p in new[] { new Vector2Int(9, 8), new Vector2Int(S - 11, 8), new Vector2Int(9, S - 14), new Vector2Int(S - 11, S - 14) }) Rivet(cv, p.x, p.y);
        GroundShade(cv, 14);
        return cv;
    }

    static Canvas Sack()
    {
        const int W = 104, H = 140, cx = 52;
        Canvas cv = new Canvas(W, H);
        Color burlapDark = C(0.36f, 0.28f, 0.17f), burlapLight = C(0.86f, 0.74f, 0.52f);
        float Half(int y) => y < 100 ? 46f * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((y - 52f) / 56f, 2f))) + 2f : 13f + (y - 100) * 0.45f;
        for (int y = 0; y < H - 2; y++)
            for (int x = 0; x < W; x++)
            {
                float half = Half(y);
                float dx = x + 0.5f - cx;
                if (Mathf.Abs(dx) > half) continue;
                // Bordes deshilachados arriba
                if (y > 118 && Hash(x / 3, 0, 9) * 18f < y - 118) continue;
                float u = dx / Mathf.Max(half, 1f);
                float v = y < 100 ? (y - 52f) / 56f : 0.6f;
                Vector3 n = new Vector3(u * 0.9f, v * 0.6f, Mathf.Sqrt(Mathf.Max(0.05f, 1f - u * u * 0.8f - v * v * 0.35f))).normalized;
                float lit = Mathf.Clamp01(0.25f + 0.8f * Vector3.Dot(n, Light3));
                Color c = Color.Lerp(burlapDark, burlapLight, lit);
                // Trama del tejido
                bool weave = ((x / 2) + (y / 2)) % 2 == 0;
                c = Mul(c, (weave ? 1.06f : 0.92f) * (0.9f + 0.2f * Noise(x * 0.2f, y * 0.2f, 8)));
                if (Mathf.Abs(dx) > half - 1.5f) c = Mul(c, 0.55f);
                cv.Set(x, y, c);
            }
        // Cuerda del cuello
        for (int i = -16; i <= 16; i++) PaintDiscSoft(cv, new Vector2(cx + i, 102 + Mathf.Sin(i * 0.5f) * 1.2f), 3.4f, C(0.70f, 0.55f, 0.32f), C(0.30f, 0.20f, 0.10f));
        GroundShade(cv, 16, 0.5f);
        return cv;
    }

    static void Straw(Canvas cv, System.Random rng, Func<int, int, bool> inside, int count, float minLen, float maxLen, float angleSpread, int x0, int y0, int x1, int y1)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 p = new Vector2(x0 + (float)rng.NextDouble() * (x1 - x0), y0 + (float)rng.NextDouble() * (y1 - y0));
            if (!inside((int)p.x, (int)p.y)) continue;
            float a = ((float)rng.NextDouble() - 0.5f) * angleSpread;
            float len = minLen + (float)rng.NextDouble() * (maxLen - minLen);
            Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * len * 0.5f;
            float shade = (float)rng.NextDouble();
            Color c = Color.Lerp(StrawDark, StrawLight, 0.3f + 0.7f * shade);
            PaintLine(cv, p - d, p + d, 1.4f + (float)rng.NextDouble() * 0.8f, c);
        }
    }

    static Canvas HayBale()
    {
        const int W = 170, H = 116;
        Canvas cv = new Canvas(W, H);
        bool Inside(int x, int y) => x >= 4 && x < W - 4 && y >= 0 && y < H - 4 && !(Mathf.Min(x - 4, W - 5 - x) < 10 && Mathf.Min(y, H - 5 - y) < 10 && new Vector2(Mathf.Min(x - 4, W - 5 - x) - 10, Mathf.Min(y, H - 5 - y) - 10).magnitude > 10);
        PaintSolid(cv, 0, 0, W - 1, H - 1, Inside, (x, y) => Mul(Color.Lerp(StrawDark, StrawLight, 0.3f + 0.6f * Noise(x * 0.05f, y * 0.9f, 3)), 0.9f), 0.6f);
        System.Random rng = new System.Random(5);
        Straw(cv, rng, Inside, 900, 10, 26, 0.5f, 4, 2, W - 4, H - 6);
        // Luz arriba, sombra a la derecha y abajo
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                if (cv.Get(x, y).a > 0f) cv.Darken(x, y, 0.72f + 0.3f * (y / (float)H) + 0.1f * (1f - x / (float)W));
        // Cordeles
        foreach (int bx in new[] { 48, 120 })
            for (int y = 0; y < H - 4; y++)
                for (int dx = -2; dx <= 2; dx++)
                    if (Inside(bx + dx, y)) cv.Set(bx + dx, y, Mul(C(0.40f, 0.24f, 0.12f), 0.8f + 0.25f * (2 - Mathf.Abs(dx)) / 2f));
        GroundShade(cv, 14);
        return cv;
    }

    static Canvas HayPile()
    {
        const int W = 245, H = 140, cx = 122;
        Canvas cv = new Canvas(W, H);
        float Top(int x) => 128f * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((x - cx) / 118f, 2f))) + (Noise(x * 0.08f, 0f, 4) - 0.5f) * 14f;
        bool Inside(int x, int y) => y >= 0 && y < Top(x);
        System.Random rng = new System.Random(6);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                if (Inside(x, y)) cv.Set(x, y, Mul(StrawDark, 0.8f + 0.3f * Noise(x * 0.1f, y * 0.1f, 2)));
        Straw(cv, rng, Inside, 2200, 12, 30, 1.6f, 0, 0, W, H);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (cv.Get(x, y).a <= 0f) continue;
                float u = (x - cx) / 118f, v = y / 128f;
                float lit = 0.75f + 0.35f * (-u * 0.5f + v * 0.6f);
                cv.Darken(x, y, Mathf.Clamp(lit, 0.45f, 1.1f));
            }
        GroundShade(cv, 18);
        return cv;
    }

    static Canvas Pumpkin(int W, int H, int seed)
    {
        Canvas cv = new Canvas(W, H);
        Color dark = C(0.50f, 0.17f, 0.03f), light = C(1f, 0.62f, 0.18f);
        float cx = W / 2f, cy = H * 0.4f, rx = W * 0.27f, ry = H * 0.38f;
        float[] lobes = { -0.62f, 0.62f, -0.33f, 0.33f, 0f };
        foreach (float l in lobes)
        {
            float k = 1f - Mathf.Abs(l) * 0.35f;
            PaintBall(cv, new Vector2(cx + l * W * 0.42f, cy), rx * (l == 0f ? 1.1f : 1f), ry * k, Mul(dark, 0.8f + 0.2f * k), Mul(light, 0.85f + 0.15f * k),
                (x, y) => 0.92f + 0.12f * Noise(x * 0.15f, y * 0.5f, seed));
        }
        // Rabillo y hoja
        PaintLog(cv, new Vector2(cx, cy + ry - 6), new Vector2(cx + 6, cy + ry + 16), 9, 6, C(0.18f, 0.20f, 0.08f), C(0.50f, 0.55f, 0.25f), seed);
        PaintLeaf(cv, new Vector2(cx - 12, cy + ry + 2), 10f, 0.3f, C(0.25f, 0.45f, 0.15f));
        GroundShade(cv, 12, 0.5f);
        return cv;
    }

    static Canvas RoadLamp()
    {
        const int W = 170, H = 384, px = 50;
        Canvas cv = new Canvas(W, H);
        // Base de piedra y poste de hierro
        PaintSolid(cv, px - 22, 0, px + 22, 30, (x, y) => Mathf.Abs(x - px) <= 22 - Mathf.Max(0, y - 22) && y <= 30,
            (x, y) => Stone(x, y, 1, C(0.35f, 0.34f, 0.33f), C(0.72f, 0.70f, 0.66f)));
        PaintLog(cv, new Vector2(px, 28), new Vector2(px, 356), 14, 11, IronDark, IronLight, 3);
        PaintBall(cv, new Vector2(px, 360), 8, 8, IronDark, IronLight);
        // Brazo con adorno
        PaintLog(cv, new Vector2(px, 336), new Vector2(140, 336), 8, 7, IronDark, IronLight, 4);
        PaintLog(cv, new Vector2(px + 4, 300), new Vector2(px + 40, 334), 5, 4, IronDark, IronLight, 5);
        // Cadena
        for (int y = 304; y < 334; y += 6) PaintDiscSoft(cv, new Vector2(130, y), 2.6f, IronLight, IronDark);
        // Farol: cristal con luz y marco de hierro
        const int lx = 130, ly0 = 236, ly1 = 296;
        for (int y = ly0 - 6; y <= ly1 + 6; y++)
            for (int x = lx - 40; x <= lx + 40; x++)
            {
                float d = new Vector2(x - lx, (y - (ly0 + ly1) / 2f) * 1.2f).magnitude / 40f;
                if (d < 1f) cv.Over(x, y, new Color(1f, 0.8f, 0.4f, (1f - d) * (1f - d) * 0.55f));
            }
        PaintSolid(cv, lx - 22, ly0, lx + 22, ly1, (x, y) =>
        {
            float t = (y - ly0) / (float)(ly1 - ly0);
            float half = Mathf.Lerp(15f, 21f, t);
            return y >= ly0 && y <= ly1 && Mathf.Abs(x - lx) <= half;
        }, (x, y) =>
        {
            float t = (y - ly0) / (float)(ly1 - ly0);
            float half = Mathf.Lerp(15f, 21f, t);
            bool frame = Mathf.Abs(x - lx) > half - 3 || y < ly0 + 4 || y > ly1 - 4 || Mathf.Abs(x - lx) < 1.5f;
            return frame ? C(0.12f, 0.12f, 0.14f) : Color.Lerp(C(1f, 0.92f, 0.6f), C(1f, 0.68f, 0.25f), t);
        }, 0.3f);
        // Tejadillo
        PaintSolid(cv, lx - 28, ly1, lx + 28, ly1 + 22, (x, y) => y >= ly1 && y <= ly1 + 20 && Mathf.Abs(x - lx) <= 28 - (y - ly1) * 1.2f,
            (x, y) => Color.Lerp(IronDark, IronLight, 0.3f + 0.3f * (1f - (x - lx + 28) / 56f)));
        GroundShade(cv, 10);
        return cv;
    }

    static Canvas RoadSign()
    {
        const int W = 110, H = 166;
        Canvas cv = new Canvas(W, H);
        PaintLog(cv, new Vector2(52, 0), new Vector2(52, 150), 13, 11, WoodDark, WoodLight, 1);
        // Tablón en forma de flecha
        bool Arrow(int x, int y) => y >= 98 && y <= 140 && x >= 6 && x <= 104 - Mathf.Abs(y - 119);
        PaintSolid(cv, 0, 90, W - 1, 150, Arrow, (x, y) =>
        {
            Color c = Wood(x, y, false, 2, OldWoodDark, OldWoodLight);
            // Flecha tallada
            bool carved = (y >= 116 && y <= 122 && x >= 22 && x <= 70) || (x >= 70 && x <= 84 && Mathf.Abs(y - 119) <= 84 - x);
            return carved ? Mul(c, 0.45f) : c;
        });
        Rivet(cv, 52, 112); Rivet(cv, 52, 128);
        GroundShade(cv, 10);
        return cv;
    }

    static Canvas Rock(int W, int H, int seed)
    {
        Canvas cv = new Canvas(W, H);
        float cx = W / 2f, rx = W * 0.47f, ry = H * 0.92f;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f - cx) / rx, v = (y + 0.5f) / ry;
                float ang = Mathf.Atan2(v, u);
                float edge = 1f + (Noise(ang * 3f, 0f, seed) - 0.5f) * 0.25f;
                float d = Mathf.Sqrt(u * u + v * v);
                if (d > edge) continue;
                float dd = d / edge;
                Vector3 n = new Vector3(u / edge, v / edge, Mathf.Sqrt(Mathf.Max(0.02f, 1f - dd * dd))).normalized;
                // Caras planas: la normal se redondea en pasos
                n = new Vector3(Mathf.Round(n.x * 3f) / 3f, Mathf.Round(n.y * 3f) / 3f, n.z).normalized;
                float lit = Mathf.Clamp01(0.2f + 0.85f * Vector3.Dot(n, Light3));
                Color c = Mul(Stone(x, y, seed, C(0.30f, 0.29f, 0.28f), C(0.78f, 0.76f, 0.72f)), 0.45f + 0.75f * lit);
                // Musgo arriba
                if (n.y > 0.45f && Fbm(x * 0.06f, y * 0.06f, seed + 5) > 0.5f) c = Color.Lerp(c, C(0.30f, 0.45f, 0.18f), 0.65f);
                // Grieta
                if (Mathf.Abs(Noise(x * 0.04f, y * 0.04f, seed + 6) - 0.5f) < 0.008f) c = Mul(c, 0.65f);
                cv.Set(x, y, WithAlpha(c, Mathf.Clamp01((edge - d) * rx * 0.6f)));
            }
        GroundShade(cv, 12, 0.5f);
        return cv;
    }

    static Canvas Stump()
    {
        const int W = 180, H = 150, cx = 78;
        Canvas cv = new Canvas(W, H);
        Color barkDark = C(0.16f, 0.11f, 0.08f), barkLight = C(0.52f, 0.40f, 0.30f);
        float Half(int y) => 46f + 22f * Mathf.Pow(Mathf.Clamp01(1f - y / 26f), 2f);
        for (int y = 0; y < 92; y++)
            for (int x = 0; x < W; x++)
            {
                float half = Half(y);
                float dx = x + 0.5f - cx;
                if (Mathf.Abs(dx) > half) continue;
                float u = (dx / half + 1f) / 2f;
                float furrow = Noise(x * 0.4f, y * 0.04f, 3) * 0.7f + Noise(x * 1.2f, y * 0.1f, 4) * 0.3f;
                Color c = Mul(Color.Lerp(barkDark, barkLight, 0.2f + 0.7f * furrow), Cyl(u));
                if (Mathf.Abs(dx) > half - 1.5f) c = Mul(c, 0.55f);
                cv.Set(x, y, c);
            }
        // Corte de arriba con anillos
        for (int y = 80; y < 104; y++)
            for (int x = cx - 48; x <= cx + 48; x++)
            {
                float u = (x + 0.5f - cx) / 46f, v = (y + 0.5f - 92f) / 11f;
                float d = Mathf.Sqrt(u * u + v * v);
                if (d > 1f) continue;
                float ring = Mathf.Sin(d * 30f + Noise(x * 0.1f, y * 0.1f, 5) * 3f);
                Color c = Color.Lerp(C(0.62f, 0.45f, 0.28f), C(0.90f, 0.75f, 0.52f), 0.5f + 0.3f * ring);
                if (d > 0.88f) c = Color.Lerp(barkDark, barkLight, 0.4f);
                cv.Set(x, y, c);
            }
        // Hacha clavada
        PaintLog(cv, new Vector2(108, 96), new Vector2(170, 146), 9, 8, WoodDark, WoodLight, 6);
        List<Vector2> blade = new List<Vector2> { new Vector2(92, 88), new Vector2(122, 104), new Vector2(116, 118), new Vector2(98, 114), new Vector2(84, 98) };
        FillPolygon(cv, blade, (x, y) => Color.Lerp(C(0.35f, 0.36f, 0.40f), C(0.90f, 0.92f, 0.95f), Mathf.Clamp01((118 - y) / 30f * 0.5f + (x - 84) / 40f * 0.5f)));
        GroundShade(cv, 14);
        return cv;
    }

    static Canvas Sunflower(int seed, float size)
    {
        int W = 112, H = Mathf.RoundToInt(236 * size);
        Canvas cv = new Canvas(W, H);
        System.Random rng = new System.Random(seed);
        float headY = H - 52;
        Color stemDark = C(0.12f, 0.28f, 0.08f), stemLight = C(0.45f, 0.65f, 0.25f);
        PaintBlade(cv, new Vector2(56, 0), headY - 4, ((float)rng.NextDouble() - 0.5f) * 0.1f, 8f, stemDark, stemLight);
        for (int i = 0; i < 3; i++)
        {
            float y = headY * (0.3f + i * 0.2f);
            int side = i % 2 == 0 ? -1 : 1;
            for (int k = 0; k < 10; k++)
                PaintLeaf(cv, new Vector2(56 + side * (8 + k * 2.2f), y + k * 1.3f - k * k * 0.1f), 8f - k * 0.4f, side * 0.4f, Color.Lerp(stemDark, stemLight, 0.4f + k * 0.05f));
        }
        Vector2 head = new Vector2(56, headY);
        // Pétalos
        for (int ring = 0; ring < 2; ring++)
            for (int i = 0; i < 22; i++)
            {
                float a = (i + ring * 0.5f) / 22f * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float lit = 0.5f + 0.5f * Vector2.Dot(dir, LightDir);
                Color c = Color.Lerp(C(0.85f, 0.55f, 0.05f), C(1f, 0.88f, 0.25f), lit * (ring == 0 ? 0.8f : 1f));
                for (int s = 0; s < 6; s++) PaintLeaf(cv, head + dir * (18 + s * 2.6f), 6.5f - s * 0.5f, a, c);
            }
        // Centro con semillas
        PaintBall(cv, head, 17, 17, C(0.15f, 0.08f, 0.03f), C(0.50f, 0.30f, 0.10f), (x, y) => ((x + y) % 3 == 0 ? 0.7f : 1.05f));
        GroundShade(cv, 10);
        return cv;
    }

    static Canvas Wheat(int seed, float size)
    {
        int W = 110, H = Mathf.RoundToInt(206 * size);
        Canvas cv = new Canvas(W, H);
        System.Random rng = new System.Random(seed);
        Color dark = C(0.55f, 0.40f, 0.14f), light = C(0.98f, 0.84f, 0.45f);
        for (int i = 0; i < 9; i++)
        {
            float lean = ((float)rng.NextDouble() - 0.5f) * 0.5f;
            float height = H * (0.7f + (float)rng.NextDouble() * 0.25f) - 10;
            Vector2 b = new Vector2(55 + ((float)rng.NextDouble() - 0.5f) * 18f, 0);
            PaintBlade(cv, b, height, lean, 3f, Mul(dark, 0.8f), light);
            // Espiga: granos a los dos lados y barbas
            Vector2 tip = b + new Vector2(lean * height, height);
            for (int g = 0; g < 9; g++)
            {
                float t = 1f - g * 0.045f;
                Vector2 p = b + new Vector2(lean * t * t * height, t * height);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 q = p + new Vector2(s * 2.6f, 0);
                    PaintLeaf(cv, q, 4f, Mathf.PI / 2f + s * 0.5f, Color.Lerp(dark, light, 0.5f + (float)rng.NextDouble() * 0.5f));
                    PaintLine(cv, q, q + new Vector2(s * 6f, 12f), 0.8f, WithAlpha(light, 0.8f));
                }
            }
        }
        GroundShade(cv, 12);
        return cv;
    }

    static Canvas Flowers(int seed, Color petal, Color center)
    {
        Canvas cv = new Canvas(56, 60);
        System.Random rng = new System.Random(seed);
        for (int i = 0; i < 4; i++)
        {
            float x = 12 + i * 10 + ((float)rng.NextDouble() - 0.5f) * 6f;
            float h = 28 + (float)rng.NextDouble() * 20f;
            float lean = ((float)rng.NextDouble() - 0.5f) * 0.3f;
            PaintBlade(cv, new Vector2(x, 0), h, lean, 2.2f, C(0.12f, 0.30f, 0.08f), C(0.40f, 0.62f, 0.22f));
            Vector2 top = new Vector2(x + lean * h, h);
            for (int p = 0; p < 5; p++)
            {
                float a = p / 5f * Mathf.PI * 2f;
                PaintLeaf(cv, top + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4.2f, 4f, a, Mul(petal, 0.85f + 0.15f * Mathf.Sin(a + 2f)));
            }
            PaintDiscSoft(cv, top, 2.4f, center, Mul(center, 0.6f));
        }
        return cv;
    }

    static Canvas Torch()
    {
        Canvas cv = new Canvas(40, 104);
        PaintLog(cv, new Vector2(20, 0), new Vector2(20, 80), 9, 11, WoodDark, WoodLight, 2);
        // Copa de hierro
        PaintSolid(cv, 4, 76, 36, 94, (x, y) => y >= 76 && y <= 94 && Mathf.Abs(x - 20) <= 8 + (y - 76) * 0.45f,
            (x, y) => Mul(Color.Lerp(IronDark, IronLight, 0.4f), Cyl((x - 4) / 32f)));
        // Brasas
        for (int x = 10; x <= 30; x++) cv.Set(x, 94, C(1f, 0.55f + Hash(x, 0, 1) * 0.3f, 0.1f));
        return cv;
    }

    static Canvas WeaponRack()
    {
        const int W = 272, H = 244;
        Canvas cv = new Canvas(W, H);
        // Armas apoyadas (detrás del travesaño de arriba)
        Color steelDark = C(0.30f, 0.31f, 0.35f), steelLight = C(0.95f, 0.96f, 1f);
        // Lanza
        PaintLog(cv, new Vector2(70, 8), new Vector2(84, 226), 6, 5, WoodDark, WoodLight, 3);
        FillPolygon(cv, new List<Vector2> { new Vector2(80, 222), new Vector2(90, 222), new Vector2(86, 244), }, (x, y) => Color.Lerp(steelDark, steelLight, (x - 80) / 10f));
        // Espada
        FillPolygon(cv, new List<Vector2> { new Vector2(126, 60), new Vector2(140, 60), new Vector2(137, 214), new Vector2(133, 226), new Vector2(129, 214) },
            (x, y) => Mathf.Abs(x - 133) < 1 ? Mul(steelDark, 1.3f) : Color.Lerp(steelDark, steelLight, x < 133 ? 0.9f : 0.45f));
        PaintLog(cv, new Vector2(112, 58), new Vector2(154, 58), 7, 7, C(0.45f, 0.35f, 0.10f), C(0.95f, 0.80f, 0.35f), 4);
        PaintLog(cv, new Vector2(133, 22), new Vector2(133, 56), 8, 8, C(0.20f, 0.10f, 0.06f), C(0.55f, 0.32f, 0.18f), 5);
        PaintBall(cv, new Vector2(133, 18), 6, 6, C(0.45f, 0.35f, 0.10f), C(0.95f, 0.80f, 0.35f));
        // Hacha
        PaintLog(cv, new Vector2(190, 8), new Vector2(178, 210), 7, 6, WoodDark, WoodLight, 6);
        FillPolygon(cv, new List<Vector2> { new Vector2(180, 176), new Vector2(214, 162), new Vector2(222, 196), new Vector2(214, 212), new Vector2(180, 200) },
            (x, y) => Color.Lerp(steelDark, steelLight, Mathf.Clamp01((222 - x) / 42f * 0.6f + (y - 162) / 50f * 0.4f)));
        // Armazón de madera
        foreach (int px in new[] { 20, 252 }) PaintLog(cv, new Vector2(px, 0), new Vector2(px, 210), 16, 14, WoodDark, WoodLight, px);
        PaintLog(cv, new Vector2(10, 168), new Vector2(262, 168), 13, 13, WoodDark, WoodLight, 7);
        PaintLog(cv, new Vector2(10, 30), new Vector2(262, 30), 13, 13, WoodDark, WoodLight, 8);
        // Escudo redondo apoyado
        PaintBall(cv, new Vector2(232, 58), 34, 34, C(0.30f, 0.10f, 0.08f), C(0.85f, 0.28f, 0.20f), (x, y) => 0.9f + 0.15f * Noise(x * 0.2f, y * 0.03f, 9));
        for (int a = 0; a < 360; a += 2)
        {
            float r = a * Mathf.Deg2Rad;
            PaintDiscSoft(cv, new Vector2(232 + Mathf.Cos(r) * 32f, 58 + Mathf.Sin(r) * 32f), 3f, IronLight, IronDark);
        }
        PaintBall(cv, new Vector2(232, 58), 9, 9, C(0.45f, 0.35f, 0.10f), C(1f, 0.88f, 0.45f));
        GroundShade(cv, 14);
        return cv;
    }

    static Canvas Well()
    {
        const int W = 345, H = 358, cx = 172;
        Canvas cv = new Canvas(W, H);
        Color sDark = C(0.32f, 0.31f, 0.30f), sLight = C(0.76f, 0.73f, 0.68f);
        // Postes y travesaño
        PaintLog(cv, new Vector2(64, 100), new Vector2(64, 300), 18, 16, WoodDark, WoodLight, 1);
        PaintLog(cv, new Vector2(282, 100), new Vector2(282, 300), 18, 16, WoodDark, WoodLight, 2);
        PaintLog(cv, new Vector2(56, 262), new Vector2(300, 262), 14, 14, WoodDark, WoodLight, 3);
        PaintLog(cv, new Vector2(300, 262), new Vector2(316, 240), 6, 6, IronDark, IronLight, 4);
        PaintLog(cv, new Vector2(316, 240), new Vector2(330, 240), 8, 8, WoodDark, WoodLight, 5);
        // Cuerda y cubo
        PaintLine(cv, new Vector2(cx, 258), new Vector2(cx, 196), 2.4f, C(0.62f, 0.48f, 0.28f));
        PaintSolid(cv, cx - 22, 156, cx + 22, 198, (x, y) => y >= 158 && y <= 196 && Mathf.Abs(x - cx) <= 15 + (y - 158) * 0.15f,
            (x, y) =>
            {
                Color c = Wood(x, y, true, 6, WoodDark, WoodLight);
                if (y > 186 && y < 191 || y > 162 && y < 167) c = Color.Lerp(IronDark, IronLight, 0.4f);
                return Mul(c, Cyl((x - cx + 22) / 44f));
            });
        PaintLog(cv, new Vector2(cx - 18, 198), new Vector2(cx, 210), 2.5f, 2.5f, IronDark, IronLight, 7);
        PaintLog(cv, new Vector2(cx + 18, 198), new Vector2(cx, 210), 2.5f, 2.5f, IronDark, IronLight, 8);
        // Brocal de piedra (redondo)
        for (int y = 0; y < 112; y++)
            for (int x = 38; x < W - 38; x++)
            {
                float u = (x - 38) / (float)(W - 76);
                Color c = Mul(StoneBlock(x, y, 34, 22, 9, sDark, sLight), Cyl(u));
                if (y > 98) c = Mul(Stone(x, y, 3, sDark, sLight), 1.15f * Cyl(u));
                if (y > 98 && y < 101) c = Mul(c, 0.6f);
                cv.Set(x, y, c);
            }
        // Tejado de tablillas
        const int roofBase = 282, apex = 356;
        for (int y = roofBase; y < apex; y++)
        {
            float t = (y - roofBase) / (float)(apex - roofBase);
            float half = 160f * (1f - t * 0.82f);
            for (int x = Mathf.FloorToInt(cx - half); x <= Mathf.CeilToInt(cx + half); x++)
            {
                Color c = RoofTile(x, y, apex, 12, C(0.22f, 0.15f, 0.10f), C(0.62f, 0.45f, 0.30f), 20, 12);
                c = Mul(c, 0.85f + 0.25f * (1f - (x - cx + half) / (2f * half)));
                if (y < roofBase + 5) c = Mul(c, 0.6f);
                cv.Set(x, y, c);
            }
        }
        GroundShade(cv, 18);
        return cv;
    }

    static Canvas Banner()
    {
        const int W = 180, H = 362;
        Canvas cv = new Canvas(W, H);
        Color clothDark = C(0.35f, 0.04f, 0.06f), clothLight = C(0.92f, 0.18f, 0.18f), gold = C(1f, 0.82f, 0.30f);
        // Tela con pliegues y cola de golondrina
        const int x0 = 44, x1 = 156, top = 326, bottom = 136;
        for (int y = bottom - 30; y < top; y++)
            for (int x = x0; x < x1; x++)
            {
                float u = (x - x0) / (float)(x1 - x0);
                float cut = bottom + Mathf.Abs(u - 0.5f) * -60f + 30f;
                if (y < bottom - 30 + (1f - Mathf.Abs(u - 0.5f) * 2f) * 34f) continue;
                float fold = 0.7f + 0.3f * Mathf.Sin(u * Mathf.PI * 5f + 0.6f);
                Color c = Mul(Color.Lerp(clothDark, clothLight, 0.45f + 0.4f * fold), 0.92f + 0.12f * Noise(x * 0.3f, y * 0.05f, 4));
                if (u < 0.06f || u > 0.94f) c = Mul(gold, fold);
                cv.Set(x, y, c);
            }
        // Emblema: sol dorado
        Vector2 e = new Vector2((x0 + x1) / 2f, 250);
        for (int i = 0; i < 12; i++)
        {
            float a = i / 12f * Mathf.PI * 2f;
            PaintLeaf(cv, e + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 26f, 8f, a, gold);
        }
        PaintBall(cv, e, 18, 18, C(0.6f, 0.4f, 0.1f), gold);
        // Mástil, barra y remate
        PaintLog(cv, new Vector2(30, 0), new Vector2(30, 348), 12, 10, WoodDark, WoodLight, 1);
        PaintLog(cv, new Vector2(26, 330), new Vector2(166, 330), 8, 8, WoodDark, WoodLight, 2);
        PaintBall(cv, new Vector2(30, 352), 9, 9, C(0.5f, 0.35f, 0.1f), gold);
        PaintBall(cv, new Vector2(168, 330), 6, 6, C(0.5f, 0.35f, 0.1f), gold);
        GroundShade(cv, 10);
        return cv;
    }

    static Canvas Campfire()
    {
        const int W = 245, H = 92, cx = 122;
        Canvas cv = new Canvas(W, H);
        System.Random rng = new System.Random(3);
        Color sDark = C(0.30f, 0.29f, 0.28f), sLight = C(0.75f, 0.72f, 0.68f);
        // Piedras de detrás
        for (int i = 0; i < 6; i++)
        {
            float x = cx - 80 + i * 32;
            PaintBall(cv, new Vector2(x, 30), 18, 13, sDark, sLight, (px, py) => 0.85f + 0.25f * Noise(px * 0.1f, py * 0.1f, i));
        }
        // Brasas
        for (int y = 14; y < 40; y++)
            for (int x = cx - 60; x < cx + 60; x++)
            {
                float d = new Vector2((x - cx) / 60f, (y - 26) / 14f).magnitude;
                if (d < 1f) cv.Set(x, y, Color.Lerp(C(1f, 0.75f, 0.2f), C(0.35f, 0.08f, 0.02f), d + Noise(x * 0.2f, y * 0.2f, 2) * 0.4f));
            }
        // Troncos cruzados con los extremos quemados
        Color logDark = C(0.15f, 0.10f, 0.07f), logLight = C(0.55f, 0.40f, 0.26f);
        PaintLog(cv, new Vector2(cx - 70, 22), new Vector2(cx + 30, 62), 16, 13, logDark, logLight, 4);
        PaintLog(cv, new Vector2(cx + 70, 22), new Vector2(cx - 30, 62), 16, 13, logDark, logLight, 5);
        PaintLog(cv, new Vector2(cx - 40, 18), new Vector2(cx + 45, 20), 15, 15, logDark, logLight, 6);
        for (int y = 30; y < 70; y++)
            for (int x = cx - 34; x < cx + 34; x++)
            {
                Color c = cv.Get(x, y);
                if (c.a > 0f) cv.Set(x, y, Color.Lerp(c, C(0.1f, 0.06f, 0.05f), 0.6f));
            }
        // Piedras de delante
        for (int i = 0; i < 6; i++)
        {
            float x = cx - 95 + i * 38 + (float)rng.NextDouble() * 6f;
            PaintBall(cv, new Vector2(x, 14), 21, 14, sDark, sLight, (px, py) => 0.85f + 0.25f * Noise(px * 0.1f, py * 0.1f, i + 10));
        }
        GroundShade(cv, 8);
        return cv;
    }

    static Canvas GrassTuft(int seed, int W, int H)
    {
        Canvas cv = new Canvas(W, H);
        System.Random rng = new System.Random(seed);
        int blades = W / 2;
        for (int i = 0; i < blades; i++)
        {
            float x = W * 0.15f + (float)rng.NextDouble() * W * 0.7f;
            float height = H * (0.45f + (float)rng.NextDouble() * 0.5f);
            float lean = ((x - W / 2f) / W) * 1.2f + ((float)rng.NextDouble() - 0.5f) * 0.5f;
            float shade = (float)rng.NextDouble();
            PaintBlade(cv, new Vector2(x, 0), height, lean, 2.6f, Color.Lerp(C(0.08f, 0.22f, 0.05f), C(0.18f, 0.36f, 0.10f), shade), Color.Lerp(C(0.40f, 0.62f, 0.20f), C(0.70f, 0.88f, 0.35f), shade));
        }
        return cv;
    }

    static Canvas Chest(bool open)
    {
        const int W = 138, H = 150, cx = 69;
        Canvas cv = new Canvas(W, H);
        Color goldDark = C(0.55f, 0.38f, 0.08f), gold = C(1f, 0.84f, 0.30f);
        const int bodyTop = 66;

        if (open)
        {
            // Tapa abierta (se ve la parte de dentro, de pie detrás)
            PaintSolid(cv, 6, bodyTop, W - 7, 140, (x, y) => x >= 8 && x <= W - 9 && y >= bodyTop && y <= 136 - (int)(Mathf.Pow((x - cx) / 61f, 2f) * 10f),
                (x, y) =>
                {
                    Color c = Mul(Wood(x, y, false, 3, WoodDark, WoodLight), 0.55f);
                    if (x < 22 || x > W - 23) c = Color.Lerp(IronDark, IronLight, 0.35f);
                    return c;
                });
            // Monedas de oro que brillan dentro
            System.Random rng = new System.Random(2);
            for (int i = 0; i < 46; i++)
            {
                Vector2 p = new Vector2(16 + (float)rng.NextDouble() * (W - 32), bodyTop - 4 + (float)rng.NextDouble() * 16f);
                PaintBall(cv, p, 7, 5, goldDark, gold);
            }
        }

        // Caja: tablones con bandas de hierro, esquinas y cerradura
        PaintSolid(cv, 4, 0, W - 5, bodyTop, (x, y) => x >= 4 && x <= W - 5 && y >= 0 && y <= bodyTop,
            (x, y) =>
            {
                Color c = Wood(x, y, false, y / 16, WoodDark, WoodLight);
                if (y % 16 < 2) c = Mul(c, 0.5f);
                bool band = (x >= 20 && x <= 30) || (x >= W - 31 && x <= W - 21) || y <= 6 || y >= bodyTop - 6;
                if (band) c = Color.Lerp(IronDark, IronLight, 0.35f + 0.3f * Noise(x * 0.3f, y * 0.3f, 7));
                return c;
            });
        if (!open)
        {
            // Tapa redondeada
            PaintSolid(cv, 4, bodyTop, W - 5, 118, (x, y) => x >= 4 && x <= W - 5 && y >= bodyTop && y <= bodyTop + 2 + 46f * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((x - cx) / 66f, 2f))) * 0.95f,
                (x, y) =>
                {
                    float v = (y - bodyTop) / 46f;
                    Color c = Mul(Wood(x, y, false, 11 + (int)(v * 3), WoodDark, WoodLight), 0.75f + 0.45f * v);
                    bool band = (x >= 20 && x <= 30) || (x >= W - 31 && x <= W - 21) || y <= bodyTop + 5;
                    if (band) c = Color.Lerp(IronDark, IronLight, 0.35f + 0.35f * v);
                    return c;
                });
        }
        // Cerradura dorada
        PaintSolid(cv, cx - 12, bodyTop - 26, cx + 12, bodyTop + 6, (x, y) => Mathf.Abs(x - cx) <= 11 && y >= bodyTop - 24 && y <= bodyTop + (open ? -4 : 6),
            (x, y) => Color.Lerp(goldDark, gold, 0.4f + 0.5f * (1f - (x - cx + 11) / 22f)));
        PaintDiscSoft(cv, new Vector2(cx, bodyTop - 10), 3f, C(0.05f, 0.03f, 0.02f), C(0.05f, 0.03f, 0.02f));
        foreach (int rx in new[] { 25, W - 26 }) { Rivet(cv, rx, 14); Rivet(cv, rx, bodyTop - 14); }
        GroundShade(cv, 12);
        return cv;
    }

    static Canvas Spikes()
    {
        const int W = 200, H = 70;
        Canvas cv = new Canvas(W, H);
        Color steelDark = C(0.25f, 0.26f, 0.30f), steelLight = C(1f, 1f, 1f);
        // Pinchos (cuatro), plateados con un borde oscuro para que se vean bien
        foreach (int sx in new[] { 32, 76, 124, 168 })
        {
            int s = sx;
            PaintSolid(cv, s - 22, 10, s + 22, 66, (x, y) => y >= 10 && y <= 66 && Mathf.Abs(x + 0.5f - s) <= 20f * (1f - (y - 10) / 56f),
                (x, y) =>
                {
                    float half = Mathf.Max(1f, 20f * (1f - (y - 10) / 56f));
                    float u = ((x + 0.5f - s) / half + 1f) / 2f;
                    return Color.Lerp(steelDark, steelLight, Mathf.Clamp01(Cyl(u) - 0.25f));
                }, 0.4f);
        }
        // Placa de hierro con remaches
        PaintSolid(cv, 0, 0, W - 1, 13, (x, y) => x >= 2 && x <= W - 3 && y >= 0 && y <= 13,
            (x, y) => Color.Lerp(C(0.10f, 0.10f, 0.12f), C(0.40f, 0.36f, 0.34f), 0.3f + 0.4f * Noise(x * 0.1f, y * 0.3f, 3)));
        for (int x = 12; x < W; x += 44) Rivet(cv, x, 7, 2.4f);
        return cv;
    }

    static Canvas Coin()
    {
        const int S = 128;
        Canvas cv = new Canvas(S, S);
        Vector2 c = new Vector2(S / 2f, S / 2f);
        Color dark = C(0.55f, 0.32f, 0.02f), light = C(1f, 0.92f, 0.45f);
        // Estrella de cinco puntas en relieve
        List<Vector2> star = new List<Vector2>();
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float r = i % 2 == 0 ? 32f : 13f;
            star.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
        }
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;
                float d = p.magnitude;
                if (d > 61f) continue;
                Vector2 n2 = p / 61f;
                Color col;
                if (d > 50f)
                {
                    // Canto con bisel
                    float lit = Vector2.Dot(n2.normalized, LightDir);
                    col = Color.Lerp(dark, light, 0.5f + 0.45f * (d > 55f ? lit : -lit));
                }
                else
                {
                    col = Color.Lerp(dark, light, 0.62f + 0.25f * Vector2.Dot(n2, LightDir));
                    if (Inside(star, new Vector2(x + 0.5f, y + 0.5f)))
                    {
                        bool lit = Inside(star, new Vector2(x + 2.5f, y - 1.5f));
                        col = lit ? Mul(light, 1.05f) : Mul(dark, 1.1f);
                        if (!Inside(star, new Vector2(x - 1.5f, y + 1.5f))) col = Color.white;
                    }
                }
                // Brillo
                if ((p - new Vector2(-22f, 22f)).magnitude < 9f) col = Color.Lerp(col, Color.white, 0.5f * (1f - (p - new Vector2(-22f, 22f)).magnitude / 9f));
                cv.Set(x, y, WithAlpha(col, Mathf.Clamp01(61f - d)));
            }
        return cv;
    }

    // ======================================================================
    // Cementerio (luz de luna: piedra fría)
    // ======================================================================

    static readonly Color GraveDark = C(0.26f, 0.27f, 0.31f), GraveLight = C(0.74f, 0.75f, 0.80f);

    static Color Granite(int x, int y, int seed)
    {
        Color c = Stone(x, y, seed, GraveDark, GraveLight);
        if (Mathf.Abs(Noise(x * 0.03f, y * 0.03f, seed + 7) - 0.5f) < 0.006f) c = Mul(c, 0.7f);
        return c;
    }

    // Musgo y suciedad abajo
    static void Weather(Canvas cv, int seed, int height)
    {
        for (int y = 0; y < height; y++)
            for (int x = 0; x < cv.W; x++)
            {
                Color c = cv.Get(x, y);
                if (c.a <= 0f) continue;
                float moss = Fbm(x * 0.05f, y * 0.08f, seed) * (1f - y / (float)height);
                if (moss > 0.3f) cv.Set(x, y, Color.Lerp(c, C(0.20f, 0.32f, 0.16f), Mathf.Clamp01((moss - 0.3f) * 2.2f)));
            }
        GroundShade(cv, 14, 0.5f);
    }

    static Canvas TombRound()
    {
        const int W = 160, H = 200, cx = 80;
        Canvas cv = new Canvas(W, H);
        PaintSolid(cv, 0, 0, W - 1, 18, (x, y) => x >= 2 && x <= W - 3 && y <= 18, (x, y) => Granite(x, y, 2));
        bool Inside(int x, int y) => y >= 18 && Mathf.Abs(x + 0.5f - cx) <= 64 && (y < 132 || new Vector2(x + 0.5f - cx, y - 132).magnitude <= 64);
        bool Cross(int x, int y) => (Mathf.Abs(x - cx) <= 6 && y >= 62 && y <= 156) || (Mathf.Abs(y - 128) <= 6 && Mathf.Abs(x - cx) <= 28);
        PaintSolid(cv, 0, 18, W - 1, H - 1, Inside, (x, y) =>
        {
            Color c = Granite(x, y, 1);
            if (Cross(x, y)) c = Mul(c, Cross(x - 2, y + 2) ? 0.55f : 1.25f);
            for (int line = 0; line < 3; line++) if (y == 44 + line * 7 && Mathf.Abs(x - cx) < 36 - line * 8) c = Mul(c, 0.6f);
            return c;
        });
        Weather(cv, 3, 70);
        return cv;
    }

    static Canvas TombCross()
    {
        const int W = 180, H = 206, cx = 90;
        Canvas cv = new Canvas(W, H);
        PaintSolid(cv, 0, 0, W - 1, 26, (x, y) => Mathf.Abs(x - cx) <= 60 - Mathf.Max(0, y - 20) && y <= 26, (x, y) => Granite(x, y, 4));
        bool Inside(int x, int y) => (Mathf.Abs(x - cx) <= 18 && y >= 26 && y <= 202) || (Mathf.Abs(y - 148) <= 18 && Mathf.Abs(x - cx) <= 72);
        PaintSolid(cv, 0, 26, W - 1, H - 1, Inside, (x, y) => Granite(x, y, 5));
        // Círculo celta
        for (int y = 100; y < 196; y++)
            for (int x = cx - 48; x <= cx + 48; x++)
            {
                float d = new Vector2(x - cx, y - 148).magnitude;
                if (d >= 34 && d <= 42 && !Inside(x, y)) cv.Set(x, y, Mul(Granite(x, y, 6), d < 36 || d > 40 ? 0.6f : 1.05f));
            }
        Weather(cv, 6, 80);
        return cv;
    }

    static Canvas TombGothic()
    {
        const int W = 192, H = 186, cx = 96;
        Canvas cv = new Canvas(W, H);
        PaintSolid(cv, 0, 0, W - 1, 16, (x, y) => x >= 2 && x <= W - 3 && y <= 16, (x, y) => Granite(x, y, 7));
        // Arco apuntado: la parte de arriba es donde se cruzan dos círculos
        bool Inside(int x, int y)
        {
            if (y < 16 || Mathf.Abs(x + 0.5f - cx) > 80) return false;
            if (y < 80) return true;
            float dl = new Vector2(x + 0.5f - (cx + 20), y - 80).magnitude;
            float dr = new Vector2(x + 0.5f - (cx - 20), y - 80).magnitude;
            return dl <= 100 && dr <= 100;
        }
        PaintSolid(cv, 0, 16, W - 1, H - 1, Inside, (x, y) =>
        {
            Color c = Granite(x, y, 8);
            // Marco tallado y líneas de texto
            bool frame = Inside(x - 10, y) && Inside(x + 10, y) && Inside(x, y + 10) && y > 28 && !(Inside(x - 13, y) && Inside(x + 13, y) && Inside(x, y + 13) && y > 31);
            if (frame) c = Mul(c, 0.62f);
            for (int line = 0; line < 4; line++) if (y >= 50 + line * 14 && y <= 52 + line * 14 && Mathf.Abs(x - cx) < 46 - line * 6) c = Mul(c, 0.55f);
            return c;
        });
        Weather(cv, 9, 60);
        return cv;
    }

    static Canvas IronFence()
    {
        const int W = 300, H = 192;
        Canvas cv = new Canvas(W, H);
        Color iDark = C(0.04f, 0.04f, 0.07f), iLight = C(0.45f, 0.48f, 0.58f);
        // Barrotes con punta de lanza
        for (int bx = 12; bx < W; bx += 24)
        {
            int b = bx;
            PaintSolid(cv, b - 4, 30, b + 4, 172, (x, y) => Mathf.Abs(x - b) <= 3 && y >= 30 && y <= 172,
                (x, y) => Color.Lerp(iDark, iLight, Mathf.Clamp01(Cyl((x - b + 3) / 6f) - 0.35f)), 0.2f);
            FillPolygon(cv, new List<Vector2> { new Vector2(b - 7, 170), new Vector2(b + 7, 170), new Vector2(b, 190) },
                (x, y) => Color.Lerp(iDark, iLight, x < b ? 0.55f : 0.2f));
        }
        foreach (int ry in new[] { 62, 146 })
            PaintSolid(cv, 0, ry - 4, W - 1, ry + 4, (x, y) => y >= ry - 3 && y <= ry + 3, (x, y) => Color.Lerp(iDark, iLight, y > ry ? 0.5f : 0.2f), 0.2f);
        // Base de piedra
        for (int y = 0; y < 30; y++)
            for (int x = 0; x < W; x++)
                cv.Set(x, y, StoneBlock(x, y, 50, 15, 3, GraveDark, GraveLight));
        Weather(cv, 10, 30);
        return cv;
    }

    static Canvas CemeteryLamp()
    {
        const int W = 100, H = 258, cx = 50;
        Canvas cv = new Canvas(W, H);
        Color iDark = C(0.04f, 0.04f, 0.07f), iLight = C(0.45f, 0.48f, 0.58f);
        // Halo de luz
        for (int y = 150; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float d = new Vector2(x - cx, (y - 214) * 0.9f).magnitude / 50f;
                if (d < 1f) cv.Over(x, y, new Color(1f, 0.78f, 0.38f, (1f - d) * (1f - d) * 0.6f));
            }
        PaintSolid(cv, cx - 16, 0, cx + 16, 22, (x, y) => Mathf.Abs(x - cx) <= 15 - Mathf.Max(0, y - 14) && y <= 22, (x, y) => Color.Lerp(iDark, iLight, 0.4f));
        PaintLog(cv, new Vector2(cx, 20), new Vector2(cx, 190), 10, 8, iDark, iLight, 3);
        const int l0 = 190, l1 = 236;
        PaintSolid(cv, cx - 20, l0, cx + 20, l1, (x, y) => y >= l0 && y <= l1 && Mathf.Abs(x - cx) <= 14 + (y - l0) * 0.12f,
            (x, y) =>
            {
                float half = 14 + (y - l0) * 0.12f;
                bool frame = Mathf.Abs(x - cx) > half - 3 || y < l0 + 4 || y > l1 - 4 || Mathf.Abs(x - cx) < 1.5f;
                return frame ? iDark : Color.Lerp(C(1f, 0.95f, 0.65f), C(1f, 0.70f, 0.28f), (y - l0) / (float)(l1 - l0));
            }, 0.3f);
        PaintSolid(cv, cx - 26, l1, cx + 26, l1 + 20, (x, y) => y >= l1 && y <= l1 + 18 && Mathf.Abs(x - cx) <= 26 - (y - l1) * 1.3f,
            (x, y) => Color.Lerp(iDark, iLight, 0.25f + 0.3f * (1f - (x - cx + 26) / 52f)));
        return cv;
    }

    static Canvas Mausoleum()
    {
        const int W = 384, H = 400, cx = 192;
        Canvas cv = new Canvas(W, H);
        // Escalones
        for (int s = 0; s < 2; s++)
        {
            int y0 = s * 14, inset = s * 14;
            PaintSolid(cv, 0, y0, W - 1, y0 + 14, (x, y) => x >= 4 + inset && x <= W - 5 - inset && y >= y0 && y <= y0 + 14, (x, y) => Granite(x, y, 20 + s));
        }
        // Muro de bloques
        for (int y = 28; y < 262; y++)
            for (int x = 40; x < W - 40; x++)
                cv.Set(x, y, Mul(StoneBlock(x, y, 46, 23, 22, GraveDark, GraveLight), 1.02f - 0.15f * (x - 40) / (W - 80f)));
        // Puerta en arco de hierro, oscura
        for (int y = 28; y < 214; y++)
            for (int x = cx - 64; x <= cx + 64; x++)
            {
                float dx = x - cx, dy = y - 160;
                float r = y < 160 ? Mathf.Abs(dx) : Mathf.Sqrt(dx * dx + dy * dy);
                if (r < 46)
                {
                    Color c = Color.Lerp(C(0.05f, 0.05f, 0.08f), C(0.16f, 0.17f, 0.22f), Noise(x * 0.05f, y * 0.05f, 4));
                    if (Mathf.Abs(Mathf.Repeat(dx, 14f) - 7f) < 1.5f || Mathf.Repeat(y, 30f) < 2.5f) c = C(0.30f, 0.32f, 0.40f);
                    cv.Set(x, y, c);
                }
                else if (r < 58 && y >= 160 - 2 || (r < 58 && Mathf.Abs(dx) >= 46))
                {
                    Color c = Granite(x, y, 23);
                    if (r > 56) c = Mul(c, 0.55f);
                    cv.Set(x, y, Mul(c, 1.1f));
                }
            }
        // Columnas
        foreach (int colX in new[] { 90, 294 })
        {
            int c0 = colX;
            for (int y = 28; y < 252; y++)
                for (int x = c0 - 18; x <= c0 + 18; x++)
                {
                    float u = (x - c0 + 18) / 36f;
                    Color c = Mul(Granite(x, y, 24), Cyl(u));
                    if (Mathf.Abs(Mathf.Repeat(x - c0 + 18, 9f)) < 1.2f) c = Mul(c, 0.8f);
                    cv.Set(x, y, c);
                }
            PaintSolid(cv, c0 - 26, 236, c0 + 26, 254, (x, y) => Mathf.Abs(x - c0) <= 25 && y >= 238 && y <= 254, (x, y) => Granite(x, y, 25));
            PaintSolid(cv, c0 - 26, 28, c0 + 26, 42, (x, y) => Mathf.Abs(x - c0) <= 25 && y >= 28 && y <= 42, (x, y) => Granite(x, y, 26));
        }
        // Cornisa y frontón con cruz
        PaintSolid(cv, 20, 254, W - 21, 278, (x, y) => x >= 22 && x <= W - 23 && y >= 256 && y <= 278, (x, y) => Mul(Granite(x, y, 27), 1.1f));
        bool Pediment(int x, int y) => y >= 278 && y <= 390 && Mathf.Abs(x - cx) <= 170 * (1f - (y - 278) / 112f);
        PaintSolid(cv, 0, 278, W - 1, 392, Pediment, (x, y) =>
        {
            Color c = Granite(x, y, 28);
            bool inner = Pediment(x - 12, y) && Pediment(x + 12, y) && Pediment(x, y + 12) && y > 290;
            if (!inner) c = Mul(c, 1.12f);
            bool cross = (Mathf.Abs(x - cx) <= 5 && y >= 300 && y <= 356) || (Mathf.Abs(y - 340) <= 5 && Mathf.Abs(x - cx) <= 20);
            if (cross) c = Mul(c, 0.55f);
            return c;
        });
        Weather(cv, 30, 90);
        return cv;
    }
}
