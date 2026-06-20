using System.Collections;
using System;
using System.Collections.Generic;
using UnityEngine;


public class AdvancedFaunaSystem : MonoBehaviour
{
    [System.Serializable]
    public class BiomConfig
    {
        // Modificat: Folosim direct tipul de variabila TerrainLayer ca filtru
        public TerrainLayer terrainLayer;

        [Header("Prefab-uri pe Faze de Timp")]
        public List<GameObject> phase1Prefabs; // Stage1 (fauna sanatoasa)
        public List<GameObject> phase2Prefabs; // Stage2 (fauna degradata)
        public List<GameObject> phase3Prefabs; // Stage3 (fauna moarta)
    }

    [Header("Referinte Nucleu")]
    [SerializeField] private Transform player;
    [SerializeField] private Terrain terrain;

    [Header("Setari Distanta (Inele Concentrice)")]
    [SerializeField] private float spawnRadiusMin = 30f;
    [SerializeField] private float spawnRadiusMax = 50f;
    [SerializeField] private float cleanupRadius = 60f;
    [SerializeField] private float checkThreshold = 5f; // Distanta parcursa pentru verificare

    [Header("Controlul Densitatatii (Resource Budgeting)")]
    [SerializeField] private int maxActiveObjects = 70; // Limita maxima pentru GPU
    [SerializeField] private int objectsPerTrigger = 8;    // Cate plante incercam sa spawnam la un pas
    [SerializeField] private float minDistanceBetweenObjects = 2f; // Evita suprapunerea
    [SerializeField] private LayerMask faunaLayerMask;

    [Header("Configuratie Biomuri")]
    [SerializeField] private List<BiomConfig> biomes;

    // State Intern
    private Vector3 lastPlayerPosition;
    public static int CurrentPhase { get; private set; } = 0; // 0 = Faza 1, 1 = Faza 2, 2 = Faza 3

    // Înlocuit: Folosim o listă internă sigură în locul evenimentului static volatil
    private List<PreplacedTree> registeredTrees = new List<PreplacedTree>();
    private System.Collections.Generic.List<PreplacedTemple> registeredTemples = new System.Collections.Generic.List<PreplacedTemple>();

    [Header("Setari Timp Faze (Varianta B)")]
    [SerializeField] private float durationPhase1 = 3f; // Timpul in secunde pentru Faza 1
    [SerializeField] private float durationPhase2 = 3600f; // Timpul in secunde pentru Faza 2
    private float nextPhaseTime; // Retine momentul exact cand se va schimba urmatoarea faza

    // Structuri pentru Object Pooling si Tracking
    private Dictionary<GameObject, Queue<GameObject>> objectPools = new Dictionary<GameObject, Queue<GameObject>>();
    private List<GameObject> activeObjects = new List<GameObject>();
    private TerrainData terrainData;
    [SerializeField] private float cleanupInterval; // Cât de des verifici
    private float cleanupTimer; // Variabila care măsoară timpul scurs

    // Metodă publică nouă pentru a permite copacilor să se înregistreze la start
    public void RegisterPreplacedTree(PreplacedTree tree)
    {
        if (!registeredTrees.Contains(tree))
        {
            registeredTrees.Add(tree);
        }
    }
    public void RegisterPreplacedTemple(PreplacedTemple temple)
    {
        if (!registeredTemples.Contains(temple))
        {
            registeredTemples.Add(temple);
        }

    }

    private void Awake()
    {
        CurrentPhase = 0;
        registeredTrees.Clear(); // Ne asigurăm că lista e complet goală la fiecare apăsare de Play
    }

    private void Start()
    {
        CurrentPhase = 0;
        if (player == null || terrain == null)
        {
            Debug.LogError("[FaunaSystem] Lipsesc referintele catre Player sau Terrain!");
            enabled = false;
            return; // verificare
        }
        terrainData = terrain.terrainData;
        lastPlayerPosition = player.position;

        InitializePools();

        SpawnInitialArea();

        nextPhaseTime = Time.time + durationPhase1;
    }

