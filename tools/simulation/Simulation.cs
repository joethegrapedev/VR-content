using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using NPOI.HSSF.UserModel;

public class Simulation : MonoBehaviour {
    static string dir = System.Environment.GetEnvironmentVariable("VR_TEST_PATH");
    static void Log(string s) { Debug.Log("SIM: "+s); }
    public static void Boot() {
        if(string.IsNullOrEmpty(dir)) return;
        Log("boot");
        var go=new GameObject("Simulation");
        DontDestroyOnLoad(go);
        go.AddComponent<Simulation>();
    }
    IEnumerator Capture(string label) {
        for(int i=0;i<3;i++) yield return null;
        Log(label+" scene="+SceneManager.GetActiveScene().name+" cameras="+Camera.allCamerasCount+" stereo="+XRSettings.isDeviceActive);
        ScreenCapture.CaptureScreenshot(Path.Combine(dir,label+".png"));
        for(int i=0;i<2;i++) yield return null;
    }
    IEnumerator InspectFloor(OptionBox[] options) {
        Vector3 center=Vector3.zero;
        int n=0;
        foreach(var o in options) if(o.taskObject && o.greenHighlight) {
            center+=o.greenHighlight.transform.position;
            n++;
        }
        if(n==0) yield break;
        center/=n;
        Log("hazard center="+center);
        var go=new GameObject("Test spectator");
        var cam=go.AddComponent<Camera>();
        cam.stereoTargetEye=StereoTargetEyeMask.None;
        cam.fieldOfView=76;
        var rt=new RenderTexture(1000,600,24);
        cam.targetTexture=rt;
        var img=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        for(int i=0;i<4;i++) {
            var pos=center+Quaternion.Euler(0,90*i,0)*new Vector3(0,2,-4);
            cam.transform.position=pos;
            cam.transform.LookAt(center);
            yield return null;
            yield return null;
            var previous=RenderTexture.active;
            RenderTexture.active=rt;
            img.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            img.Apply();
            RenderTexture.active=previous;
            File.WriteAllBytes(Path.Combine(dir,"spectator"+i+".png"),img.EncodeToPNG());
        }
        cam.targetTexture=null;
        Destroy(go);
        Destroy(img);
        rt.Release();
    }
    float bootTime;
    void Awake(){bootTime=Time.realtimeSinceStartup;}
    void Update(){if(Time.realtimeSinceStartup-bootTime>420) Application.Quit(3);}
    IEnumerator Start() {
        Application.runInBackground=true;
        XRSettings.eyeTextureResolutionScale=0.4f;
        QualitySettings.SetQualityLevel(0);
        yield return null;
        var displays = new List<XRDisplaySubsystemDescriptor>();
        SubsystemManager.GetSubsystemDescriptors(displays);
        bool display=false, input=false;
        foreach(var d in displays) if(d.id.Contains("Mock")) {
            var sub=d.Create(); sub.Start(); display=sub.running; Log(d.id+" running="+display);
        }
        var inputs = new List<XRInputSubsystemDescriptor>();
        SubsystemManager.GetSubsystemDescriptors(inputs);
        foreach(var d in inputs) if(d.id.Contains("Mock")) {
            var sub=d.Create(); sub.Start(); input=sub.running; Log(d.id+" running="+input);
        }
        yield return Capture("menu");
        TimerSettings.setTime=180f;
        SceneManager.LoadScene("Keyboard");
        yield return Capture("keyboard");
        var keys = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
        foreach(var key in new[]{UnityEngine.InputSystem.Key.V,UnityEngine.InputSystem.Key.R,UnityEngine.InputSystem.Key.T,UnityEngine.InputSystem.Key.E,UnityEngine.InputSystem.Key.S,UnityEngine.InputSystem.Key.T,UnityEngine.InputSystem.Key.Enter}) {
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keys, new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
            yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keys, new UnityEngine.InputSystem.LowLevel.KeyboardState());
            yield return null;
        }
        yield return null;
        Log("after typing "+SceneManager.GetActiveScene().name);
        if(SceneManager.GetActiveScene().name!="5SD Map") { Application.Quit(2); yield break; }
        yield return Capture("warehouse");
        var timer=FindObjectOfType<MyRuntimeTest>();
        if(timer==null) { Log("no timer"); Application.Quit(1); yield break; }
        Log("timer="+timer.countdown+" tasks="+timer.tasks+" limit="+TimerSettings.setTime);
        yield return CheckClock(timer);
        var options=FindObjectsOfType<OptionBox>(true);
        yield return InspectFloor(options);
        var seen=new HashSet<string>();
        foreach (var option in FindObjectsOfType<OptionBox>(true)) {
            if(option.savescript!=timer || !option.taskObject || !seen.Add(option.taskObject.name)) continue;
            for(var t=option.transform;t!=null;t=t.parent) t.gameObject.SetActive(true);
            yield return null;
            if(seen.Count==1) option.WrongOption();
            option.CorrectOption();
            Log(option.taskObject.name+" tasks="+timer.tasks+" points="+option.scorescript.Total);
            yield return null;
        }

