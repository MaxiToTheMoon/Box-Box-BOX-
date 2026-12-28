using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[System.Serializable]
public class CarPartCondition
{
    public string partName;

    [Range(0, 100)] public int condition = 100;
    [Range(0, 100)] public int minWear;
    [Range(0, 100)] public int maxWear;
    [Min(0f)] public float maxPenaltySeconds = 5f;

    public float PenaltyMultiplier => condition >= 70 ? 0f
        : condition >= 40 ? 0.25f : condition >= 20 ? 0.6f : 1f;
    public float PenaltySeconds => Mathf.Max(0f, maxPenaltySeconds) * PenaltyMultiplier;

    public CarPartCondition(string partName, int minWear = 0, int maxWear = 0, float maxPenaltySeconds = 5f)
    {
        this.partName = partName;
        this.minWear = minWear;
        this.maxWear = maxWear;
        this.maxPenaltySeconds = maxPenaltySeconds;
    }

    public void ApplyWear()
    {
        int min = Mathf.Min(minWear, maxWear);
        int max = Mathf.Max(minWear, maxWear);

        int wear = Random.Range(min, max + 1);

        condition = Mathf.Max(0, condition - wear);
    }
}

public class RaceManager : MonoBehaviour
{
    public enum Difficulty { Easy, Medium, Hard }

    public static Difficulty SelectedDifficulty { get; set; } = Difficulty.Medium;

    [System.Serializable]
    private struct DifficultySettings
    {
        [Min(1)] public int participants;
        [Min(1)] public int startingPosition;
        [Min(1)] public int laps;
        [Min(1)] public int distanceMeters;
        [Min(1)] public int componentCount;
        [Min(1f)] public float targetSeconds;
        [Min(0.25f)] public float trafficSpawnInterval;

        public DifficultySettings(int participants, int startingPosition, int laps, int distanceMeters, int componentCount,
            float targetSeconds, float trafficSpawnInterval)
        {
            this.participants = participants;
            this.startingPosition = startingPosition;
            this.laps = laps;
            this.distanceMeters = distanceMeters;
            this.componentCount = componentCount;
            this.targetSeconds = targetSeconds;
            this.trafficSpawnInterval = trafficSpawnInterval;
        }
    }

    public static RaceManager Instance { get; private set; }

    public event System.Action<int, int> OnPositionChanged;
    public event System.Action RaceFinished;
    public event System.Action RaceReset;
    public event System.Action PartsChanged;

    [Header("Notification Settings")]
    [SerializeField] private RaceNotificationsUI notificationsPrefab;

    [Header("Race Settings")]
    private int totalLaps;
    [Header("Difficulty Settings")]
    [SerializeField] private DifficultySettings easy = new(20, 10, 3, 1000, 6, 50f, 2.5f);
    [SerializeField] private DifficultySettings medium = new(32, 16, 4, 1400, 10, 78f, 1.5f);
    [SerializeField] private DifficultySettings hard = new(36, 17, 6, 2000, 12, 95f, 0.75f);

    private int competitors;
    private float targetTime;
    public float TrafficSpawnInterval { get; private set; }

    [Header("Drive Timing Settings")]
    [SerializeField] private float secondsPerPosition = 10f;

    private Transform mechCar;
    private float routeStartZ;

    [Header("Car Parts Settings")]
    [SerializeField] private CarPartCondition[] carParts =
    {
        new("Engine Oil", 20, 40, 8f),
        new("Front Wing", 4, 16, 4f),
        new("Rear Wing", 3, 12, 3f),
        new("Brake Calipers", 12, 25),
        new("Seat", 1, 4, 1f),
        new("Steering Wheel", 2, 6, 2f),
        new("Pedals", 3, 8, 2f),
        new("Gearbox", 8, 18),
        new("Engine", 10, 22, 7f),
        new("Suspension", 6, 15, 4f),
        new("Helmet", 1, 3, 1f),
        new("Battery", 8, 20, 3f)
    };

