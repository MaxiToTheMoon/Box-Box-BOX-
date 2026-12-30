using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using FMOD.Studio;
using FMODUnity;
using Object=UnityEngine.Object;

public static class BetaMenuSmoke
{
    const string Report="Temp/menu-smoke.txt";
    static string[] keys={"Master","Engine","Effects","Mute","Controls"};
    static Keyboard keyboard;
    static void Check(bool state,string message)
    {
        if(!state)throw new Exception(message);
        File.AppendAllText(Report,"PASS "+message+"\n");
    }
    public static void Backup()
    {
        foreach(string key in keys)
        {
            string k="Box.Options."+key;
            SessionState.SetBool(k+"-original",PlayerPrefs.HasKey(k));
            SessionState.SetFloat(k+"-value",key=="Mute"||key=="Controls"?PlayerPrefs.GetInt(k):PlayerPrefs.GetFloat(k));
        }
    }
    public static void Restore()
    {
        foreach(string key in keys)
        {
            string k="Box.Options."+key;
            if(!SessionState.GetBool(k+"-original",false))PlayerPrefs.DeleteKey(k);
            else if(key=="Mute"||key=="Controls")PlayerPrefs.SetInt(k,(int)SessionState.GetFloat(k+"-value",0));
            else PlayerPrefs.SetFloat(k,SessionState.GetFloat(k+"-value",1));
        }
        PlayerPrefs.Save();
    }
    public static string Run()
    {
        File.WriteAllText(Report,"RUNNING\n");
        SceneFader.Instance.StartCoroutine(Guard());
        return "started";
    }
    static IEnumerator Guard()
    {
        var test=RunSteps();
        keyboard=InputSystem.AddDevice<Keyboard>();
        try {
            while(true)
            {
                bool more;
                try { more=test.MoveNext(); }
                catch(Exception e){File.AppendAllText(Report,"FAIL "+e+"\n");yield break;}
                if(!more)break;
                yield return test.Current;
            }
            File.AppendAllText(Report,"DONE\n");
        }finally{InputSystem.RemoveDevice(keyboard);}
    }
    static PauseMenuController Menu()=>Object.FindFirstObjectByType<PauseMenuController>();
    static void Press(Key key){ EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus(); InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));InputSystem.Update(); }
    static void Release()=>InputSystem.QueueStateEvent(keyboard,new KeyboardState());
    static IEnumerator RunSteps()
    {
        SceneManager.LoadScene("MainMenu");
        yield return new WaitForSecondsRealtime(.6f);
        var m=Menu();
        Check(m && Object.FindObjectsByType<PauseMenuController>(FindObjectsSortMode.None).Length==1,"one main menu overlay");
        GameObject.Find("HowToPlayButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        var next=GameObject.Find("Next  >").GetComponent<UnityEngine.UI.Button>();
        for(int i=1;i<7;i++) next.onClick.Invoke();
        Check(!next.interactable && GameObject.Find("Heading").GetComponent<TMPro.TMP_Text>().text.Contains("Race Progression"),"all seven guide pages from home");
        m.Back();
        GameObject.Find("OptionsButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        var o=m.settings;o.defaults.onClick.Invoke();o.master.value=.61f;o.engine.value=.37f;o.effects.value=.54f;
        o.controlsTab.onClick.Invoke();Check(o.controlsPage.activeInHierarchy,"controls tab");
        o.gameplayTab.onClick.Invoke();
        m.Back();
        Object.FindFirstObjectByType<MenuManager>().PlayHard();
        yield return new WaitUntil(()=>!SceneFader.Instance.IsTransitioning); yield return null;
        m=Menu();var race=RaceManager.Instance;
        Check(SceneManager.GetActiveScene().name=="PitScene" && race && race.CompletedLaps==0,"start hard run in pits");
        var slot=Object.FindFirstObjectByType<InventorySlot>();
        var item=AssetDatabase.LoadAssetAtPath<Item>("Assets/InventorySystem/Items/Suspension.asset");
        slot.SetItem(item);slot.OnBeginDrag(new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left});
        Check(slot.DragController.SourceSlot==slot,"real drag started");
        Press(Key.P);yield return null;yield return null;Release();yield return null;Check(slot.DragController.SourceSlot==null && slot.item==item && Time.timeScale==0,"pit pause cancels drag without losing spare");
        m.instructions.onClick.Invoke();Press(Key.P);yield return null;yield return null;Release();yield return null;
        Check(m.pausePanel.activeInHierarchy,"P guide to pause");
        m.restart.onClick.Invoke();m.cancel.onClick.Invoke();Check(m.pausePanel.activeInHierarchy,"cancel restart");
        m.resume.onClick.Invoke();yield return null;
        for(int i=0;i<3;i++){m.OpenPause();m.OpenPause();m.Back();}
        Check(!PauseMenuController.IsPaused && Time.timeScale==1,"repeat pause/resume preserves scale");
        Object.FindFirstObjectByType<SceneNavigation>().GoToDriving();
        m.OpenPause();Check(!PauseMenuController.IsPaused,"no pause during fade");
        yield return new WaitForSecondsRealtime(2.8f);
        m=Menu();Check(m.drivingHint.activeSelf && !GameSettings.ShowControls && GameSettings.Get(GameSettings.Volume.Engine)==.37f,"intro hints appear with permanent hints off");
        var player=GameObject.FindGameObjectWithTag("Player");var car=player.GetComponent<CarHandler>();var rb=player.GetComponent<Rigidbody>();
        car.currentGear=4;rb.linearVelocity=Vector3.forward*40;
        /*
        var engine=Object.FindFirstObjectByType<CarSoundEngine>();engine.ShiftUp();
        var voice=(EventInstance)typeof(CarSoundEngine).GetField("activeEngineInstance",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(engine);
        var before=rb.position;var elapsed=race.RunTime;
        Press(Key.P);yield return null;yield return null;Release();yield return null;
        Check(PauseMenuController.IsPaused && Time.timeScale==0,"P pauses high-speed drive");
        before=rb.position;elapsed=race.RunTime;int gear=car.currentGear;
        Press(Key.W);yield return new WaitForSecondsRealtime(.3f);Release();yield return null;
        Check(rb.position==before && race.RunTime==elapsed && car.currentGear==gear,"physics, timer and shift input frozen");
        bool audioPaused;Check(voice.isValid() && voice.getPaused(out audioPaused)==FMOD.RESULT.OK && audioPaused,"FMOD engine paused");
        m.options.onClick.Invoke();o=m.settings;o.master.value=.62f;o.engine.value=.38f;o.effects.value=.55f;o.mute.onClick.Invoke();
        var bus=RuntimeManager.GetBus("bus:/");bus.getVolume(out float volume);bus.getMute(out bool muted);voice.getVolume(out float engineVolume);
        Check(Mathf.Abs(volume-.62f)<.001f && muted && Mathf.Abs(engineVolume-.38f)<.001f,"volume and mute apply live while paused");
        o.gameplayTab.onClick.Invoke();o.showControls.onClick.Invoke();m.Back();m.Back();
    
        voice.getPaused(out audioPaused);Check(!audioPaused && m.drivingHint.activeSelf,"resume restores engine and driving hints");
        */
        m.OpenPause();race.CarParts[0].condition=17;m.restart.onClick.Invoke();m.confirm.onClick.Invoke();
        yield return new WaitForSecondsRealtime(2.8f);
        m=Menu();Check(SceneManager.GetActiveScene().name=="PitScene" && race.CompletedLaps==0 && race.CarParts[0].condition==100 && RaceManager.SelectedDifficulty==RaceManager.Difficulty.Hard && Time.timeScale==1,"restart resets run and preserves difficulty");
        foreach(var s in Object.FindObjectsByType<InventorySlot>(FindObjectsSortMode.None))if(s.item!=null)throw new Exception("restart inventory");
        m.OpenPause();m.mainMenu.onClick.Invoke();m.confirm.onClick.Invoke();
        yield return new WaitForSecondsRealtime(2.8f);
        Check(SceneManager.GetActiveScene().name=="MainMenu" && Time.timeScale==1,"confirmed return to home");
        Object.FindFirstObjectByType<MenuManager>().PlayEasy();
        yield return new WaitForSecondsRealtime(2.8f);
        Check(SceneManager.GetActiveScene().name=="PitScene" && race.CompletedLaps==0 && RaceManager.SelectedDifficulty==RaceManager.Difficulty.Easy,"start new race after returning home");
    }
}