        Log("unique hazards="+seen.Count);
        yield return WaitForMenu();
        var path=Path.Combine(Application.dataPath,"Output/RSAF_VIP_Leaderboard.xls");
        using(var f=File.OpenRead(path)) {
            var sheet=new HSSFWorkbook(f).GetSheetAt(0);
            var row=sheet.GetRow(1);
            Log("row="+row.GetCell(1)+" "+row.GetCell(2)+" "+row.GetCell(3)+" "+row.GetCell(4));
            if(display && input && row.GetCell(1).ToString().TrimEnd('\u200B').ToUpperInvariant()=="VRTEST" && row.GetCell(2).NumericCellValue==510 && row.GetCell(4).ToString()=="13/13") Log("score verified"); else throw new System.Exception("Unexpected score");
        }
        // Exercise the reported path with a fresh 10-minute player and no door trigger.
        yield return NewPlayer("manual",600);
        timer=FindObjectOfType<MyRuntimeTest>();
        yield return CheckClock(timer);
        var pause=FindObjectOfType<PauseMenu>(true);
        pause.DisplayWristUI();
        if(Time.timeScale!=0 || !pause.endButton.activeSelf) throw new System.Exception("Pause did not open");
        pause.EndGame();
        pause.EndGame();
        CheckDNF(timer);
        yield return WaitForMenu();
        CheckRow("RSAF_Leaderboard.xls","manual");

        yield return NewPlayer("early",180);
        timer=FindObjectOfType<MyRuntimeTest>();
        pause=FindObjectOfType<PauseMenu>(true);
        pause.DisplayWristUI();
        pause.EndGame();
        CheckDNF(timer);
        yield return WaitForMenu();
        CheckRow("RSAF_VIP_Leaderboard.xls","early");

        foreach(var duration in new[]{600,180}) {
            var name="expired"+duration;
            yield return NewPlayer(name,duration);
            timer=FindObjectOfType<MyRuntimeTest>();
            yield return CheckClock(timer);
            timer.countdown=TimerSettings.setTime-0.1f;
            Log("before expiry "+timer.countdown+" finished field="+timer.finished);
            for(int i=0;i<90 && timer.countdown<duration;i++) yield return null;
            Log("crossing "+timer.countdown+" display="+timer.TMP_Text.text);
            if(timer.countdown!=duration) throw new System.Exception("Clock missed limit");
            CheckDNF(timer);
            yield return WaitForMenu();
            CheckRow(duration==600 ? "RSAF_Leaderboard.xls" : "RSAF_VIP_Leaderboard.xls",name);
        }
        File.WriteAllText(Path.Combine(dir,"complete"),"ok");
        Application.Quit();
    }

    IEnumerator CheckClock(MyRuntimeTest timer) {
        if(timer.countdown!=0) throw new System.Exception("Timer started before PPE");
        foreach(var ppe in FindObjectsOfType<WearPPE>(true)) {
            if(!ppe.PPEGameobject || ppe.PPEGameobject.tag!="CorrectPPE") continue;
            ppe.CheckPPEType();
            if(!ppe.DoorScript.enabled) throw new System.Exception("Door still locked");
            break;
        }
        for(int i=0;i<160 && timer.countdown<2.05f;i++) yield return null;
        Log("PPE clock "+timer.TMP_Text.text+" limit="+TimerSettings.setTime+" elapsed="+timer.countdown);
        if(timer.countdown<2 || timer.TMP_Text.text!="00:02") throw new System.Exception("Wrist clock stopped");
        var pause=FindObjectOfType<PauseMenu>(true);
        float before=timer.countdown;
        pause.DisplayWristUI();
        yield return null;
        yield return null;
        if(Time.timeScale!=0 || timer.countdown!=before) throw new System.Exception("Pause failed");
        pause.DisplayWristUI();
        yield return null;
        yield return null;
        if(timer.countdown<=before) throw new System.Exception("Resume failed");
        Log("Pause and resume verified");
    }
    IEnumerator NewPlayer(string name,int limit) {
        File.WriteAllText(Path.Combine(Application.dataPath,"_MyProject/saves/PlayerInfo.json"),"{\"Player\":\""+name+"\"}");
        TimerSettings.setTime=limit;
        SceneManager.LoadScene("5SD Map");
        for(int i=0;i<4;i++) yield return null;
        Log("Next player "+name);
    }
    void CheckDNF(MyRuntimeTest timer) {
        if(timer.finished || timer.TMP_Text.text!="DNF") throw new System.Exception("Wrist DNF missing");
    }
    void CheckRow(string file,string name) {
        using(var f=File.OpenRead(Path.Combine(Application.dataPath,"Output",file))) {
            var sheet=new HSSFWorkbook(f).GetSheetAt(0);
            int n=0;
            for(int i=1;i<=sheet.LastRowNum;i++) {
                var row=sheet.GetRow(i);
                if(row==null || row.GetCell(1)?.ToString()!=name) continue;
                Log("saved "+name+" "+row.GetCell(3)+" "+row.GetCell(4));
                if(row.GetCell(3).ToString()!="DNF" || row.GetCell(4).ToString()!="0/13") throw new System.Exception("Incorrect DNF");
                n++;
            }
            if(n!=1) throw new System.Exception("Unexpected rows for "+name+": "+n);
        }
    }
    IEnumerator WaitForMenu() {
        var until=Time.realtimeSinceStartup+25;
        while(SceneManager.GetActiveScene().name!="Menu" && Time.realtimeSinceStartup<until) yield return null;
        yield return null;
        if(SceneManager.GetActiveScene().name!="Menu" || Time.timeScale!=1 || AudioListener.pause) throw new System.Exception("Menu did not reset");
        Log("Back at menu, clock and audio reset");
    }
}