    private void Update()
    {
        // ==============================
        // LOGICA TEMPORALA AUTOMATA 
        // ==============================
        if (CurrentPhase == 0 && Time.time >= nextPhaseTime)
        {
            CurrentPhase = 1; // Faza 2
            nextPhaseTime = Time.time + durationPhase2; // Fixam momentul pentru Faza 3
            Debug.Log("[Ecosistem VR] Trecere la Faza 2.");
            maxActiveObjects = 100;

            // Actualizăm direct toți copacii înregistrați
            foreach (var tree in registeredTrees)
            {
                if (tree != null) tree.HandlePhaseChanged(CurrentPhase);
            }
            foreach (PreplacedTemple temple in registeredTemples)
            {
                if (temple != null)
                {
                    temple.HandlePhaseChanged(CurrentPhase);
                }
            }

        }
        else if (CurrentPhase == 1 && Time.time >= nextPhaseTime)
        {
            CurrentPhase = 2; // Faza 3
            Debug.Log("[Ecosistem VR] Trecere la Faza 3.");
            maxActiveObjects = 80;
            //pentru ceata
            StartCoroutine(ApplyFogCoroutine());


            // Actualizăm direct toți copacii înregistrați
            foreach (var tree in registeredTrees)
            {
                if (tree != null) tree.HandlePhaseChanged(CurrentPhase);
            }
            foreach (PreplacedTemple temple in registeredTemples)
            {
                if (temple != null)
                {
                    temple.HandlePhaseChanged(CurrentPhase);
                }
            }
        }

        cleanupTimer += Time.deltaTime;
        if (cleanupTimer >= cleanupInterval)
        {
            CleanupFarObjects();
            cleanupTimer = 0f;
        }
        if (Vector3.Distance(player.position, lastPlayerPosition) > checkThreshold)
        {
            lastPlayerPosition = player.position;
            GenerateFaunaInRing();
        }
    }
    private IEnumerator ApplyFogCoroutine()
    {
        // Așteptăm un frame pentru a ne asigura că alte sisteme de iluminare au terminat de inițializat
        yield return null;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.04f;
        RenderSettings.fogColor = new Color(0.2f, 0.23f, 0.2f);

        // Forțăm o actualizare a mediului
        DynamicGI.UpdateEnvironment();
    }

    // ==========================================
    // 1. LOGICA DE OBJECT POOLING (REMANAGEMENT MEMORIE)
    // ==========================================
    private void InitializePools()
    {
        foreach (var config in biomes)
        {
            // Inregistram toate prefab-urile din toate fazele in dictionarul de pool-uri
            RegisterPrefabsToPool(config.phase1Prefabs);
            RegisterPrefabsToPool(config.phase2Prefabs);
            RegisterPrefabsToPool(config.phase3Prefabs);
        }
    }

    private void RegisterPrefabsToPool(List<GameObject> prefabs)
    {
        if (prefabs == null) return;
        foreach (var prefab in prefabs)
        {
            if (prefab != null && !objectPools.ContainsKey(prefab))
            {
                objectPools.Add(prefab, new Queue<GameObject>());
            }
        }
    }

    private GameObject GetObjectFromPool(BiomConfig config, List<GameObject> activePrefabsList)
    {
        if (activePrefabsList == null || activePrefabsList.Count == 0) return null;

        // Alegem un prefab tinta din lista fazei curente
        GameObject targetPrefab = activePrefabsList[UnityEngine.Random.Range(0, activePrefabsList.Count)];

        // Reciclare din Pool bazat pe prefab-ul specific ales
        if (objectPools.ContainsKey(targetPrefab) && objectPools[targetPrefab].Count > 0)
        {
            GameObject obj = objectPools[targetPrefab].Dequeue();
            if (obj != null)
            {
                obj.SetActive(true);
                return obj;
            }
        }

        // Instantiere doar daca pool-ul e gol
        GameObject newObj = Instantiate(targetPrefab, transform);

        // Atasam identificatorul ca obiectul sa stie in ce coada sa se intoarca la cleanup
        PoolIdentifier id = newObj.AddComponent<PoolIdentifier>();
        id.sourcePrefab = targetPrefab;

        return newObj;
    }

    private void ReturnToPool(GameObject obj, TerrainLayer layer)
    {
        if (obj == null) return;

        PoolIdentifier id = obj.GetComponent<PoolIdentifier>();
        if (id != null && id.sourcePrefab != null && objectPools.ContainsKey(id.sourcePrefab))
        {
            obj.SetActive(false);
            objectPools[id.sourcePrefab].Enqueue(obj);
        }
        else
        {
            Destroy(obj); // Fallback in caz de layer lipsa
        }
    }

    // ==========================================
    // 2. ALGORITMUL DE GENERARE IN INEL
    // ==========================================
    private void GenerateFaunaInRing()
    {
        if (activeObjects.Count >= maxActiveObjects) return;

        for (int i = 0; i < objectsPerTrigger; i++)
        {
            // Calculam coordonatele obiectului
            Vector2 randomDirection = UnityEngine.Random.insideUnitCircle.normalized; //directia in care sa se genereze noul obiect
            float randomRadius = UnityEngine.Random.Range(spawnRadiusMin, spawnRadiusMax); //distanta la care se genereaza

            Vector3 spawnPos = new Vector3(
                player.position.x + (randomDirection.x * randomRadius),
                0f,
                player.position.z + (randomDirection.y * randomRadius)
            );

            spawnPos.y = terrain.SampleHeight(spawnPos) + terrain.transform.position.y;

            if (IsPositionTooCrowded(spawnPos)) continue;

            // Filtram direct dupa referinta de TerrainLayer gasita sub pozitie
            TerrainLayer currentLayer = GetTerrainLayerAtPosition(spawnPos);
            if (currentLayer == null) continue;

            BiomConfig currentBiom = biomes.Find(b => b.terrainLayer == currentLayer);

            if (currentBiom != null)
            {
                List<GameObject> targetPrefabsList = GetPrefabsForCurrentPhase(currentBiom);

                GameObject faunaObj = GetObjectFromPool(currentBiom, targetPrefabsList);
                if (faunaObj != null)
                {
                    faunaObj.transform.position = spawnPos;
                    float randomYRotation = UnityEngine.Random.Range(0f, 360f);
                    faunaObj.transform.rotation = Quaternion.Euler(-90f, randomYRotation, 0f);
                    activeObjects.Add(faunaObj);
                }
            }
        }
    }

