using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Genera el nivel sin fin de la aldea. Va construyendo tramos al azar por delante de Noah
// (suelo, huecos, plataformas, escalones, malos, pinchos, monedas y baúles)
// y borra lo que se queda atrás. Cuantos más metros, más difícil.
// Una casilla del mapa mide 1 unidad; la superficie del suelo normal está a la altura 0.
public class LevelGenerator : MonoBehaviour
{
    [Header("Mapas de baldosas")]
    [SerializeField] private Tilemap ground;
    [SerializeField] private Tilemap platforms;

    [Header("Baldosas del suelo (bordes con hierba y relleno)")]
    [SerializeField] private TileBase topLeft;
    [SerializeField] private TileBase top;
    [SerializeField] private TileBase topRight;
    [SerializeField] private TileBase left;
    [SerializeField] private TileBase middle;
    [SerializeField] private TileBase right;

    [Header("Baldosas de las plataformas")]
    [SerializeField] private TileBase platformLeft;
    [SerializeField] private TileBase platformMiddle;
    [SerializeField] private TileBase platformRight;

    [Header("Cosas que se colocan")]
    [SerializeField] private GameObject walkerPrefab;
    [SerializeField] private GameObject ghostPrefab;
    [SerializeField] private GameObject skeletonPrefab;
    [SerializeField] private GameObject coinPrefab;
    [SerializeField] private GameObject spikePrefab;
    [SerializeField] private GameObject chestPrefab;
    // Armas que pueden salir de los baúles
    [SerializeField] private WeaponData[] chestWeapons;
    // Dibujos del escudo y de la armadura que se pueden encontrar en el suelo
    [SerializeField] private Sprite shieldSprite;
    [SerializeField] private Sprite armorSprite;

    [Header("Distancias")]
    // Primera casilla que construye el generador (antes está la zona de salida, hecha a mano)
    [SerializeField] private int startX = 20;
    // Construye hasta esta distancia por delante de Noah
    [SerializeField] private float buildAhead = 45f;
    // Borra lo que está más atrás de esta distancia (tiene que ser más que lo que puede retroceder Noah
    // más media pantalla, para que no se vea el vacío)
    [SerializeField] private float removeBehind = 45f;
    // Metros para llegar a la dificultad máxima
    [SerializeField] private float metersToMaxDifficulty = 1500f;
    // Dificultad con la que empieza el nivel (0 = fácil, 1 = la máxima)
    [Range(0f, 1f)] [SerializeField] private float minDifficulty = 0f;
    // Añade los tramos más difíciles (nivel 2)
    [SerializeField] private bool hardPieces = false;
    // Cada cuántos metros sale un baúl (más o menos)
    [SerializeField] private float metersBetweenChests = 120f;
    // Cada cuántos metros sale un baúl con un arma (las armas se gastan)
    [SerializeField] private float metersBetweenWeapons = 70f;
    // Cada cuántos metros sale una armadura (es un premio poco común)
    [SerializeField] private float metersBetweenArmors = 250f;

    [Header("Nivel siguiente")]
    // Escena a la que se pasa al entrar en la casa de la meta, que sale a esos metros (vacío = este nivel no tiene fin)
    [SerializeField] private string nextScene = "Cemetery";
    [SerializeField] private float metersToNextLevel = 500f;
    // Dibujo de la meta (en Resources) y mensaje al entrar en ella
    [SerializeField] private string finishSprite = "Meta/CasaReal";
    [SerializeField] private string finishMessage = "¡META!";
    // Mensaje y voz (Resources/Voz) al empezar el nivel (vacío = nada)
    [SerializeField] private string startMessage = "";
    [SerializeField] private string startVoice = "";

    [Header("Decoración de la aldea (detrás de Noah, sin choques)")]
    [SerializeField] private GameObject[] decorProps;
    // Probabilidad de poner un adorno en cada casilla de suelo
    [Range(0f, 1f)] [SerializeField] private float decorChance = 0.22f;
    // Hierba delante de Noah (por encima de él, para dar profundidad)
    [SerializeField] private GameObject[] frontGrass;
    [Range(0f, 1f)] [SerializeField] private float frontGrassChance = 0.15f;

