using UnityEngine;

public class QuickMapBuilder : MonoBehaviour
{
    [Header("--- TEXTURAS GENERALES (AUTO-NORMAL MAPS) ---")]
    public Texture2D texPiedraCamino;
    public Texture2D texPastoTierra;
    public Texture2D texMuroMazmorra;
    public Texture2D texMadera;
    public Texture2D texBaldosasLozas;
    public Texture2D texMarmol;

    [Header("--- PREFABS ARQUITECTURA Y PROPS ---")]
    public GameObject prefabPilar;
    public GameObject prefabPuerta;
    public GameObject prefabPedestal;
    public GameObject prefabMonolito;
    public GameObject prefabAltar;
    public GameObject prefabFogata;
    public GameObject prefabLibrero;

    [Header("--- ILUMINACIÓN Y AMBIENTACIÓN ---")]
    public GameObject prefabAntorcha;
    public GameObject prefabVela;
    public GameObject prefabCandelabro;

    [Header("--- PROPS DE ENTORNO Y CLUTTER ---")]
    public GameObject prefabBarril;
    public GameObject prefabCaja;
    public GameObject prefabArbol;
    public GameObject prefabPasto;
    public GameObject prefabRoca;

    private const float WALL_H = 4.5f;
    private const float WALL_T = 0.5f;

