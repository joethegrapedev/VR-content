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
        for(int i=0;i<6;i++) yield return null;
        Log(label+" scene="+SceneManager.GetActiveScene().name+" cameras="+Camera.allCamerasCount+" stereo="+XRSettings.isDeviceActive);
        ScreenCapture.CaptureScreenshot(Path.Combine(dir,label+".png"));
        for(int i=0;i<4;i++) yield return null;
    }
    IEnumerator Start() {
        Application.runInBackground=true;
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
        var kb=FindObjectOfType<Keyboards>();
        if(kb!=null) kb.InsertChar("VRTEST");
        File.WriteAllText(Path.Combine(Application.dataPath,"_MyProject/saves/PlayerInfo.json"),"{\"Player\":\"VRTEST\"}");
        SceneManager.LoadScene("5SD Map");
        yield return Capture("warehouse");
        var timer=FindObjectOfType<MyRuntimeTest>();
        if(timer==null) { Log("no timer"); Application.Quit(1); yield break; }
        Log("timer="+timer.countdown+" tasks="+timer.tasks+" limit="+TimerSettings.setTime);
        timer.countdown=TimerSettings.setTime;
        yield return Capture("timeout");
        var path=Path.Combine(Application.dataPath,"Output/RSAF_VIP_Leaderboard.xls");
        using(var f=File.OpenRead(path)) {
            var sheet=new HSSFWorkbook(f).GetSheetAt(0);
            var row=sheet.GetRow(1);
            Log("row="+row.GetCell(1)+" "+row.GetCell(2)+" "+row.GetCell(3)+" "+row.GetCell(4));
            if(display && input && row.GetCell(1).ToString()=="VRTEST") File.WriteAllText(Path.Combine(dir,"complete"),"ok");
        }
        Application.Quit();
    }
}
