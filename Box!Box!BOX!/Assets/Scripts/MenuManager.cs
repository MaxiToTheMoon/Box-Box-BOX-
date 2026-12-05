using UnityEngine;

public class MenuManager : MonoBehaviour
{
    [SerializeField] private GameObject mainButtons;
    [SerializeField] private GameObject difficultyPanel;
    [SerializeField] private GameObject creditsPanel;

    public void ShowCredits()
    {
        mainButtons.SetActive(false);
        creditsPanel.SetActive(true);
    }

    public void OpenCreditLink(string url) => Application.OpenURL(url);

public void PlayGame()
{
    if (SceneFader.Instance.IsTransitioning) return;

    mainButtons.SetActive(false);
    difficultyPanel.SetActive(true);
}

public void BackToMain()
{
    creditsPanel.SetActive(false);
    difficultyPanel.SetActive(false);
    mainButtons.SetActive(true);
}

public void PlayEasy()   => StartRace(RaceManager.Difficulty.Easy);
public void PlayMedium() => StartRace(RaceManager.Difficulty.Medium);
public void PlayHard()   => StartRace(RaceManager.Difficulty.Hard);

private void StartRace(RaceManager.Difficulty difficulty)
{
    if (SceneFader.Instance.IsTransitioning) return;

    RaceManager.SelectedDifficulty = difficulty;
    Time.timeScale = 1f;

    if (RaceManager.Instance != null)
        RaceManager.Instance.ResetRace();

    SceneFader.Instance.LoadScene("PitScene");
}
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
