using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PitRepairMinigame : MonoBehaviour
{
    private readonly struct Zone
    {
        public readonly float End;
        public readonly int Condition;
        public readonly Color32 Color;

        public Zone(float end, int condition, Color32 color)
        {
            End = end;
            Condition = condition;
            Color = color;
        }
    }

    private static readonly Color32 PanelColor = new(15, 18, 23, 247);
    private static readonly Color32 BorderColor = new(62, 70, 83, 255);
    private static readonly Color32 Orange = new(255, 170, 85, 255);
    private static readonly Color32 Yellow = new(242, 211, 94, 255);
    private static readonly Color32 Green = new(105, 222, 145, 255);

    private static readonly Zone[] AllZones =
    {
        new(0.25f, 39, Orange), new(0.40f, 69, Yellow), new(0.60f, 100, Green),
        new(0.75f, 69, Yellow), new(1f, 39, Orange)
    };

    private static readonly Zone[] ImprovedZones =
    {
        new(0.375f, 69, Yellow), new(0.625f, 100, Green), new(1f, 69, Yellow)
    };

    private static readonly Zone[] FullRepair = { new(1f, 100, Green) };
    private const float ResultDuration = 2.4f;
    private const float SweepSeconds = 0.72f;
    private const float ResultFadeDuration = 0.3f;

    private InventorySlot sourceSlot;
    private Item spare;
    private CarPartCondition part;
    private int startingCondition;
    private Zone[] zones;
    private float elapsed;
    private float needlePosition;
    private float resultTime;

    private TMP_FontAsset font;
    private RectTransform layer;
    private GameObject modal;
    private TextMeshProUGUI partTitle;
    private TextMeshProUGUI prompt;
    private RectTransform needle;
    private readonly UnityEngine.UI.Image[] bands = new UnityEngine.UI.Image[AllZones.Length];
    private readonly TextMeshProUGUI[] bandLabels = new TextMeshProUGUI[AllZones.Length];
    private UnityEngine.UI.Button fitButton;
    private CanvasGroup result;
    private TextMeshProUGUI resultPart;
    private TextMeshProUGUI resultTitle;
    private TextMeshProUGUI resultValues;

    public bool TryOpen(InventorySlot slot, TMP_FontAsset repairFont)
    {
        if (!isActiveAndEnabled || spare != null || slot == null || slot.item == null ||
            PauseMenuController.IsPaused)
            return false;

        RaceManager race = RaceManager.Instance;
        CarPartCondition candidate = race != null ? race.GetRepairablePart(slot.item.itemName) : null;
        if (candidate == null) return false;

        if (layer == null)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return false;
            font = repairFont;
            CreateUI(canvas.rootCanvas);
        }

        sourceSlot = slot;
        spare = slot.item;
        part = candidate;
        startingCondition = part.condition;
        zones = startingCondition < 39 ? AllZones : startingCondition < 69 ? ImprovedZones : FullRepair;
        elapsed = 0f;
        SetNeedle(0f);
        partTitle.text = part.partName.ToUpperInvariant();
        prompt.text = zones.Length == 1
            ? $"{startingCondition}% condition  ·  Press FIX to restore to 100%"
            : $"{startingCondition}% condition  ·  Stop the marker to fix the part";
        LayoutZones();
        result.gameObject.SetActive(false);
        modal.SetActive(true);
        fitButton.Select();
        return true;
    }

    // Sample input against the marker that was actually drawn, then advance for the next frame.
    private void LateUpdate()
    {
        if (spare != null)
        {
            if (!IsAttemptValid())
            {
                CloseAttempt();
            }
            else if (!PauseMenuController.IsPaused && zones.Length > 1)
            {
                elapsed += Time.deltaTime;
                SetNeedle(Mathf.PingPong(elapsed / SweepSeconds, 1f));
            }
        }

        if (result == null || !result.gameObject.activeSelf || PauseMenuController.IsPaused)
            return;

        resultTime -= Time.deltaTime;
        result.alpha = Mathf.Clamp01(resultTime / ResultFadeDuration);
        if (resultTime <= 0f) result.gameObject.SetActive(false);
    }

    private bool IsAttemptValid()
    {
        RaceManager race = RaceManager.Instance;
        return sourceSlot != null && sourceSlot.item == spare && race != null &&
            race.GetRepairablePart(spare.itemName) == part && part.condition == startingCondition;
    }

    private void Confirm()
    {
        if (spare == null || PauseMenuController.IsPaused) return;
        if (!IsAttemptValid())
        {
            CloseAttempt();
            return;
        }

        Zone selected = zones[zones.Length - 1];
        foreach (Zone zone in zones)
        {
            if (needlePosition >= zone.End) continue;
            selected = zone;
            break;
        }

        InventorySlot slot = sourceSlot;
        string partName = spare.itemName;
        string displayName = part.partName;
        CloseAttempt();
        if (!RaceManager.Instance.TryRepairPart(partName, selected.Condition)) return;

        slot.Clear();
        resultPart.text = displayName.ToUpperInvariant();
        resultTitle.text = selected.Condition switch
        {
            39 => "QUICK FIX",
            69 => "SOLID FIX",
            _ => zones.Length == 1 ? "FULLY RESTORED" : "PERFECT FIX"
        };
        resultTitle.color = selected.Color;
        resultValues.text = $"{startingCondition}% → {selected.Condition}%";
        resultTime = ResultDuration;
        result.alpha = 1f;
        result.gameObject.SetActive(true);
    }

    private void CloseAttempt()
    {
        sourceSlot = null;
        spare = null;
        part = null;
        if (modal != null) modal.SetActive(false);
    }

    private void OnDisable()
    {
        CloseAttempt();
        if (result != null) result.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (layer != null) Destroy(layer.gameObject);
    }

    private void SetNeedle(float position)
    {
        needlePosition = position;
        needle.anchorMin = new Vector2(position, 0f);
        needle.anchorMax = new Vector2(position, 1f);
        needle.offsetMin = new Vector2(-2f, -5f);
        needle.offsetMax = new Vector2(2f, 5f);
    }

    private void LayoutZones()
    {
        float start = 0f;
        for (int i = 0; i < bands.Length; i++)
        {
            bands[i].gameObject.SetActive(i < zones.Length);
            if (i >= zones.Length) continue;

            Zone zone = zones[i];
            Place(bands[i].rectTransform, new Vector2(start, 0f), new Vector2(zone.End, 1f),
                Vector2.zero, Vector2.zero);
            bands[i].color = zone.Color;
            bandLabels[i].text = $"{zone.Condition}%";
            start = zone.End;
        }
        needle.gameObject.SetActive(zones.Length > 1);
    }

    private void CreateUI(Canvas root)
    {
        layer = new GameObject("PitRepairUI", typeof(RectTransform), typeof(Canvas),
            typeof(GraphicRaycaster)).GetComponent<RectTransform>();
        layer.gameObject.layer = root.gameObject.layer;
        layer.SetParent(root.transform, false);
        Place(layer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Canvas canvas = layer.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingLayerID = root.sortingLayerID;
        canvas.sortingOrder = root.sortingOrder + 1;

        UnityEngine.UI.Image shade = AddImage(layer, "Modal", new Color32(0, 0, 0, 155));
        shade.raycastTarget = true;
        modal = shade.gameObject;
        RectTransform frame = AddImage(shade.rectTransform, "Frame", BorderColor).rectTransform;
        Vector2 center = new(0.5f, 0.5f);
        Place(frame, center, center, new Vector2(-300f, -124f), new Vector2(300f, 124f));
        RectTransform panel = AddImage(frame, "Panel", PanelColor).rectTransform;
        Place(panel, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));

        partTitle = AddLabel(panel, "Part", 40f, Color.white);
        Place(partTitle.rectTransform, Vector2.up, Vector2.one, new Vector2(24f, -70f), new Vector2(-24f, -15f));
        prompt = AddLabel(panel, "Instructions", 23f, new Color32(209, 218, 228, 255));
        Place(prompt.rectTransform, Vector2.up, Vector2.one, new Vector2(24f, -106f), new Vector2(-24f, -68f));
        RectTransform bar = AddImage(panel, "TimingBar", BorderColor).rectTransform;
        Place(bar, Vector2.up, Vector2.one, new Vector2(32f, -150f), new Vector2(-32f, -118f));
        for (int i = 0; i < bands.Length; i++)
        {
            bands[i] = AddImage(bar, "Band", Color.white);
            bandLabels[i] = AddLabel(bands[i].rectTransform, "Quality", 21f, PanelColor);
        }
        needle = AddImage(bar, "Marker", Color.white).rectTransform;
        needle.gameObject.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;

        fitButton = AddButton<FitPressButton>(panel, "FIX", new Vector2(8f, 20f), new Vector2(168f, 70f), Confirm);
        UnityEngine.UI.Button cancel = AddButton<UnityEngine.UI.Button>(panel, "CANCEL", new Vector2(-168f, 20f),
            new Vector2(-8f, 70f), CloseAttempt);
        fitButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = cancel };
        cancel.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = fitButton };
        modal.SetActive(false);

        // Float above the pit inventory, centered beneath the car and clear of the GO button.
        RectTransform strip = AddImage(layer, "RepairResult", PanelColor).rectTransform;
        Vector2 resultAnchor = new(0.5f, 0.30f);
        Place(strip, resultAnchor, resultAnchor, new Vector2(-195f, 14f), new Vector2(195f, 138f));
        result = strip.gameObject.AddComponent<CanvasGroup>();
        result.interactable = false;
        result.blocksRaycasts = false;
        resultPart = AddLabel(strip, "RepairedPart", 24f, new Color32(209, 218, 228, 255));
        Place(resultPart.rectTransform, Vector2.up, Vector2.one, new Vector2(12f, -38f), new Vector2(-12f, -8f));
        resultTitle = AddLabel(strip, "Outcome", 26f, Color.white);
        Place(resultTitle.rectTransform, Vector2.up, Vector2.one, new Vector2(16f, -70f), new Vector2(-16f, -38f));
        resultValues = AddLabel(strip, "Condition", 40f, Color.white);
        Place(resultValues.rectTransform, Vector2.zero, Vector2.right, new Vector2(16f, 8f), new Vector2(-16f, 54f));
        result.gameObject.SetActive(false);
    }

    private T AddButton<T>(RectTransform parent, string label,
        Vector2 min, Vector2 max, UnityEngine.Events.UnityAction click) where T : UnityEngine.UI.Button
    {
        UnityEngine.UI.Image image = AddImage(parent, label, new Color32(188, 25, 37, 255));
        Vector2 anchor = new(0.5f, 0f);
        Place(image.rectTransform, anchor, anchor, min, max);
        image.raycastTarget = true;
        T button = image.gameObject.AddComponent<T>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.82f, 0.82f, 0.82f);
        colors.pressedColor = new Color(0.65f, 0.65f, 0.65f);
        button.colors = colors;
        button.onClick.AddListener(click);
        AddLabel(image.rectTransform, "Label", 27f, Color.white).text = label;
        return button;
    }

    private static UnityEngine.UI.Image AddImage(RectTransform parent, string name, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image))
            .GetComponent<UnityEngine.UI.Image>();
        image.gameObject.layer = parent.gameObject.layer;
        image.rectTransform.SetParent(parent, false);
        Place(image.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private TextMeshProUGUI AddLabel(RectTransform parent, string name, float size, Color color)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        label.gameObject.layer = parent.gameObject.layer;
        label.rectTransform.SetParent(parent, false);
        Place(label.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        if (font != null) label.font = font;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    private static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}
