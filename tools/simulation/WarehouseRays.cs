using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using System.Collections.Generic;

// Only the two legacy controller rays. Leave AutoHand UI, teleport and raycasts alone.
public sealed class WarehouseRays : MonoBehaviour {
    readonly List<LineRenderer> rays=new List<LineRenderer>();
    public static void Boot() {
        var go=new GameObject("Warehouse ray visibility");
        DontDestroyOnLoad(go);
        go.AddComponent<WarehouseRays>();
    }
    void OnEnable() {
        SceneManager.sceneLoaded+=Scan;
        Scan(SceneManager.GetActiveScene(),LoadSceneMode.Single);
    }
    void OnDisable() { SceneManager.sceneLoaded-=Scan; }
    void Scan(Scene scene, LoadSceneMode mode) {
        WarehouseSession.Enter(this,scene);
        rays.Clear();
        foreach(var l in FindObjectsOfType<LineRenderer>(true)) {
            if((l.name=="Controller (left)" || l.name=="Controller (right)") &&
               l.transform.parent && l.transform.parent.name=="TrackerOffsets") rays.Add(l);
        }
    }
    void LateUpdate() {
        var eye=Camera.main;
        foreach(var l in rays) {
            if(!l) continue;
            var node=l.name=="Controller (left)" ? XRNode.LeftHand : XRNode.RightHand;
            var hand=InputDevices.GetDeviceAtXRNode(node);
            bool tracked;
            bool visible=hand.isValid && (!hand.TryGetFeatureValue(CommonUsages.isTracked,out tracked) || tracked);
            if(eye && l.positionCount>0) {
                var origin=l.GetPosition(0);
                if(!l.useWorldSpace) origin=l.transform.TransformPoint(origin);
                if((origin-eye.transform.position).sqrMagnitude<0.0225f) visible=false;
            }
            l.forceRenderingOff=!visible;
            if(l.startWidth>0.003f) l.startWidth=0.003f;
            if(l.endWidth>0.003f) l.endWidth=0.003f;
        }
    }
}
