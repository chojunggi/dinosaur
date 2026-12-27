using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HanbitPlans {
[InitializeOnLoad]
public static class CheckMuseum {
    const string ScenePath="Assets/HanbitPlans/Exhibition/HanbitEditable.unity";
    const string Key="HanbitPlans.Trial";
    static double ready;
    static CheckMuseum(){EditorApplication.playModeStateChanged+=Changed;}
    static MuseumWalker Driver(Scene s){
        foreach(var g in s.GetRootGameObjects()){
            var w=g.GetComponentInChildren<MuseumWalker>();if(w)return w;
        }
        throw new Exception("MuseumWalker not found");
    }
    const string Report="Library/HanbitPlacementTest.txt";
    static void Log(string s){
        File.AppendAllText(Report,s+Environment.NewLine);
        Debug.Log(s);
    }
    [MenuItem("Hanbit/Plans/Create and verify")]
    public static void Both(){
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
        MuseumBake.Create();
        Run();
    }
    static void Positions(MuseumWalker w,bool write,string phase){

        foreach(string group in new[]{"03_Dinosaurs","04_Visitors"}){
            var parent=w.transform.Find(group);
            int count=group=="03_Dinosaurs"?3:13;
            if(!parent||parent.childCount!=count)throw new Exception("Unexpected count "+group);
            for(int i=0;i<count;i++){
                var a=parent.GetChild(i);
                string key=Key+"."+group+"."+i;
                if(write){
                    var old=a.position;
                    a.position+=new Vector3(.12f+.01f*i,0,-.08f);
                    if(!PrefabUtility.IsPartOfPrefabInstance(a))throw new Exception("Missing prefab "+a.name);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(a);
                    SessionState.SetVector3(key,a.position);
                    Log(group+" "+i+" "+a.name+" "+old.ToString("F4")+" -> "+a.position.ToString("F4"));
                }else{
                    var expected=SessionState.GetVector3(key,Vector3.positiveInfinity);
                    float delta=Vector3.Distance(expected,a.position);
                    if(!(delta<=.001f))throw new Exception(phase+" "+group+" "+i+" "+a.name+" expected "+expected+" got "+a.position);
                }
            }
            if(!write)Log(phase+" "+group+" "+count+" passed (1 mm)");
        }
    }
    [MenuItem("Hanbit/Plans/2 Test saved placement and route")]
    public static void Run(){
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
        var source=SceneManager.GetSceneByPath(ScenePath);
        if(source.isLoaded&&source.isDirty)throw new Exception("Save the editable scene first.");
        File.WriteAllText(Report,DateTime.Now.ToString("s")+Environment.NewLine);
        string temp=AssetDatabase.GenerateUniqueAssetPath("Assets/HanbitPlans/Trial.unity");
        if(!AssetDatabase.CopyAsset(ScenePath,temp))throw new Exception("Create editable scene first.");
        var scene=EditorSceneManager.OpenScene(temp,OpenSceneMode.Additive);
        try{
            Positions(Driver(scene),true,"Edit");
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new Exception("Trial save failed");
        }finally{EditorSceneManager.CloseScene(scene,true);}
        scene=EditorSceneManager.OpenScene(temp,OpenSceneMode.Additive);
        try{Positions(Driver(scene),false,"Reload");}
        finally{EditorSceneManager.CloseScene(scene,true);}
        var prior=EditorSceneManager.playModeStartScene;
        SessionState.SetString(Key+".prior",prior?AssetDatabase.GetAssetPath(prior):"");
        SessionState.SetBool(Key+".passed",false);SessionState.SetString(Key,temp);
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(temp);
        EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state){
        var temp=SessionState.GetString(Key,"");if(temp=="")return;
        if(state==PlayModeStateChange.EnteredEditMode){
            EditorApplication.update-=Tick;
            SessionState.EraseString(Key);
            string path=SessionState.GetString(Key+".prior","");
            EditorSceneManager.playModeStartScene=path==""?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            if(SessionState.GetBool(Key+".passed",false)){
                SessionState.SetBool(Key+".passed",false);
                var trial=EditorSceneManager.OpenScene(temp,OpenSceneMode.Additive);
                try{
                    Positions(Driver(trial),false,"After Play");
                    Log("HANBIT PASS - saved transforms + route");
                }finally{EditorSceneManager.CloseScene(trial,true);}
            }
            if(temp.StartsWith("Assets/HanbitPlans/Trial")&&temp.EndsWith(".unity"))AssetDatabase.DeleteAsset(temp);
        }
        if(state!=PlayModeStateChange.EnteredPlayMode)return;
        ready=EditorApplication.timeSinceStartup+1.4;
        EditorApplication.update+=Tick;
    }
    static void Tick(){
        if(EditorApplication.timeSinceStartup<ready)return;
        EditorApplication.update-=Tick;
        try{
            var s=SceneManager.GetActiveScene();
            if(s.path!=SessionState.GetString(Key,""))throw new Exception("Unexpected start scene");
            MuseumBake.Validate(s);var w=Driver(s);
            Positions(w,false,"Play");
            Route(w);
            Positions(w,false,"End of walk");
            SessionState.SetBool(Key+".passed",true);
        }catch(Exception ex){Log("FAILED "+ex);throw;}finally{EditorApplication.isPlaying=false;}
    }
    static void Route(MuseumWalker t){
        var p=t.player;var origin=p.transform.position;
        var route=new[]{new Vector2(0,-7),new Vector2(10,-7),new Vector2(10,14),new Vector2(16.85f,14),new Vector2(16.85f,26.7f),new Vector2(18.75f,26.7f),new Vector2(18.75f,14),new Vector2(22.2f,14),new Vector2(22.2f,23.4f),new Vector2(12.65f,23.4f),new Vector2(22.2f,23.4f),new Vector2(22.2f,40),new Vector2(-22.2f,40),new Vector2(-22.2f,31.6f),new Vector2(-17.54f,31.6f)};
        try{
            p.enabled=false;p.transform.position=new Vector3(0,.04f,-21);p.enabled=true;Physics.SyncTransforms();
            for(int j=0;j<route.Length;j++){
                for(int i=0;i<2000;i++){
                    var v=p.transform.position;var d=route[j]-new Vector2(v.x,v.z);
                    if(d.magnitude<.065f)break;
                    t.Walk(new Vector3(d.x,0,d.y).normalized,1f/60);
                    if(i==1999)throw new System.Exception("Blocked "+j+" at "+p.transform.position);
                }
                Log("Walk "+j+" "+p.transform.position.ToString("F3"));
                if(j==9||j==14){
                    float h=t.eye.transform.position.y;
                    if(Mathf.Abs(h-(j==9?6.52f:11.184f))>.1f)throw new System.Exception("Eye height "+h);
                    Log("Stop "+j+" camera height = "+h);
                }
            }
            Log("Terrace route passed");
        }finally{p.enabled=false;p.transform.position=origin;p.enabled=true;}
    }
}
}