    [ContextMenu("Generar Nivel Completo")]
    public void BuildLevel()
    {
        Random.InitState(730);

        GameObject existing = GameObject.Find("_GRAYBOX_MAPA");
        if (existing != null) DestroyImmediate(existing);

        GameObject root = new GameObject("_GRAYBOX_MAPA");

        // MATERIALES CON NORMAL MAPS PROCEDURALES
        Material matFloorExt = CreateBumpMat("Mat_Ext_Pasto", new Color(0.35f, 0.38f, 0.28f), texPastoTierra, new Vector2(4, 4), 0.35f);
        Material matWallExt = CreateBumpMat("Mat_Ext_Riscos", new Color(0.28f, 0.28f, 0.25f), texMuroMazmorra, new Vector2(3, 3), 0.5f);

        Material matFloorStone = CreateBumpMat("Mat_Dungeon_Floor", new Color(0.42f, 0.40f, 0.38f), texBaldosasLozas != null ? texBaldosasLozas : texPiedraCamino, new Vector2(4, 4), 0.45f);
        Material matWallDungeon = CreateBumpMat("Mat_Dungeon_Wall", new Color(0.25f, 0.24f, 0.26f), texMuroMazmorra, new Vector2(2, 2), 0.5f);
        Material matWood = CreateBumpMat("Mat_Dungeon_Wood", new Color(0.45f, 0.30f, 0.18f), texMadera, new Vector2(2, 2), 0.35f);

        Material matFloorMarble = CreateBumpMat("Mat_Boss_Marble", new Color(0.55f, 0.55f, 0.58f), texMarmol != null ? texMarmol : texPiedraCamino, new Vector2(6, 6), 0.3f);
        Material matRiscosBoss = CreateBumpMat("Mat_Boss_Riscos", new Color(0.18f, 0.16f, 0.17f), texMuroMazmorra, new Vector2(2, 2), 0.55f);

        Material matFireGlow = CreateEmissiveMat("Mat_Fire", new Color(1.0f, 0.45f, 0.05f), 3.2f);
        Material matTorchFlame = CreateEmissiveMat("Mat_TorchFlame", new Color(1.0f, 0.55f, 0.1f), 3.5f);
        Material matCandleWax = CreateSimpleMat("Mat_CandleWax", new Color(0.85f, 0.82f, 0.72f));
        Material matDoorMat = CreateBumpMat("Mat_Door_Metal", new Color(0.40f, 0.38f, 0.42f), texMuroMazmorra, new Vector2(1, 2), 0.4f);
        Material matFoliage = CreateSimpleMat("Mat_Foliage", new Color(0.20f, 0.48f, 0.24f));

        // =========================================================================
        // 01. ENTRADA EXTERIOR (Sur: X: 0, Z: -28 a 0)
        // =========================================================================
        Transform r1 = BuildCustomRoom(root.transform, "01_Entrada_Exterior", new Vector3(0, 0, -14), 16, 28, matFloorExt, matWallExt, false, true, false, false);

        SpawnAutoProp(r1, prefabArbol, "Arbol_Ext_1", new Vector3(-6.5f, 0, -22), 7.5f, matFoliage, true);
        SpawnAutoProp(r1, prefabArbol, "Arbol_Ext_2", new Vector3(6.5f, 0, -22), 7.5f, matFoliage, true);
        SpawnAutoProp(r1, prefabArbol, "Arbol_Ext_3", new Vector3(-6.5f, 0, -8), 6.5f, matFoliage, true);
        SpawnAutoProp(r1, prefabArbol, "Arbol_Ext_4", new Vector3(6.5f, 0, -8), 6.5f, matFoliage, true);

        SpawnAutoProp(r1, prefabPedestal, "Pedestal_Carolynn", new Vector3(-3.0f, 0, -16), 1.0f, matWallDungeon, true);
        SpawnAutoProp(r1, prefabPedestal, "Pedestal_Maki", new Vector3(3.0f, 0, -16), 1.0f, matWallDungeon, true);

        SpawnDoorVisual(r1, "Puerta_Entrada_Mazmorra", new Vector3(0, 0, 0), new Vector3(5f, 4.2f, 0.6f), matDoorMat);
        SpawnRandomClutter(r1, new Vector3(0, 0, -12), 6f, 10f, 3, 2);

        // =========================================================================
        // 02. GRAN VESTÍBULO CENTRAL (HUB NO LINEAL) (X: 0, Z: 0 a 24)
        // =========================================================================
        Transform r2 = BuildCustomRoom(root.transform, "02_Gran_Vestibulo_Hub", new Vector3(0, 0, 12), 20, 24, matFloorStone, matWallDungeon, true, true, true, true);

        Vector3[] pilaresHub = { new Vector3(-5, 0, 7), new Vector3(5, 0, 7), new Vector3(-5, 0, 17), new Vector3(5, 0, 17) };
        for (int i = 0; i < pilaresHub.Length; i++)
        {
            SpawnAutoProp(r2, prefabPilar, $"Pilar_Hub_{i + 1}", pilaresHub[i], 5.0f, matWallDungeon, true);
            SpawnCandleCluster(r2, pilaresHub[i] + new Vector3(1.2f, 0.05f, 0), matCandleWax, matFireGlow);
        }

        SpawnChandelier(r2, new Vector3(0, 3.2f, 12), 3.5f, matDoorMat, matCandleWax, matFireGlow);
        SpawnTorch(r2, new Vector3(-9.5f, 2.2f, 12), Quaternion.Euler(0, 90, 0), matWood, matTorchFlame);
        SpawnTorch(r2, new Vector3(9.5f, 2.2f, 12), Quaternion.Euler(0, -90, 0), matWood, matTorchFlame);
        SpawnRandomClutter(r2, new Vector3(0, 0, 12), 7f, 9f, 4, 3);

        // =========================================================================
        // 03. ALA OESTE: CÁMARA DE COMBATE (X: -36 a -10, Z: 12)
        // =========================================================================
        BuildCorridorDirect(root.transform, "Pasillo_Ala_Oeste", new Vector3(-16, 0, 12), 12, 5, matFloorStone, matWallDungeon, true);
        Transform r3 = BuildCustomRoom(root.transform, "03_Arena_Combate", new Vector3(-36, 0, 12), 26, 26, matFloorStone, matWallDungeon, false, false, false, true);

        Vector3[] colCombate = { new Vector3(-42, 0, 6), new Vector3(-30, 0, 6), new Vector3(-42, 0, 18), new Vector3(-30, 0, 18) };
        for (int i = 0; i < colCombate.Length; i++)
        {
            SpawnAutoProp(r3, prefabPilar, $"Pilar_Combate_{i + 1}", colCombate[i], 5.0f, matWallDungeon, true);
        }

        SpawnChandelier(r3, new Vector3(-36, 3.2f, 12), 3.2f, matDoorMat, matCandleWax, matFireGlow);
        SpawnRandomClutter(r3, new Vector3(-36, 0, 12), 10f, 10f, 6, 6);

        // =========================================================================
        // 04. ALA ESTE: ARCHIVO / BIBLIOTECA (X: 10 a 36, Z: 12)
        // =========================================================================
        BuildCorridorDirect(root.transform, "Pasillo_Ala_Este", new Vector3(16, 0, 12), 12, 5, matFloorStone, matWallDungeon, true);
        Transform r4 = BuildCustomRoom(root.transform, "04_Archivo_Biblioteca", new Vector3(36, 0, 12), 26, 26, matFloorStone, matWallDungeon, false, false, true, false);

        SpawnBookshelf(r4, new Vector3(48f, 0, 12), new Vector3(1.8f, 3.8f, 20f), matWood);
        SpawnBookshelf(r4, new Vector3(36f, 0, 24), new Vector3(20f, 3.8f, 1.8f), matWood);
        SpawnBookshelf(r4, new Vector3(36f, 0, 0), new Vector3(20f, 3.8f, 1.8f), matWood);

        SpawnChandelier(r4, new Vector3(36, 3.2f, 12), 3.0f, matWood, matCandleWax, matFireGlow);
        SpawnRandomClutter(r4, new Vector3(36, 0, 12), 9f, 9f, 5, 5);

        // =========================================================================
        // 05. ALA NORTE: CÁMARA DEL JEFE EL NUL (Z: 24 a 68)
        // =========================================================================
        BuildCorridorDirect(root.transform, "Pasillo_Hacia_Boss", new Vector3(0, 0, 30), 6, 12, matFloorStone, matWallDungeon, false);
        SpawnDoorVisual(r2, "Puerta_Camara_Boss", new Vector3(0, 0, 24), new Vector3(5.5f, 4.2f, 0.6f), matDoorMat);

        Transform r5 = BuildCustomRoom(root.transform, "05_Camara_ElNul_Boss", new Vector3(0, 0, 52), 32, 32, matFloorMarble, matRiscosBoss, true, true, false, false);
        Vector3 centerBoss = new Vector3(0, 0, 52);

        GameObject magmaBoss = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        magmaBoss.name = "Foso_Magma_ElNul";
        magmaBoss.transform.parent = r5;
        magmaBoss.transform.position = centerBoss + new Vector3(0, 0.05f, 0);
        magmaBoss.transform.localScale = new Vector3(10, 0.1f, 10);
        magmaBoss.GetComponent<MeshRenderer>().sharedMaterial = matRiscosBoss;

        Vector3[] colBoss = { centerBoss + new Vector3(-10, 0, -10), centerBoss + new Vector3(10, 0, -10), centerBoss + new Vector3(-10, 0, 10), centerBoss + new Vector3(10, 0, 10) };
        for (int i = 0; i < colBoss.Length; i++)
        {
            SpawnAutoProp(r5, prefabPilar, $"Pilar_Boss_{i + 1}", colBoss[i], 6.0f, matRiscosBoss, true);
            SpawnCandleCluster(r5, colBoss[i] + new Vector3(1.4f, 0.05f, 0), matCandleWax, matFireGlow);
        }

        GameObject lightBoss = new GameObject("Luz_Boss_Roja");
        lightBoss.transform.parent = r5;
        lightBoss.transform.position = centerBoss + new Vector3(0, 5f, 0);
        Light lBoss = lightBoss.AddComponent<Light>();
        lBoss.type = LightType.Point;
        lBoss.range = 35f;
        lBoss.color = new Color(1.0f, 0.35f, 0.15f);
        lBoss.intensity = 3.5f;

        SpawnDoorVisual(r5, "Puerta_Progreso_Santuario", new Vector3(0, 0, 68), new Vector3(6f, 4.5f, 0.6f), matDoorMat);

        // =========================================================================
        // 06. EL GRAN SANTUARIO (Z: 68 a 156)
        // =========================================================================
        BuildCorridorDirect(root.transform, "Pasillo_Hacia_Santuario", new Vector3(0, 0, 74), 6, 12, matFloorExt, matWallExt, false);
        Transform r6 = BuildCustomRoom(root.transform, "06_Gran_Santuario", new Vector3(0, 0, 118), 36, 76, matFloorExt, matWallExt, true, true, false, false);

        Vector3 posCamp = new Vector3(0, 0, 100);
        SpawnAutoProp(r6, prefabFogata, "Fogata_Central", posCamp, 1.3f, matFireGlow, true);

        GameObject lightFogata = new GameObject("Luz_Fogata");
        lightFogata.transform.parent = r6;
        lightFogata.transform.position = posCamp + new Vector3(0, 1.4f, 0);
        Light lFog = lightFogata.AddComponent<Light>();
        lFog.type = LightType.Point;
        lFog.range = 18f;
        lFog.color = new Color(1.0f, 0.58f, 0.2f);
        lFog.intensity = 3.5f;

        // 24 Monolitos en hilera doble ceremonial
        for (int i = 0; i < 24; i++)
        {
            float side = (i % 2 == 0) ? -1f : 1f;
            int row = i / 2;
            float zPos = 86f + (row * 5.5f);
            float xPos = side * 8.0f;

            Vector3 posM = new Vector3(xPos, 0, zPos);
            Quaternion rotM = Quaternion.Euler(0, side > 0 ? -90 : 90, 0);

            SpawnMonolithProp(r6, prefabMonolito, $"Monolito_{i + 1:D2}", posM, rotM, 3.2f, matWallDungeon);
            SpawnGrass(r6, posM + new Vector3(side * 0.8f, 0, 0), matFoliage);
            SpawnCandleCluster(r6, posM + new Vector3(side * 1.1f, 0.05f, 0), matCandleWax, matFireGlow);
        }

        Vector3 posAltar = new Vector3(0, 0, 150);
        SpawnAutoProp(r6, prefabAltar, "Altar_Final", posAltar, 1.5f, matFloorExt, true);
        SpawnDoorVisual(r6, "Puerta_Boveda_Carta", new Vector3(0, 0, 156), new Vector3(5f, 4.0f, 0.6f), matWood);

        // =========================================================================
        // 07. BÓVEDA SECRETA DE LA CARTA (Z: 156 a 176)
        // =========================================================================
        Transform r7 = BuildCustomRoom(root.transform, "07_Boveda_Carta_Final", new Vector3(0, 0, 166), 16, 20, matWood, matWallDungeon, true, false, false, false);

        SpawnBox(r7, "Mesa_Carta", new Vector3(0, 0.5f, 170), new Vector3(2.0f, 1.0f, 2.8f), matWood, true);
        SpawnCandleCluster(r7, new Vector3(-0.6f, 1.05f, 170), matCandleWax, matFireGlow);
        SpawnCandleCluster(r7, new Vector3(0.6f, 1.05f, 170), matCandleWax, matFireGlow);

        GameObject lightCarta = new GameObject("Luz_Carta");
        lightCarta.transform.parent = r7;
        lightCarta.transform.position = new Vector3(0, 3.2f, 170);
        Light spotCarta = lightCarta.AddComponent<Light>();
        spotCarta.type = LightType.Point;
        spotCarta.range = 12f;
        spotCarta.color = new Color(1.0f, 0.88f, 0.65f);
        spotCarta.intensity = 2.8f;

        Debug.Log("¡ESTRUCTURA MODULAR GENERADA LIMPIA Y SIN ERRORES!");
    }

