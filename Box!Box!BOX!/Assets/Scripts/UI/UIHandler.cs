
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIHandler : MonoBehaviour
{
    const float KilometersPerHourPerMeterPerSecond = 3.6f;
    const int SplitSegments = 4;
    const float SplitDisplaySeconds = 3f;

    static readonly string[] PositiveSplitMessages =
        { "You are doing great!", "Keep it up!", "Nice pace!", "Keep the rhythm!" };
    static readonly string[] NegativeSplitMessages =
        { "Go faster!", "You can catch up!", "Find your rhythm!", "Keep pushing!" };

    [Header("Informazioni veicolo")]
    [SerializeField] TextMeshProUGUI distanceTravelledText;
    [SerializeField] TextMeshProUGUI gearText;
    [SerializeField] GameObject upshiftIndicator;
    [SerializeField] TextMeshProUGUI speedText;
    [SerializeField] TextMeshProUGUI timerText;

    [Header("Obiettivi della corsa")]
    [SerializeField] TextMeshProUGUI targetTimeText;
    [SerializeField] TextMeshProUGUI targetDistanceText;
    [SerializeField] TextMeshProUGUI splitText;

    CarHandler playerCarHandler;
    RaceManager raceManager;
    int nextSplit = 1;
    float previousDistance;
    float previousRunTime;
    float splitHideTime;
    RectTransform progressFill;
    readonly Image[] splitMarkers = new Image[SplitSegments - 1];

    void Awake()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
            playerCarHandler = player.GetComponent<CarHandler>();
        else
            Debug.LogError("UIHandler: Player non trovato!");
    }

    void Start()
    {
        raceManager = RaceManager.Instance;

        if (raceManager == null)
        {
            Debug.LogError("UIHandler: RaceManager non trovato!");
            return;
        }

        // Visualizza gli obiettivi della corsa
        UpdateObjectives();
        BuildProgressBar();
    }

    void UpdateObjectives()
    {
        if (targetTimeText != null)
        {
            targetTimeText.text = FormatTime(raceManager.TargetTime);
        }
    }

    void BuildProgressBar()
    {
        if (targetDistanceText == null) return;

        targetDistanceText.enabled = false;
        RectTransform track = CreateProgressImage(targetDistanceText.rectTransform, "Trip progress track",
            new Color(0.23f, 0.26f, 0.32f), new Vector2(0f, 0.38f), new Vector2(1f, 0.62f)).rectTransform;
        progressFill = CreateProgressImage(track, "Progress fill", new Color(0.42f, 0.74f, 1f),
            Vector2.zero, Vector2.up).rectTransform;

        for (int i = 0; i < splitMarkers.Length; i++)
        {
            float fraction = (float)(i + 1) / SplitSegments;
            splitMarkers[i] = CreateProgressImage(track, $"Split {i + 1}", new Color(0.72f, 0.75f, 0.81f),
                new Vector2(fraction, -0.3f), new Vector2(fraction, 1.3f));
            splitMarkers[i].rectTransform.sizeDelta = new Vector2(4f, 0f);
        }
    }

    static Image CreateProgressImage(RectTransform parent, string label, Color color, Vector2 min, Vector2 max)
    {
        Image image = new GameObject(label, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        RectTransform rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    void UpdateTimer()
    {
        if (timerText == null || raceManager == null)
            return;

        timerText.text = FormatTime(raceManager.RunTime);
    }

    string FormatTime(float time)
    {
        int centiseconds = Mathf.FloorToInt(time * 100f);

        int minutes = centiseconds / 6000;
        int seconds = centiseconds / 100 % 60;
        int fraction = centiseconds % 100;

        return $"{minutes:00}:{seconds:00}:{fraction:00}";
    }

    void Update()
    {
        UpdateTimer();
        UpdateSplit();

        if (playerCarHandler == null)
            return;

        if (progressFill != null && raceManager.TargetDistance > 0)
        {
            float progress = Mathf.Clamp01(playerCarHandler.DistanceTravelled / raceManager.TargetDistance);
            progressFill.anchorMax = new Vector2(progress, 1f);
        }

        if (distanceTravelledText != null)
            distanceTravelledText.text =
                raceManager != null && raceManager.TargetDistance > 0
                    ? $"{playerCarHandler.DistanceTravelled:0} / {raceManager.TargetDistance} m"
                    : $"{playerCarHandler.DistanceTravelled:0} m";

        if (gearText != null)
        {
            if (playerCarHandler.currentGear == 0)
                gearText.text = "F";
            else
                gearText.text = playerCarHandler.currentGear.ToString();
        }

        if (speedText != null)
            speedText.text =
                Mathf.RoundToInt(playerCarHandler.CurrentSpeed * KilometersPerHourPerMeterPerSecond).ToString();
    }

    void UpdateSplit()
    {
        if (splitText == null)
            return;

        if (raceManager == null || !raceManager.IsDriving || playerCarHandler == null ||
            raceManager.TargetDistance <= 0 || raceManager.TargetTime <= 0f)
        {
            splitText.transform.parent.gameObject.SetActive(false);
            return;
        }

        float distance = playerCarHandler.DistanceTravelled;
        float runTime = raceManager.RunTime;
        float splitFraction = (float)nextSplit / SplitSegments;
        float splitDistance = raceManager.TargetDistance * splitFraction;

        if (nextSplit < SplitSegments && distance >= splitDistance)
        {
            float crossing = Mathf.InverseLerp(previousDistance, distance, splitDistance);
            float splitTime = Mathf.Lerp(previousRunTime, runTime, crossing);
            float deltaSeconds = splitTime - raceManager.TargetTime * splitFraction;
            int deltaTenths = Mathf.RoundToInt(deltaSeconds * 10f);
            bool onPace = deltaTenths <= 0;
            string[] messages = onPace ? PositiveSplitMessages : NegativeSplitMessages;
            string message = messages[(raceManager.CompletedLaps + nextSplit - 1) % messages.Length];
            string color = onPace ? "#54F78B" : "#FFC26B";
            if (splitMarkers[nextSplit - 1] != null && ColorUtility.TryParseHtmlString(color, out Color markerColor))
                splitMarkers[nextSplit - 1].color = markerColor;
            splitText.text = $"<color={color}>{deltaTenths / 10f:+0.0;-0.0;0.0} s</color>   {message}";
            splitHideTime = runTime + SplitDisplaySeconds;
            nextSplit++;
        }

        GameObject splitPanel = splitText.transform.parent.gameObject;
        bool showSplit = runTime < splitHideTime;
        if (splitPanel.activeSelf != showSplit)
            splitPanel.SetActive(showSplit);

        previousDistance = distance;
        previousRunTime = runTime;
    }

    void LateUpdate()
    {
        if (upshiftIndicator == null)
            return;

        bool showUpshift = playerCarHandler != null && playerCarHandler.CanShiftUp &&
            Time.timeScale > 0f &&
            !PauseMenuController.BlockDrivingInput &&
            (raceManager == null || !raceManager.IsRaceFinished) &&
            (SceneFader.Instance == null || !SceneFader.Instance.IsTransitioning);

        if (upshiftIndicator.activeSelf != showUpshift)
            upshiftIndicator.SetActive(showUpshift);
    }
}
