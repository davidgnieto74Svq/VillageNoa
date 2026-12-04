using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Dibuja por código el arte realista que no es suelo:
//  - Árboles y arbustos de la aldea, y el árbol seco del cementerio (ramas con corteza y miles de hojas con luz).
//  - La meta del nivel 1 (casa con entramado de madera y tejado de tejas) y la del nivel 2 (castillo de piedra).
//  - Los murciélagos del nivel 2 (4 dibujos de aleteo).
// Menú: Village > Generar árboles, metas y murciélagos. Los dibujos se cambian aquí (colores, tamaños, semillas).
public static partial class PropArtGenerator
{
    const string TreeFolder = "Assets/Sprites/Village/Real";
    const string CemeteryFolder = "Assets/Sprites/Cemetery/Real";
    const string MetaFolder = "Assets/Resources/Meta";
    const string BatFolder = "Assets/Sprites/Cemetery/Murcielago";

    // Luz desde arriba a la izquierda
    static readonly Vector2 LightDir = new Vector2(-0.55f, 0.83f).normalized;

    [MenuItem("Village/Generar árboles, metas y murciélagos")]
    public static void GenerateAll()
    {
        EnsureFolder(TreeFolder);
        EnsureFolder(CemeteryFolder);
        EnsureFolder(MetaFolder);
        EnsureFolder(BatFolder);

        // Árboles de la aldea (dos tipos de copa) y arbustos
        SaveTree(TreeFolder + "/Arbol 1.png", Oak(101, 1f));
        SaveTree(TreeFolder + "/Arbol 2.png", Oak(202, 0.85f));
        SaveTree(TreeFolder + "/Arbol 3.png", Oak(303, 1.1f));
        for (int i = 0; i < 3; i++) SaveBush(TreeFolder + "/Arbusto " + (i + 1) + ".png", 400 + i * 17, 1f + i * 0.15f);
        // Árbol seco del cementerio
        SaveTree(CemeteryFolder + "/Arbol seco.png", DeadTree(505));

        SaveSprite(PaintHouse(), MetaFolder + "/CasaReal.png", 64f, new Vector2(0.5f, 0f));
        SaveSprite(PaintCastle(), MetaFolder + "/Castillo.png", 64f, new Vector2(0.5f, 0f));

        for (int i = 0; i < 4; i++) SaveSprite(PaintBat(i), BatFolder + "/Murcielago " + i + ".png", 110f, new Vector2(0.5f, 62f / 170f));

        AssetDatabase.SaveAssets();
        Debug.Log("PropArtGenerator: árboles, metas y murciélagos generados");
    }

    // ======================================================================
    // Lienzo
    // ======================================================================

    class Canvas
    {
        public readonly int W, H;
        public readonly Color[] P;
        public Canvas(int w, int h) { W = w; H = h; P = new Color[w * h]; }
        public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        public Color Get(int x, int y) => In(x, y) ? P[y * W + x] : default;
        public void Set(int x, int y, Color c) { if (In(x, y)) P[y * W + x] = c; }

        // Pinta encima con transparencia
        public void Over(int x, int y, Color c)
        {
            if (!In(x, y) || c.a <= 0.001f) return;
            int i = y * W + x;
            Color d = P[i];
            float a = c.a + d.a * (1f - c.a);
            if (a <= 0f) return;
            P[i] = new Color(
                (c.r * c.a + d.r * d.a * (1f - c.a)) / a,
                (c.g * c.a + d.g * d.a * (1f - c.a)) / a,
                (c.b * c.a + d.b * d.a * (1f - c.a)) / a, a);
        }

        // Multiplica el color (para sombras) sin tocar la transparencia
        public void Darken(int x, int y, float k)
        {
            if (!In(x, y)) return;
            int i = y * W + x;
            Color d = P[i];
            P[i] = new Color(d.r * k, d.g * k, d.b * k, d.a);
        }
    }

