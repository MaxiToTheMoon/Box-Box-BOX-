using UnityEngine;
using TMPro;

public class RaceHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text positionText;
    [SerializeField] private TMP_Text lapText;
    private TMP_Text gapText;

    private void Awake()
    {
        gapText = Instantiate(lapText, lapText.transform.parent, false);
        gapText.name = "GapText";
        Vector2 columnSpacing = lapText.rectTransform.anchoredPosition - positionText.rectTransform.anchoredPosition;
        gapText.rectTransform.anchoredPosition = lapText.rectTransform.anchoredPosition + new Vector2(columnSpacing.x, 0f);
    }

    void Update()
    {
        RaceManager race = RaceManager.Instance;

        if (race==null)
            return;

        positionText.SetText(
            "<size=22>POSITION</size>\n<b>{0}° / {1}</b>",
            race.Position,
            race.Competitors
        );

        lapText.SetText(
            "<size=22>LAP</size>\n<b>{0} / {1}</b>",
            race.CurrentLap,
            race.TotalLaps
        );

        gapText.SetText("<size=22>GAP</size>\n<b>{0:1} s</b><size=18> / POS</size>", race.SecondsPerPosition);
    }
}
