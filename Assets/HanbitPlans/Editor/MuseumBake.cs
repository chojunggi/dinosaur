using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace HanbitPlans {
public sealed class MuseumBake {

    const string Output="Assets/HanbitPlans/Exhibition";
    const string ScenePath=Output+"/HanbitEditable.unity";
    readonly Dictionary<string,Transform> groups=new Dictionary<string,Transform>();
    Transform root;
    Mesh container;
    int number;

    static Transform[] Children(Transform t)=>t.Cast<Transform>().ToArray();
    static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}

    public const string Walkthrough="Assets/HanbitWalkthrough/HanbitCave.unity";
    const string R3Scene="Assets/HanbitR3/HanbitR3.unity";
    const string R2Scene="Assets/HanbitR2/HanbitR2.unity";
    const string CurrentSceneMenu="Hanbit/Plans/Play the currently open scene";
    static string Preference=>"Hanbit.R3.CurrentScene."+Application.dataPath;

    [InitializeOnLoadMethod]
    static void SetupPlay(){
        if(Application.isBatchMode || AssetDatabase.IsAssetImportWorkerProcess())return;
        EditorApplication.delayCall+=DefaultPlay;
    }
    static void DefaultPlay(){
        if(EditorApplication.isPlayingOrWillChangePlaymode ||
           !string.IsNullOrEmpty(SessionState.GetString("HanbitPlans.Trial","")) ||
           !string.IsNullOrEmpty(SessionState.GetString("Hanbit.R3.Run","")) ||
           !string.IsNullOrEmpty(SessionState.GetString("Hanbit.R2.Run","")) ||
           !string.IsNullOrEmpty(SessionState.GetString("Hanbit.Audit.Run","")))return;
        if(EditorApplication.isCompiling || EditorApplication.isUpdating){EditorApplication.delayCall+=DefaultPlay;return;}
        bool current=EditorPrefs.GetBool(Preference,false);
        var start=AssetDatabase.LoadAssetAtPath<SceneAsset>(R3Scene);
        if(!start){Debug.LogError("Missing museum scene "+R3Scene);return;}
        EditorSceneManager.playModeStartScene=current?null:start;
        Menu.SetChecked(CurrentSceneMenu,current);
    }
    [MenuItem(CurrentSceneMenu)]
    static void TogglePlay(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        EditorPrefs.SetBool(Preference,!EditorPrefs.GetBool(Preference,false));
        DefaultPlay();
    }
    [MenuItem("Hanbit/R3/Open museum")]
    static void OpenR3(){
        if(SceneManager.GetActiveScene().path!=R3Scene && CanReplaceCurrent())
            EditorSceneManager.OpenScene(R3Scene,OpenSceneMode.Single);
    }
    [MenuItem("Hanbit/R2/Open museum")]
    static void OpenR2(){
        if(SceneManager.GetActiveScene().path!=R2Scene && CanReplaceCurrent())
            EditorSceneManager.OpenScene(R2Scene,OpenSceneMode.Single);
    }
    [MenuItem("Hanbit/Plans/Open editable museum")]
    static void Open(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(SceneManager.GetActiveScene().path!=Walkthrough && CanReplaceCurrent())
            EditorSceneManager.OpenScene(Walkthrough,OpenSceneMode.Single);
    }

    static bool CanReplaceCurrent(){
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)return false;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return false;
        for(int i=0;i<SceneManager.sceneCount;i++){
            if(!SceneManager.GetSceneAt(i).isDirty)continue;
            Debug.LogWarning("Save your scene before opening the editable museum.");
            return false;
        }
        return true;
    }

    [MenuItem("Hanbit/Plans/Legacy/Open local exhibition")]
    static void OpenLegacy(){
        if(!File.Exists(ScenePath)){Create();return;}
        if(SceneManager.GetActiveScene().path==ScenePath)return;
        if(CanReplaceCurrent())EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
    }

    [MenuItem("Hanbit/Plans/Legacy/Create local exhibition")]
    public static void Create(){
        if(File.Exists(ScenePath)){
            Selection.activeObject=AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            Debug.Log("Existing scene preserved: "+ScenePath);return;
        }
        if(!CanReplaceCurrent())throw new OperationCanceledException("Scene creation cancelled. Current scene preserved.");
        Build(false);
    }

    static void Build(bool background){
        bool reuse=Directory.Exists(Output);
        Check(!reuse || !Directory.EnumerateFileSystemEntries(Output).Any(),
              "Exhibition contains files. Existing assets were preserved.");
        var previous=SceneManager.GetActiveScene();
        var setup=EditorSceneManager.GetSceneManagerSetup();
        bool restore=setup.Length>0 && setup.All(entry=>!string.IsNullOrEmpty(entry.path));
        Scene copy=default;
        bool ownsOutput=false;
        try{
            copy=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                background?NewSceneMode.Additive:NewSceneMode.Single);
            if(background){
                if(copy.IsValid() && copy.isLoaded && SceneManager.GetActiveScene()!=copy)
                    SceneManager.SetActiveScene(copy);
                if(!copy.IsValid() || !copy.isLoaded || SceneManager.GetActiveScene()!=copy){
                    Debug.Log("Automatic setup deferred. Use Hanbit > Plans > Open editable museum.");
                    return;
                }
            }
            Check(copy.IsValid() && copy.isLoaded && SceneManager.GetActiveScene()==copy,
                  "Unity did not open an empty museum scene. Exit Prefab Mode and try again.");
            if(!reuse){
                var guid=AssetDatabase.CreateFolder("Assets/HanbitPlans","Exhibition");
                Check(!string.IsNullOrEmpty(guid) && AssetDatabase.GUIDToAssetPath(guid)==Output,
                      "Cannot create Exhibition folder");
            }
            ownsOutput=true;
            var builder=new MuseumBake();
            builder.ConvertScene();
            Check(builder.root.gameObject.scene==copy,"Museum root belongs to another scene");
            EditorSceneManager.MarkSceneDirty(copy);
            Check(EditorSceneManager.SaveScene(copy,ScenePath),"Save failed");
            if(background){
                RestoreActive(previous);
                EditorSceneManager.CloseScene(copy,true);
            }
            copy=EditorSceneManager.OpenScene(ScenePath,background?OpenSceneMode.Additive:OpenSceneMode.Single);
            Validate(copy);
            Selection.activeObject=AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            Debug.Log("Hanbit editable scene saved and reloaded. "+ScenePath);
        }catch{
            if(!background && copy.IsValid() && copy.isLoaded){
                if(restore)EditorSceneManager.RestoreSceneManagerSetup(setup);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            }
            if(background){CloseTemporary(previous,copy);copy=default;}
            if(ownsOutput && AssetDatabase.IsValidFolder(Output)){
                string backup=AssetDatabase.GenerateUniqueAssetPath(Output+"_Incomplete");
                string error=AssetDatabase.MoveAsset(Output,backup);
                if(!string.IsNullOrEmpty(error))Debug.LogWarning(error);
            }
            throw;
        }finally{
            if(background)CloseTemporary(previous,copy);
            EditorUtility.ClearProgressBar();
        }
    }
    static void RestoreActive(Scene previous){
        if(previous.IsValid() && previous.isLoaded && SceneManager.GetActiveScene()!=previous)
            SceneManager.SetActiveScene(previous);
    }
    static void CloseTemporary(Scene previous,Scene copy){
        RestoreActive(previous);
        if(copy.IsValid() && copy.isLoaded && copy!=previous)EditorSceneManager.CloseScene(copy,true);
    }
    public static void Validate(Scene scene){
        var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        var driver=all.Select(t=>t.GetComponent<MuseumWalker>()).Single(w=>w);
        Check(driver.eye&&driver.player&&driver.eye.transform.IsChildOf(driver.player.transform),"Player links");

        Check(driver.transform.Find("04_Visitors").childCount==13&&driver.transform.Find("03_Dinosaurs").childCount==3,"Missing exhibits");
        foreach(var t in all){
            var f=t.GetComponent<MeshFilter>();if(f)Check(f.sharedMesh,"Missing mesh "+t.name);
            var r=t.GetComponent<Renderer>();if(r)Check(r.sharedMaterials.All(m=>m),"Missing material "+t.name);
        }
    }
    Transform Group(string key){
        if(!groups.TryGetValue(key,out var g)){
            g=new GameObject(key).transform;g.SetParent(root,false);groups.Add(key,g);
        }
        return g;
    }
    void SaveResource(Object obj){
        if(!obj||EditorUtility.IsPersistent(obj))return;
        obj.hideFlags=HideFlags.None;
        if(obj is Material){
            AssetDatabase.CreateAsset(obj,Output+"/Material_"+(++number).ToString("D3")+".mat");
        }else{
            if(!container){container=(Mesh)obj;AssetDatabase.CreateAsset(obj,Output+"/Architecture.asset");}
            else AssetDatabase.AddObjectToAsset(obj,container);
        }
    }
    static GameObject Mint(string name)=>AssetDatabase.LoadAssetAtPath<GameObject>("Assets/HanbitTerrace/MintGallery/"+name+".prefab");
    void ConvertScene(){
        root=new GameObject("Hanbit Museum").transform;
        var layout=new TerraceWalk{
            transform=root,
            shell=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HanbitPlans/StoneShell.bytes"),
            rex=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TrexUnity/RampagingTRex.fbx"),
            skin=AssetDatabase.LoadAssetAtPath<Material>("Assets/HanbitMuseum/Generated/TrexSkin.mat")
        };
        Check(layout.shell&&layout.rex&&layout.skin,"Missing shell, T. rex or skin");
        layout.Generate();
        var finish=new TerraceFinish{transform=root};
        finish.Bake();finish.Generate();
        new TerraceDaylight{transform=root,finish=finish}.Generate();
        var portrait=new TerracePortrait{transform=root,
            skinShader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/HanbitPlans/Hide.shader"),
            visitorShader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/HanbitPlans/Fabric.shader")};
        portrait.Bake();portrait.Apply();
        var visitors=new[]{"woman-with-long-black-hair","realistic-man","realistic-person","realistic-boy","young-girl-character"};
        int[] roles={0,3,4,1,2,0,4,1,3,2,4,0,3};
        int visitorIndex=0;
        var controller=root.gameObject.AddComponent<MuseumWalker>();
        controller.player=root.Find("Child").GetComponent<CharacterController>();
        controller.eye=controller.player.GetComponentInChildren<Camera>();
        controller.probe=root.GetComponentInChildren<ReflectionProbe>();
        var original=Children(root);
        foreach(var t in original){
            if(t.name=="Visitor"){
                var child=Children(t).Single(a=>a.gameObject.activeSelf);
                var asset=Mint(visitors[roles[visitorIndex++]]);
                if(asset){
                    var guest=Object.Instantiate(asset,t,false);
                    guest.transform.localPosition=Vector3.zero;
                    guest.transform.localScale=Vector3.one*child.localScale.y;
                    guest.transform.localRotation=child.localRotation;
                    Object.DestroyImmediate(child.gameObject);
                }
                t.name="Visitor "+visitorIndex.ToString("D2");
                t.SetParent(Group("04_Visitors"),true);
                continue;
            }
            if(t.name=="rex"||t.name=="diplodocus"||t.name=="titan"){
                var target=Group("03_Dinosaurs");
                var asset=t.name=="rex"?null:Mint(t.name=="titan"?"Argentinosaurus":"Diplodocus");
                if(asset){
                    var model=Object.Instantiate(asset,target,false);
                    model.name=asset.name;
                    model.transform.localPosition=new Vector3(0,.4f,t.name=="titan"?34:20);
                    Object.DestroyImmediate(t.gameObject);
                }else t.SetParent(target,true);
                continue;
            }
            if(t.GetComponent<CharacterController>()){t.SetParent(Group("07_Player"),true);continue;}
            if(t.GetComponent<Light>()||t.GetComponent<ReflectionProbe>()){t.SetParent(Group("06_Lights"),true);continue;}
            if(t.GetComponent<BoxCollider>()){t.SetParent(Group("08_Collision"),true);continue;}
            if(t.GetComponent<TextMesh>()){t.SetParent(Group("09_Signs"),true);continue;}
            var mf=t.GetComponent<MeshFilter>();
            if(!mf||EditorUtility.IsPersistent(mf.sharedMesh))continue;
            if(!t.GetComponent<MeshRenderer>().enabled){Object.DestroyImmediate(t.gameObject);continue;}
            Split(mf);
        }
        foreach(var m in root.GetComponentsInChildren<MeshFilter>(true))SaveResource(m.sharedMesh);
        foreach(var m in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))SaveResource(m.sharedMesh);
        foreach(var r in root.GetComponentsInChildren<Renderer>(true))foreach(var m in r.sharedMaterials)SaveResource(m);
        if(container){EditorUtility.SetDirty(container);AssetDatabase.SaveAssetIfDirty(container);}
        int count=0;
        foreach(var pair in groups.OrderBy(p=>p.Key)){
            EditorUtility.DisplayProgressBar("Hanbit",pair.Key,(float)count/groups.Count);
            pair.Value.SetSiblingIndex(count++);

            var items=pair.Key=="04_Visitors"||pair.Key=="03_Dinosaurs"||pair.Key=="06_Lights"||pair.Key=="07_Player"?
                Children(pair.Value):new[]{pair.Value};
            int index=0;
            foreach(var t in items){
                string path=Output+"/"+pair.Key+"_"+(++index)+".prefab";
                PrefabUtility.SaveAsPrefabAssetAndConnect(t.gameObject,path,InteractionMode.AutomatedAction,out bool ok);
                Check(ok,"Prefab failed "+path);
            }
        }
        controller.player=root.GetComponentInChildren<CharacterController>();
        controller.eye=controller.player.GetComponentInChildren<Camera>();
        controller.probe=root.GetComponentInChildren<ReflectionProbe>();
        EditorUtility.SetDirty(controller);
    }
    void Split(MeshFilter source){
        var m=source.sharedMesh;var r=source.GetComponent<MeshRenderer>();
        var v=m.vertices;var n=m.normals;var uv=m.uv;var tan=m.tangents;var tri=m.triangles;
        bool plant=source.name=="Understorey";
        bool shell=source.name=="Terrace shell";
        bool stone=m.name=="986D50";
        bool bed=source.name=="Botanical bed";
        bool leaf=m.name.StartsWith("Gallery ")&&r.sharedMaterial.IsKeywordEnabled("_EMISSION")&&r.sharedMaterial.mainTexture;
        int step=plant?2016:stone?180:shell?24:bed?4:leaf?16:24;
        var parts=new Dictionary<string,List<int>>();
        for(int start=0;start<v.Length;){
            int length=Math.Min(v.Length-start,stone&&v.Length-start==24?24:step);
            var p=v[start];string zone=p.z< -11.85f?"01_Cave":p.z<12?"02_Hall":"02_Giants";
            string id=zone+"|"+m.name+"_"+start;
            if(plant)id="05_Plants|Fern_"+Mathf.RoundToInt(p.z*1000)+"_"+start;
            else if(leaf||bed||!shell||m.name=="29383D"||m.name=="CF984E"){
                string group=leaf?"05_Plants":bed?"05_Beds":zone;
                int span=leaf?2:6;
                id=group+"|"+m.name+"_"+Mathf.FloorToInt(p.x/span)+"_"+Mathf.FloorToInt(p.z/span);
            }else if(stone)id="01_Cave|Rock_"+start;
            else if(m.name=="DCCFB5")id="02_Floors|Floor_"+start;
            else if(m.name=="9DDADA")id="02_Terrace|Glass_"+start;
            if(!parts.TryGetValue(id,out var list)){list=new List<int>();parts[id]=list;}
            for(int j=0;j<length;j++)list.Add(start+j);
            start+=length;
        }
        // Each independent primitive uses a contiguous vertex range. Preserve triangle order and UV seams.
        var remap=new int[v.Length];var owners=new int[v.Length];
        var bins=parts.ToArray();var faces=new List<int>[bins.Length];
        for(int b=0;b<bins.Length;b++){
            faces[b]=new List<int>();var list=bins[b].Value;
            for(int j=0;j<list.Count;j++){owners[list[j]]=b;remap[list[j]]=j;}
        }
        for(int i=0;i<tri.Length;i+=3){
            int b=owners[tri[i]];
            if(b!=owners[tri[i+1]]||b!=owners[tri[i+2]]){
                source.transform.SetParent(Group("05_Combined"),true);return;
            }
            for(int j=0;j<3;j++)faces[b].Add(remap[tri[i+j]]);
        }
        for(int b=0;b<bins.Length;b++){
            var ids=bins[b].Value;var key=bins[b].Key.Split('|');
            var bounds=new Bounds(v[ids[0]],Vector3.zero);foreach(int i in ids)bounds.Encapsulate(v[i]);
            var center=bounds.center;
            if(plant||leaf)center.y=bounds.min.y;
            var piece=new Mesh{name=key[1],indexFormat=m.indexFormat};
            piece.vertices=ids.Select(i=>v[i]-center).ToArray();
            if(n.Length==v.Length)piece.normals=ids.Select(i=>n[i]).ToArray();
            if(uv.Length==v.Length)piece.uv=ids.Select(i=>uv[i]).ToArray();
            if(tan.Length==v.Length)piece.tangents=ids.Select(i=>tan[i]).ToArray();
            piece.triangles=faces[b].ToArray();piece.RecalculateBounds();
            var go=new GameObject(key[1]+"_"+Group(key[0]).childCount);
            go.transform.SetParent(Group(key[0]),false);go.transform.localPosition=center;
            go.AddComponent<MeshFilter>().sharedMesh=piece;
            var target=go.AddComponent<MeshRenderer>();target.sharedMaterial=r.sharedMaterial;
            target.shadowCastingMode=r.shadowCastingMode;target.receiveShadows=r.receiveShadows;
            if(shell&&!stone&&groups.TryGetValue("08_Collision",out var physics)){
                var hit=Children(physics).FirstOrDefault(t=>(t.position-go.transform.position).sqrMagnitude<.00001f);
                if(hit)hit.SetParent(go.transform,true);
            }
        }
        Object.DestroyImmediate(source.gameObject);Object.DestroyImmediate(m);
    }
}
}
