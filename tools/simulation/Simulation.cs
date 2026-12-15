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
        foreach(var ppe in FindObjectsOfType<WearPPE>(true)) {
            if(!ppe.PPEGameobject || ppe.PPEGameobject.tag!="CorrectPPE") continue;
            ppe.CheckPPEType();
            Log("PPE door enabled="+ppe.DoorScript.enabled);
            break;
        }
        var exit=FindObjectOfType<DetectPlayer>(true);
        if(!exit) throw new System.Exception("No room exit");
        var player=new GameObject("Simulated player");
        player.tag="Player";
        var body=player.AddComponent<BoxCollider>();
        body.enabled=false;
        exit.SendMessage("OnTriggerEnter",body);
        yield return null;
        yield return null;
        Log("timer started="+timer.enabled+" elapsed="+timer.countdown);
        if(!timer.enabled) throw new System.Exception("No timer");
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
        yield return Capture("completed");
        var path=Path.Combine(Application.dataPath,"Output/RSAF_VIP_Leaderboard.xls");
        using(var f=File.OpenRead(path)) {
            var sheet=new HSSFWorkbook(f).GetSheetAt(0);
            var row=sheet.GetRow(1);
            Log("row="+row.GetCell(1)+" "+row.GetCell(2)+" "+row.GetCell(3)+" "+row.GetCell(4));
            if(display && input && row.GetCell(1).ToString().ToUpperInvariant()=="VRTEST" && row.GetCell(2).NumericCellValue==510 && row.GetCell(4).ToString()=="13/13") File.WriteAllText(Path.Combine(dir,"complete"),"ok");
        }
        Application.Quit();
    }
}