    [Header("Aspecto realista")]
    // Lo oscura que se ve la tierra en lo más hondo (0 = nada)
    [Range(0f, 1f)] [SerializeField] private float soilShade = 0.6f;
    // Lo oscuras que son las sombras de los adornos en el suelo (0 = sin sombras)
    [Range(0f, 1f)] [SerializeField] private float decorShadow = 0.5f;

    const int Bottom = -10;

    HeroPlayer player;
    Transform spawned;
    int nextX;
    int removedUpTo;
    float nextChestX;
    float nextWeaponX;
    float nextArmorX;
    float playerStartX;
    // Última casilla con adorno (para no poner dos pegados)
    int lastDecorX = -100;
    bool finishBuilt;
    Transform shade;

    void Start()
    {
        player = FindAnyObjectByType<HeroPlayer>();
        playerStartX = player.transform.position.x;
        spawned = new GameObject("Generado").transform;
        CreateSoilShade();
        nextX = startX;
        removedUpTo = startX - 40;
        nextChestX = startX + 40f;
        nextWeaponX = startX + 60f;
        nextArmorX = startX + metersBetweenArmors;

        Invoke(nameof(ShowStartMessage), 0.3f);

        // Las armas solo salen de baúles: las puestas a mano en la escena se cambian por un baúl con esa arma
        foreach (WeaponPickup loose in FindObjectsByType<WeaponPickup>())
        {
            if (loose.Weapon == null) continue;
            PlaceChest(loose.transform.position.x, TreasureChest.Content.Weapon, loose.Weapon);
            Destroy(loose.gameObject);
        }
    }

    void Update()
    {
        if (player == null) return;

        // Construye por delante hasta tener suficiente nivel
        while (nextX < player.transform.position.x + buildAhead) BuildPiece();

        // Se cuenta desde lo más lejos que ha llegado (Noah puede retroceder un poco)
        RemoveBehind(playerStartX + player.Meters - removeBehind);
    }

    // La sombra de la tierra sigue a la cámara de lado a lado
    void LateUpdate()
    {
        if (shade != null && Camera.main != null)
        {
            shade.position = new Vector3(Camera.main.transform.position.x, shade.position.y, 0f);
        }
    }

    // Franja que oscurece la tierra hacia abajo (como si le diera menos luz), por delante del suelo
    private void CreateSoilShade()
    {
        if (soilShade <= 0f) return;
        GameObject go = new GameObject("Sombra de la tierra");
        shade = go.transform;
        shade.position = new Vector3(0f, -0.6f, 0f);
        shade.localScale = new Vector3(80f, -0.6f - Bottom, 1f);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = SoftSprites.Gradient;
        renderer.color = new Color(1f, 1f, 1f, soilShade);
        // El suelo pasa al orden 1 y la sombra va justo por delante (2), por detrás de todo lo que está encima
        TilemapRenderer groundRenderer = ground.GetComponent<TilemapRenderer>();
        groundRenderer.sortingOrder = 1;
        renderer.sortingLayerID = groundRenderer.sortingLayerID;
        renderer.sortingOrder = 2;
    }

    // minDifficulty al empezar, 1 a la dificultad máxima
    private float Difficulty => Mathf.Lerp(minDifficulty, 1f, (nextX - playerStartX) / metersToMaxDifficulty);

    // ---------- Cambio de nivel ----------

    private void ShowStartMessage()
    {
        ScoreManager hud = FindAnyObjectByType<ScoreManager>();
        if (hud != null && startMessage != "") hud.ShowMessage(startMessage, 2.5f);
        if (startVoice != "") Narrator.Say(startVoice);
    }

    // Suelo llano con la casa de la meta
    private void Finish()
    {
        finishBuilt = true;
        int x = nextX;
        Ground(24, 0);
        FinishHouse.Spawn(x + 12f, spawned, finishSprite, OnFinish);
    }

    // El héroe ha entrado en la casa: avisa y, un momento después, carga el nivel siguiente (los puntos se conservan)
    private void OnFinish()
    {
        ScoreManager hud = FindAnyObjectByType<ScoreManager>();
        if (hud != null) hud.ShowMessage(finishMessage, 2.5f);
        Narrator.Say("meta");
        // Por si es el último nivel: los puntos cuentan para el récord
        RunnerGameOver.SaveBest(GameSession.Score);
        Invoke(nameof(LoadNextLevel), 2.5f);
    }

