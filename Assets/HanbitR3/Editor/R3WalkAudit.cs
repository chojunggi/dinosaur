using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace HanbitPlans {
[InitializeOnLoad]
public static class R3WalkAudit {
    const string K="Hanbit.R3.Run", SceneFile="Assets/HanbitR3/HanbitR3.unity";
    const int W=1600,H=900;
    static FirstEncounter encounter;
    static double arrival;
    static bool offered,compareEntrance;
    static readonly Vector2[] route={
        new Vector2(0,-23),new Vector2(0,-22.2f),new Vector2(2.74f,-18.84f),
        new Vector2(0,-15.14f),new Vector2(0,-14.9f),new Vector2(0,-12.30f),
        new Vector2(0,-7),new Vector2(10,-7),new Vector2(10,14),new Vector2(16.85f,14),
        new Vector2(16.85f,26.7f),new Vector2(18.75f,26.7f),new Vector2(18.75f,14),
        new Vector2(22.2f,14),new Vector2(22.2f,23.4f),new Vector2(12.65f,23.4f),
        new Vector2(22.2f,23.4f),new Vector2(22.2f,40),new Vector2(-22.2f,40),
        new Vector2(-22.2f,31.6f),new Vector2(-17.54f,31.6f)};
    static double ready,deadline;
    static int shot,j,steps,frame;
    static bool priorBackground;
    static R2Walker walker;
    static string folder;
    static R3WalkAudit(){EditorApplication.playModeStateChanged+=State;}
    [MenuItem("Hanbit/R3/Walk and capture")]
    public static void Run(){Begin(false);}
    [MenuItem("Hanbit/R3/Compare entrance walk")]
    public static void CompareEntrance(){Begin(true);}
    static void Begin(bool compare){
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
        var asset=AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneFile);
        if(!asset)throw new FileNotFoundException(SceneFile);
        var live=SceneManager.GetSceneByPath(SceneFile);if(live.IsValid() && live.isLoaded && live.isDirty)throw new InvalidOperationException("Save the scene first.");

        var prior=EditorSceneManager.playModeStartScene;
        SessionState.SetString(K+"prior",prior?AssetDatabase.GetAssetPath(prior):"");
        string dir=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Captures","Walk-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(dir);
        SessionState.SetBool(K+"compare",compare);
        SessionState.SetString(K,dir);
        EditorSceneManager.playModeStartScene=asset;
        EditorApplication.isPlaying=true;
    }
    static void State(PlayModeStateChange state){
        folder=SessionState.GetString(K,"");if(folder=="")return;
        if(state==PlayModeStateChange.ExitingPlayMode){Application.runInBackground=priorBackground;return;}
        if(state==PlayModeStateChange.EnteredEditMode){
            EditorApplication.update-=Tick;
            SessionState.EraseString(K);
            SessionState.EraseBool(K+"compare");
            string path=SessionState.GetString(K+"prior","");
            EditorSceneManager.playModeStartScene=path==""?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            if(!File.Exists(Path.Combine(folder,"Report.txt")))return;
            ZipFile.CreateFromDirectory(folder,folder+".zip",System.IO.Compression.CompressionLevel.Fastest,false);
            Debug.Log("Audit: "+folder+".zip");
            EditorUtility.RevealInFinder(folder+".zip");return;
        }
        if(state!=PlayModeStateChange.EnteredPlayMode)return;
        ready=EditorApplication.timeSinceStartup+1.4;deadline=ready+240;
        compareEntrance=SessionState.GetBool(K+"compare",false);
        priorBackground=Application.runInBackground;Application.runInBackground=true;
        frame=-1;shot=j=steps=0;walker=null;encounter=null;arrival=0;offered=false;
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;
    }
    static void Log(string s){File.AppendAllText(Path.Combine(folder,"Report.txt"),s+Environment.NewLine);Debug.Log(s);}
    static void Stop(){Application.runInBackground=priorBackground;EditorApplication.update-=Tick;EditorApplication.isPlaying=false;}
    static void Tick(){
        if(!EditorApplication.isPlaying){EditorApplication.update-=Tick;return;}
        EditorApplication.QueuePlayerLoopUpdate();
        if(EditorApplication.timeSinceStartup<ready || EditorApplication.isPaused)return;
        try{
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException();
            if(frame==Time.frameCount)return;
            frame=Time.frameCount;
            if(!walker){
                var s=SceneManager.GetActiveScene();
                Log(Application.dataPath+" | "+Application.unityVersion+" | "+s.path);
                if(s.path!=SceneFile)throw new Exception("Wrong active scene");
                walker=UnityEngine.Object.FindObjectOfType<R2Walker>();
                if(!walker || !walker.eye || !walker.player)throw new Exception("Missing camera or controller");
                walker.enabled=false;
                Physics.SyncTransforms();
                Vector3 p=walker.player.transform.position;
                Log("START "+p.ToString("F4"));
                if(Vector2.Distance(new Vector2(p.x,p.z),new Vector2(0,-33.2f))>.3f)throw new Exception("Not at cave entrance");
            }
            if(!encounter)encounter=walker.GetComponent<FirstEncounter>();
            if(!encounter || !encounter.Ready)throw new Exception("R3 sequence not initialized");
            if(shot++==0){
                if(compareEntrance){CaptureView("01-Entrance");return;}
                Capture("01-Entrance",walker.eye.transform.position,new Vector3(0,4.96f,-22),54);return;
            }
            var body=walker.player.transform;
            // Through the reveal use real elapsed time so the family can lead. Fast-forward the long walk only.
            int limit=j<=6 ? 1 : 6;
            for(int k=0;k<limit && j<route.Length;k++){
                var p=body.position;var d=route[j]-new Vector2(p.x,p.z);
                if(j==2||j==3){
                    float ahead=Mathf.Min(route[j].y,p.z+.19f);
                    d=new Vector2(FirstEncounter.CaveX(ahead)-p.x,ahead-p.z);
                }
                if(d.magnitude<.055f){
                    var eye=walker.eye.transform.position;
                    if(arrival==0){
                        arrival=EditorApplication.timeSinceStartup;
                        Log("Point "+j+" eye "+eye.ToString("F4")+" t="+Time.time+" FOV="+walker.eye.fieldOfView);
                        if(j==2)Capture("02b-Fish",eye,new Vector3(4.28f,1.25f,-18.18f),65);
                        if(j==1){
                            if(compareEntrance)CaptureView("02-Fossils");
                            else Capture("02-Fossils",eye,new Vector3(.7f,1.24f,-19.6f),65);
                        }
                        if(j==3){
                            body.rotation=Quaternion.identity;
                            if(!encounter.DoorClosed)throw new Exception("Door opened before 3m");
                            CaptureView("03a-Closed");
                        }
                        if(j==5){
                            body.rotation=Quaternion.identity;
                            CaptureReveal("03c-Threshold");
                            CheckVault(eye);
                        }
                        if(j==6){
                            if(Mathf.Abs(eye.y-1.10f)>.09f)throw new Exception("Incorrect hall floor height");
                            CaptureReveal("04-Hall");
                            if(compareEntrance){
                                Log("PASS: entrance to hall, both vault checks, before and after captures");
                                Stop();return;
                            }
                        }
                        if(j==10)Capture("07-Stairs",eye,new Vector3(18.75f,3,20),65);
                    }
                    double elapsed=EditorApplication.timeSinceStartup-arrival;
                    if(j==4){
                        if(!encounter.DoorOpen){
                            if(elapsed>20)throw new Exception("D02 failed to open at t="+Time.time+" closed="+encounter.DoorClosed);
                            return;
                        }
                        body.rotation=Quaternion.identity;
                        CaptureReveal("03b-Claws");
                        CheckVault(eye);
                        Log("D02 open and threshold released");
                    }
                    if(j==6){
                        if(!encounter.MetRex || elapsed<2.5)return;
                        if(!offered){
                            Capture("05-Greeting",eye,new Vector3(-3.6f,2.1f,-1),65);
                            encounter.Feed();encounter.Measure();offered=true;return;
                        }
                        if(!encounter.Ate || elapsed<5.2)return;
                        if(!encounter.Roared){
                            Capture("06-Scale",eye,new Vector3(0,1.2f,0),65);
                            encounter.Roar();encounter.Measure();
                        }
                    }
                    if(j==15 || j==20){
                        bool lower=j==15;
                        if(elapsed<2 || !(lower?encounter.MetA:encounter.MetB))return;
                        if(Mathf.Abs(eye.y-(lower?6.52f:11.184f))>.10f)throw new Exception("Height mismatch");
                        Capture(lower?"08-Diplodocus":"09-Titan",eye,
                            lower?new Vector3(11.3f,6.52f,20.3f):new Vector3(-16.2f,11.18f,33.9f),65);
                    }
                    steps=0;j++;arrival=0;return;
                }
                Vector3 dir=new Vector3(d.x,0,d.y).normalized;
                body.rotation=Quaternion.LookRotation(dir);
                float dt=j<=6 ? Mathf.Clamp(Time.unscaledDeltaTime,.002f,.045f) : 1f/60;
                walker.Walk(dir,Mathf.Min(dt,d.magnitude/walker.MoveSpeed));
                if(++steps>6500){
                    Capture("Blocked",walker.eye.transform.position,walker.eye.transform.position+dir,65);
                    throw new Exception("Blocked toward "+j+" at "+p.ToString("F4"));
                }
            }
            if(j==route.Length){
                if(!encounter.MetRex || !encounter.Ate || !encounter.Measured || !encounter.Roared ||
                   !encounter.MetA || !encounter.MetB)throw new Exception("Incomplete sequence");
                Log("PASS: skull, cave, double doors, feeding, call, scale, platforms A and B");Stop();
            }
        }catch(Exception ex){Log("FAILED: "+ex);Stop();}
    }
    // Test the actual vault mesh independently of framing or physics colliders.
    static bool Blocked(Vector3 from,Vector3 to,Vector3[] vertices,int[] indices){
        Vector3 d=to-from;
        for(int i=0;i<indices.Length;i+=3){
            Vector3 a=vertices[indices[i]];
            Vector3 u=vertices[indices[i+1]]-a,v=vertices[indices[i+2]]-a;
            Vector3 h=Vector3.Cross(d,v);
            float det=Vector3.Dot(u,h);
            if(Mathf.Abs(det)<1e-7f)continue;
            Vector3 s=from-a;
            float x=Vector3.Dot(s,h)/det;
            if(x<0 || x>1)continue;
            Vector3 q=Vector3.Cross(s,u);
            float y=Vector3.Dot(d,q)/det;
            if(y<0 || x+y>1)continue;
            float t=Vector3.Dot(v,q)/det;
            if(t>0 && t<1)return true;
        }
        return false;
    }
    static void CheckVault(Vector3 eye){
        if(Mathf.Abs(eye.y-1.10f)>.065f)throw new Exception("Incorrect approach height");
        var vault=GameObject.Find("D02_Vault_M010").GetComponent<MeshFilter>();
        var mesh=vault.sharedMesh;
        var vertices=mesh.vertices;
        var triangles=mesh.triangles;
        for(int i=0;i<vertices.Length;i++)vertices[i]=vault.transform.TransformPoint(vertices[i]);
        var rex=encounter.ExhibitRex;
        if(!rex)throw new Exception("T. rex missing");
        // Landmarks in the exhibit mesh's local space. Shins first, then chin,
        // both small arms, abdomen and tail.
        Vector3[] marks={
            new Vector3(-.79f,.67f,-.75f),new Vector3(.77f,.82f,1.07f),
            new Vector3(-4.84f,1.17f,-.46f),new Vector3(-2.70f,1.20f,-.43f),
            new Vector3(-2.72f,1.20f,.89f),new Vector3(.01f,1.90f,0),
            new Vector3(5.30f,3.30f,.50f)};
        for(int i=0;i<marks.Length;i++){
            var target=rex.TransformPoint(marks[i]);
            if(Blocked(eye,target,vertices,triangles)!=(i>=2))
                throw new Exception("Unexpected vault sightline at landmark "+i);
        }
        Log("Vault sightlines passed at "+eye.ToString("F3"));
    }
    // Use the live player camera. Both frames are rendered in the same tick
    // so that the player, moving guides, lighting and T. rex pose stay identical.
    static void CaptureView(string file){
        RenderPlayerCamera(file+"-now.png");
    }
    static void CaptureReveal(string file){
        CaptureView(file);
        if(!compareEntrance)return;
        var rex=encounter.ExhibitRex;
        Vector3 current=rex.localPosition;
        Log(file+" local Z="+current.z+" reference Z=1 FOV="+walker.eye.fieldOfView);
        try{
            // Original 53edb94 R3 prefab placement; never write to the saved scene.
            rex.localPosition=new Vector3(current.x,current.y,1f);
            RenderPlayerCamera(file+"-before.png");
        }finally{
            rex.localPosition=current;
        }
    }
    static void Capture(string file,Vector3 at,Vector3 goal,float angle){
        Camera cam=walker.eye;
        var t=cam.transform;var p=t.localPosition;var q=t.localRotation;
        float oldFov=cam.fieldOfView;
        try{
            t.position=at;t.LookAt(goal);cam.fieldOfView=angle;
            CaptureView(file);
        }finally{
            cam.fieldOfView=oldFov;t.localPosition=p;t.localRotation=q;
        }
    }
    static void RenderPlayerCamera(string filename){
        Camera cam=walker.eye;
        var prior=cam.targetTexture;var prev=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(W,H,24,RenderTextureFormat.ARGB32);
        Texture2D cur=null;
        try{
            cur=new Texture2D(W,H,TextureFormat.RGB24,false);
            cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            cur.ReadPixels(new Rect(0,0,W,H),0,0);cur.Apply();
            File.WriteAllBytes(Path.Combine(folder,filename),cur.EncodeToPNG());
        }finally{
            cam.targetTexture=prior;RenderTexture.active=prev;
            RenderTexture.ReleaseTemporary(rt);
            if(cur)UnityEngine.Object.Destroy(cur);
        }
    }
}
}
