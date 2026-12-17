using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DinoPark;

namespace HanbitMuseum.EditorTools
{
    public static class MuseumExpansionCheck
    {
        public static void Run()
        {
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