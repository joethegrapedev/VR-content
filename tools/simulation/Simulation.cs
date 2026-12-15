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
        var eye=Camera.main;
        foreach(var r in FindObjectsOfType<Renderer>()) {
            var l=r as LineRenderer;
            if (!l && (eye==null || r.bounds.SqrDistance(eye.transform.position)>0.25f)) continue;
            Log("render "+r.name+" parent="+r.transform.parent?.name+" type="+r.GetType().Name+" material="+r.sharedMaterial?.name+" size="+r.bounds.size+" active="+r.enabled+" width="+l?.startWidth+" count="+l?.positionCount);
            if(l) l.forceRenderingOff=true;
        }
        yield return Capture("without-lines");
        foreach(var r in FindObjectsOfType<Renderer>()) if(r is LineRenderer) r.forceRenderingOff=false;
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
        yield return Capture("completed");
        var path=Path.Combine(Application.dataPath,"Output/RSAF_VIP_Leaderboard.xls");
        using(var f=File.OpenRead(path)) {
            var sheet=new HSSFWorkbook(f).GetSheetAt(0);
            var row=sheet.GetRow(1);
            Log("row="+row.GetCell(1)+" "+row.GetCell(2)+" "+row.GetCell(3)+" "+row.GetCell(4));
            if(display && input && row.GetCell(1).ToString().TrimEnd('\u200B').ToUpperInvariant()=="VRTEST" && row.GetCell(2).NumericCellValue==510 && row.GetCell(4).ToString()=="13/13") Log("score verified"); else throw new System.Exception("Unexpected score");
        }
        TimerSettings.setTime=600f;
        SceneManager.LoadScene("5SD Map");
        for(int i=0;i<4;i++) yield return null;
        timer=FindObjectOfType<MyRuntimeTest>();
        var timeoutPlayer=new GameObject("Simulated player");
        timeoutPlayer.tag="Player";
        var hit=timeoutPlayer.AddComponent<BoxCollider>();
        hit.enabled=false;
        FindObjectOfType<DetectPlayer>(true).SendMessage("OnTriggerEnter",hit);
        yield return null;
        yield return null;
        timer.countdown=TimerSettings.setTime;
        for(int i=0;i<4;i++) yield return null;
        using(var f=File.OpenRead(Path.Combine(Application.dataPath,"Output/RSAF_Leaderboard.xls"))) {
            var row=new HSSFWorkbook(f).GetSheetAt(0).GetRow(1);
            Log("timeout row="+row.GetCell(1)+" "+row.GetCell(2)+" "+row.GetCell(3)+" "+row.GetCell(4));
            if(row.GetCell(4).ToString()!="0/13") throw new System.Exception("Unexpected timeout task count");
        }
        File.WriteAllText(Path.Combine(dir,"complete"),"ok");
        Application.Quit();
    }
}
