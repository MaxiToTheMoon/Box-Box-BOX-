using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenuController : MonoBehaviour
{
    private enum Screen { Closed, Pause, Options, Guide, Restart, Leave }

    public Button resume, restart, options, instructions, mainMenu, confirm, cancel;
    public GameObject pausePanel, confirmation, drivingHint;
    public TMP_Text confirmText;
    public OptionsMenuController settings;
    public static bool IsPaused { get; private set; }
    private static int resumeFrame = -1;
    public static bool BlockDrivingInput => IsPaused || resumeFrame == Time.frameCount;

    private Screen current;
    private InputAction pauseAction;
    private float previousScale;
    private bool ownsPause;
    private bool inHome;
    private bool driving;
    private float hintTimeRemaining;
    private RaceManager race;
    private GameObject homeButtons;
    private GameObject priorSelection;
    private HowToPlayGuide guide;
    private readonly List<CanvasGroup> disabledGroups = new();
    private readonly List<CanvasGroup> addedGroups = new();

    private void Awake()
    {
        string scene = gameObject.scene.name;
        inHome = scene == "MainMenu";
        driving = scene == "DrivingScene";
        guide = new HowToPlayGuide(transform, resume, Back);
        pausePanel.SetActive(false);
        confirmation.SetActive(false);
        settings.gameObject.SetActive(false);
        resume.onClick.AddListener(Back);
        options.onClick.AddListener(OpenOptions);
        instructions.onClick.AddListener(OpenGuide);
        restart.onClick.AddListener(() => Show(Screen.Restart));
        mainMenu.onClick.AddListener(() => Show(Screen.Leave));
        cancel.onClick.AddListener(Back);
        confirm.onClick.AddListener(Confirm);
        settings.back.onClick.AddListener(Back);
        pauseAction = new InputAction("Pause or back", binding: "<Keyboard>/p");
        pauseAction.performed += OnPauseKey;
        pauseAction.Enable();
        GameSettings.Changed += RefreshHint;
        RefreshHint();
    }

    private void Start()
    {
        race = RaceManager.Instance;
        if (driving && (race == null || race.CompletedLaps == 0))
        {
            hintTimeRemaining = 5f;
            RefreshHint();
        }
    }

    private void Update()
    {
        if (!driving || hintTimeRemaining <= 0f || current != Screen.Closed ||
            (SceneFader.Instance != null && SceneFader.Instance.IsTransitioning))
            return;

        hintTimeRemaining -= Time.deltaTime;
        if (hintTimeRemaining <= 0f)
            RefreshHint();
    }

    public void BindHome(GameObject buttons)
    {
        homeButtons = buttons;
    }

    private void OnPauseKey(InputAction.CallbackContext context)
    {
        if (SceneFader.Instance.IsTransitioning) return;
        if (current != Screen.Closed) Back();
        else if (!inHome) OpenPause();
    }

    public void OpenPause()
    {
        if (inHome || current != Screen.Closed || Time.timeScale <= 0f || SceneFader.Instance.IsTransitioning ||
            (race != null && race.IsRaceFinished)) return;
        previousScale = Time.timeScale;
        ownsPause = IsPaused = true;
        Time.timeScale = 0f;
        GameAudioSettings.PauseGameplay(true);
        foreach (var drag in FindObjectsByType<InventoryDragController>(FindObjectsSortMode.None))
            drag.EndDrag();
        Show(Screen.Pause);
    }

    public void OpenOptions() => Show(Screen.Options);
    public void OpenGuide() => Show(Screen.Guide);

    private void Show(Screen target)
    {
        if (current == Screen.Closed && target != Screen.Closed)
        {
            priorSelection = EventSystem.current?.currentSelectedGameObject;
            BlockBackground();
        }
        current = target;
        if (inHome && homeButtons != null) homeButtons.SetActive(target == Screen.Closed);
        pausePanel.SetActive(target == Screen.Pause);
        settings.gameObject.SetActive(target == Screen.Options);
        guide.SetVisible(target == Screen.Guide);
        confirmation.SetActive(target == Screen.Restart || target == Screen.Leave);
        confirmText.text = target == Screen.Restart ? "Restart this run?\nLap progress, spares and repairs will be lost." :
            "Return to the main menu?\nYour current run will be lost.";
        RefreshHint();
        if (target == Screen.Closed) RestoreBackground();
        GameObject focus = target switch
        {
            Screen.Pause => resume.gameObject,
            Screen.Options => settings.master.gameObject,
            Screen.Guide => guide.BackButton,
            Screen.Restart or Screen.Leave => cancel.gameObject,
            _ => priorSelection
        };
        EventSystem.current?.SetSelectedGameObject(focus);
    }

    // A raycast shield alone cannot stop keyboard Submit on a selected background button.
    private void BlockBackground()
    {
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!canvas.isRootCanvas || canvas.transform == transform || canvas.sortingOrder >= 32767) continue;
            var group = canvas.GetComponent<CanvasGroup>();
            if (!group)
            {
                group = canvas.gameObject.AddComponent<CanvasGroup>();
                addedGroups.Add(group);
            }
            if (group.interactable)
            {
                group.interactable = false;
                disabledGroups.Add(group);
            }
        }
    }

    private void RestoreBackground()
    {
        foreach (var group in disabledGroups) if (group) group.interactable = true;
        foreach (var group in addedGroups) if (group) Destroy(group);
        disabledGroups.Clear();
        addedGroups.Clear();
    }

    private void RefreshHint() => drivingHint.SetActive(driving && current == Screen.Closed &&
        (hintTimeRemaining > 0f || GameSettings.ShowControls));

    public void Back()
    {
        if (current == Screen.Closed) return;
        if (ownsPause && current != Screen.Pause) { Show(Screen.Pause); return; }
        ReleasePause();
        Show(Screen.Closed);
    }

    private void ReleasePause()
    {
        if (!ownsPause) return;
        ownsPause = IsPaused = false;
        resumeFrame = Time.frameCount;
        Time.timeScale = previousScale;
        GameAudioSettings.PauseGameplay(false);
    }

    private void Confirm()
    {
        if (SceneFader.Instance.IsTransitioning || (current != Screen.Restart && current != Screen.Leave)) return;
        bool startAgain = current == Screen.Restart;
        // Hold the freeze through the fade-out. Scene unload releases it before the next scene starts.
        if (race != null) race.ResetRace();
        SceneFader.Instance.LoadScene(startAgain ? "PitScene" : "MainMenu");
    }

    private void OnDestroy()
    {
        GameSettings.Changed -= RefreshHint;
        if (pauseAction != null) { pauseAction.performed -= OnPauseKey; pauseAction.Dispose(); }
        ReleasePause();
        RestoreBackground();
    }
}
