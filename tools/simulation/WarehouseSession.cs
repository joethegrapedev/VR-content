using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

public static class WarehouseSession {
    static MyRuntimeTest active;
    static bool ending;
    static float limit;
    static WarehouseRays host;

    public static void Enter(WarehouseRays owner,Scene scene) {
        host=owner;
        active=null;
        ending=false;
        if(scene.name!="5SD Map") return;
        Time.timeScale=1;
        AudioListener.pause=false;
        limit=TimerSettings.setTime==180f ? 180f : 600f;
        foreach(var text in Object.FindObjectsOfType<TMP_Text>(true)) {
            if(string.IsNullOrEmpty(text.text) || !text.text.Contains("Players are given")) continue;
            text.text=text.text.Replace("10 minutes",limit==180f?"3 minutes":"10 minutes")
                .Replace("once you exit this room","when you select the correct PPE");
        }
        Debug.Log("Warehouse session ready, limit "+limit);
    }
    public static void Begin() {
        if(ending || active) return;
        active=Object.FindObjectOfType<MyRuntimeTest>(true);
        if(!active) { Debug.LogError("Warehouse timer missing"); return; }
        active.countdown=0;
        active.enabled=true;
        active.TMP_Text.text="00:00";
        Debug.Log("Warehouse timer started by PPE");
    }
    public static void Tick(object component) {
        var t=(MyRuntimeTest)component;
        if(ending || t!=active || Time.timeScale==0) return;
        if(t.tasks>=13) { Finish(t,true); return; }
        t.countdown=Mathf.Min(limit,t.countdown+Time.deltaTime);
        int s=(int)t.countdown;
        t.TMP_Text.text=(s/60).ToString("00")+":"+(s%60).ToString("00");
        if(t.countdown>=limit) Finish(t,false);
    }
    public static void End(object component) {
        if(ending) return;
        var menu=(PauseMenu)component;
        if(menu.endButton) menu.endButton.SetActive(false);
        Finish(menu.RunTimescript,false);
    }
    static void Finish(MyRuntimeTest t,bool completed) {
        if(ending) return;
        ending=true;
        Time.timeScale=1;
        AudioListener.pause=false;
        if(t) {
            t.finished=completed;
            if(!completed) t.TMP_Text.text="DNF";
            try { t.UpdateExcel(); }
            catch(System.Exception e) {
                Debug.LogError("Warehouse result could not be saved: "+e);
                t.TMP_Text.text="Save failed";
            }
        }
        host.StartCoroutine(ReturnToMenu());
    }
    static IEnumerator ReturnToMenu() {
        yield return new WaitForSecondsRealtime(3f);
        AudioListener.pause=false;
        Time.timeScale=1;
        SceneManager.LoadScene("Menu");
    }
}