    private void LoadNextLevel()
    {
        // Si la escena no existe o no está en la lista de escenas (Build Profiles), vuelve al menú
        // para que el héroe no se quede atascado dentro de la casa
        if (Application.CanStreamedLevelBeLoaded(nextScene))
        {
            SceneManager.LoadScene(nextScene);
            return;
        }
        Debug.LogWarning("LevelGenerator: la escena " + nextScene + " no está en la lista de escenas (Build Profiles)");
        SceneManager.LoadScene("Menu");
    }

    // ---------- Tramos ----------

    private void BuildPiece()
    {
        // Al llegar a los metros de la meta se pone la casa, y después ya solo hay suelo llano
        if (finishBuilt)
        {
            Ground(10, 0);
            return;
        }
        if (nextScene != "" && nextX >= playerStartX + metersToNextLevel)
        {
            Finish();
            return;
        }

        float d = Difficulty;
        int choice = Random.Range(0, hardPieces ? 10 : 8);

        switch (choice)
        {
            case 0: Flat(); break;
            case 1: Pit(); break;
            case 2: PlatformsOverPit(); break;
            case 3: Step(); break;
            case 4: Spikes(); break;
            case 5: Skeleton(); break;
            case 6: Ghost(); break;
            case 7: HighPlatforms(); break;
            case 8: Ambush(); break;
            case 9: PitAndSpikes(); break;
        }

        // Un baúl de vez en cuando, en un trozo de suelo llano
        if (nextX >= nextChestX)
        {
            nextChestX = nextX + metersBetweenChests * Random.Range(0.8f, 1.2f);
            Chest();
        }

        // Un baúl con un arma de vez en cuando
        if (nextX >= nextWeaponX)
        {
            nextWeaponX = nextX + metersBetweenWeapons * Random.Range(0.8f, 1.2f);
            WeaponChest();
        }

        // Una armadura de vez en cuando, un poco alta (hay que saltar para cogerla)
        if (nextX >= nextArmorX && armorSprite != null)
        {
            nextArmorX = nextX + metersBetweenArmors * Random.Range(0.8f, 1.2f);
            int x = nextX;
            Ground(6, 0);
            ArmorPickup.Spawn(armorSprite, new Vector3(x + 3f, 2.5f, 0f)).transform.SetParent(spawned);
        }

        // Al principio, tramos más tranquilos entre medias
        if (Random.value > d) Ground(Random.Range(3, 6), 0);
    }

    // Suelo llano con esqueletos que andan y monedas
    private void Flat()
    {
        int length = Random.Range(8, 14);
        int x = nextX;
        Ground(length, 0);
        int walkers = Random.value < 0.4f + Difficulty * 0.5f ? (Difficulty > 0.5f ? 2 : 1) : 0;
        for (int i = 0; i < walkers; i++) Spawn(walkerPrefab, x + 5 + i * 3, 0f);
        CoinRow(x + 2, 1, Random.Range(2, 4));

        // De vez en cuando, un escudo en el suelo
        if (Random.value < 0.12f && shieldSprite != null) ShieldPickup.Spawn(shieldSprite, new Vector3(x + length - 2, 1f, 0f)).transform.SetParent(spawned);
    }

    // Un hueco que hay que saltar, con monedas en arco por encima
    private void Pit()
    {
        Ground(3, 0);
        int gap = Random.Range(2, 4) + Mathf.RoundToInt(Difficulty * 2f);
        CoinArc(nextX, nextX + gap, 0);
        nextX += gap;
        Ground(4, 0);
    }

    // Un hueco largo con plataformas pequeñas para cruzarlo
    private void PlatformsOverPit()
    {
        Ground(3, 0);
        int count = Random.Range(2, 4);
        int x = nextX + 2;
        int height = 1;
        for (int i = 0; i < count; i++)
        {
            Platform(x, height, 2);
            CoinRow(x, height + 1, 2);
            x += 4;
            height = Mathf.Clamp(height + Random.Range(-1, 2), 1, 3);
        }
        // Un fantasma de vez en cuando
        if (Random.value < Difficulty) Spawn(ghostPrefab, nextX + 6, 5f);
        nextX = x + 1;
        Ground(4, 0);
    }