    // =========================================================================
    // CONSTRUCCIÓN MODULAR SIN DEPENDENCIAS
    // =========================================================================
    private Transform BuildCustomRoom(Transform parent, string roomName, Vector3 centerPos, float width, float depth, Material matFloor, Material matWall, bool openSouth, bool openNorth, bool openWest, bool openEast)
    {
        GameObject roomObj = new GameObject(roomName);
        roomObj.transform.parent = parent;
        roomObj.transform.position = centerPos;

        SpawnPiso(roomObj.transform, "Piso", centerPos, new Vector3(width, 0.6f, depth), matFloor);

        float halfW = width * 0.5f;
        float halfD = depth * 0.5f;
        float wallY = centerPos.y + (WALL_H * 0.5f);

        BuildWallSection(roomObj.transform, "Wall_South", new Vector3(centerPos.x, wallY, centerPos.z - halfD - (WALL_T * 0.5f)), width, true, openSouth, matWall);
        BuildWallSection(roomObj.transform, "Wall_North", new Vector3(centerPos.x, wallY, centerPos.z + halfD + (WALL_T * 0.5f)), width, true, openNorth, matWall);
        BuildWallSection(roomObj.transform, "Wall_West", new Vector3(centerPos.x - halfW - (WALL_T * 0.5f), wallY, centerPos.z), depth, false, openWest, matWall);
        BuildWallSection(roomObj.transform, "Wall_East", new Vector3(centerPos.x + halfW + (WALL_T * 0.5f), wallY, centerPos.z), depth, false, openEast, matWall);

        return roomObj.transform;
    }

