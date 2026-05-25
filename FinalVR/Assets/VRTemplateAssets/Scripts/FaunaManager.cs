using System.Collections;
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
        public List<GameObject> phase1Prefabs; // Flori, iarba mica
        public List<GameObject> phase2Prefabs; // Arbusti, tufisuri
        public List<GameObject> phase3Prefabs; // Copaci mari, fauna densa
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
    [SerializeField] private LayerMask faunaLayerMask; // Îți va permite să bifezi layerele direct din Unity

    [Header("Configuratie Biomuri")]
    [SerializeField] private List<BiomConfig> biomes;

    // State Intern
    private Vector3 lastPlayerPosition;
    private int currentPhase = 0; // 0 = Faza 1, 1 = Faza 2, 2 = Faza 3

    // Structuri pentru Object Pooling si Tracking
    private Dictionary<TerrainLayer, Queue<GameObject>> objectPools = new Dictionary<TerrainLayer, Queue<GameObject>>();
    private List<GameObject> activeObjects = new List<GameObject>();
    private TerrainData terrainData;
    [SerializeField] private float cleanupInterval; // Cât de des verifici (0.5 = de două ori pe secundă)
    private float cleanupTimer; // Variabila care măsoară timpul scurs

    private void Start()
    {
        if (player == null || terrain == null)
        {
            Debug.LogError("[FaunaSystem] Lipsesc referintele catre Player sau Terrain!");
            enabled = false;
            return;//verificare
        }
        cleanupTimer = 0f;
        cleanupInterval = 0.2f;
        terrainData = terrain.terrainData;
        lastPlayerPosition = player.position;

        InitializePools();
        StartCoroutine(TemporalPhaseRoutine());

        // Faza initiala: Umplem discul de 0-30m la start
        SpawnInitialArea();
    }

    private void Update()
    {
        // Verificam deplasarea playerului (reducere masiva a consumului CPU in VR)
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

    // ==========================================
    // 1. LOGICA DE OBJECT POOLING (REMANAGEMENT MEMORIE)
    // ==========================================
    private void InitializePools()
    {
        foreach (var config in biomes)
        {
            if (config.terrainLayer != null && !objectPools.ContainsKey(config.terrainLayer))
            {
                objectPools.Add(config.terrainLayer, new Queue<GameObject>());
            }
        }
    }

    private GameObject GetObjectFromPool(BiomConfig config, List<GameObject> activePrefabsList)
    {
        if (activePrefabsList == null || activePrefabsList.Count == 0) return null;

        TerrainLayer layerKey = config.terrainLayer;

        // Reciclare din Pool
        if (objectPools.ContainsKey(layerKey) && objectPools[layerKey].Count > 0)
        {
            GameObject obj = objectPools[layerKey].Dequeue();
            if (obj != null)
            {
                obj.SetActive(true);
                return obj;
            }
        }

        // Instantiere doar daca pool-ul e gol
        GameObject randomPrefab = activePrefabsList[Random.Range(0, activePrefabsList.Count)];
        GameObject newObj = Instantiate(randomPrefab, transform);
        return newObj;
    }

    private void ReturnToPool(GameObject obj, TerrainLayer layer)
    {
        if (layer != null && objectPools.ContainsKey(layer))
        {
            obj.SetActive(false);
            objectPools[layer].Enqueue(obj);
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
            // Calculam punctul in inelul de 30m - 50m
            Vector2 randomDirection = Random.insideUnitCircle.normalized;
            float randomRadius = Random.Range(spawnRadiusMin, spawnRadiusMax);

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
                    float randomYRotation = Random.Range(0f, 360f);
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
            Vector2 randomPoint = Random.insideUnitCircle * spawnRadiusMin;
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

                    float randomYRotation = Random.Range(0f, 360f);
                    obj.transform.rotation = Quaternion.Euler(-90f, randomYRotation, 0f);


                    activeObjects.Add(obj);
                }
            }
        }
    }

    // ==========================================
    // 3. LOGICA TEMPORALA (CORUTINA)
    // ==========================================
    private IEnumerator TemporalPhaseRoutine()
    {
        yield return new WaitForSeconds(60f);
        currentPhase = 1; // Faza 2
        Debug.Log("[Ecosistem VR] Trecere la Faza 2.");

        yield return new WaitForSeconds(60f);
        currentPhase = 2; // Faza 3 (Maturitate)
        Debug.Log("[Ecosistem VR] Trecere la Faza 3.");
    }

    // ==========================================
    // 4. METODE HELPER DE COLOANA
    // ==========================================
    private List<GameObject> GetPrefabsForCurrentPhase(BiomConfig biom)
    {
        switch (currentPhase)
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

        Collider[] hitColliders = Physics.OverlapSphere(targetPos, minDistanceBetweenObjects, faunaLayerMask);//verifica daca sunt la o distanta mai mica de minDistanceBetweenObjects fata de alte obiecte din Fauna layer 

        if (hitColliders.Length > 0)
        {
            return true;
        }

        return false;
    }

    // Aceasta metoda returneaza acum obiectul exact de tip TerrainLayer gasit pe sol
    private TerrainLayer GetTerrainLayerAtPosition(Vector3 worldPos)
    {
        int mapX = Mathf.RoundToInt(((worldPos.x - terrain.transform.position.x) / terrainData.size.x) * terrainData.alphamapWidth);
        int mapZ = Mathf.RoundToInt(((worldPos.z - terrain.transform.position.z) / terrainData.size.z) * terrainData.alphamapHeight);

        if (mapX < 0 || mapX >= terrainData.alphamapWidth || mapZ < 0 || mapZ >= terrainData.alphamapHeight)
        {
            return null;
        }

        float[,,] splatmapData = terrainData.GetAlphamaps(mapX, mapZ, 1, 1);

        float maxMix = 0f;
        int maxIndex = 0;

        for (int n = 0; n < terrainData.alphamapLayers; n++)
        {
            if (splatmapData[0, 0, n] > maxMix)
            {
                maxMix = splatmapData[0, 0, n];
                maxIndex = n;
            }
        }

        // Returneaza direct referinta TerrainLayer-ului din vectorul de straturi al terenului
        if (terrainData.terrainLayers.Length > maxIndex)
        {
            return terrainData.terrainLayers[maxIndex];
        }

        return null;
    }
}