    private void CleanupFarObjects()
    {
        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            GameObject obj = activeObjects[i];
            if (obj == null)
            {
                activeObjects.RemoveAt(i);
                continue;
            }

            Vector3 diferenta = player.position - obj.transform.position;
            diferenta.y = 0f;//ca atunci cand calculez distanta sa nu ia in calcul altitudinea obiectului
            if (diferenta.sqrMagnitude > (cleanupRadius * cleanupRadius))//sqrMagnitude pentru eficienta (nu extrage radical din distanta)
            {
                activeObjects.RemoveAt(i);
                TerrainLayer layer = GetTerrainLayerAtPosition(obj.transform.position);
                ReturnToPool(obj, layer);
            }
        }
    }

    private void SpawnInitialArea()
    {
        int initialSpawnCount = maxActiveObjects / 2;
        for (int i = 0; i < initialSpawnCount; i++)
        {
            Vector2 randomPoint = UnityEngine.Random.insideUnitCircle * spawnRadiusMin;
            Vector3 spawnPos = new Vector3(player.position.x + randomPoint.x, 0, player.position.z + randomPoint.y);
            spawnPos.y = terrain.SampleHeight(spawnPos) + terrain.transform.position.y;

            if (IsPositionTooCrowded(spawnPos)) continue;

            TerrainLayer layer = GetTerrainLayerAtPosition(spawnPos);
            if (layer == null) continue;

            BiomConfig config = biomes.Find(b => b.terrainLayer == layer);

            if (config != null)
            {
                GameObject obj = GetObjectFromPool(config, config.phase1Prefabs);
                if (obj != null)
                {
                    obj.transform.position = spawnPos;

                    float randomYRotation = UnityEngine.Random.Range(0f, 360f);
                    obj.transform.rotation = Quaternion.Euler(-90f, randomYRotation, 0f);

                    activeObjects.Add(obj);
                }
            }
        }
    }

    // ==========================================
    // 4. METODE HELPER DE COLOANA
    // ==========================================
    private List<GameObject> GetPrefabsForCurrentPhase(BiomConfig biom)
    {
        switch (CurrentPhase)
        {
            case 0: return biom.phase1Prefabs;
            case 1: return biom.phase2Prefabs;
            case 2: return biom.phase3Prefabs;
            default: return biom.phase1Prefabs;
        }
    }

    private bool IsPositionTooCrowded(Vector3 targetPos)
    {
        int faunaLayerMask = 1 << 3; //Fauna layer

        Collider[] hitColliders = Physics.OverlapSphere(targetPos, minDistanceBetweenObjects, faunaLayerMask);

        if (hitColliders.Length > 0)
        {
            return true;
        }

        return false;
    }
    /// <summary>
    /// Determină stratul dominant de textură (TerrainLayer) de pe suprafața 
    /// terenului la o anumită coordonată globală din scenă.
    /// </summary>
    private TerrainLayer GetTerrainLayerAtPosition(Vector3 worldPos)
    {   // 1. Transformarea coordonatelor globale (X, Z) în coordonate locale pe harta de texturi (Alphamap)
        int mapX = Mathf.RoundToInt(((worldPos.x - terrain.transform.position.x) / terrainData.size.x) * terrainData.alphamapWidth);
        int mapZ = Mathf.RoundToInt(((worldPos.z - terrain.transform.position.z) / terrainData.size.z) * terrainData.alphamapHeight);
        // 2. Verificarea limitelor pentru a preveni erori de tip IndexOutOfRangeException

        if (mapX < 0 || mapX >= terrainData.alphamapWidth || mapZ < 0 || mapZ >= terrainData.alphamapHeight)
        {
            return null;
        }

        // 3. Extragerea vectorului tridimensional de mixaj al texturilor (Splatmap) pentru pixelul curent
        float[,,] splatmapData = terrainData.GetAlphamaps(mapX, mapZ, 1, 1);

        float maxMix = 0f;
        int maxIndex = 0;

        // 4. Identificarea texturii cu ponderea (opacitatea) cea mai mare în acel punct
        for (int n = 0; n < terrainData.alphamapLayers; n++)
        {
            if (splatmapData[0, 0, n] > maxMix)
            {
                maxMix = splatmapData[0, 0, n];
                maxIndex = n;
            }
        }

        // 5. Returnarea referinței către obiectul TerrainLayer dominant
        if (terrainData.terrainLayers.Length > maxIndex)
        {
            return terrainData.terrainLayers[maxIndex];
        }
        return null;
    }
}


public class PoolIdentifier : MonoBehaviour
{
    public GameObject sourcePrefab;
}