    private void BuildWallSection(Transform parent, string name, Vector3 pos, float length, bool isHorizontal, bool hasOpening, Material mat)
    {
        if (!hasOpening)
        {
            Vector3 size = isHorizontal ? new Vector3(length + (WALL_T * 2), WALL_H, WALL_T) : new Vector3(WALL_T, WALL_H, length + (WALL_T * 2));
            SpawnBox(parent, name, pos, size, mat, true);
        }
        else
        {
            float sideLen = (length - 5.0f) * 0.5f;
            if (sideLen > 0.1f)
            {
                if (isHorizontal)
                {
                    SpawnBox(parent, $"{name}_L", new Vector3(pos.x - (length * 0.5f) + (sideLen * 0.5f), pos.y, pos.z), new Vector3(sideLen, WALL_H, WALL_T), mat, true);
                    SpawnBox(parent, $"{name}_R", new Vector3(pos.x + (length * 0.5f) - (sideLen * 0.5f), pos.y, pos.z), new Vector3(sideLen, WALL_H, WALL_T), mat, true);
                }
                else
                {
                    SpawnBox(parent, $"{name}_L", new Vector3(pos.x, pos.y, pos.z - (length * 0.5f) + (sideLen * 0.5f)), new Vector3(WALL_T, WALL_H, sideLen), mat, true);
                    SpawnBox(parent, $"{name}_R", new Vector3(pos.x, pos.y, pos.z + (length * 0.5f) - (sideLen * 0.5f)), new Vector3(WALL_T, WALL_H, sideLen), mat, true);
                }
            }
        }
    }

