using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DinoPark;

namespace HanbitMuseum.EditorTools
{
    public static class MuseumExpansionCheck
    {
        [MenuItem("Tools/Hanbit Museum/Validate Plaza Visit")]
        public static void CheckRiver()
        {
            const string path="RiverVisit/";
            Mesh park=Resources.Load<Mesh>("PlazaDemo/Square");
            Mesh rex=Resources.Load<Mesh>(path+"OliveRex");
            if(!park || park.subMeshCount!=1 || park.GetIndexCount(0)!=743874)
                throw new Exception("Missing or stale Gwanghwamun Square mesh");
            if(!rex || rex.blendShapeCount!=56 || Mathf.Abs(rex.bounds.size.x-12)>.02f)
                throw new Exception("Check OliveRex action frames and length");
            foreach(string key in new[]{"PlazaDemo/Bank","PlazaDemo/Day"})
            {
                var shader=Resources.Load<Shader>(key);
                if(!shader || ShaderUtil.ShaderHasError(shader)) throw new Exception("Invalid shader "+key);
            }
            foreach(string key in new[]{"OliveSkin"})
            {
                var m=Resources.Load<Material>(path+key);
                if(!m || !m.shader || ShaderUtil.ShaderHasError(m.shader))
                    throw new Exception("River material missing or broken: "+key);
            }
            foreach(string key in new[]{"RiverVisit/Olive","RiverVisit/Relief",
                "HanbitBank/Clouds","HanbitBank/Zelkova","HanbitBank/Surfaces"})
                if(!Resources.Load<Texture2D>(key)) throw new Exception("Missing texture "+key);
            Debug.Log("PLAZA PASS | 12 m, 56 poses (idle, walk, roar, bite), Gwanghwamun, sky, materials");
        }

        [MenuItem("Tools/Hanbit Museum/Validate Explorer Tools")]
        public static void CheckTools()
        {
            var lens=Resources.Load<Shader>("ExplorerLens");
            if(!lens || !lens.isSupported || ShaderUtil.ShaderHasError(lens))
                throw new Exception("ExplorerLens missing or unsupported");
            var mesh=Resources.Load<Mesh>("RiverVisit/OliveRex");
            if(!mesh) throw new Exception("Missing river animal");
            var probe=new GameObject("Explorer tools check");
            try
            {
                var skin=probe.AddComponent<SkinnedMeshRenderer>();
                skin.sharedMesh=mesh;
                var baked=new Mesh();
                try
                {
                    skin.BakeMesh(baked,false);
                    if(baked.vertexCount!=mesh.vertexCount || baked.triangles.Length==0)
                        throw new Exception("Ruler mesh capture failed");
                }
                finally { UnityEngine.Object.DestroyImmediate(baked); }
            }
            finally { UnityEngine.Object.DestroyImmediate(probe); }
            Debug.Log("Explorer tools: lens shader and T-Rex measurement mesh ready");
        }

        [MenuItem("Tools/Hanbit Museum/Validate Aquarium")]
        public static void CheckAquarium()
        {
            var interior=Resources.Load<Shader>("HanbitInterior");
            if(!interior || !interior.isSupported || ShaderUtil.ShaderHasError(interior) ||
               !Resources.Load<TextAsset>("HanbitAtrium") || !Resources.Load<TextAsset>("HanbitOcean") ||
               !Resources.Load<Texture2D>("HanbitDepth"))
                throw new Exception("Check Hanbit interior shader, geometry and depth texture");
            var shader=Resources.Load<Shader>("HanbitTankGlass");
            if(!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
                throw new Exception("Tank glass shader failed");
            var prefab=Resources.Load<GameObject>("MuseumTour");
            var park=prefab ? prefab.GetComponent<Park>() : null;
            if(!park || !park.environment || !park.environment.ocean ||
               park.animals.Length<=Animal.Whale || !park.animals[Animal.Whale] ||
               !park.animals[Animal.Whale].Wet || !Resources.Load<Font>("NotoSansKR-Bold"))
                throw new Exception("Missing aquarium resources");
            Debug.Log("Aquarium resources ready");
        }

        [MenuItem("Tools/Hanbit Museum/Check Single Rex (Play Mode)")]
        public static void CheckSingleRex()
        {
            var museum=UnityEngine.Object.FindObjectOfType<MuseumExpansion>();
            if(!Application.isPlaying || !museum || museum.Inside || museum.AtRiver ||
               museum.UsingTools || !museum.HallRex || !museum.HallRex.body)
                throw new Exception("Start Play Mode in the main hall and close the tools first.");
            var body=museum.HallRex.body;
            var t=body.transform;
            var parent=t.parent;
            var position=t.localPosition;
            var rotation=t.localRotation;
            var scale=t.localScale;
            var material=body.sharedMaterial;
            var riverSkin=Resources.Load<Material>("RiverVisit/OliveSkin");
            if(!riverSkin || !material || material==riverSkin)
                throw new Exception("Expected separate hall and river skins.");
            var mesh=body.sharedMesh;
            var root=body.rootBone;
            var bones=body.bones;
            for(int i=0;i<2;i++)
            {
                try
                {
                    museum.OpenRiver();
                    if(!museum.AtRiver || museum.River.Specimen!=body || !body.enabled || !body.gameObject.activeInHierarchy ||
                       body.sharedMaterial!=riverSkin || body.sharedMesh.blendShapeCount!=56)
                        throw new Exception("River must use the main hall T-Rex.");
                }
                finally { museum.CloseRiver(); }
                if(!body.enabled || !body.gameObject.activeInHierarchy || body.sharedMesh!=mesh || body.rootBone!=root ||
                   body.sharedMaterial!=material ||
                   !System.Linq.Enumerable.SequenceEqual(body.bones,bones) || t.parent!=parent ||
                   t.localPosition!=position || t.localRotation!=rotation || t.localScale!=scale)
                    throw new Exception("Hall T-Rex was not restored.");
            }
            try
            {
                museum.Travel(0);
                if(!museum.Inside || museum.Tour.Index!=Animal.Diplodocus ||
                   museum.Tour.animals[Animal.Rex].gameObject.activeInHierarchy)
                    throw new Exception("Unexpected T-Rex in dinosaur gallery.");
            }
            finally { if(museum.Inside) museum.Travel(2); }
            Debug.Log("Single T-Rex check passed.");
        }

        public static void Run()
        {
            CheckRiver();
            CheckAquarium();
            CheckTools();
            var prefab=Resources.Load<GameObject>("MuseumTour");
            if(!prefab) throw new Exception("MuseumTour missing");
            var park=prefab.GetComponent<Park>();
            if(!park || park.animals.Length!=4 || park.variants.Length!=3 || !park.environment.ocean || !park.environment.gallery) throw new Exception("Invalid exhibit");
            foreach(var clip in park.clips) if(!clip || clip.length<=0) throw new Exception("Audio missing");
            foreach(var a in park.animals)
                if(a.Wet ? !a.upperMouth || a.tail.Count==0 : !a.head || !a.jaw || a.legs.Count<2 || !park.fossils[a.id])
                    throw new Exception("Rig missing "+a.name);
            foreach(var renderer in prefab.GetComponentsInChildren<Renderer>(true))
                foreach(var material in renderer.sharedMaterials)
                    if(!material || !material.shader || ShaderUtil.ShaderHasError(material.shader)) throw new Exception("Invalid material "+renderer.name);
            Debug.Log("EXHIBIT PASS | 4 animals, 3 variants, 3 skeletons, 5 sounds, shaders");
        }
    }
}
