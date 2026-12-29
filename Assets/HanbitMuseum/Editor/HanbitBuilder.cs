using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace HanbitMuseum.EditorTools
{
    public static class HanbitBuilder
    {
        const string Root = "Assets/HanbitMuseum";
        const string Data = Root + "/Data/";
        const string Output = Root + "/Generated";
        const string SceneFile = Output + "/MuseumHall.unity";

        [Serializable] class Part
        {
            public string name,folder;
            public int v,i;
            public float[] pos;
        }
        [Serializable] class Hit {public int group; public float x,y,z,w,h,l,angle;}
        [Serializable] class Layout {public Part[] groups;public Hit[] bounds;}

        // Only the standalone project opts into building the scene on first import.
        [InitializeOnLoadMethod]
        static void Init()
        {
            if (Application.isBatchMode || !File.Exists("HanbitMuseumFirstOpen.txt")) return;
            EditorApplication.delayCall += FirstOpen;
            EditorSceneManager.sceneOpened += (scene, mode) =>
            {
                if (scene.path == SceneFile && mode == OpenSceneMode.Single)
                    EditorApplication.delayCall += UpgradeHall;
            };
        }
        static void UpgradeHall()
        {
            if (!EditorApplication.isCompiling && !EditorApplication.isUpdating)
                TrexInstaller.UpgradeOpenHall();
        }
        static void FirstOpen()
        {
            if(EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += FirstOpen;
                return;
            }
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene=SceneManager.GetActiveScene();
            if(!scene.IsValid() || !scene.isLoaded || scene.isDirty || SceneManager.sceneCount!=1) return;
            if(scene.path==SceneFile) { UpgradeHall(); return; }
            if(!string.IsNullOrEmpty(scene.path)) return;
            // Never displace another project scene or a visitor's unsaved objects.
            foreach(var root in scene.GetRootGameObjects())
                if(root.transform.childCount!=0 ||
                    !(root.name=="Main Camera" && root.GetComponent<Camera>() ||
                      root.name=="Directional Light" && root.GetComponent<Light>())) return;
            // Match the default Play scene in the full project. Standalone exports keep their hall.
            const string currentMuseum = "Assets/HanbitR3/HanbitR3.unity";
            if(File.Exists(currentMuseum)) EditorSceneManager.OpenScene(currentMuseum);
            else if(File.Exists(SceneFile)) EditorSceneManager.OpenScene(SceneFile);
            else Build();
        }
        [MenuItem("Tools/Hanbit Museum/Open or create hall")]
        public static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(File.Exists(SceneFile))
            {
                EditorSceneManager.OpenScene(SceneFile);
                TrexInstaller.UpgradeOpenHall();
            }
            else Build();
        }
        [MenuItem("Tools/Hanbit Museum/Build fresh copy")]
        public static void BuildCopy()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }
        static GameObject Node(string name,Transform parent=null)
        {
            var g = new GameObject(name);
            if(parent!=null)g.transform.SetParent(parent,false);
            return g;
        }
        static Texture2D ImageFile(string name)
        {
            string path = Data+name+".png";
            var t = AssetImporter.GetAtPath(path) as TextureImporter;
            if(t==null)throw new FileNotFoundException(path);
            bool depth = name=="Shade";
            t.textureType=TextureImporterType.Default;
            t.sRGBTexture=false;
            t.maxTextureSize=name=="Mural"?4096:2048;
            t.mipmapEnabled=!depth;
            t.npotScale=TextureImporterNPOTScale.None;
            t.filterMode=depth?FilterMode.Point:FilterMode.Trilinear;
            t.wrapMode=(name=="Cloud"||name=="Stone")?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            t.textureCompression=TextureImporterCompression.Uncompressed;
            t.anisoLevel=depth?0:4;
            t.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Mesh ReadPart(Part p,BinaryReader reader)
        {
            var verts=new Vector3[p.v]; var normals=new Vector3[p.v];var uv=new Vector2[p.v];
            var colors=new Color32[p.v];var indices=new int[p.i];
            for(int j=0;j<p.v;j++)
            {
                verts[j]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                normals[j]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                uv[j]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                colors[j]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
            }
            for(int j=0;j<p.i;j++)indices[j]=reader.ReadInt32();
            var mesh=new Mesh {name=p.name, vertices=verts, normals=normals, uv=uv, colors32=colors, triangles=indices};
            mesh.RecalculateBounds();
            return mesh;
        }
        static void Attach(GameObject obj,Mesh m,Material mat)
        {
            obj.AddComponent<MeshFilter>().sharedMesh=m;
            var mr=obj.AddComponent<MeshRenderer>();
            mr.sharedMaterial=mat;
            mr.shadowCastingMode=ShadowCastingMode.Off;
            mr.receiveShadows=false;
            mr.lightProbeUsage=LightProbeUsage.Off;
            mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }
        public static void Build()
        {
            var layout=JsonUtility.FromJson<Layout>(File.ReadAllText(Data+"Scene.json"));
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Root+"/HanbitDay.shader");
            if(!shader)throw new InvalidOperationException("HanbitDay shader import incomplete. Retry Tools > Hanbit Museum > Open or create hall.");
            var atlas=ImageFile("Labels");
            var shade=ImageFile("Shade");
            var cloud=ImageFile("Cloud");
            var shop=ImageFile("Mural");
            var field=ImageFile("Field");
            var news=ImageFile("Stone");
            string dir=Output;
            for(int i=2;AssetDatabase.IsValidFolder(dir);i++) dir=Output+"_"+i;
            AssetDatabase.CreateFolder(Root,Path.GetFileName(dir));
            var mat=new Material(shader){name="Hanbit daylight"};
            mat.SetTexture("_Atlas",atlas);mat.SetTexture("_Shade",shade);mat.SetTexture("_Cloud",cloud);
            mat.SetTexture("_Shop",shop);
            mat.SetTexture("_Field",field);
            mat.SetTexture("_News",news);
            AssetDatabase.CreateAsset(mat,dir+"/Daylight.mat");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var museum=Node("Hanbit Museum");
            var parents=new Dictionary<string,Transform>();
            var parts=new List<Transform>();
            using(var reader=new BinaryReader(File.OpenRead(Data+"Blocks.bytes")))
            {
                for(int j=0;j<layout.groups.Length;j++)
                {
                    var data=layout.groups[j];
                    if(!parents.TryGetValue(data.folder,out var parent))
                    {
                        parent=Node(data.folder,museum.transform).transform;
                        parents.Add(data.folder,parent);
                    }
                    var part=Node(data.name,parent);
                    part.transform.localPosition=new Vector3(data.pos[0],data.pos[1],data.pos[2]);
                    var mesh=ReadPart(data,reader);
                    AssetDatabase.CreateAsset(mesh,dir+"/"+j.ToString("D2")+"_"+data.name+".asset");
                    Attach(part,mesh,mat);
                    parts.Add(part.transform);
                }
                if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidDataException("Extra mesh data");
            }
            foreach(var h in layout.bounds)
            {
                var hit=Node("Collision",parts[h.group]);
                hit.transform.position=new Vector3(h.x,h.y,h.z);
                hit.transform.rotation=Quaternion.Euler(0,h.angle,0);
                hit.AddComponent<BoxCollider>().size=new Vector3(h.w,h.h,h.l);
            }
            var centers=new[]{new Vector3(0,.728f,0),new Vector3(-8.26f,.728f,21.76f),new Vector3(7.85f,.728f,21f)};
            var headings=new[]{103.75f,146.72f,225.31f};
            for(int i=0;i<centers.Length;i++)
            {
                var anchor=Node("DinoAnchor"+(i+1),museum.transform).transform;
                anchor.localPosition=centers[i];
                anchor.localRotation=Quaternion.Euler(0,headings[i],0);
            }
            var sky=GameObject.CreatePrimitive(PrimitiveType.Cube);
            sky.name="Summer sky";
            UnityEngine.Object.DestroyImmediate(sky.GetComponent<Collider>());
            Mesh cube=UnityEngine.Object.Instantiate(sky.GetComponent<MeshFilter>().sharedMesh);
            cube.name="Sky box";
            var color=new Color32[cube.vertexCount];
            for(int k=0;k<color.Length;k++)color[k]=new Color32(255,255,255,19);
            cube.colors32=color;
            AssetDatabase.CreateAsset(cube,dir+"/Sky.asset");
            sky.GetComponent<MeshFilter>().sharedMesh=cube;
            sky.GetComponent<MeshRenderer>().sharedMaterial=mat;
            sky.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            sky.transform.localScale=Vector3.one*502;
            var light=Node("Sun for added characters").AddComponent<Light>();
            light.type=LightType.Directional;
            light.transform.rotation=Quaternion.LookRotation(new Vector3(.42f,-1,.27f));
            light.color=new Color(1,.953f,.873f); light.intensity=1.1f; light.shadows=LightShadows.Soft;
            RenderSettings.sun=light;RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.63f,.69f,.78f);
            var player=Node("Child view");
            player.transform.position=new Vector3(3.2f,.02f,-12);
            player.transform.rotation=Quaternion.Euler(0,-11,0);
            var motor=player.AddComponent<CharacterController>();
            motor.height=1.22f; motor.radius=.22f; motor.center=Vector3.up*.61f;
            motor.skinWidth=.025f; motor.stepOffset=.26f; motor.minMoveDistance=0;
            var view=Node("Main Camera",player.transform);
            view.tag="MainCamera";
            view.transform.localPosition=Vector3.up*1.16f;
            view.transform.localRotation=Quaternion.Euler(-14,0,0);
            var cam=view.AddComponent<Camera>();cam.fieldOfView=58;
            cam.nearClipPlane=.08f; cam.farClipPlane=550f;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.65f,.84f,1);
            view.AddComponent<AudioListener>();
            var walk=player.AddComponent<HanbitWalk>();walk.eyes=view.transform;walk.eyeHeight=1.16f;
            TrexInstaller.Install(museum.transform, dir);
            var path=dir+"/MuseumHall.unity";
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,path)) throw new IOException("Scene save failed: "+path);
            if(File.Exists("HanbitMuseumFirstOpen.txt") && EditorBuildSettings.scenes.Length==0)
                EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
            if(SceneView.lastActiveSceneView!=null)
                SceneView.lastActiveSceneView.LookAt(new Vector3(0,3,3),Quaternion.Euler(19,-17,0),21,false,true);
            Debug.Log("Hanbit Museum ready. Press Play. "+path);
        }
    }
}

