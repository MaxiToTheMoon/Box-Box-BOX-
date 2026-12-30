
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

    float nextEncounterPlayerZ;
    float timeLastCarSpawned = -Mathf.Infinity;
    const float PairChance = 0.25f;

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

        nextEncounterPlayerZ = playerCarTransform.position.z;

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
        float playerZ = playerCarTransform.position.z;
        if (Time.time - timeLastCarSpawned < spawnInterval || playerZ < nextEncounterPlayerZ)
            return;

        GameObject firstCar = FindAvailableCar();
        if (firstCar == null)
            return;

        var (clearChance, extraLead, oncomingChance) = RaceManager.SelectedDifficulty switch
        {
            RaceManager.Difficulty.Easy => (0.55f, 50f, 0f),
            RaceManager.Difficulty.Hard => (0.32f, 20f, 0.65f),
            _ => (0.45f, 35f, 0.35f)
        };
        float roll = Random.value;
        bool pair = roll >= 1f - PairChance;
        bool opposingPair = pair && Random.value < 0.5f;
        bool isOncoming = roll < clearChance || opposingPair;
        float laneMidpoint = (Utils.TrafficLanes[0].xPosition + Utils.TrafficLanes[1].xPosition) * 0.5f;
        int playerLane = playerCarTransform.position.x < laneMidpoint ? 0 : 1;
        int firstLaneInDirection = isOncoming ? 2 : 0;
        int lane = isOncoming || pair ? firstLaneInDirection + Random.Range(0, 2) : playerLane;
        float spawnZ = playerZ + Mathf.Clamp(initialSpawnDistance + extraLead, minSpawnAhead, maxSpawnAhead);
        Vector3 firstPosition = SpawnPosition(lane, spawnZ);
        if (!IsSpawnClear(firstPosition))
            return;

        float speed = isOncoming ? Random.Range(26f, 34f) : Random.Range(15f, 20f);
        GameObject secondCar = null;
        Vector3 secondPosition = default;
        int secondLane = firstLaneInDirection + 1 - (lane - firstLaneInDirection);
        if (pair)
        {
            // Check both lanes before activating either car; a blocked pair must not spawn half an encounter.
            secondCar = FindAvailableCar(firstCar);
            float stagger = Random.Range(3f, 7f);
            float secondZ = Mathf.Clamp(spawnZ + (opposingPair ? stagger : -stagger),
                playerZ + minSpawnAhead, playerZ + maxSpawnAhead);
            secondPosition = SpawnPosition(secondLane, secondZ);
            if (secondCar == null || !IsSpawnClear(secondPosition))
                return;
        }

        ActivateCar(firstCar, lane, firstPosition, speed);
        if (pair)
        {
            ActivateCar(secondCar, secondLane, secondPosition, speed + Random.Range(-1f, 1f));

            if (!opposingPair && Random.value < oncomingChance)
            {
                const int innerOpposingLane = 2;
                Vector3 oncomingPosition = SpawnPosition(innerOpposingLane, spawnZ - Random.Range(12f, 20f));
                GameObject oncomingCar = FindAvailableCar();
                if (oncomingCar != null && IsSpawnClear(oncomingPosition))
                    ActivateCar(oncomingCar, innerOpposingLane, oncomingPosition, Random.Range(26f, 34f));
            }
        }

        timeLastCarSpawned = Time.time;
        nextEncounterPlayerZ = playerZ + Random.Range(minSpawnGap, maxSpawnGap);
    }

    GameObject FindAvailableCar(GameObject excluded = null)
    {
        foreach (GameObject car in carPool)
        {
            if (car != excluded && !car.activeInHierarchy)
                return car;
        }
        return null;
    }

    Vector3 SpawnPosition(int lane, float z)
    {
        return new Vector3(Utils.TrafficLanes[lane].xPosition, spawnHeightOffset, z);
    }

    bool IsSpawnClear(Vector3 spawnPosition)
    {
        return Physics.OverlapBoxNonAlloc(
            spawnPosition,
            new Vector3(0.35f, 1f, 8f),
            overlappedCheckColliders,
            Quaternion.identity,
            otherCarsLayerMask
        ) == 0;
    }

    void ActivateCar(GameObject car, int lane, Vector3 position, float speed)
    {
        car.GetComponent<TrafficHandler>().ConfigureDirection(lane, speed);
        car.transform.position = position;
        car.SetActive(true);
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