    // ======================================================================
    // Ruido
    // ======================================================================

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0xFFFFFF;
        }
    }

    static float Noise(float x, float y, int seed)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float tx = x - ix, ty = y - iy;
        tx = tx * tx * (3f - 2f * tx);
        ty = ty * ty * (3f - 2f * ty);
        float a = Hash(ix, iy, seed), b = Hash(ix + 1, iy, seed);
        float c = Hash(ix, iy + 1, seed), d = Hash(ix + 1, iy + 1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
    }

    static float Fbm(float x, float y, int seed) =>
        Noise(x, y, seed) * 0.5f + Noise(x * 2f, y * 2f, seed + 1) * 0.25f +
        Noise(x * 4f, y * 4f, seed + 2) * 0.15f + Noise(x * 8f, y * 8f, seed + 3) * 0.1f;

    static Color C(float r, float g, float b, float a = 1f) => new Color(r, g, b, a);
    static Color Mul(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

    // ======================================================================
    // Árboles
    // ======================================================================

    class TreeStyle
    {
        public int seed;
        public float trunkLength, trunkWidth, spread, shrink = 0.72f;
        public int depth;
        public bool leaves;
        public Color barkDark, barkLight;
        public Color leafDark, leafMid, leafLight;
        public float clusterRadius;
        public float ppu = 128f;
    }

    static TreeStyle Oak(int seed, float size) => new TreeStyle
    {
        seed = seed, trunkLength = 145f * size, trunkWidth = 34f * size, spread = 1.2f, depth = 5, leaves = true,
        barkDark = C(0.17f, 0.12f, 0.09f), barkLight = C(0.52f, 0.42f, 0.32f),
        leafDark = C(0.06f, 0.15f, 0.05f), leafMid = C(0.22f, 0.42f, 0.13f), leafLight = C(0.62f, 0.78f, 0.32f),
        clusterRadius = 46f * size,
    };

    static TreeStyle DeadTree(int seed) => new TreeStyle
    {
        seed = seed, trunkLength = 150f, trunkWidth = 30f, spread = 1.15f, depth = 7, shrink = 0.68f, leaves = false,
        barkDark = C(0.10f, 0.09f, 0.10f), barkLight = C(0.48f, 0.46f, 0.47f),
        ppu = 128f,
    };

    struct Segment { public Vector2 a, b; public float wa, wb; }

    static void SaveTree(string path, TreeStyle st)
    {
        Canvas cv = new Canvas(900, 900);
        Vector2 root = new Vector2(450f, 14f);
        PaintTree(cv, st, root);
        SaveCropped(cv, path, st.ppu, root);
    }

    static void PaintTree(Canvas cv, TreeStyle st, Vector2 root)
    {
        System.Random rng = new System.Random(st.seed);
        float R() => (float)rng.NextDouble();
        List<Segment> segments = new List<Segment>();
        List<Vector2> tips = new List<Vector2>();
        List<Vector2> mids = new List<Vector2>();

        // Base del tronco más ancha y dos raíces que se meten en el suelo
        float flare = st.trunkLength * 0.14f;
        segments.Add(new Segment { a = root + Vector2.down * 6f, b = root + Vector2.up * flare, wa = st.trunkWidth * 1.45f, wb = st.trunkWidth });

        void Grow(Vector2 start, float angle, float length, float width, int depth)
        {
            Vector2 current = start;
            float a = angle;
            const int parts = 3;
            for (int i = 0; i < parts; i++)
            {
                a += (R() - 0.5f) * (st.leaves ? 0.25f : 0.45f);
                // Las ramas tienden a subir hacia la luz
                a = Mathf.LerpAngle(a * Mathf.Rad2Deg, 90f, st.leaves ? 0.06f : 0.03f) * Mathf.Deg2Rad;
                Vector2 next = current + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * length / parts;
                float w0 = Mathf.Lerp(width, width * st.shrink, i / (float)parts);
                float w1 = Mathf.Lerp(width, width * st.shrink, (i + 1) / (float)parts);
                segments.Add(new Segment { a = current, b = next, wa = w0, wb = w1 });
                current = next;
            }
            if (depth >= 2) mids.Add(Vector2.Lerp(start, current, 0.55f));
            if (depth >= st.depth || width * st.shrink < 1.2f)
            {
                tips.Add(current);
                return;
            }

            int children = depth == 0 ? (R() < 0.5f ? 3 : 2) : (R() < 0.3f ? 3 : 2);
            for (int k = 0; k < children; k++)
            {
                float t = children == 1 ? 0f : k / (float)(children - 1) - 0.5f;
                float childAngle = a + t * st.spread + (R() - 0.5f) * 0.4f;
                float childLength = length * (0.66f + R() * 0.16f);
                float childWidth = width * st.shrink * (0.8f + R() * 0.25f);
                Grow(current, childAngle, childLength, childWidth, depth + 1);
            }
        }

        Grow(root + Vector2.up * flare, Mathf.PI / 2f + (R() - 0.5f) * 0.1f, st.trunkLength - flare, st.trunkWidth, 0);

        // Copa por detrás de las ramas (sombra del interior)
        List<Vector3> clusters = new List<Vector3>();
        if (st.leaves)
        {
            foreach (Vector2 tip in tips) clusters.Add(new Vector3(tip.x + (R() - 0.5f) * 16f, tip.y + R() * 10f, st.clusterRadius * (0.75f + R() * 0.5f)));
            foreach (Vector2 mid in mids) if (R() < 0.85f) clusters.Add(new Vector3(mid.x + (R() - 0.5f) * 20f, mid.y + R() * 15f, st.clusterRadius * (0.7f + R() * 0.35f)));
            PaintFoliage(cv, clusters, st, rng, true);
        }

        foreach (Segment s in segments) PaintBranch(cv, s, st);

        if (st.leaves) PaintFoliage(cv, clusters, st, rng, false);
    }

    // Rama con corteza: luz a la izquierda, sombra a la derecha y surcos a lo largo
    static void PaintBranch(Canvas cv, Segment s, TreeStyle st)
    {
        Vector2 d = s.b - s.a;
        float length = d.magnitude;
        if (length < 0.01f) return;
        Vector2 dir = d / length;
        Vector2 perp = new Vector2(-dir.y, dir.x);
        float maxR = Mathf.Max(s.wa, s.wb) * 0.5f + 1f;
        int x0 = Mathf.FloorToInt(Mathf.Min(s.a.x, s.b.x) - maxR), x1 = Mathf.CeilToInt(Mathf.Max(s.a.x, s.b.x) + maxR);
        int y0 = Mathf.FloorToInt(Mathf.Min(s.a.y, s.b.y) - maxR), y1 = Mathf.CeilToInt(Mathf.Max(s.a.y, s.b.y) + maxR);

        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float t = Mathf.Clamp01(Vector2.Dot(p - s.a, dir) / length);
                Vector2 c = s.a + dir * length * t;
                float r = Mathf.Max(Mathf.Lerp(s.wa, s.wb, t) * 0.5f, 0.6f);
                float dist = (p - c).magnitude;
                if (dist > r + 0.7f) continue;

                // -1 = lado derecho, 1 = lado izquierdo (de donde viene la luz)
                float across = Mathf.Clamp(Vector2.Dot(p - c, perp) / r, -1f, 1f);
                if (dir.y < 0f) across = -across;
                float light = 0.5f + 0.42f * across;
                float along = Vector2.Dot(p, dir), side = Vector2.Dot(p, perp);
                float furrow = Noise(side * 0.32f, along * 0.05f, st.seed + 7) * 0.65f + Noise(side * 1.1f, along * 0.2f, st.seed + 8) * 0.35f;
                float shade = light * (0.6f + 0.7f * furrow);
                if (Mathf.Abs(across) > 0.82f) shade *= 0.72f;
                Color col = Color.Lerp(st.barkDark, st.barkLight, Mathf.Clamp01(shade));
                float alpha = Mathf.Clamp01(r + 0.7f - dist);
                cv.Over(x, y, WithAlpha(col, alpha));
            }
        }
    }

    // Hojas: cada grupo es una bola de muchas hojitas; las del lado de la luz y las de arriba son más claras
    static void PaintFoliage(Canvas cv, List<Vector3> clusters, TreeStyle st, System.Random rng, bool back)
    {
        float R() => (float)rng.NextDouble();
        float minY = float.MaxValue, maxY = float.MinValue;
        foreach (Vector3 c in clusters) { minY = Mathf.Min(minY, c.y - c.z); maxY = Mathf.Max(maxY, c.y + c.z); }

        // Las de abajo primero: las de arriba quedan delante
        List<Vector3> ordered = new List<Vector3>(clusters);
        ordered.Sort((a, b) => a.y.CompareTo(b.y));

        foreach (Vector3 cluster in ordered)
        {
            Vector2 center = new Vector2(cluster.x, cluster.y);
            float radius = cluster.z;
            int count = Mathf.RoundToInt(radius * radius * (back ? 0.12f : 0.32f));
            for (int i = 0; i < count; i++)
            {
                float rr = radius * (back ? 1.05f : 1f) * Mathf.Sqrt(R());
                float angle = R() * Mathf.PI * 2f;
                Vector2 p = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * rr;
                Vector2 normal = (p - center) / radius;
                float lit = Vector2.Dot(normal, LightDir);
                float height = Mathf.InverseLerp(minY, maxY, p.y);
                float s = back
                    ? 0.12f + R() * 0.15f
                    : 0.44f + 0.2f * lit + 0.4f * (height - 0.5f) + (R() - 0.5f) * 0.3f;
                s = Mathf.Clamp01(s);
                Color col = s < 0.5f ? Color.Lerp(st.leafDark, st.leafMid, s * 2f) : Color.Lerp(st.leafMid, st.leafLight, (s - 0.5f) * 2f);
                // Un poco de variación de tono (más amarillo o más azulado)
                float hue = (R() - 0.5f) * 0.12f;
                col = new Color(Mathf.Clamp01(col.r * (1f + hue)), col.g, Mathf.Clamp01(col.b * (1f - hue)), 1f);
                PaintLeaf(cv, p, (back ? 4.5f : 2.4f) + R() * 1.8f, R() * Mathf.PI, col);
            }
        }
    }

    // Hojita: un óvalo girado, con el borde suave y un lado un poco más claro
    static void PaintLeaf(Canvas cv, Vector2 p, float size, float angle, Color col)
    {
        float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
        float rx = size, ry = size * 0.58f;
        int r = Mathf.CeilToInt(size) + 1;
        for (int y = -r; y <= r; y++)
        {
            for (int x = -r; x <= r; x++)
            {
                float u = (x * cos + y * sin) / rx, v = (-x * sin + y * cos) / ry;
                float d = u * u + v * v;
                if (d > 1.15f) continue;
                float alpha = Mathf.Clamp01((1.15f - d) * 4f);
                float k = 1f + v * 0.12f;
                cv.Over(Mathf.FloorToInt(p.x) + x, Mathf.FloorToInt(p.y) + y, new Color(col.r * k, col.g * k, col.b * k, alpha));
            }
        }
    }

    static void SaveBush(string path, int seed, float size)
    {
        TreeStyle st = Oak(seed, 1f);
        st.clusterRadius = 34f * size;
        Canvas cv = new Canvas(400, 260);
        System.Random rng = new System.Random(seed);
        List<Vector3> clusters = new List<Vector3>();
        int n = 7;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)(n - 1);
            float angle = Mathf.Lerp(165f, 15f, t) * Mathf.Deg2Rad;
            float x = 200f + Mathf.Cos(angle) * 95f * size;
            float y = 20f + Mathf.Sin(angle) * 60f * size;
            clusters.Add(new Vector3(x, y, st.clusterRadius * (0.8f + (float)rng.NextDouble() * 0.35f)));
        }
        clusters.Add(new Vector3(200f, 55f * size, st.clusterRadius * 1.15f));
        // Relleno de abajo, para que no quede hueco en medio
        for (int i = -2; i <= 2; i++) clusters.Add(new Vector3(200f + i * 38f * size, 26f, st.clusterRadius * 0.9f));
        PaintFoliage(cv, clusters, st, rng, true);
        PaintFoliage(cv, clusters, st, rng, false);
        // Sombra en la base
        for (int y = 0; y < 30; y++)
            for (int x = 0; x < cv.W; x++)
                if (cv.Get(x, y).a > 0f) cv.Darken(x, y, Mathf.Lerp(0.55f, 1f, y / 30f));
        SaveCropped(cv, path, 128f, new Vector2(200f, 14f));
    }

    // ======================================================================
    // Casa (meta del nivel 1)
    // ======================================================================

    static Canvas PaintHouse()
    {
        const int W = 448, H = 500;
        Canvas cv = new Canvas(W, H);
        const int wallL = 70, wallR = 378, foundTop = 36, wallTop = 236, eaveY = 226;
        const int doorL = 180, doorR = 268, doorTop = 118, doorCx = 224, doorR2 = 44;
        int seed = 7;

        Color plaster = C(0.90f, 0.84f, 0.70f), beam = C(0.34f, 0.22f, 0.14f), beamLight = C(0.52f, 0.36f, 0.22f);
        Color stoneDark = C(0.36f, 0.34f, 0.32f), stoneLight = C(0.70f, 0.67f, 0.62f);

        // Chimenea (detrás del tejado)
        for (int y = 330; y < 470; y++)
            for (int x = 300; x < 338; x++)
            {
                Color c = StoneBlock(x, y, 11, 12, 18, stoneDark, stoneLight);
                if (y > 458) c = Mul(stoneLight, 0.85f + 0.1f * Hash(x, y, 3));
                if (x > 330) c = Mul(c, 0.75f);
                cv.Set(x, y, c);
            }

        // Pared: cimientos de piedra, yeso y vigas de madera
        bool IsBeam(int x, int y) =>
            (y >= foundTop && y < foundTop + 10) || (y >= wallTop - 10 && y < wallTop) ||
            (x >= wallL && x < wallL + 10) || (x >= wallR - 10 && x < wallR) ||
            (x >= 164 && x < 174) || (x >= 274 && x < 284) ||
            (y >= 172 && y < 180 && (x < 164 || x >= 284));

        for (int y = 0; y < wallTop; y++)
        {
            for (int x = wallL; x < wallR; x++)
            {
                Color c;
                if (y < foundTop)
                {
                    c = StoneBlock(x, y, 30, 18, 5, stoneDark, stoneLight);
                }
                else if (IsBeam(x, y))
                {
                    bool vertical = (x >= wallL && x < wallL + 10) || (x >= wallR - 10 && x < wallR) || (x >= 164 && x < 174) || (x >= 274 && x < 284);
                    float grain = vertical ? Noise(x * 0.9f, y * 0.06f, seed) : Noise(x * 0.06f, y * 0.9f, seed);
                    c = Color.Lerp(beam, beamLight, grain * 0.8f);
                }
                else
                {
                    float n = Fbm(x * 0.03f, y * 0.03f, seed + 1);
                    c = Mul(plaster, 0.86f + 0.16f * n);
                    // Suciedad abajo
                    if (y < 80) c = Color.Lerp(c, C(0.55f, 0.48f, 0.38f), (1f - (y - foundTop) / 44f) * 0.35f * Fbm(x * 0.08f, y * 0.04f, seed + 2));
                    // Sombra junto a las vigas
                    if (IsBeam(x, y + 3) || IsBeam(x - 3, y) || IsBeam(x + 3, y) || IsBeam(x, y - 3)) c = Mul(c, 0.88f);
                }
                c = Mul(c, 0.94f + 0.1f * Hash(x, y, seed + 3));
                // Sombra del alero
                if (y > 196) c = Mul(c, Mathf.Lerp(1f, 0.55f, (y - 196) / 40f));
                // Sombra en el suelo
                if (y < 12) c = Mul(c, Mathf.Lerp(0.7f, 1f, y / 12f));
                cv.Set(x, y, c);
            }
        }

        // Ventanas con luz cálida, contraventanas verdes y jardineras con flores
        PaintWindow(cv, 96, 100, 60, 66, seed);
        PaintWindow(cv, 292, 100, 60, 66, seed + 5);

        // Puerta en arco con marco de piedra
        for (int y = 0; y < doorTop + doorR2 + 12; y++)
        {
            for (int x = doorL - 12; x < doorR + 12; x++)
            {
                float dx = x + 0.5f - doorCx, dy = y + 0.5f - doorTop;
                bool inArch = y < doorTop || dx * dx + dy * dy < doorR2 * doorR2;
                bool inFrame = y < doorTop + 0 ? (x >= doorL - 12 && x < doorR + 12) : dx * dx + dy * dy < (doorR2 + 12) * (doorR2 + 12);
                if (!inFrame) continue;
                if (inArch && x >= doorL && x < doorR)
                {
                    // Tablones de la puerta
                    int plank = (x - doorL) / 22;
                    int lx = (x - doorL) % 22;
                    float grain = Noise(x * 0.5f, y * 0.04f, seed + 10 + plank);
                    Color c = Color.Lerp(C(0.28f, 0.16f, 0.09f), C(0.56f, 0.35f, 0.19f), 0.3f + grain * 0.6f);
                    if (lx < 2) c = Mul(c, 0.45f);
                    // Herrajes
                    if ((y >= 28 && y < 36 || y >= 96 && y < 104) && x < doorR - 10) c = C(0.18f, 0.18f, 0.19f) * (Hash(x / 6, y, 2) > 0.85f ? 1.6f : 1f);
                    // Sombra del marco
                    float edge = Mathf.Min(x - doorL, doorR - 1 - x);
                    if (edge < 6) c = Mul(c, 0.6f + edge * 0.06f);
                    cv.Set(x, y, WithAlpha(c, 1f));
                }
                else if (y >= 6 || x < doorL || x >= doorR)
                {
                    // Piedras del marco
                    float ang = Mathf.Atan2(dy, dx);
                    int stone = y < doorTop ? y / 22 : 100 + Mathf.FloorToInt(ang / 0.3f);
                    Color c = Color.Lerp(stoneDark, stoneLight, 0.45f + 0.4f * Hash(stone, x < doorCx ? 0 : 1, 5));
                    bool mortar = y < doorTop ? y % 22 < 2 : Mathf.Repeat(ang / 0.3f, 1f) < 0.08f;
                    if (mortar) c = Mul(c, 0.6f);
                    c = Mul(c, 0.9f + 0.15f * Hash(x, y, 6));
                    cv.Set(x, y, c);
                }
            }
        }
        // Escalón y tirador
        for (int y = 0; y < 7; y++)
            for (int x = doorL - 16; x < doorR + 16; x++)
                cv.Set(x, y, Mul(stoneLight, (y > 4 ? 1f : 0.8f) * (0.9f + 0.1f * Hash(x, y, 9))));
        PaintDisc(cv, new Vector2(252, 66), 5f, C(0.85f, 0.68f, 0.25f), C(0.45f, 0.32f, 0.1f));

        // Tejado de tejas (triángulo), con alero y aleros de madera
        const int roofL = 36, roofR = 412, apexY = 436;
        for (int y = eaveY - 10; y < apexY; y++)
        {
            float t = (y - (eaveY - 10)) / (float)(apexY - (eaveY - 10));
            float half = (roofR - roofL) * 0.5f * (1f - t);
            float cx = (roofL + roofR) * 0.5f;
            for (int x = Mathf.FloorToInt(cx - half); x < Mathf.CeilToInt(cx + half); x++)
            {
                float fromEdge = Mathf.Min(x - (cx - half), (cx + half) - x);
                Color c;
                if (fromEdge < 9f || y < eaveY - 2)
                {
                    // Tablas del borde
                    c = Color.Lerp(C(0.22f, 0.14f, 0.09f), C(0.42f, 0.28f, 0.17f), Noise(x * 0.1f, y * 0.1f, seed + 20));
                    if (fromEdge < 2f || y < eaveY - 8) c = Mul(c, 0.7f);
                }
                else
                {
                    c = RoofTile(x, y, apexY, seed + 21, C(0.40f, 0.13f, 0.09f), C(0.84f, 0.40f, 0.25f), 24, 15);
                    // Más claro a la izquierda y arriba
                    c = Mul(c, 0.82f + 0.25f * (1f - (x - roofL) / (float)(roofR - roofL)) + 0.08f * t);
                    if (fromEdge < 14f) c = Mul(c, 0.8f);
                }
                cv.Set(x, y, c);
            }
        }

        // Cartel "META" encima de la puerta
        PaintSign(cv, doorCx, 200, "META", 5, C(0.30f, 0.19f, 0.11f), C(1f, 0.86f, 0.22f));
        return cv;
    }

    static void PaintWindow(Canvas cv, int x0, int y0, int w, int h, int seed)
    {
        // Contraventanas
        for (int y = y0; y < y0 + h; y++)
        {
            for (int i = 0; i < 22; i++)
            {
                float grain = Noise(i * 0.4f, y * 0.05f, seed);
                Color shutter = Color.Lerp(C(0.13f, 0.30f, 0.21f), C(0.28f, 0.52f, 0.36f), grain);
                if (i % 7 == 0) shutter = Mul(shutter, 0.6f);
                cv.Set(x0 - 24 + i, y, shutter);
                cv.Set(x0 + w + 2 + i, y, Mul(shutter, 0.9f));
            }
        }
        // Marco y cristal con luz cálida
        for (int y = y0; y < y0 + h; y++)
        {
            for (int x = x0; x < x0 + w; x++)
            {
                int lx = x - x0, ly = y - y0;
                bool frame = lx < 5 || lx >= w - 5 || ly < 5 || ly >= h - 5;
                bool bar = Mathf.Abs(lx - w / 2) < 2 || Mathf.Abs(ly - h / 2) < 2;
                Color c;
                if (frame) c = Color.Lerp(C(0.30f, 0.19f, 0.11f), C(0.46f, 0.31f, 0.18f), Noise(x * 0.3f, y * 0.3f, seed + 1));
                else if (bar) c = C(0.22f, 0.14f, 0.08f);
                else
                {
                    float t = ly / (float)h;
                    c = Color.Lerp(C(1f, 0.78f, 0.36f), C(0.95f, 0.55f, 0.20f), t);
                    // Reflejo
                    if (Mathf.Abs((lx - ly) - 8) < 4) c = Color.Lerp(c, Color.white, 0.35f);
                }
                cv.Set(x, y, c);
            }
        }
        // Jardinera con flores
        for (int y = y0 - 14; y < y0; y++)
            for (int x = x0 - 4; x < x0 + w + 4; x++)
                cv.Set(x, y, Color.Lerp(C(0.30f, 0.18f, 0.10f), C(0.48f, 0.30f, 0.17f), Noise(x * 0.1f, y * 0.6f, seed + 2)));
        System.Random rng = new System.Random(seed);
        Color[] flowers = { C(0.92f, 0.18f, 0.25f), C(1f, 0.55f, 0.75f), C(1f, 0.85f, 0.2f), C(0.95f, 0.95f, 0.95f) };
        for (int i = 0; i < 70; i++)
        {
            Vector2 p = new Vector2(x0 - 2 + (float)rng.NextDouble() * (w + 4), y0 - 2 + (float)rng.NextDouble() * 12f);
            bool leaf = rng.NextDouble() < 0.5;
            Color c = leaf ? Color.Lerp(C(0.1f, 0.3f, 0.08f), C(0.35f, 0.6f, 0.2f), (float)rng.NextDouble()) : flowers[rng.Next(flowers.Length)];
            PaintLeaf(cv, p, leaf ? 3.2f : 2.6f, (float)rng.NextDouble() * 3f, c);
        }
    }

    // Teja de barro: filas que se solapan, cada teja redondeada y de un tono un poco distinto
    static Color RoofTile(int x, int y, int topY, int seed, Color dark, Color light, int tileW, int tileH)
    {
        int fromTop = topY - y;
        int row = fromTop / tileH;
        int ly = tileH - 1 - fromTop % tileH;   // 0 = abajo de la teja
        int offset = row % 2 == 0 ? 0 : tileW / 2;
        int col = Mathf.FloorToInt((x + offset) / (float)tileW);
        float u = ((x + offset) - col * tileW) / (float)tileW;
        float v = ly / (float)tileH;
        float round = Mathf.Sin(u * Mathf.PI);
        float shade = 0.35f + 0.45f * round + 0.2f * v;
        Color c = Color.Lerp(dark, light, shade);
        c = Mul(c, 0.85f + 0.28f * Hash(col, row, seed));
        // Sombra de la fila de encima
        if (ly < 3) c = Mul(c, 0.5f + ly * 0.12f);
        if (u < 0.05f || u > 0.95f) c = Mul(c, 0.7f);
        c = Mul(c, 0.93f + 0.12f * Hash(x, y, seed + 1));
        return c;
    }

    // Bloque de piedra con junta, bisel y grano. blockW x blockH píxeles, filas desplazadas
    static Color StoneBlock(int x, int y, int blockW, int blockH, int seed, Color dark, Color light)
    {
        int row = Mathf.FloorToInt(y / (float)blockH);
        int ly = y - row * blockH;
        int offset = Mathf.FloorToInt(Hash(row, 0, seed) * blockW);
        int col = Mathf.FloorToInt((x + offset) / (float)blockW);
        int lx = (x + offset) - col * blockW;
        Color mortar = Mul(dark, 0.55f);
        if (ly < 2 || lx < 2) return mortar;
        float v = Hash(col, row, seed + 1);
        float n = Fbm(x * 0.07f, y * 0.07f, seed + 2);
        Color c = Color.Lerp(dark, light, Mathf.Clamp01(0.3f + 0.45f * v + 0.35f * (n - 0.5f)));
        // Bisel: arriba e izquierda con luz, abajo y derecha en sombra
        if (ly >= blockH - 3) c = Mul(c, 1.15f);
        if (lx < 4) c = Mul(c, 1.07f);
        if (ly < 4) c = Mul(c, 0.82f);
        if (lx >= blockW - 3) c = Mul(c, 0.86f);
        return Mul(c, 0.92f + 0.14f * Hash(x, y, seed + 3));
    }

    static void PaintDisc(Canvas cv, Vector2 center, float radius, Color light, Color dark)
    {
        int r = Mathf.CeilToInt(radius) + 1;
        for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
            {
                float d = Mathf.Sqrt(x * x + y * y) / radius;
                if (d > 1f) continue;
                float lit = Mathf.Clamp01(0.5f + 0.5f * Vector2.Dot(new Vector2(x, y) / radius, LightDir));
                cv.Set(Mathf.RoundToInt(center.x) + x, Mathf.RoundToInt(center.y) + y, Color.Lerp(dark, light, lit));
            }
    }

    // ======================================================================
    // Cartel con letras grandes
    // ======================================================================

    static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
    {
        { 'M', new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" } },
        { 'E', new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" } },
        { 'T', new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" } },
        { 'A', new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" } },
    };

    // Tablón con el texto centrado en (cx, cy). cell = píxeles por cuadrito de letra
    static void PaintSign(Canvas cv, int cx, int cy, string text, int cell, Color board, Color letters)
    {
        int letterW = 5 * cell, letterH = 7 * cell, gap = cell + 2;
        int textW = text.Length * letterW + (text.Length - 1) * gap;
        int bw = textW + cell * 6, bh = letterH + cell * 4;
        int bx = cx - bw / 2, by = cy - bh / 2;

        for (int y = by - 3; y < by + bh + 3; y++)
            for (int x = bx - 3; x < bx + bw + 3; x++)
            {
                bool rim = x < bx || x >= bx + bw || y < by || y >= by + bh;
                Color c = rim ? C(0.15f, 0.09f, 0.05f) : Color.Lerp(board, Mul(board, 1.45f), Noise(x * 0.05f, y * 0.5f, 33));
                if (!rim && (y - by) % 16 == 0) c = Mul(c, 0.7f);
                cv.Set(x, y, c);
            }

        int tx = cx - textW / 2, ty = cy - letterH / 2;
        // Sombra de las letras y luego las letras
        for (int pass = 0; pass < 2; pass++)
        {
            int ox = pass == 0 ? 2 : 0, oy = pass == 0 ? -2 : 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (!Glyphs.TryGetValue(text[i], out string[] glyph)) continue;
                int lx0 = tx + i * (letterW + gap);
                for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 5; col++)
                    {
                        if (glyph[row][col] != '1') continue;
                        for (int py = 0; py < cell; py++)
                            for (int px = 0; px < cell; px++)
                            {
                                int x = lx0 + col * cell + px + ox, y = ty + (6 - row) * cell + py + oy;
                                Color c = pass == 0 ? C(0.05f, 0.03f, 0.02f) : Mul(letters, 0.9f + 0.15f * (py / (float)cell));
                                cv.Set(x, y, c);
                            }
                    }
            }
        }
    }

    // ======================================================================
    // Castillo (meta del nivel 2)
    // ======================================================================

    static Canvas PaintCastle()
    {
        const int W = 640, H = 690;
        Canvas cv = new Canvas(W, H);
        Color dark = C(0.30f, 0.30f, 0.36f), light = C(0.70f, 0.70f, 0.74f);
        const int gateCx = 320, gateHalf = 48, gateTop = 140;

        // Muralla entre las torres
        PaintStoneRect(cv, 110, 0, 530, 250, dark, light, 41, false);
        PaintMerlons(cv, 110, 530, 250, 26, 22, 14, dark, light);

        // Torres redondas con tejado cónico y bandera
        PaintTower(cv, 20, 150, 430, dark, light, 51);
        PaintTower(cv, 490, 620, 430, dark, light, 52);

        // Torre de la puerta
        PaintStoneRect(cv, 230, 0, 410, 360, dark, light, 43, false);
        PaintMerlons(cv, 226, 414, 360, 30, 24, 16, dark, light);

        // Puerta en arco: dentro hay luz de antorchas y el rastrillo subido
        for (int y = 0; y < gateTop + gateHalf + 16; y++)
        {
            for (int x = gateCx - gateHalf - 16; x < gateCx + gateHalf + 16; x++)
            {
                float dx = x + 0.5f - gateCx, dy = y + 0.5f - gateTop;
                float r = y < gateTop ? Mathf.Abs(dx) : Mathf.Sqrt(dx * dx + dy * dy);
                if (r < gateHalf)
                {
                    float t = y / (float)(gateTop + gateHalf);
                    Color c = Color.Lerp(C(1f, 0.72f, 0.32f), C(0.35f, 0.16f, 0.08f), Mathf.Pow(t, 0.8f));
                    c = Mul(c, 0.85f + 0.2f * Noise(x * 0.05f, y * 0.05f, 61));
                    // Rastrillo subido (rejas de hierro arriba)
                    if (y > gateTop - 4)
                    {
                        bool bar = Mathf.Abs(Mathf.Repeat(x - gateCx + 6, 16) - 8) < 2.2f || Mathf.Repeat(y, 14) < 3;
                        if (bar) c = C(0.12f, 0.12f, 0.14f);
                    }
                    if (y > gateTop - 12 && y <= gateTop - 4 && Mathf.Abs(Mathf.Repeat(x - gateCx + 6, 16) - 8) < 2.2f)
                        c = C(0.12f, 0.12f, 0.14f);
                    // Sombra en los lados
                    float side = gateHalf - Mathf.Abs(dx);
                    if (side < 10) c = Mul(c, 0.55f + side * 0.045f);
                    cv.Set(x, y, c);
                }
                else if (r < gateHalf + 14 && y >= gateTop - 2)
                {
                    // Dovelas del arco
                    float ang = Mathf.Atan2(dy, dx);
                    int stone = Mathf.FloorToInt(ang / 0.24f);
                    Color c = Color.Lerp(dark, light, 0.5f + 0.35f * Hash(stone, 1, 62));
                    if (Mathf.Repeat(ang / 0.24f, 1f) < 0.09f || r > gateHalf + 12) c = Mul(c, 0.55f);
                    c = Mul(c, 0.9f + 0.15f * Hash(x, y, 63));
                    cv.Set(x, y, c);
                }
            }
        }

        // Ventanas iluminadas
        PaintArchWindow(cv, 320, 280, 14, 40);
        PaintArchWindow(cv, 85, 250, 11, 34);
        PaintArchWindow(cv, 85, 340, 11, 30);
        PaintArchWindow(cv, 555, 250, 11, 34);
        PaintArchWindow(cv, 555, 340, 11, 30);
        PaintArchWindow(cv, 170, 150, 7, 30);
        PaintArchWindow(cv, 470, 150, 7, 30);

        // Antorchas a los lados de la puerta
        PaintTorch(cv, 242, 112);
        PaintTorch(cv, 398, 112);

        // Musgo y sombra al pie de los muros
        for (int y = 0; y < 50; y++)
            for (int x = 0; x < W; x++)
            {
                Color c = cv.Get(x, y);
                if (c.a <= 0f || c.r > 0.8f || Mathf.Abs(x - 320) < 50) continue;
                float moss = Fbm(x * 0.04f, y * 0.08f, 70) * (1f - y / 50f);
                if (moss > 0.35f) c = Color.Lerp(c, C(0.22f, 0.32f, 0.17f), (moss - 0.35f) * 1.4f);
                c = Mul(c, Mathf.Lerp(0.6f, 1f, y / 50f));
                cv.Set(x, y, c);
            }

        PaintSign(cv, gateCx, 230, "META", 5, C(0.30f, 0.12f, 0.10f), C(1f, 0.86f, 0.22f));
        return cv;
    }

    // Muro de bloques de piedra (round = sombreado de torre redonda)
    static void PaintStoneRect(Canvas cv, int x0, int y0, int x1, int y1, Color dark, Color light, int seed, bool round)
    {
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                Color c = StoneBlock(x, y, 40, 20, seed, dark, light);
                float u = (x - x0) / (float)(x1 - x0);
                c = round ? Mul(c, Mathf.Clamp(0.35f + 0.75f * Mathf.Cos((u - 0.32f) * Mathf.PI * 0.95f), 0.3f, 1.1f))
                          : Mul(c, 1.02f - 0.12f * u);
                cv.Set(x, y, c);
            }
    }

    // Almenas encima de un muro
    static void PaintMerlons(Canvas cv, int x0, int x1, int baseY, int height, int width, int gap, Color dark, Color light)
    {
        for (int x = x0; x < x1; x++)
        {
            int local = (x - x0) % (width + gap);
            if (local >= width) continue;
            for (int y = baseY; y < baseY + height; y++)
            {
                Color c = StoneBlock(x, y, width, 13, 44, dark, light);
                if (y >= baseY + height - 4) c = Mul(light, 0.95f + 0.1f * Hash(x, y, 45));
                if (local >= width - 4) c = Mul(c, 0.75f);
                cv.Set(x, y, c);
            }
        }
    }

    static void PaintTower(Canvas cv, int x0, int x1, int top, Color dark, Color light, int seed)
    {
        PaintStoneRect(cv, x0, 0, x1, top, dark, light, seed, true);
        // Cornisa
        for (int y = top - 14; y < top; y++)
            for (int x = x0 - 8; x < x1 + 8; x++)
            {
                float u = (x - x0 + 8) / (float)(x1 - x0 + 16);
                Color c = Mul(StoneBlock(x, y, 24, 7, seed + 1, dark, light), Mathf.Clamp(0.4f + 0.7f * Mathf.Cos((u - 0.32f) * Mathf.PI * 0.95f), 0.3f, 1.1f));
                if (y < top - 11) c = Mul(c, 0.6f);
                cv.Set(x, y, c);
            }

        // Tejado cónico de pizarra
        int cx = (x0 + x1) / 2, apex = top + 200;
        float baseHalf = (x1 - x0) / 2f + 16f;
        for (int y = top; y < apex; y++)
        {
            float t = (y - top) / (float)(apex - top);
            float half = baseHalf * (1f - t);
            for (int x = Mathf.FloorToInt(cx - half); x <= Mathf.CeilToInt(cx + half); x++)
            {
                float u = half > 0.5f ? (x - (cx - half)) / (2f * half) : 0.5f;
                Color c = RoofTile(x, y, apex, seed + 2, C(0.12f, 0.13f, 0.19f), C(0.42f, 0.45f, 0.56f), 18, 13);
                c = Mul(c, Mathf.Clamp(0.4f + 0.75f * Mathf.Cos((u - 0.3f) * Mathf.PI * 0.95f), 0.3f, 1.15f));
                if (y < top + 4) c = Mul(c, 0.6f);
                cv.Set(x, y, c);
            }
        }

        // Mástil y banderín rojo
        for (int y = apex - 4; y < apex + 34; y++)
            for (int x = cx - 1; x <= cx + 1; x++) cv.Set(x, y, x == cx - 1 ? C(0.6f, 0.6f, 0.6f) : C(0.25f, 0.25f, 0.27f));
        for (int y = apex + 18; y < apex + 34; y++)
        {
            float t = (y - (apex + 18)) / 16f;
            int len = Mathf.RoundToInt(30f * (1f - Mathf.Abs(t - 0.5f) * 1.6f));
            for (int i = 0; i < len; i++)
            {
                float wave = Mathf.Sin(i * 0.35f) * 1.5f;
                Color c = Color.Lerp(C(0.95f, 0.15f, 0.15f), C(0.55f, 0.05f, 0.08f), i / 30f + (wave > 0 ? 0f : 0.15f));
                cv.Set(cx + 2 + i, y + Mathf.RoundToInt(wave), c);
            }
        }
    }

    // Ventana estrecha en arco con luz dentro (centro x, abajo y, medio ancho, alto)
    static void PaintArchWindow(Canvas cv, int cx, int y0, int half, int height)
    {
        int frame = 4;
        for (int y = y0 - frame; y < y0 + height + half + frame; y++)
            for (int x = cx - half - frame; x <= cx + half + frame; x++)
            {
                float dx = x - cx, dy = y - (y0 + height);
                float r = y < y0 + height ? Mathf.Abs(dx) : Mathf.Sqrt(dx * dx + dy * dy);
                if (y < y0 - frame) continue;
                if (r < half && y >= y0)
                {
                    float t = (y - y0) / (float)(height + half);
                    Color c = Color.Lerp(C(1f, 0.82f, 0.42f), C(0.85f, 0.45f, 0.15f), t);
                    if (Mathf.Abs(dx) < 1.5f) c = C(0.15f, 0.12f, 0.12f);
                    cv.Set(x, y, c);
                }
                else if (r < half + frame)
                {
                    cv.Set(x, y, C(0.16f, 0.16f, 0.2f));
                }
            }
    }

    static void PaintTorch(Canvas cv, int x, int y)
    {
        // Brillo alrededor
        for (int dy = -40; dy <= 40; dy++)
            for (int dx = -40; dx <= 40; dx++)
            {
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 40f;
                if (d > 1f) continue;
                Color c = cv.Get(x + dx, y + 18 + dy);
                if (c.a <= 0f) continue;
                float glow = (1f - d) * (1f - d) * 0.6f;
                cv.Set(x + dx, y + 18 + dy, new Color(Mathf.Min(1f, c.r + glow), Mathf.Min(1f, c.g + glow * 0.6f), Mathf.Min(1f, c.b + glow * 0.2f), c.a));
            }
        // Soporte de hierro y palo
        for (int dy = 0; dy < 22; dy++)
            for (int dx = -3; dx <= 3; dx++)
                cv.Set(x + dx, y + dy, dy < 5 ? C(0.15f, 0.15f, 0.17f) : C(0.35f + dx * 0.03f, 0.22f, 0.12f));
        // Llama: capa naranja y capa amarilla
        for (int dy = 0; dy < 26; dy++)
            for (int dx = -9; dx <= 9; dx++)
            {
                float t = dy / 26f;
                float width = 8.5f * Mathf.Sin((1f - t) * Mathf.PI * 0.5f + 0.2f) * (1f - t * 0.6f);
                if (Mathf.Abs(dx) > width) continue;
                bool inner = Mathf.Abs(dx) < width * 0.5f && t < 0.6f;
                Color c = inner ? C(1f, 0.95f, 0.6f) : Color.Lerp(C(1f, 0.6f, 0.12f), C(0.95f, 0.25f, 0.05f), t);
                cv.Set(x + dx, y + 22 + dy, c);
            }
    }

    // ======================================================================
    // Murciélago (4 dibujos: alas arriba, a media altura, abajo, a media altura)
    // ======================================================================

    static Canvas PaintBat(int frame)
    {
        const int W = 200, H = 170;
        Canvas cv = new Canvas(W, H);
        float[] lift = { 0.95f, 0.3f, -0.55f, 0.3f };
        float e = lift[frame];
        Color membrane = C(0.24f, 0.18f, 0.21f), bone = C(0.46f, 0.36f, 0.34f);
        Vector2 body = new Vector2(100f, 62f);

        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 Rot(Vector2 v, float a) => new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a));
            Vector2 M(Vector2 v) => new Vector2(100f + side * (v.x - 100f), v.y);

            // Ala derecha y luego se refleja para la izquierda
            Vector2 shoulder = new Vector2(110f, 70f);
            Vector2 wrist = shoulder + Rot(new Vector2(34f, 6f), e);
            Vector2 f1 = wrist + Rot(new Vector2(50f, 12f), e + 0.1f);
            Vector2 f2 = wrist + Rot(new Vector2(46f, -8f), e - 0.4f);
            Vector2 f3 = wrist + Rot(new Vector2(32f, -14f), e - 0.9f);
            Vector2 hip = new Vector2(106f, 48f);

            List<Vector2> poly = new List<Vector2> { shoulder, wrist, f1 };
            AddScallop(poly, f1, f2, wrist);
            AddScallop(poly, f2, f3, wrist);
            AddScallop(poly, f3, hip, wrist);
            for (int i = 0; i < poly.Count; i++) poly[i] = M(poly[i]);

            FillPolygon(cv, poly, (x, y) =>
            {
                float n = Noise(x * 0.15f, y * 0.15f, 80);
                float light = 0.8f + 0.35f * n + (y - 50f) * 0.004f;
                return WithAlpha(Mul(membrane, light), 0.97f);
            });

            // Huesos de los dedos
            PaintLine(cv, M(shoulder), M(wrist), 3.6f, bone);
            PaintLine(cv, M(wrist), M(f1), 2.2f, bone);
            PaintLine(cv, M(wrist), M(f2), 1.8f, bone);
            PaintLine(cv, M(wrist), M(f3), 1.6f, bone);
            PaintDisc(cv, M(wrist + Rot(new Vector2(3f, 4f), e)), 2.5f, C(0.6f, 0.5f, 0.45f), C(0.3f, 0.24f, 0.22f));
        }

        // Cuerpo peludo
        for (int y = 30; y < 100; y++)
            for (int x = 70; x < 130; x++)
            {
                float dx = (x - body.x) / 14f, dy = (y - body.y) / 20f;
                float angle = Mathf.Atan2(dy, dx);
                float fuzz = 1f + (Noise(angle * 5f, 0f, 81) - 0.5f) * 0.18f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > fuzz) continue;
                float lit = Vector2.Dot(new Vector2(dx, dy), LightDir);
                Color c = Color.Lerp(C(0.20f, 0.13f, 0.11f), C(0.55f, 0.40f, 0.30f), Mathf.Clamp01(0.45f + 0.4f * lit));
                // Barriga más clara y pelo
                if (Mathf.Abs(dx) < 0.45f && dy < 0.2f) c = Color.Lerp(c, C(0.62f, 0.48f, 0.38f), 0.35f);
                c = Mul(c, 0.85f + 0.3f * Noise(x * 0.9f, y * 0.25f, 82));
                cv.Over(x, y, WithAlpha(c, Mathf.Clamp01((fuzz - d) * 8f)));
            }

        // Orejas
        for (int s = -1; s <= 1; s += 2)
        {
            List<Vector2> ear = new List<Vector2> { new Vector2(100 + s * 3, 88), new Vector2(100 + s * 16, 108), new Vector2(100 + s * 13, 84) };
            FillPolygon(cv, ear, (x, y) => C(0.30f, 0.20f, 0.18f));
            List<Vector2> inner = new List<Vector2> { new Vector2(100 + s * 7, 89), new Vector2(100 + s * 14, 102), new Vector2(100 + s * 12, 87) };
            FillPolygon(cv, inner, (x, y) => C(0.62f, 0.38f, 0.38f));
        }
        // Cabeza
        PaintDiscSoft(cv, new Vector2(100f, 82f), 12.5f, C(0.58f, 0.43f, 0.33f), C(0.20f, 0.13f, 0.11f));
        // Hocico
        PaintDiscSoft(cv, new Vector2(100f, 75f), 5.5f, C(0.62f, 0.45f, 0.38f), C(0.32f, 0.22f, 0.19f));
        cv.Set(98, 76, C(0.08f, 0.05f, 0.05f));
        cv.Set(102, 76, C(0.08f, 0.05f, 0.05f));
        // Colmillos
        for (int i = 0; i < 3; i++) { cv.Set(97, 70 - i, Color.white); cv.Set(103, 70 - i, Color.white); }
        // Ojos grandes y brillantes (que se vean bien de noche)
        for (int s = -1; s <= 1; s += 2)
        {
            PaintDiscSoft(cv, new Vector2(100f + s * 5.5f, 84f), 3.6f, C(1f, 0.88f, 0.3f), C(0.95f, 0.55f, 0.1f));
            PaintDiscSoft(cv, new Vector2(100f + s * 5.5f, 83.5f), 1.7f, C(0.05f, 0.03f, 0.03f), C(0.05f, 0.03f, 0.03f));
            cv.Set(100 + s * 5 - 1, 86, Color.white);
        }
        // Patitas
        for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 6; i++) cv.Set(100 + s * 5, 42 - i, C(0.25f, 0.18f, 0.16f));
        return cv;
    }

    // Borde de ala entre dos dedos: curva que se mete hacia la muñeca
    static void AddScallop(List<Vector2> poly, Vector2 from, Vector2 to, Vector2 wrist)
    {
        Vector2 control = Vector2.Lerp((from + to) * 0.5f, wrist, 0.38f);
        for (int i = 1; i <= 8; i++)
        {
            float t = i / 8f;
            poly.Add((1 - t) * (1 - t) * from + 2 * (1 - t) * t * control + t * t * to);
        }
    }

    static void FillPolygon(Canvas cv, List<Vector2> poly, Func<int, int, Color> color)
    {
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        foreach (Vector2 p in poly) { minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
        for (int y = Mathf.FloorToInt(minY); y <= Mathf.CeilToInt(maxY); y++)
            for (int x = Mathf.FloorToInt(minX); x <= Mathf.CeilToInt(maxX); x++)
            {
                // Varias muestras por píxel para que el borde quede suave
                int inside = 0;
                for (int s = 0; s < 4; s++)
                {
                    Vector2 p = new Vector2(x + 0.25f + (s % 2) * 0.5f, y + 0.25f + (s / 2) * 0.5f);
                    if (Inside(poly, p)) inside++;
                }
                if (inside == 0) continue;
                Color c = color(x, y);
                cv.Over(x, y, WithAlpha(c, c.a * inside / 4f));
            }
    }

    static bool Inside(List<Vector2> poly, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
        {
            if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                inside = !inside;
        }
        return inside;
    }

    static void PaintLine(Canvas cv, Vector2 a, Vector2 b, float width, Color col)
    {
        Segment s = new Segment { a = a, b = b, wa = width, wb = width * 0.6f };
        Vector2 d = b - a;
        float length = d.magnitude;
        if (length < 0.01f) return;
        Vector2 dir = d / length;
        int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) - width), x1 = Mathf.CeilToInt(Mathf.Max(a.x, b.x) + width);
        int y0 = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - width), y1 = Mathf.CeilToInt(Mathf.Max(a.y, b.y) + width);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float t = Mathf.Clamp01(Vector2.Dot(p - a, dir) / length);
                float r = Mathf.Lerp(s.wa, s.wb, t) * 0.5f;
                float dist = (p - (a + dir * length * t)).magnitude;
                if (dist > r + 0.6f) continue;
                cv.Over(x, y, WithAlpha(col, Mathf.Clamp01(r + 0.6f - dist)));
            }
    }

    static void PaintDiscSoft(Canvas cv, Vector2 center, float radius, Color light, Color dark)
    {
        int r = Mathf.CeilToInt(radius) + 1;
        for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
            {
                Vector2 p = new Vector2(Mathf.Floor(center.x) + x + 0.5f, Mathf.Floor(center.y) + y + 0.5f);
                Vector2 v = (p - center) / radius;
                float d = v.magnitude;
                if (d > 1.1f) continue;
                float lit = Mathf.Clamp01(0.5f + 0.55f * Vector2.Dot(v, LightDir));
                cv.Over(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), WithAlpha(Color.Lerp(dark, light, lit), Mathf.Clamp01((1.1f - d) * 6f)));
            }
    }

    // ======================================================================
    // Guardar
    // ======================================================================

    // Recorta lo transparente y guarda con el punto de apoyo en "anchor" (píxeles del lienzo)
    static void SaveCropped(Canvas cv, string path, float ppu, Vector2 anchor)
    {
        int minX = cv.W, minY = cv.H, maxX = -1, maxY = -1;
        for (int y = 0; y < cv.H; y++)
            for (int x = 0; x < cv.W; x++)
                if (cv.P[y * cv.W + x].a > 0.01f) { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
        if (maxX < 0) return;
        minX = Mathf.Max(0, minX - 2); minY = Mathf.Max(0, minY - 2);
        maxX = Mathf.Min(cv.W - 1, maxX + 2); maxY = Mathf.Min(cv.H - 1, maxY + 2);
        Canvas cropped = new Canvas(maxX - minX + 1, maxY - minY + 1);
        for (int y = 0; y < cropped.H; y++)
            for (int x = 0; x < cropped.W; x++)
                cropped.P[y * cropped.W + x] = cv.P[(y + minY) * cv.W + x + minX];
        Vector2 pivot = new Vector2((anchor.x - minX) / cropped.W, (anchor.y - minY) / cropped.H);
        SaveSprite(cropped, path, ppu, pivot);
    }

    static void SaveSprite(Canvas cv, string path, float ppu, Vector2 pivot)
    {
        Texture2D texture = new Texture2D(cv.W, cv.H, TextureFormat.RGBA32, false);
        // Los píxeles transparentes toman el color de al lado (así el borde no sale con halo oscuro)
        Color[] colors = new Color[cv.P.Length];
        for (int i = 0; i < colors.Length; i++)
        {
            Color c = cv.P[i];
            colors[i] = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), Mathf.Clamp01(c.a));
        }
        texture.SetPixels(colors);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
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
