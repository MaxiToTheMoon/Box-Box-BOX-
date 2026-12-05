
using TMPro;
using UnityEngine;

public class UIHandler : MonoBehaviour
{
    [Header("Informazioni veicolo")]
    [SerializeField] TextMeshProUGUI distanceTravelledText;
    [SerializeField] TextMeshProUGUI gearText;
    [SerializeField] TextMeshProUGUI speedText;
    [SerializeField] TextMeshProUGUI timerText;

    [Header("Obiettivi della corsa")]
    [SerializeField] TextMeshProUGUI targetTimeText;
    [SerializeField] TextMeshProUGUI targetDistanceText;

    CarHandler playerCarHandler;
    RaceManager raceManager;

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
    }

    void UpdateObjectives()
    {
        if (targetTimeText != null)
        {
            targetTimeText.text =
                FormatTime(raceManager.TargetTime);
        }

        if (targetDistanceText != null)
        {
            targetDistanceText.text =
                raceManager.TargetDistance.ToString("0000") + " m";
        }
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

        if (playerCarHandler == null)
            return;

        if (distanceTravelledText != null)
            distanceTravelledText.text =
                playerCarHandler.DistanceTravelled.ToString("0000") + " m";

        if (gearText != null)
        {
            if (playerCarHandler.currentGear == 0)
                gearText.text = "F";
            else
                gearText.text = playerCarHandler.currentGear.ToString();
        }

        if (speedText != null)
            speedText.text =
                Mathf.RoundToInt(playerCarHandler.CurrentSpeed).ToString();
    }
}