    public CarPartCondition[] CarParts { get; private set; } = System.Array.Empty<CarPartCondition>();
        

    [Header("Component Deterioration Settings")]
    public UnityEvent onLapCompleted = new();

    public int CompletedLaps { get; private set; } 
    public int Position { get; private set; }
    public float DriveTime { get; private set; }
    public bool IsDriving { get; private set; }
    public float LastPenaltySeconds { get; private set; }
    public float CurrentPenaltySeconds
    {
        get
        {
            float total = 0f;
            foreach (CarPartCondition part in CarParts) total += part.PenaltySeconds;
            return total;
        }
    }
    public int PredictedFinalPosition => Mathf.Clamp(Position +
        Mathf.FloorToInt(CurrentPenaltySeconds / Mathf.Max(1f, secondsPerPosition)), 1, Competitors);

    public int TotalLaps => totalLaps;
    public int Competitors => competitors;
    public int CurrentLap => Mathf.Min(CompletedLaps + 1, totalLaps);
    public float TargetTime => targetTime;
    public float SecondsPerPosition => Mathf.Max(1f, secondsPerPosition);
    public int TargetDistance { get; private set; }

    public bool IsRaceFinished => CompletedLaps >= totalLaps;
    public bool IsFinalPit => CurrentLap == TotalLaps && !IsRaceFinished;
    public float RunTime => IsDriving ? Time.time - runStartTime : DriveTime;

    private float runStartTime;
    private float departurePenaltySeconds;
    
    private void Awake()
    {

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        DontDestroyOnLoad(gameObject);

        ResetRace();

        SceneManager.sceneLoaded += OnSceneLoaded;

        if (notificationsPrefab != null)
        {
            RaceNotificationsUI notifications = Instantiate(notificationsPrefab);
            DontDestroyOnLoad(notifications.gameObject);
            notifications.Initialize(this);
        }
        else
        {
            Debug.LogWarning("Assign Notifications Prefab on RaceManager to display notifications.", this);
        }
    }

    private void OnDestroy()
    {
        if (Instance != this) return;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }

    public void ResetRace()
    {
        if (InventoryTransfer.Instance != null)
        {
            InventoryTransfer.Instance.ClearInventory();
        }

        DifficultySettings settings = SelectedDifficulty switch
        {
            Difficulty.Easy => easy,
            Difficulty.Hard => hard,
            _ => medium
        };
        
        totalLaps = Mathf.Max(1, settings.laps);
        competitors = Mathf.Max(1, settings.participants);
        targetTime = Mathf.Max(1f, settings.targetSeconds);
        TargetDistance = settings.distanceMeters > 0 ? settings.distanceMeters : 1000;
        TrafficSpawnInterval = Mathf.Max(0.25f, settings.trafficSpawnInterval);
        secondsPerPosition = Mathf.Max(1f, secondsPerPosition);

        CompletedLaps = 0;
        Position = Mathf.Clamp(settings.startingPosition, 1, competitors);

        DriveTime = 0f;
        runStartTime = 0f;
        IsDriving = false;
        departurePenaltySeconds = 0f;
        LastPenaltySeconds = 0f;

        foreach (CarPartCondition part in carParts)
        {
            part.condition = 100;
        }

        // The serialized catalog is ordered from lowest to highest maximum penalty.
        int componentCount = settings.componentCount > 0 ? settings.componentCount : carParts.Length;
        CarParts = new CarPartCondition[Mathf.Min(componentCount, carParts.Length)];
        System.Array.Copy(carParts, CarParts, CarParts.Length);

        RaceReset?.Invoke();
        PartsChanged?.Invoke();
    }

    // Call after a replacement has actually been fitted; consume its inventory item only on success.
    public bool TryRepairPart(string partName) => TryRepairPart(partName, 100);

