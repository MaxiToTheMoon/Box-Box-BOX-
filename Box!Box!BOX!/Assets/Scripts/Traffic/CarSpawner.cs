
using System.Collections;
using UnityEngine;

public class CarSpawner : MonoBehaviour
{
    [Header("Pool")]
    [SerializeField] GameObject[] carPrefabs;
    [SerializeField] int poolSize = 30;
    GameObject[] carPool;

    Transform playerCarTransform;

    [Header("Spawn Settings")]
    [SerializeField] float initialSpawnDistance = 80f;
    [SerializeField] float minSpawnAhead = 40f;
    [SerializeField] float maxSpawnAhead = 160f;

    [SerializeField] float minSpawnGap = 16f;
    [SerializeField] float maxSpawnGap = 26f;

    [SerializeField] float spawnInterval = 0.8f;
    [SerializeField] float spawnHeightOffset = 0.113f;

    float nextSpawnZ;
    float timeLastCarSpawned = -Mathf.Infinity;

    WaitForSeconds wait = new WaitForSeconds(0.25f);

    [Header("Collision Check")]
    [SerializeField] LayerMask otherCarsLayerMask;

    Collider[] overlappedCheckColliders = new Collider[8];

    void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player == null)
        {
            return;
        }

        if (carPrefabs == null || carPrefabs.Length == 0)
        {
            return;
        }

        if (RaceManager.Instance != null)
            spawnInterval = RaceManager.Instance.TrafficSpawnInterval;

        playerCarTransform = player.transform;

        carPool = new GameObject[poolSize];

        for (int i = 0; i < carPool.Length; i++)
        {
            int prefabIndex = i % carPrefabs.Length;

            carPool[i] = Instantiate(carPrefabs[prefabIndex]);
            carPool[i].SetActive(false);
        }

        nextSpawnZ = playerCarTransform.position.z + initialSpawnDistance;

        //if (RaceManager.Instance != null)
        //{
        //    spawnInterval = RaceManager.Instance.TrafficSpawnInterval;
        //}

        StartCoroutine(UpdateLessOftenCO());
    }

    IEnumerator UpdateLessOftenCO()
    {
        while (true)
        {
            CleanupCarsBeyondView();
            SpawnNewCars();

            yield return wait;
        }
    }

    void SpawnNewCars()
    {
        if (Time.time - timeLastCarSpawned < spawnInterval)
            return;

        if (nextSpawnZ < playerCarTransform.position.z + minSpawnAhead)
        {
            nextSpawnZ = playerCarTransform.position.z + minSpawnAhead;
        }

        if (nextSpawnZ > playerCarTransform.position.z + maxSpawnAhead)
            return;

        GameObject carToSpawn = null;

        foreach (GameObject car in carPool)
        {
            if (car.activeInHierarchy)
                continue;

            carToSpawn = car;
            break;
        }

        if (carToSpawn == null)
            return;

        // Scegliamo una corsia casuale
        bool oppositeDirection  = Random.value < 0.5f;

        // Selezioniamo le corsie compatibili con la direzione
        float[] lanes = oppositeDirection
            ? Utils.OppositeDirectionLanes
            : Utils.PlayerDirectionLanes;
        
        // Scegliamo una corsia
        int laneIndex = Random.Range(0, lanes.Length);

        float spawnX = lanes[laneIndex];

        // Posizione di spawn
        Vector3 spawnPosition = new Vector3(
            spawnX,
            spawnHeightOffset,
            playerCarTransform.position.z + 100
        );

        // Controllo collisioni
        if (Physics.OverlapBoxNonAlloc(
            spawnPosition,
            new Vector3(0.35f, 1f, 8f),
            overlappedCheckColliders,
            Quaternion.identity,
            otherCarsLayerMask
        ) > 0)
        {
            return;
        }

        // Configuriamo la macchina prima di attivarla
        TrafficHandler trafficHandler =
            carToSpawn.GetComponent<TrafficHandler>();

        trafficHandler.ConfigureDirection(laneIndex, oppositeDirection);

        carToSpawn.transform.position = spawnPosition;
        carToSpawn.SetActive(true);

        timeLastCarSpawned = Time.time;
    }

    void CleanupCarsBeyondView()
    {
        foreach (GameObject car in carPool)
        {
            if (!car.activeInHierarchy)
                continue;

            float distance = car.transform.position.z -
                             playerCarTransform.position.z;

            if (distance > 200 || distance < -50)
            {
                car.SetActive(false);
            }
        }
    }
}