using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RaceCarStatusUI : MonoBehaviour
{
    [SerializeField] private TMP_Text statusText;

    private struct PartRow
    {
        public TextMeshProUGUI Name;
        public TextMeshProUGUI Condition;
        public TextMeshProUGUI Wear;
        public TextMeshProUGUI Penalty;
    }

    private RaceManager race;
    private TextMeshProUGUI summary;
    private PartRow[] rows;

    private void Start()
    {
        race = RaceManager.Instance;

        if (race == null || statusText == null)
        {
            Debug.LogError(
                "CarStatusUI: RaceManager or StatusText is missing.",
                this
            );

            return;
        }

        BuildLayout();
        race.PartsChanged += Refresh;
        race.RaceFinished += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (race != null)
        {
            race.PartsChanged -= Refresh;
            race.RaceFinished -= Refresh;
        }
    }

    public void Refresh()
    {
        if (race == null || summary == null) return;

        string caption = race.IsRaceFinished ? "FINAL PENALTY APPLIED"
            : race.IsFinalPit ? "EXPECTED FINAL PENALTY" : "NEXT TRIP PENALTY";
        float penalty = race.IsRaceFinished ? race.LastPenaltySeconds : race.CurrentPenaltySeconds;
        summary.text = $"<size=25><b>RACE CAR STATUS</b></size>\n" +
            $"<color=#B8C0CC>{caption}</color>  <size=20><b>+{penalty:0.##} s</b></size>";
        if (race.IsFinalPit)
            summary.text += $"\nExpected position: {race.PredictedFinalPosition} / {race.Competitors}";

        for (int i = 0; i < rows.Length; i++)
        {
            CarPartCondition part = race.CarParts[i];
            PartRow row = rows[i];
            int minimum = Mathf.Min(part.minWear, part.maxWear);
            int maximum = Mathf.Max(part.minWear, part.maxWear);

            string wear = maximum == 0
                ? "0%"
                : minimum == maximum
                    ? $"{minimum}%"
                    : $"{minimum}-{maximum}%";

            float severity = part.PenaltyMultiplier;
            string color = severity == 0f ? "69DE91" : severity == 0.25f ? "F2D35E"
                : severity == 0.6f ? "FFAA55" : "FF6B70";
            float maxPenalty = Mathf.Max(0f, part.maxPenaltySeconds);
            row.Name.text = part.partName;
            row.Condition.text = $"<color=#{color}>{part.condition}%</color>";
            row.Wear.text = $"<size=12><color=#B8C0CC>WEAR PER LAP</color></size>\n<b>{wear}</b>";
            row.Penalty.text = $"<size=12><color=#B8C0CC>PENALTY / MAX</color></size>\n" +
                $"<b><color=#{color}>+{part.PenaltySeconds:0.##} s</color></b>" +
                $" <color=#B8C0CC>/ {maxPenalty:0.##} s</color>";
        }
    }

    private void BuildLayout()
    {
        RectTransform root = statusText.rectTransform;
        statusText.enabled = false;
        summary = CreateText(root, "Race summary", new(0f, 0.885f), Vector2.one, 15, TextAlignmentOptions.TopLeft);
        TextMeshProUGUI legend = CreateText(root, "Condition legend", Vector2.zero, new(1f, 0.04f), 14, TextAlignmentOptions.Center);
        legend.text = "<color=#69DE91>70-100%</color>   <color=#F2D35E>40-69%</color>   " +
            "<color=#FFAA55>20-39%</color>   <color=#FF6B70>0-19%</color>";

        rows = new PartRow[race.CarParts.Length];
        for (int i = 0; i < rows.Length; i++)
        {
            float top = Mathf.Lerp(0.885f, 0.04f, (float)i / rows.Length);
            float bottom = Mathf.Lerp(0.885f, 0.04f, (float)(i + 1) / rows.Length);
            GameObject card = new("Component row", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform cardRect = (RectTransform)card.transform;
            Place(cardRect, root, new(0f, bottom), new(1f, top));
            cardRect.offsetMin = new(0f, 3f);

            Image background = card.GetComponent<Image>();
            background.color = new Color(0.126f, 0.146f, 0.18f);
            background.raycastTarget = false;

            rows[i] = new PartRow
            {
                Name = CreateText(cardRect, "Name", new(0.035f, 0.57f), new(0.74f, 0.98f), 18, TextAlignmentOptions.Left),
                Condition = CreateText(cardRect, "Condition", new(0.74f, 0.57f), new(0.965f, 0.98f), 18, TextAlignmentOptions.Right),
                Wear = CreateText(cardRect, "Wear per lap", new(0.035f, 0.04f), new(0.44f, 0.57f), 16, TextAlignmentOptions.Left),
                Penalty = CreateText(cardRect, "Penalty and maximum", new(0.46f, 0.04f), new(0.965f, 0.57f), 16, TextAlignmentOptions.Left)
            };
            rows[i].Name.fontStyle = FontStyles.Bold;
            rows[i].Condition.fontStyle = FontStyles.Bold;
        }
    }

    private TextMeshProUGUI CreateText(RectTransform parent, string label, Vector2 min, Vector2 max,
        float size, TextAlignmentOptions alignment)
    {
        var text = new GameObject(label, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        Place(text.rectTransform, parent, min, max);
        text.font = statusText.font;
        text.fontSharedMaterial = statusText.fontSharedMaterial;
        text.fontSize = size;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    private static void Place(RectTransform rect, RectTransform parent, Vector2 min, Vector2 max)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