    public bool TryRepairPart(string partName, int targetCondition)
    {
        CarPartCondition part = GetRepairablePart(partName);
        if (part == null || targetCondition <= part.condition || targetCondition > 100)
            return false;

        part.condition = targetCondition;
        PartsChanged?.Invoke();
        return true;
    }

    public CarPartCondition GetRepairablePart(string partName)
    {
        if (string.IsNullOrWhiteSpace(partName) || IsDriving || IsRaceFinished ||
            SceneManager.GetActiveScene().name != "PitScene" ||
            (SceneFader.Instance != null && SceneFader.Instance.IsTransitioning)) return null;

        CarPartCondition part = FindActivePart(partName);
        return part != null && part.condition < 100 ? part : null;
    }

    public bool HasActivePart(string partName) => FindActivePart(partName) != null;

    private CarPartCondition FindActivePart(string partName)
    {
        if (string.IsNullOrWhiteSpace(partName)) return null;

        string normalized = partName.Replace('_', ' ').Trim();
        if (string.Equals(normalized, "Brakes", System.StringComparison.OrdinalIgnoreCase))
            normalized = "Brake Calipers";
        foreach (CarPartCondition part in CarParts)
        {
            if (!string.Equals(part.partName, normalized, System.StringComparison.OrdinalIgnoreCase)) continue;
            return part;
        }
        return null;
    }

    public void FinishRaceFromPit()
    {
        if (!IsFinalPit || IsDriving ||
            SceneManager.GetActiveScene().name != "PitScene" ||
            (SceneFader.Instance != null && SceneFader.Instance.IsTransitioning))
            return;

        LastPenaltySeconds = CurrentPenaltySeconds;
        // No supply trip on the last lap: only the remaining component penalty applies.
        UpdateRacePosition(targetTime + LastPenaltySeconds);
        CompletedLaps = totalLaps;
        IsDriving = false;
        RaceFinished?.Invoke();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "ShopScene" && IsDriving)
        {
            CompleteSupplyRun();
        }

        IsDriving = scene.name == "DrivingScene" && !IsRaceFinished && !IsFinalPit;

        mechCar = null;

        if (IsDriving)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");

            if (player == null)
            {
                Debug.LogError("Player object not found in the scene.");
                IsDriving = false;
                return;
            }

            mechCar = player.transform;
            routeStartZ = mechCar.position.z;
            runStartTime = Time.time;
            DriveTime = 0f;
            departurePenaltySeconds = CurrentPenaltySeconds;
        }
    }

    private bool CompleteSupplyRun()
    {
        if (!IsDriving || IsRaceFinished || IsFinalPit) return false;

        DriveTime = Time.time - runStartTime;
        IsDriving = false;

        int previousPosition = Position;

        LastPenaltySeconds = departurePenaltySeconds;
        UpdateRacePosition(DriveTime + LastPenaltySeconds);
        CompletedLaps++;

        foreach (CarPartCondition part in CarParts)
        {
            part.ApplyWear();
        }

        onLapCompleted.Invoke();
        PartsChanged?.Invoke();

        OnPositionChanged?.Invoke(previousPosition, Position);
        return true;
    }

    public int GetPositionGain(float timeDifference)
    {
        // Count only full intervals, both ahead of and behind the target.
        int positionChange = (int)(timeDifference / SecondsPerPosition);
        return Position - Mathf.Clamp(Position + positionChange, 1, Competitors);
    }

    private void UpdateRacePosition(float evaluatedTime)
    {
        Position -= GetPositionGain(evaluatedTime - targetTime);
    }

    private void Update()
    {
        if (PauseMenuController.IsPaused || !IsDriving || mechCar == null) return;

        float distance = mechCar.position.z - routeStartZ;

        if (distance < TargetDistance) return;

        if (CompleteSupplyRun() && !IsRaceFinished)
        {
            SceneFader.Instance.LoadScene("ShopScene");
        }
    }
}