    // Un escalón alto que hay que subir de un salto, a veces con un malo encima
    private void Step()
    {
        Ground(4, 0);
        int height = Random.Range(1, 3);
        int x = nextX;
        int width = Random.Range(4, 7);
        Ground(width, height);
        if (Random.value < 0.3f + Difficulty * 0.4f) Spawn(height == 2 ? skeletonPrefab : walkerPrefab, x + width / 2f, height);
        else CoinRow(x + 1, height + 1, width - 2);
        Ground(3, 0);
    }

    // Pinchos en el suelo: hay que saltarlos (el escudo no sirve)
    private void Spikes()
    {
        int x = nextX;
        int length = 10;
        Ground(length, 0);
        Spawn(spikePrefab, x + 4, 0f);
        if (Difficulty > 0.4f) Spawn(spikePrefab, x + 7, 0f);
        CoinArc(x + 3, x + 6, 0);
    }

    // Un esqueleto que tira huesos (mejor con el escudo o derribarlo desde lejos)
    private void Skeleton()
    {
        int x = nextX;
        Ground(14, 0);
        Spawn(skeletonPrefab, x + 10, 0f);
        if (Difficulty > 0.6f) Spawn(walkerPrefab, x + 5, 0f);
    }

    // Un fantasma que vuela hacia Noah
    private void Ghost()
    {
        int x = nextX;
        Ground(12, 0);
        Spawn(ghostPrefab, x + 10, Random.Range(3f, 6f));
        CoinRow(x + 2, 1, 3);
    }

    // Plataformas altas con monedas (premio para quien se arriesga a subir)
    private void HighPlatforms()
    {
        int x = nextX;
        Ground(16, 0);
        Platform(x + 3, 3, 3);
        Platform(x + 8, 5, 4);
        CoinRow(x + 3, 4, 3);
        CoinRow(x + 8, 6, 4);
        if (Random.value < 0.3f + Difficulty * 0.5f) Spawn(walkerPrefab, x + 12, 0f);
    }

    // Emboscada (nivel 2): un esqueleto que anda, otro que tira huesos y un fantasma
    private void Ambush()
    {
        int x = nextX;
        Ground(18, 0);
        Spawn(walkerPrefab, x + 6, 0f);
        Spawn(skeletonPrefab, x + 12, 0f);
        Spawn(ghostPrefab, x + 15, 4f);
    }

    // Un hueco y, al caer al otro lado, unos pinchos (nivel 2)
    private void PitAndSpikes()
    {
        Ground(4, 0);
        int gap = Random.Range(2, 4);
        CoinArc(nextX, nextX + gap, 0);
        nextX += gap;
        int x = nextX;
        Ground(12, 0);
        Spawn(spikePrefab, x + 7, 0f);
    }

    private void Chest()
    {
        int x = nextX;
        Ground(6, 0);

        // Corazón si le faltan (a veces), escudo si no lo lleva (a veces) y si no, un arma
        float roll = Random.value;
        if (player.Hearts < player.MaxHearts && roll < 0.35f) PlaceChest(x + 3, TreasureChest.Content.Heart, null);
        else if (!player.HasShield && roll < 0.7f) PlaceChest(x + 3, TreasureChest.Content.Shield, null);
        else PlaceChest(x + 3, TreasureChest.Content.Weapon, RandomWeapon());
    }

    // Un baúl que siempre lleva un arma
    private void WeaponChest()
    {
        int x = nextX;
        Ground(6, 0);
        PlaceChest(x + 3, TreasureChest.Content.Weapon, RandomWeapon());
    }

    private WeaponData RandomWeapon() => chestWeapons[Random.Range(0, chestWeapons.Length)];

    // Pone un baúl sobre el suelo normal, con esto dentro
    private void PlaceChest(float x, TreasureChest.Content content, WeaponData weapon)
    {
        Spawn(chestPrefab, x, 0f).GetComponent<TreasureChest>().Setup(content, weapon);
    }

    // ---------- Piezas básicas ----------

    // Pone suelo desde nextX con la superficie a esta altura, y avanza nextX
    private void Ground(int length, int height)
    {
        for (int i = 0; i < length; i++)
        {
            int x = nextX + i;
            for (int y = Bottom; y < height; y++) ground.SetTile(new Vector3Int(x, y, 0), middle);
        }
        // Pone los bordes con hierba (también en la columna de antes, por si cambia la altura)
        for (int x = nextX - 1; x <= nextX + length; x++) RefreshColumn(x, height + 3);
        Decorate(nextX, length, height);
        nextX += length;
    }

