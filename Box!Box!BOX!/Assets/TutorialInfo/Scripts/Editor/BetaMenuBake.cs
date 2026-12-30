using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class BetaMenuBake
{
    static TMP_FontAsset font;
    static GameObject buttonPrefab;
    static readonly Color Red = new Color32(188,25,37,255);
    static readonly Color Dark = new Color32(15,18,23,247);
    static readonly Color Track = new Color32(57,62,70,255);

    static GameObject Box(string name, Transform parent, float l, float b, float r, float t)
    {
        var o = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)o.transform;
        rect.SetParent(parent,false);
        rect.anchorMin = new Vector2(l,b); rect.anchorMax = new Vector2(r,t);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        o.layer = 5;
        return o;
    }
    static Image Paint(GameObject o, Color color)
    {
        var image = o.AddComponent<Image>(); image.color = color; return image;
    }
    static TMP_Text Text(Transform parent,string name,string value,float l,float b,float r,float t,int size)
    {
        var label=Box(name,parent,l,b,r,t).AddComponent<TextMeshProUGUI>();
        label.font=font;label.fontSize=size;label.fontSizeMin=size*.7f;label.fontSizeMax=size;label.enableAutoSizing=true;
        label.color=Color.white;label.alignment=TextAlignmentOptions.Center;label.text=value;label.raycastTarget=false;
        return label;
    }
    static Button Button(Transform parent,string name,float l,float b,float r,float t)
    {
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(buttonPrefab,parent);
        obj.name=name;
        var rect=(RectTransform)obj.transform;
        rect.anchorMin=new Vector2(l,b);rect.anchorMax=new Vector2(r,t);
        rect.offsetMin=rect.offsetMax=Vector2.zero;
        obj.GetComponentInChildren<TMP_Text>().text=name.ToUpperInvariant();
        PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        PrefabUtility.RecordPrefabInstancePropertyModifications(rect);
        PrefabUtility.RecordPrefabInstancePropertyModifications(obj.GetComponentInChildren<TMP_Text>());
        return obj.GetComponent<Button>();
    }
    static void CopyHomeButton()
    {
        var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene("Assets/Scenes/MainMenu.unity");
        try
        {
            foreach(var root in scene.GetRootGameObjects())
            foreach(var candidate in root.GetComponentsInChildren<Button>(true))
            {
                if(candidate.name!="CreditsButton")continue;
                var copy=Object.Instantiate(candidate);
                copy.name="MenuButton";
                copy.onClick=new UnityEngine.UI.Button.ButtonClickedEvent();
                buttonPrefab=PrefabUtility.SaveAsPrefabAsset(copy.gameObject,"Assets/Prefabs/MenuButton.prefab");
                Object.DestroyImmediate(copy.gameObject);
                return;
            }
            throw new System.InvalidOperationException("Home button not found");
        }
        finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);}
    }
    static GameObject Panel(Transform parent,string title)
    {
        var panel=Box(title,parent,0,0,1,1);Paint(panel,Dark);
        Text(panel.transform,"Title",title.ToUpperInvariant(),.10f,.84f,.90f,.96f,58);
        Paint(Box("Redline",panel.transform,.35f,.83f,.65f,.838f),Red);
        return panel;
    }
    static Slider Volume(Transform parent,string caption,float y,out TMP_Text percent)
    {
        Text(parent,caption,caption,.02f,y,.34f,y+.16f,32);
        var row=Box(caption+" slider",parent,.36f,y+.025f,.83f,y+.135f);
        Paint(row,new Color(0,0,0,0));
        Paint(Box("Rail",row.transform,0,.36f,1,.64f),Track);
        var fillArea=Box("Fill area",row.transform,.02f,.36f,.98f,.64f);
        var fill=Paint(Box("Fill",fillArea.transform,0,0,1,1),Red);
        var area=Box("Handle area",row.transform,.02f,0,.98f,1);
        var handle=Paint(Box("Handle",area.transform,0,.08f,0,.92f),Color.white);
        handle.rectTransform.sizeDelta=new Vector2(18,0);
        var slider=row.AddComponent<Slider>();slider.fillRect=fill.rectTransform;slider.handleRect=handle.rectTransform;
        slider.targetGraphic=handle;slider.value=1;
        percent=Text(parent,caption+" value","100%",.84f,y,.98f,y+.16f,30);return slider;
    }
    public static string Build()
    {
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath("d616a96cdc8058f4cb3f6ffdd414db58"));
        CopyHomeButton();
        var root=Box("RaceMenus",null,0,0,1,1);
        var canvas=root.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=30000;
        var scaler=root.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;root.AddComponent<GraphicRaycaster>();
        var m=root.AddComponent<PauseMenuController>();var parent=root.transform;
        m.drivingHint=Box("Driving hints",parent,.025f,.015f,.66f,.049f);
        var hint=Paint(m.drivingHint,Dark);hint.raycastTarget=false;
        Text(hint.transform,"Keys","STEER: A/D or LEFT/RIGHT   •   GAS: W or UP   •   BRAKE: S, DOWN or SPACE   •   SHIFT UP: LEFT SHIFT   •   SELF-DESTRUCT: R   •   PAUSE: P",0,0,1,1,22);
        m.pausePanel=Panel(parent,"Run paused");var p=m.pausePanel.transform;
        m.resume=Button(p,"Resume",.35f,.67f,.65f,.76f);m.restart=Button(p,"Restart",.35f,.55f,.65f,.64f);
        m.options=Button(p,"Options",.35f,.43f,.65f,.52f);m.instructions=Button(p,"How to play",.35f,.31f,.65f,.40f);
        m.mainMenu=Button(p,"Main menu",.35f,.19f,.65f,.28f);
        m.confirmation=Panel(parent,"Confirm");var c=m.confirmation.transform;
        m.confirmText=Text(c,"Prompt","",.12f,.46f,.88f,.72f,40);
        m.cancel=Button(c,"Cancel",.25f,.28f,.48f,.38f);m.confirm=Button(c,"Confirm",.52f,.28f,.75f,.38f);
        var settings=Panel(parent,"Options");var s=settings.transform;
        var o=settings.AddComponent<OptionsMenuController>();m.settings=o;
        o.audioTab=Button(s,"Audio",.17f,.70f,.38f,.79f);o.controlsTab=Button(s,"Controls",.395f,.70f,.605f,.79f);o.gameplayTab=Button(s,"Gameplay",.62f,.70f,.83f,.79f);
        o.audioPage=Box("Audio settings",s,.16f,.20f,.84f,.67f);
        var a=o.audioPage.transform;
        o.master=Volume(a,"Master volume",.78f,out o.masterValue);
        o.engine=Volume(a,"Engine volume",.57f,out o.engineValue);
        o.effects=Volume(a,"Sound effects",.36f,out o.effectsValue);
        o.mute=Button(a,"Mute all",.32f,.06f,.68f,.24f);
        o.controlsPage=Box("Controls reference",s,.14f,.19f,.86f,.68f);
        Text(o.controlsPage.transform,"Driving","<b>DRIVING</b>\nW / Up   •   Hold to accelerate\nLeft Shift   •   Engage first gear or shift up; downshift is automatic\nA / D or Left / Right   •   Steer\nS / Down / Space   •   Hold to brake\nR   •   Self-destruct and respawn",0,.28f,1,1,31);
        Text(o.controlsPage.transform,"Pits","<b>PITS & SHOP</b>   Drag and drop to move parts or fit a spare at the pits.\n<b>PAUSE</b>   P pauses, resumes or goes back one screen.",0,0,1,.28f,29);
        o.gameplayPage=Box("Gameplay settings",s,.17f,.20f,.83f,.67f);
        o.showControls=Button(o.gameplayPage.transform,"Show commands: off",.23f,.51f,.77f,.72f);
        Text(o.gameplayPage.transform,"Explanation","Show the driving shortcuts on the road.",0,.23f,1,.47f,30);
        o.back=Button(s,"Back",.17f,.055f,.38f,.15f);o.defaults=Button(s,"Restore defaults",.59f,.055f,.83f,.15f);
        m.pausePanel.SetActive(false);m.confirmation.SetActive(false);settings.SetActive(false);m.drivingHint.SetActive(false);
        var prefab=PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/RaceMenus.prefab");
        Object.DestroyImmediate(root);
        return AssetDatabase.GetAssetPath(prefab);
    }
}