    private Transform BuildCorridorDirect(Transform parent, string name, Vector3 centerPos, float width, float depth, Material matFloor, Material matWall, bool isHorizontalAxis)
    {
        GameObject corObj = new GameObject(name);
        corObj.transform.parent = parent;
        corObj.transform.position = centerPos;

        SpawnPiso(corObj.transform, "Piso_Corridor", centerPos, new Vector3(width, 0.6f, depth), matFloor);
        float wallY = centerPos.y + (WALL_H * 0.5f);

        if (isHorizontalAxis)
        {
            SpawnBox(corObj.transform, "Wall_Top", new Vector3(centerPos.x, wallY, centerPos.z + (depth * 0.5f) + (WALL_T * 0.5f)), new Vector3(width, WALL_H, WALL_T), matWall, true);
            SpawnBox(corObj.transform, "Wall_Bot", new Vector3(centerPos.x, wallY, centerPos.z - (depth * 0.5f) - (WALL_T * 0.5f)), new Vector3(width, WALL_H, WALL_T), matWall, true);
        }
        else
        {
            SpawnBox(corObj.transform, "Wall_Left", new Vector3(centerPos.x - (width * 0.5f) - (WALL_T * 0.5f), wallY, centerPos.z), new Vector3(WALL_T, WALL_H, depth), matWall, true);
            SpawnBox(corObj.transform, "Wall_Right", new Vector3(centerPos.x + (width * 0.5f) + (WALL_T * 0.5f), wallY, centerPos.z), new Vector3(WALL_T, WALL_H, depth), matWall, true);
        }

        return corObj.transform;
    }

