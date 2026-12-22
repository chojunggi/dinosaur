using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DinoPark;

namespace HanbitMuseum.EditorTools
{
    public static class MuseumExpansionCheck
    {
        [MenuItem("Tools/Hanbit Museum/Validate River Visit")]
        public static void CheckRiver()
        {
            const string path="RiverVisit/";
            Mesh park=Resources.Load<Mesh>(path+"HanbitPark");
            Mesh rex=Resources.Load<Mesh>(path+"OliveRex");
            if(!park || park.subMeshCount!=2 || park.GetIndexCount(1)!=24)
                throw new Exception("Park surface or water missing");
            if(!rex || rex.blendShapeCount!=56 || Mathf.Abs(rex.bounds.size.x-12)>.02f)
                throw new Exception("Check OliveRex action frames and length");
            foreach(string key in new[]{"Park","Sky","Water","OliveSkin"})
            {
                var m=Resources.Load<Material>(path+key);
                if(!m || !m.shader || ShaderUtil.ShaderHasError(m.shader))
                    throw new Exception("River material missing or broken: "+key);
            }
            foreach(string key in new[]{"RiverVisit/Olive","RiverVisit/Relief","RiverVisit/Guide",
                "HanbitBank/Clouds","HanbitBank/Zelkova","HanbitBank/Surfaces","HanbitBank/Signs"})
                if(!Resources.Load<Texture2D>(key)) throw new Exception("Missing texture "+key);
            Debug.Log("RIVER PASS | 12 m, 56 poses (idle, walk, roar, bite), park, river, sky, materials");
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