    // Adornos de la aldea sobre el suelo (árboles, vallas, farolas...) y algo de hierba delante
    private void Decorate(int x0, int length, int height)
    {
        // Sin adornos en los bordes del trozo (se verían flotando sobre el hueco)
        for (int x = x0 + 1; x < x0 + length - 1; x++)
        {
            if (decorProps != null && decorProps.Length > 0 && x - lastDecorX >= 3 && Random.value < decorChance)
            {
                lastDecorX = x;
                GameObject prop = Spawn(decorProps[Random.Range(0, decorProps.Length)], x + 0.5f, height);
                AddDecorShadow(prop, height);
            }
            if (frontGrass != null && frontGrass.Length > 0 && Random.value < frontGrassChance)
            {
                Spawn(frontGrass[Random.Range(0, frontGrass.Length)], x + Random.Range(0f, 1f), height);
            }
        }
    }

    // Sombra suave en el suelo, al pie de un adorno (árbol, valla, farola...)
    private void AddDecorShadow(GameObject prop, float height)
    {
        if (decorShadow <= 0f) return;
        Renderer propRenderer = prop.GetComponentInChildren<Renderer>();
        if (propRenderer == null) return;
        float width = Mathf.Min(propRenderer.bounds.size.x, 4f) * 0.9f;

        GameObject go = new GameObject("Sombra");
        go.transform.SetParent(prop.transform, true);
        go.transform.position = new Vector3(propRenderer.bounds.center.x, height + 0.04f, 0f);
        go.transform.localScale = new Vector3(width, width * 0.22f, 1f);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = SoftSprites.Shadow;
        renderer.color = new Color(1f, 1f, 1f, decorShadow);
        renderer.sortingOrder = 3;
    }

    // Elige la baldosa de cada casilla según si tiene suelo encima o a los lados
    private void RefreshColumn(int x, int maxY)
    {
        for (int y = Bottom; y < maxY; y++)
        {
            Vector3Int cell = new Vector3Int(x, y, 0);
            if (ground.GetTile(cell) == null) continue;

            bool up = ground.GetTile(cell + Vector3Int.up) != null;
            bool l = ground.GetTile(cell + Vector3Int.left) != null;
            bool r = ground.GetTile(cell + Vector3Int.right) != null;
            TileBase tile = !up ? (!l ? topLeft : !r ? topRight : top) : (!l ? left : !r ? right : middle);
            ground.SetTile(cell, tile);
        }
    }

    // Plataforma que se atraviesa saltando desde abajo (superficie a esta altura)
    private void Platform(int x, int height, int width)
    {
        for (int i = 0; i < width; i++)
        {
            TileBase tile = i == 0 ? platformLeft : i == width - 1 ? platformRight : platformMiddle;
            platforms.SetTile(new Vector3Int(x + i, height - 1, 0), tile);
        }
    }

    private void CoinRow(float x, float y, int count)
    {
        for (int i = 0; i < count; i++) Spawn(coinPrefab, x + i + 0.5f, y);
    }

    private void CoinArc(float x0, float x1, float baseY)
    {
        for (int i = 0; i <= 2; i++)
        {
            float t = i / 2f;
            Spawn(coinPrefab, Mathf.Lerp(x0, x1, t), baseY + 2f + Mathf.Sin(t * Mathf.PI) * 1.2f);
        }
    }

    private GameObject Spawn(GameObject prefab, float x, float y)
    {
        return Instantiate(prefab, new Vector3(x, y, 0f), Quaternion.identity, spawned);
    }

    // ---------- Borrar lo de atrás ----------

    private void RemoveBehind(float limitX)
    {
        int limit = Mathf.FloorToInt(limitX);
        for (; removedUpTo < limit; removedUpTo++)
        {
            for (int y = Bottom; y < 12; y++)
            {
                ground.SetTile(new Vector3Int(removedUpTo, y, 0), null);
                platforms.SetTile(new Vector3Int(removedUpTo, y, 0), null);
            }
        }

        // Objetos que se han quedado atrás
        for (int i = spawned.childCount - 1; i >= 0; i--)
        {
            Transform child = spawned.GetChild(i);
            if (child.position.x < limitX) Destroy(child.gameObject);
        }
    }
}
