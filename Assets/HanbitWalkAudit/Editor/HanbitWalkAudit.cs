using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace HanbitPlans {
[InitializeOnLoad]
public static class HanbitWalkAudit {
    const string K="Hanbit.Audit.Run", SceneFile="Assets/HanbitWalkthrough/HanbitCave.unity";
    const string Refs="Assets/HanbitWalkAudit/Editor/";
    const int W=960,H=540;
    static readonly string[] names={"Cave","Hall","Giants","Diplodocus","Titan","Family","Parents","Gallery"};
    static readonly Vector3[] pos={
        new Vector3(0,1.12f,-21),new Vector3(0,1.12f,-10.6f),new Vector3(13,1.12f,13),
        new Vector3(12.695f,7.65f,22.34f),new Vector3(-17.553f,12.55f,31.86f),
        new Vector3(-2.25f,1.32f,-2.62f),new Vector3(1.11f,1.3f,-3.66f),new Vector3(-6,1.12f,25.55f)};
    static readonly Vector3[] target={
        new Vector3(0,1.55f,-11),new Vector3(0,2.3f,1),new Vector3(6,3.6f,20),
        new Vector3(11.3f,6.52f,20.3f),new Vector3(-16.20f,11.18f,33.9f),
        new Vector3(-3.58f,1.18f,-3.82f),new Vector3(2.31f,1.12f,-4.2f),new Vector3(-11,6.5f,34)};
    static readonly float[] fov={68,68,64,57,66,41,56,72};
    static readonly Vector2[] route={
        new Vector2(0,-7),new Vector2(10,-7),new Vector2(10,14),new Vector2(16.85f,14),
        new Vector2(16.85f,26.7f),new Vector2(18.75f,26.7f),new Vector2(18.75f,14),
        new Vector2(22.2f,14),new Vector2(22.2f,23.4f),new Vector2(12.65f,23.4f),
        new Vector2(22.2f,23.4f),new Vector2(22.2f,40),new Vector2(-22.2f,40),
        new Vector2(-22.2f,31.6f),new Vector2(-17.54f,31.6f)};
    static double ready,deadline;
    static int shot,j,steps;
    static MuseumWalker walker;
    static string folder;
    static HanbitWalkAudit(){EditorApplication.playModeStateChanged+=State;}
    [MenuItem("Hanbit/Plans/Walk and compare")]
    public static void Run(){
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
        var asset=AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneFile);
        if(!asset)throw new FileNotFoundException(SceneFile);
        var live=SceneManager.GetSceneByPath(SceneFile);if(live.IsValid() && live.isLoaded && live.isDirty)throw new InvalidOperationException("Save the scene first.");
        foreach(var n in names)if(!File.Exists(Refs+n+".bytes"))throw new FileNotFoundException(n);
        var prior=EditorSceneManager.playModeStartScene;
        SessionState.SetString(K+"prior",prior?AssetDatabase.GetAssetPath(prior):"");
        string dir=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Captures","Walk-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(dir);
        SessionState.SetString(K,dir);
        EditorSceneManager.playModeStartScene=asset;
        EditorApplication.isPlaying=true;
    }
    static void State(PlayModeStateChange state){
        folder=SessionState.GetString(K,"");if(folder=="")return;
        if(state==PlayModeStateChange.EnteredEditMode){
            EditorApplication.update-=Tick;
            SessionState.EraseString(K);
            string path=SessionState.GetString(K+"prior","");
            EditorSceneManager.playModeStartScene=path==""?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            if(!File.Exists(Path.Combine(folder,"Report.txt")))return;
            var report=File.ReadAllText(Path.Combine(folder,"Report.txt"));
            if(!report.Contains("PASS:") && !report.Contains("FAILED:"))Log("INCOMPLETE: Play Mode stopped early.");
            ZipFile.CreateFromDirectory(folder,folder+".zip",System.IO.Compression.CompressionLevel.Fastest,false);
            Debug.Log("Audit: "+folder+".zip");
            EditorUtility.RevealInFinder(folder+".zip");return;
        }
        if(state!=PlayModeStateChange.EnteredPlayMode)return;
        Log("Comparison JPG: LEFT = earlier reference, RIGHT = current Unity camera.");
        Log("Fixed camera views are separate from controller movement. Walk- files are arrival views.");
        ready=EditorApplication.timeSinceStartup+1.4;deadline=ready+180;
        shot=j=steps=0;walker=null;
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;
    }
    static void Log(string s){File.AppendAllText(Path.Combine(folder,"Report.txt"),s+Environment.NewLine);Debug.Log(s);}
    static void Stop(){EditorApplication.update-=Tick;EditorApplication.isPlaying=false;}
    static void Tick(){
        if(!EditorApplication.isPlaying){EditorApplication.update-=Tick;return;}
        if(EditorApplication.timeSinceStartup<ready || EditorApplication.isPaused)return;
        try{
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException();
            if(!walker){
                var s=SceneManager.GetActiveScene();
                Log(Application.dataPath+" | "+Application.unityVersion+" | "+s.path);
                if(s.path!=SceneFile)throw new Exception("Wrong active scene");
                walker=UnityEngine.Object.FindObjectOfType<MuseumWalker>();
                if(!walker || !walker.eye || !walker.player)throw new Exception("Missing camera or controller");
                walker.enabled=false;
                Physics.SyncTransforms();
                Vector3 p=walker.player.transform.position;
                Log("START "+p.ToString("F4"));
                if(Vector2.Distance(new Vector2(p.x,p.z),new Vector2(0,-21))>.3f)throw new Exception("Not at cave entrance");
            }
            if(shot<names.Length){
                int i=shot++;
                Capture("Compare-"+names[i],pos[i],target[i],fov[i],i);return;
            }
            var body=walker.player.transform;
            for(int k=0;k<8 && j<route.Length;k++){
                var p=body.position;var d=route[j]-new Vector2(p.x,p.z);
                if(d.magnitude<.065f){
                    Log("Point "+j+" "+p.ToString("F4"));
                    if(j==9||j==14){
                        Vector3 eye=walker.eye.transform.position;int idx=j==9?3:4;
                        Log("Eye "+eye.ToString("F4"));
                        Capture("Walk-"+names[idx],eye,target[idx],68,-1);
                        if(Mathf.Abs(eye.y-(j==9?6.52f:11.184f))>.10f)throw new Exception("Height mismatch");
                    }
                    steps=0;j++;continue;
                }
                Vector3 dir=new Vector3(d.x,0,d.y).normalized;
                body.rotation=Quaternion.LookRotation(dir);
                walker.Walk(dir,1f/60);
                if(++steps>2000){
                    Capture("Blocked",walker.eye.transform.position,walker.eye.transform.position+dir,68,-1);
                    throw new Exception("Blocked toward "+j+" at "+p.ToString("F4"));
                }
            }
            if(j==route.Length){Log("PASS: cave to both viewing platforms");Stop();}
        }catch(Exception ex){Log("FAILED: "+ex);Stop();}
    }
    static void Capture(string file,Vector3 at,Vector3 goal,float angle,int i){
        Camera cam=walker.eye;
        var t=cam.transform;var p=t.localPosition;var q=t.localRotation;
        var prior=cam.targetTexture;var prev=RenderTexture.active;float oldFov=cam.fieldOfView;
        var rt=RenderTexture.GetTemporary(W,H,24,RenderTextureFormat.ARGB32);
        var cur=new Texture2D(W,H,TextureFormat.RGB24,false);
        Texture2D reference=null,pair=null;
        try{
            t.position=at;t.LookAt(goal);cam.fieldOfView=angle;
            cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            cur.ReadPixels(new Rect(0,0,W,H),0,0);cur.Apply();
            File.WriteAllBytes(Path.Combine(folder,file+"-now.png"),cur.EncodeToPNG());
            if(i<0)return;
            reference=new Texture2D(2,2,TextureFormat.RGB24,false);
            if(!reference.LoadImage(File.ReadAllBytes(Refs+names[i]+".bytes"))||reference.width!=2*W||reference.height!=H)throw new Exception("Invalid reference");
            pair=new Texture2D(2*W,H,TextureFormat.RGB24,false);
            pair.SetPixels(0,0,W,H,reference.GetPixels(W,0,W,H));pair.SetPixels(W,0,W,H,cur.GetPixels());pair.Apply();
            File.WriteAllBytes(Path.Combine(folder,file+".jpg"),pair.EncodeToJPG(96));
        }finally{
            cam.targetTexture=prior;RenderTexture.active=prev;cam.fieldOfView=oldFov;
            t.localPosition=p;t.localRotation=q;RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.Destroy(cur);if(reference)UnityEngine.Object.Destroy(reference);if(pair)UnityEngine.Object.Destroy(pair);
        }
    }
}
}