    // =========================================================================
    // PROPS Y CLUTTER
    // =========================================================================
    private void SpawnRandomClutter(Transform parent, Vector3 centerPos, float halfWidth, float halfDepth, int numBarrels, int numBoxes)
    {
        for (int b = 0; b < numBarrels; b++)
        {
            float side = (Random.value > 0.5f) ? 1f : -1f;
            float rX = centerPos.x + (side * Random.Range(halfWidth * 0.55f, halfWidth * 0.85f));
            float rZ = centerPos.z + Random.Range(-halfDepth * 0.7f, halfDepth * 0.7f);

            bool acostado = (Random.value > 0.65f);
            GameObject barrel = SpawnAutoProp(parent, prefabBarril, $"Barril_{b + 1}", new Vector3(rX, centerPos.y, rZ), 1.15f, null, false);

            if (acostado)
            {
                barrel.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), 90);
                barrel.transform.position += new Vector3(0, 0.35f, 0);
            }
            else if (Random.value > 0.6f)
            {
                SpawnAutoProp(parent, prefabBarril, $"Barril_Top_{b + 1}", new Vector3(rX, centerPos.y + 1.15f, rZ), 1.1f, null, false);
            }
        }

        for (int c = 0; c < numBoxes; c++)
        {
            float side = (Random.value > 0.5f) ? 1f : -1f;
            float rX = centerPos.x + (side * Random.Range(halfWidth * 0.5f, halfWidth * 0.85f));
            float rZ = centerPos.z + Random.Range(-halfDepth * 0.7f, halfDepth * 0.7f);
            SpawnAutoProp(parent, prefabCaja, $"Caja_{c + 1}", new Vector3(rX, centerPos.y, rZ), 1.05f, null, false);
        }
    }

    private GameObject SpawnAutoProp(Transform parent, GameObject prefab, string name, Vector3 groundSurfacePos, float targetHeightMeters, Material fallbackMat, bool isStatic)
    {
        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab, parent);
            go.name = name;

            Renderer[] rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int r = 1; r < rends.Length; r++) b.Encapsulate(rends[r].bounds);

                if (b.size.y > 0.001f)
                {
                    float factor = targetHeightMeters / b.size.y;
                    go.transform.localScale = go.transform.localScale * factor;

                    Bounds bPost = rends[0].bounds;
                    for (int r = 1; r < rends.Length; r++) bPost.Encapsulate(rends[r].bounds);

                    float liftY = go.transform.position.y - bPost.min.y;
                    go.transform.position = new Vector3(groundSurfacePos.x, groundSurfacePos.y + liftY, groundSurfacePos.z);
                }
                else
                {
                    go.transform.position = groundSurfacePos;
                }
            }
            else
            {
                go.transform.position = groundSurfacePos;
            }
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.parent = parent;
            go.transform.localScale = new Vector3(targetHeightMeters * 0.7f, targetHeightMeters, targetHeightMeters * 0.7f);
            go.transform.position = groundSurfacePos + new Vector3(0, targetHeightMeters * 0.5f, 0);
            if (fallbackMat != null) go.GetComponent<MeshRenderer>().sharedMaterial = fallbackMat;
        }

        go.isStatic = isStatic;
        return go;
    }

    private GameObject SpawnMonolithProp(Transform parent, GameObject prefab, string name, Vector3 groundPos, Quaternion rot, float targetHeightMeters, Material fallbackMat)
    {
        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab, parent);
            go.name = name;
            go.transform.rotation = rot;

            Renderer[] rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int r = 1; r < rends.Length; r++) b.Encapsulate(rends[r].bounds);

                if (b.size.y > 0.001f)
                {
                    float factor = targetHeightMeters / b.size.y;
                    go.transform.localScale = go.transform.localScale * factor;

                    Bounds bPost = rends[0].bounds;
                    for (int r = 1; r < rends.Length; r++) bPost.Encapsulate(rends[r].bounds);

                    float liftY = go.transform.position.y - bPost.min.y;
                    go.transform.position = new Vector3(groundPos.x, groundPos.y + liftY, groundPos.z);
                }
                else
                {
                    go.transform.position = groundPos;
                }
            }
            else
            {
                go.transform.position = groundPos;
            }
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.parent = parent;
            go.transform.localScale = new Vector3(1.2f, targetHeightMeters, 0.8f);
            go.transform.position = groundPos + new Vector3(0, targetHeightMeters * 0.5f, 0);
            go.transform.rotation = rot;
            if (fallbackMat != null) go.GetComponent<MeshRenderer>().sharedMaterial = fallbackMat;
        }

        go.isStatic = false;
        return go;
    }

    private void SpawnGrass(Transform parent, Vector3 pos, Material matFoliage)
    {
        if (prefabPasto != null)
        {
            SpawnAutoProp(parent, prefabPasto, "Pasto", pos, 0.85f, matFoliage, true);
            return;
        }

        GameObject patch = new GameObject("Pasto_Modular");
        patch.transform.parent = parent;
        patch.transform.position = pos;
        patch.isStatic = true;

        for (int i = 0; i < 3; i++)
        {
            GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.transform.parent = patch.transform;
            blade.transform.position = pos + new Vector3(Random.Range(-0.3f, 0.3f), 0.35f, Random.Range(-0.3f, 0.3f));
            blade.transform.localScale = new Vector3(0.08f, 0.7f, 0.25f);
            blade.transform.rotation = Quaternion.Euler(0, Random.Range(0, 180), Random.Range(-8, 8));
            blade.GetComponent<MeshRenderer>().sharedMaterial = matFoliage;
            DestroyImmediate(blade.GetComponent<Collider>());
        }
    }

    private void SpawnBookshelf(Transform parent, Vector3 pos, Vector3 targetScale, Material woodMat)
    {
        if (prefabLibrero != null)
        {
            SpawnAutoProp(parent, prefabLibrero, "Librero", pos, targetScale.y, woodMat, true);
            return;
        }

        GameObject shelf = SpawnBox(parent, "Librero_Modular", pos + new Vector3(0, targetScale.y * 0.5f, 0), targetScale, woodMat, true);
        int divisions = 4;
        for (int d = 1; d <= divisions; d++)
        {
            float yOff = pos.y + (targetScale.y / (divisions + 1)) * d;
            SpawnBox(shelf.transform, $"Balda_{d}", new Vector3(pos.x, yOff, pos.z), new Vector3(targetScale.x * 1.02f, 0.12f, targetScale.z * 0.98f), woodMat, true);
        }
    }

    private GameObject SpawnPiso(Transform parent, string name, Vector3 surfacePos, Vector3 size, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.parent = parent;
        go.transform.localScale = size;
        go.transform.position = new Vector3(surfacePos.x, surfacePos.y - (size.y * 0.5f), surfacePos.z);
        go.isStatic = true;
        if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    private GameObject SpawnBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool isStatic)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.parent = parent;
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.isStatic = isStatic;
        if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    private GameObject SpawnDoorVisual(Transform parent, string name, Vector3 groundPos, Vector3 scale, Material mat)
    {
        GameObject doorObj;
        if (prefabPuerta != null)
        {
            doorObj = Instantiate(prefabPuerta, groundPos, Quaternion.identity, parent);
            doorObj.name = name;
        }
        else
        {
            doorObj = SpawnBox(parent, name, groundPos + new Vector3(0, scale.y * 0.5f, 0), scale, mat, false);
        }
        doorObj.isStatic = false;
        return doorObj;
    }

    private void SpawnTorch(Transform parent, Vector3 pos, Quaternion rot, Material woodMat, Material flameMat)
    {
        if (prefabAntorcha != null)
        {
            GameObject torchInst = Instantiate(prefabAntorcha, pos, rot, parent);
            torchInst.transform.localScale = Vector3.one * 0.8f;
            torchInst.isStatic = true;
            return;
        }

        GameObject torchRoot = new GameObject("Antorcha_Pared");
        torchRoot.transform.parent = parent;
        torchRoot.transform.position = pos;
        torchRoot.transform.rotation = rot;
        torchRoot.isStatic = true;

        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        handle.name = "Mango";
        handle.transform.parent = torchRoot.transform;
        handle.transform.localPosition = new Vector3(0, 0.15f, 0.15f);
        handle.transform.localRotation = Quaternion.Euler(25f, 0, 0);
        handle.transform.localScale = new Vector3(0.08f, 0.35f, 0.08f);
        handle.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
        DestroyImmediate(handle.GetComponent<Collider>());

        GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flame.name = "Fuego";
        flame.transform.parent = torchRoot.transform;
        flame.transform.localPosition = new Vector3(0, 0.48f, 0.3f);
        flame.transform.localScale = new Vector3(0.18f, 0.28f, 0.18f);
        flame.GetComponent<MeshRenderer>().sharedMaterial = flameMat;
        DestroyImmediate(flame.GetComponent<Collider>());

        GameObject lightObj = new GameObject("Luz");
        lightObj.transform.parent = torchRoot.transform;
        lightObj.transform.localPosition = new Vector3(0, 0.55f, 0.35f);
        Light torchLight = lightObj.AddComponent<Light>();
        torchLight.type = LightType.Point;
        torchLight.range = 8.5f;
        torchLight.color = new Color(1.0f, 0.60f, 0.18f);
        torchLight.intensity = 2.8f;
    }

    private void SpawnCandleCluster(Transform parent, Vector3 basePos, Material waxMat, Material flameMat)
    {
        if (prefabVela != null)
        {
            GameObject candleInstance = Instantiate(prefabVela, basePos, Quaternion.identity, parent);
            candleInstance.transform.localScale = Vector3.one * 0.8f;
            candleInstance.isStatic = true;
            return;
        }

        GameObject cluster = new GameObject("Cluster_Velas");
        cluster.transform.parent = parent;
        cluster.transform.position = basePos;

        for (int i = 0; i < 3; i++)
        {
            float[] heights = { 0.4f, 0.6f, 0.3f };
            Vector3[] offsets = { new Vector3(-0.15f, 0, -0.1f), new Vector3(0.12f, 0, 0.12f), new Vector3(-0.06f, 0, 0.16f) };

            GameObject candle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            candle.name = $"Vela_{i + 1}";
            candle.transform.parent = cluster.transform;
            candle.transform.position = basePos + offsets[i] + new Vector3(0, heights[i] * 0.5f, 0);
            candle.transform.localScale = new Vector3(0.15f, heights[i] * 0.5f, 0.15f);
            candle.GetComponent<MeshRenderer>().sharedMaterial = waxMat;
            candle.isStatic = true;
            DestroyImmediate(candle.GetComponent<Collider>());

            GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "Llama";
            flame.transform.parent = cluster.transform;
            flame.transform.position = basePos + offsets[i] + new Vector3(0, heights[i] + 0.1f, 0);
            flame.transform.localScale = new Vector3(0.12f, 0.16f, 0.12f);
            flame.GetComponent<MeshRenderer>().sharedMaterial = flameMat;
            DestroyImmediate(flame.GetComponent<Collider>());
        }

        GameObject clusterLightObj = new GameObject("Luz_Vela");
        clusterLightObj.transform.parent = cluster.transform;
        clusterLightObj.transform.position = basePos + new Vector3(0, 0.7f, 0);
        Light clusterLight = clusterLightObj.AddComponent<Light>();
        clusterLight.type = LightType.Point;
        clusterLight.range = 4.0f;
        clusterLight.color = new Color(1.0f, 0.68f, 0.25f);
        clusterLight.intensity = 1.8f;
    }

    private void SpawnChandelier(Transform parent, Vector3 centerPos, float radius, Material frameMat, Material waxMat, Material flameMat)
    {
        if (prefabCandelabro != null)
        {
            GameObject ch = Instantiate(prefabCandelabro, centerPos, Quaternion.identity, parent);
            ch.transform.localScale = Vector3.one * 1.5f;
            ch.isStatic = true;
            return;
        }

        GameObject chandelier = new GameObject("Candelabro");
        chandelier.transform.parent = parent;
        chandelier.transform.position = centerPos;

        GameObject chain = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        chain.transform.parent = chandelier.transform;
        chain.transform.position = centerPos + new Vector3(0, 2f, 0);
        chain.transform.localScale = new Vector3(0.08f, 2f, 0.08f);
        chain.GetComponent<MeshRenderer>().sharedMaterial = frameMat;
        chain.isStatic = true;
        DestroyImmediate(chain.GetComponent<Collider>());

        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.transform.parent = chandelier.transform;
        ring.transform.position = centerPos;
        ring.transform.localScale = new Vector3(radius, 0.12f, radius);
        ring.GetComponent<MeshRenderer>().sharedMaterial = frameMat;
        ring.isStatic = true;
        DestroyImmediate(ring.GetComponent<Collider>());

        for (int i = 0; i < 6; i++)
        {
            float ang = i * 60f * Mathf.Deg2Rad;
            Vector3 vPos = centerPos + new Vector3(Mathf.Cos(ang) * (radius * 0.45f), 0.1f, Mathf.Sin(ang) * (radius * 0.45f));
            SpawnCandleCluster(chandelier.transform, vPos, waxMat, flameMat);
        }

        GameObject ringLightObj = new GameObject("Luz_Candelabro");
        ringLightObj.transform.parent = chandelier.transform;
        ringLightObj.transform.position = centerPos - new Vector3(0, 0.4f, 0);
        Light ringLight = ringLightObj.AddComponent<Light>();
        ringLight.type = LightType.Point;
        ringLight.range = radius * 4.5f;
        ringLight.color = new Color(1.0f, 0.72f, 0.3f);
        ringLight.intensity = 3.6f;
    }

    // =========================================================================
    // CREACIÓN DE MATERIALES Y AUTO-NORMAL MAPS (BUMP RELIEVE)
    // =========================================================================
    private Material CreateBumpMat(string name, Color tintColor, Texture2D texture, Vector2 tiling, float bumpStrength = 0.4f)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shader) { name = name };

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tintColor);
        else mat.color = tintColor;

        if (texture != null)
        {
            mat.SetTexture("_BaseMap", texture);
            mat.SetTextureScale("_BaseMap", tiling);
            mat.EnableKeyword("_BASEMAP");
            mat.mainTexture = texture;
            mat.mainTextureScale = tiling;

            Texture2D normalMap = GenerateProceduralNormal(texture, bumpStrength);
            if (normalMap != null)
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.SetFloat("_BumpScale", 0.75f);
                mat.EnableKeyword("_NORMALMAP");
            }
        }
        return mat;
    }

    private Texture2D GenerateProceduralNormal(Texture2D source, float strength)
    {
        if (source == null) return null;

        RenderTexture rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(source, rt);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;

        Texture2D readable = new Texture2D(source.width, source.height, TextureFormat.RGB24, false);
        readable.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        readable.Apply();

        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);

        Texture2D normalTex = new Texture2D(readable.width, readable.height, TextureFormat.RGBA32, true);

        for (int y = 0; y < readable.height; y++)
        {
            for (int x = 0; x < readable.width; x++)
            {
                int xL = Mathf.Max(0, x - 1);
                int xR = Mathf.Min(readable.width - 1, x + 1);
                int yD = Mathf.Max(0, y - 1);
                int yU = Mathf.Min(readable.height - 1, y + 1);

                float lumL = readable.GetPixel(xL, y).grayscale;
                float lumR = readable.GetPixel(xR, y).grayscale;
                float lumD = readable.GetPixel(x, yD).grayscale;
                float lumU = readable.GetPixel(x, yU).grayscale;

                float dX = (lumL - lumR) * strength;
                float dY = (lumD - lumU) * strength;

                Vector3 n = new Vector3(dX, dY, 1.0f).normalized;

                Color normalColor = new Color(
                    (n.x * 0.5f) + 0.5f,
                    (n.y * 0.5f) + 0.5f,
                    (n.z * 0.5f) + 0.5f,
                    1.0f
                );

                normalTex.SetPixel(x, y, normalColor);
            }
        }

        normalTex.Apply();
        normalTex.name = source.name + "_GeneratedNormal";
        return normalTex;
    }

    private Material CreateSimpleMat(string name, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shader) { name = name };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        else mat.color = color;
        return mat;
    }

    private Material CreateEmissiveMat(string name, Color emissionColor, float intensity)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shader) { name = name };
        Color hdrColor = emissionColor * Mathf.Pow(2f, intensity);

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", emissionColor);
        else mat.color = emissionColor;

        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", hdrColor);
            mat.EnableKeyword("_EMISSION");
        }
        return mat;
    }
}