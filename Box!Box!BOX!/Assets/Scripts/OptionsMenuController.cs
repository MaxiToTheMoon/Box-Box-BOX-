using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OptionsMenuController : MonoBehaviour
{
    public GameObject audioPage, controlsPage, gameplayPage;
    public Button audioTab, controlsTab, gameplayTab, mute, showControls, defaults, back;
    public Slider master, engine, effects;
    public TMP_Text masterValue, engineValue, effectsValue;

    private void Awake()
    {
        audioTab.onClick.AddListener(() => Select(audioPage));
        controlsTab.onClick.AddListener(() => Select(controlsPage));
        gameplayTab.onClick.AddListener(() => Select(gameplayPage));
        master.onValueChanged.AddListener(v => GameSettings.Set(GameSettings.Volume.Master, v));
        engine.onValueChanged.AddListener(v => GameSettings.Set(GameSettings.Volume.Engine, v));
        effects.onValueChanged.AddListener(v => GameSettings.Set(GameSettings.Volume.Effects, v));
        mute.onClick.AddListener(GameSettings.ToggleMute);
        showControls.onClick.AddListener(GameSettings.ToggleControls);
        defaults.onClick.AddListener(GameSettings.Defaults);
    }

    private void OnEnable()
    {
        GameSettings.Changed += Refresh;
        Select(audioPage);
        Refresh();
    }

    private void OnDisable()
    {
        GameSettings.Changed -= Refresh;
        PlayerPrefs.Save();
    }

    private void Select(GameObject page)
    {
        audioPage.SetActive(page == audioPage);
        controlsPage.SetActive(page == controlsPage);
        gameplayPage.SetActive(page == gameplayPage);
        audioTab.interactable = page != audioPage;
        controlsTab.interactable = page != controlsPage;
        gameplayTab.interactable = page != gameplayPage;
    }

    private void Refresh()
    {
        Display(master, masterValue, GameSettings.Volume.Master);
        Display(engine, engineValue, GameSettings.Volume.Engine);
        Display(effects, effectsValue, GameSettings.Volume.Effects);
        mute.GetComponentInChildren<TMP_Text>().text = GameSettings.Mute ? "MUTE ALL: ON" : "MUTE ALL: OFF";
        showControls.GetComponentInChildren<TMP_Text>().text = GameSettings.ShowControls ? "SHOW COMMANDS: ON" : "SHOW COMMANDS: OFF";
    }

    private static void Display(Slider slider, TMP_Text label, GameSettings.Volume channel)
    {
        float value = GameSettings.Get(channel);
        slider.SetValueWithoutNotify(value);
        label.text = Mathf.RoundToInt(value * 100f) + "%";
    }
}
