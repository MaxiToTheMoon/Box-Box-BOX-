using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

internal sealed class HowToPlayGuide
{
    public GameObject BackButton { get; }
    private readonly GameObject panel;
    private readonly Button template;
    private readonly TMP_Text heading;
    private readonly TMP_Text instructions;
    private readonly RawImage photo;
    private readonly AspectRatioFitter aspect;
    private readonly RectTransform arrow;
    private readonly Button previous;
    private readonly Button next;
    private int page;

    private static readonly (string title, string photo, Vector2 arrowTip, float arrowAngle, string instructions)[] Pages =
    {
        ("Start at the Pits", "PitScene", new Vector2(.89f,.065f), -25f, "You start in the pits. Check <b>Car Status</b>, then select <b>GO!</b> to take the supply car out while your team races.\n<b>Easy:</b> 3 laps / 6 parts   <b>Medium:</b> 4 laps / 10 parts   <b>Hard:</b> 6 laps / 12 parts"),
        ("Driving", "DrivingScene", new Vector2(.91f,.86f), 25f, "Steer with <b>A/D or Left/Right</b>. Reach the distance target to enter the shop; splits show time ahead or behind.\nPress <b>R</b> to self-destruct and respawn, or <b>P</b> to pause. Enable <b>Show commands</b> in Options to keep the controls visible."),
        ("Gear Shifting", "DrivingScene", new Vector2(.85f,.075f), -28f, "<b>W or Up:</b> accelerate   <b>S, Down or Space:</b> brake\n<b>Left Shift:</b> engage first gear or shift up when the green arrow lights up. Gears drop automatically as you slow."),
        ("Parts Shop", "ShopScene", new Vector2(.82f,.57f), 12f, "The shelves carry only parts listed in <b>Car Status</b>. Drag the spares you need into the trunk: <b>4 slots on Easy, 6 on Medium and Hard</b>. Select <b>BOX!</b> to return to the pits."),
        ("Back at the Pits", "PitScene", new Vector2(.638f,.404f), 143f, "Drag a matching spare from the trunk or pit inventory onto the car to start a repair. Store unused spares in the pit inventory."),
        ("Fix a Part", "RepairMinigame", new Vector2(.5f,.5f), 0f, "Press <b>FIX</b> when the marker reaches the green zone for the best repair: orange <b>39%</b>, yellow <b>69%</b>, green <b>100%</b>. Only improvements are offered. If 100% is the only result, press <b>FIX</b> to confirm."),
        ("Check the Repair", "RepairResult", new Vector2(.5f,.36f), 0f, "The result shows the repaired part and its condition before and after. A successful fix consumes the spare; <b>CANCEL</b> leaves both the part and the spare unchanged."),
        ("Component Wear", "PitScene", new Vector2(.177f,.779f), 158f, "Parts wear after each supply run. <b>Wear per lap</b> shows the possible loss; <b>Penalty / Max</b> shows the current and worst-case time cost.\nAt 70% condition or higher there is no penalty. It increases below 70%, 40% and 20%."),
        ("Race Progression", "PitScene", new Vector2(.57f,.93f), 32f, "Repeat the supply loop until the final lap. Drive time plus departure penalties is compared with the target: each full <b>GAP</b> (5 s) gains or costs one place.\nOn the final lap, repair before selecting <b>FINISH THE RACE</b>: only remaining penalties count.")
    };

    internal HowToPlayGuide(Transform parent, Button buttonTemplate, UnityAction backAction)
    {
        template = buttonTemplate;
        panel = new GameObject("How to play", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        Place(panel, 0, 0, 1, 1);
        panel.GetComponent<Image>().color = new Color(.035f, .05f, .07f, .98f);
        heading = Label("Heading", .05f, .88f, .95f, .98f, 48);
        instructions = Label("Instructions", .09f, .16f, .91f, .35f, 30);

        var frame = new GameObject("Screenshot frame", typeof(RectTransform));
        frame.transform.SetParent(panel.transform, false);
        Place(frame, .07f, .36f, .93f, .86f);
        var image = new GameObject("Scene screenshot", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        image.transform.SetParent(frame.transform, false);
        photo = image.GetComponent<RawImage>();
        photo.raycastTarget = false;
        aspect = image.GetComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        var marker = new GameObject("Guide arrow", typeof(RectTransform), typeof(RawImage));
        arrow = (RectTransform)marker.transform;
        arrow.SetParent(photo.transform, false);
        arrow.pivot = new Vector2(1f, .5f);
        var arrowImage = marker.GetComponent<RawImage>();
        arrowImage.texture = Resources.Load<Texture2D>("HowToPlay/Arrow");
        arrowImage.raycastTarget = false;

        var back = CloneButton(panel.transform, "Back", backAction);
        BackButton = back.gameObject;
        previous = CloneButton(panel.transform, "<  Prev", () => Show(page - 1));
        next = CloneButton(panel.transform, "Next  >", () => Show(page + 1));
        PositionButton(back, .18f);
        PositionButton(previous, .58f);
        PositionButton(next, .82f);
        panel.SetActive(false);
    }

    private void Show(int index)
    {
        page = Mathf.Clamp(index, 0, Pages.Length - 1);

        panel.SetActive(true);
        var step = Pages[page];
        heading.text = $"{page + 1} / {Pages.Length}   {step.title}";
        instructions.text = step.instructions;
        photo.texture = Resources.Load<Texture2D>("HowToPlay/" + step.photo)
            ?? Resources.Load<Texture2D>("HowToPlay/PitScene");
        if (photo.texture != null) aspect.aspectRatio = (float)photo.texture.width / photo.texture.height;
        // Size and position the annotation relative to the fitted photo, not the canvas.
        Vector2 arrowSize = new Vector2(.14f, .14f * aspect.aspectRatio * .4f);
        arrow.gameObject.SetActive(step.arrowAngle != 0f);
        arrow.anchorMin = step.arrowTip - new Vector2(arrowSize.x, arrowSize.y * .5f);
        arrow.anchorMax = step.arrowTip + new Vector2(0f, arrowSize.y * .5f);
        arrow.sizeDelta = arrow.anchoredPosition = Vector2.zero;
        arrow.localRotation = Quaternion.Euler(0f, 0f, step.arrowAngle);
        previous.interactable = page > 0;
        next.interactable = page < Pages.Length - 1;
    }

    public void SetVisible(bool visible)
    {
        if (visible) Show(0);
        else panel.SetActive(false);
    }

    private Button CloneButton(Transform parent, string caption, UnityAction action)
    {
        var button = Object.Instantiate(template, parent);
        button.name = caption;
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);
        var label = button.GetComponentInChildren<TMP_Text>();
        label.enableAutoSizing = false;
        label.text = caption.ToUpperInvariant();
        return button;
    }

    private TMP_Text Label(string name, float left, float bottom, float right, float top, float size)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(panel.transform, false);
        Place(obj, left, bottom, right, top);
        var label = obj.GetComponent<TextMeshProUGUI>();
        label.font = template.GetComponentInChildren<TMP_Text>().font;
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSize = size;
        label.fontSizeMin = size * .85f;
        label.fontSizeMax = size;
        label.raycastTarget = false;
        return label;
    }

    private static void PositionButton(Button button, float horizontalAnchor)
    {
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(horizontalAnchor, .085f);
        rect.anchoredPosition = Vector2.zero;
        // Keep the cloned home button dimensions instead of stretching its background.
    }

    private static void Place(GameObject obj, float left, float bottom, float right, float top)
    {
        var rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}

