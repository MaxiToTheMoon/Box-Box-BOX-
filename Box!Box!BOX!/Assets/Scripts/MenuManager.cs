using UnityEngine;

public class MenuManager : MonoBehaviour
{
    [SerializeField] private GameObject mainButtons;
    [SerializeField] private GameObject difficultyPanel;

public void PlayGame()
{
    if (SceneFader.Instance.IsTransitioning) return;

    mainButtons.SetActive(false);
    difficultyPanel.SetActive(true);
}

public void BackToMain()
{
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
