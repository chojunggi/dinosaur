using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using HanbitMuseum.EditorTools;
using Object=UnityEngine.Object;

namespace Hanbit.City.EditorTools
{
    public static class HanRiverScene
    {
        const string Root="Assets/HanbitCity/";
        const string PathToScene=Root+"HanRiver.unity";

        [MenuItem("Tools/Hanbit Museum/Explore Han River")]
        public static void Explore()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(File.Exists(PathToScene))EditorSceneManager.OpenScene(PathToScene);
            else Create();
            EditorApplication.EnterPlaymode();
        }
        static T Asset<T>(string path) where T:Object
        {
            var obj=AssetDatabase.LoadAssetAtPath<T>(Root+path);
            if(!obj)throw new FileNotFoundException(Root+path);
            return obj;
        }
        static void Create()
        {
            var data=Asset<TextAsset>("Hanbit.bytes");
            var city=Asset<Shader>("HanbitCity.shader");
            var river=Asset<Shader>("HanRiver.shader");
            var sky=Asset<Shader>("HanSky.shader");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Hanbit | Explorer",typeof(Camera),typeof(AudioListener));
            camera.tag="MainCamera";
            camera.transform.SetPositionAndRotation(new Vector3(-278,63,-332),Quaternion.Euler(6,23,0));
            var world=camera.AddComponent<HanbitWorld>();
            world.data=data;world.cityShader=city;world.riverShader=river;world.skyShader=sky;
            var sun=new GameObject("Afternoon sun").AddComponent<Light>();
            sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;
            sun.transform.rotation=Quaternion.LookRotation(new Vector3(.57f,-.76f,.32f));
            sun.intensity=1.12f;sun.color=new Color(1,.96f,.9f);
            RenderSettings.sun=sun;RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.6f,.72f,.82f);
            RenderSettings.ambientEquatorColor=new Color(.53f,.58f,.62f);
            RenderSettings.ambientGroundColor=new Color(.34f,.36f,.34f);
            AddRex();
            if(!EditorSceneManager.SaveScene(scene,PathToScene))
                throw new IOException("Could not save "+PathToScene);
        }
        // Use the project's existing FBX, material, rig measurements and idle controller.
        // No importer changes and no edits to any museum scene.
        static void AddRex()
        {
            const string source="Assets/TrexUnity/RampagingTRex.fbx";
            const string folder="Assets/HanbitMuseum/Generated/";
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(source);
            var skin=AssetDatabase.LoadAssetAtPath<Material>(folder+"TrexSkin.mat");
            var controller=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(folder+"Trex.controller");
            var idle=AssetDatabase.LoadAllAssetsAtPath(source).OfType<AnimationClip>().FirstOrDefault(a=>
                !a.name.StartsWith("__") && a.name.IndexOf("idle",StringComparison.OrdinalIgnoreCase)>=0);
            if(!model || !skin || !controller || !idle){
                Debug.LogWarning("Missing museum T-Rex assets. The city will open without the exhibit.");return;
            }
            var anchor=new GameObject("River walk | 12 m T-Rex");
            try{
                var fit=new GameObject("Scale").transform;
                fit.SetParent(anchor.transform,false);
                var rex=Object.Instantiate(model,fit,false);
                rex.transform.localPosition=Vector3.zero;
                var animator=rex.GetComponent<Animator>();
                if(!animator)animator=rex.AddComponent<Animator>();
                animator.applyRootMotion=false;
                rex.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial=skin;
                idle.SampleAnimation(rex,0);
                TrexInstaller.FitToStand(fit,rex);
                animator.runtimeAnimatorController=controller;
                anchor.transform.SetPositionAndRotation(new Vector3(-269,.025f,-311),Quaternion.Euler(0,-68,0));
            }catch(Exception ex){
                Object.DestroyImmediate(anchor);
                Debug.LogWarning("City loaded without T-Rex. "+ex.Message);
            }
        }
    }
}
