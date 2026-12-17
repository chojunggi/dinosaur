using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HanbitMuseum.EditorTools
{
    internal static class TrexInstaller
    {
        const string Root = "Assets/TrexUnity/";
        const string Model = Root + "RampagingTRex.fbx";
        const string ScenePath = "Assets/HanbitMuseum/Generated/MuseumHall.unity";
        const string Marker = "T-Rex setup complete";

        // Only migrate a pristine first exhibit. A manually placed model or a deliberate
        // return to the skeleton through DinoPlacement must survive subsequent opens.
        internal static void UpgradeOpenHall(bool explicitRequest = false)
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!explicitRequest && (scene.path != ScenePath || scene.isDirty)) return;
            var museum = scene.GetRootGameObjects().FirstOrDefault(x => x.name == "Hanbit Museum");
            if (!museum || !scene.path.StartsWith("Assets/", StringComparison.Ordinal))
            {
                if (explicitRequest) Debug.LogWarning("저장된 MuseumHall 씬을 먼저 열어 주세요.");
                return;
            }
            string folder = Path.GetDirectoryName(scene.path).Replace('\\', '/');
            if (Install(museum.transform, folder, explicitRequest))
                EditorSceneManager.MarkSceneDirty(scene);
        }

        [MenuItem("Tools/Hanbit Museum/Install T-Rex")]
        static void InstallCurrent() => UpgradeOpenHall(true);

        internal static bool Install(Transform museum, string folder, bool explicitRequest = false)
        {
            var anchor = museum.Find("DinoAnchor1");
            var skeleton = museum.Find("Specimens/Specimen 1");
            if (!anchor || !skeleton) return false;
            if (anchor.childCount > 0)
            {
                if (explicitRequest) Debug.Log("01 전시대에 이미 모델이 있어 유지했습니다.", anchor);
                return false;
            }
            if (!explicitRequest && (museum.Find(Marker) || !skeleton.gameObject.activeSelf)) return false;
            GameObject exhibit = null;
            try
            {
                PrepareModel();
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
                var clips = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>()
                    .Where(c => !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase)).ToArray();
                var idle = clips.FirstOrDefault(c => IsClip(c.name, "idle"));
                var roar = clips.FirstOrDefault(c => IsClip(c.name, "roar"));
                if (!model || !idle || !roar || idle.length <= 0 || roar.length <= 0)
                    throw new InvalidOperationException("RampagingTRex.fbx에 idle 및 roar 클립이 필요합니다.");

                var skin = MakeMaterial(folder);
                var controller = MakeController(folder, idle, roar);
                exhibit = new GameObject("Dino Preview");
                exhibit.transform.SetParent(anchor, false);
                var rex = Object.Instantiate(model, exhibit.transform, false);
                rex.name = "Rampaging T-Rex";
                rex.transform.localPosition = Vector3.zero;
                var animator = rex.GetComponent<Animator>();
                if (!animator) animator = rex.AddComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var body = rex.GetComponentInChildren<SkinnedMeshRenderer>();
                if (!body || !body.sharedMesh) throw new InvalidOperationException("티라노 스킨 메시를 찾을 수 없습니다.");
                body.sharedMaterial = skin;
                body.updateWhenOffscreen = true;
                idle.SampleAnimation(rex, 0f);
                FitToStand(exhibit.transform, rex);
                var show = exhibit.AddComponent<TrexExhibit>();
                show.animator = animator;
                show.body = body;
                show.leftFoot = rex.GetComponentsInChildren<Transform>().FirstOrDefault(
                    t => t.name.StartsWith("bn_LeftFoot.", StringComparison.Ordinal));
                if (show.leftFoot)
                    show.roarLift = MeasureLift(rex, body, roar, anchor.position.y);
                idle.SampleAnimation(rex, 0f);
                animator.runtimeAnimatorController = controller;
                AssetDatabase.SaveAssets();
                skeleton.gameObject.SetActive(false);
                if (!museum.Find(Marker)) new GameObject(Marker).transform.SetParent(museum, false);
            }
            catch (Exception error)
            {
                if (exhibit) Object.DestroyImmediate(exhibit);
                Debug.LogError("티라노 배치 실패. Tools → Hanbit Museum → Install T-Rex로 다시 시도하세요.\n" + error);
                return false;
            }
            // Clear the previous skeleton from the static shadow texture.
            try { HanbitShadows.Bake(); }
            catch (Exception error)
            {
                Debug.LogWarning("기존 그림자를 갱신하려면 Rebake museum shadows를 실행하세요. " + error.Message);
            }
            Debug.Log("01 전시대에 티라노를 배치했습니다. Play 후 스페이스 또는 티라노 터치로 포효합니다.", exhibit);
            return true;
        }

        static bool IsClip(string name, string key)
        {
            return name.EndsWith(key, StringComparison.OrdinalIgnoreCase);
        }

        static void PrepareModel()
        {
            var importer = AssetImporter.GetAtPath(Model) as ModelImporter;
            if (!importer) throw new FileNotFoundException(Model);
            if (importer.animationType != ModelImporterAnimationType.Generic || !importer.importAnimation ||
                importer.optimizeGameObjects)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.importAnimation = true;
                importer.optimizeGameObjects = false;
                importer.SaveAndReimport();
                importer = (ModelImporter)AssetImporter.GetAtPath(Model);
            }
            var clips = importer.clipAnimations;
            if (clips.Length == 0) clips = importer.defaultClipAnimations;
            bool changed = false;
            foreach (var clip in clips)
            {
                bool loop = IsClip(clip.name, "idle");
                if (!loop && !IsClip(clip.name, "roar")) continue;
                if (clip.loopTime == loop) continue;
                clip.loopTime = loop;
                changed = true;
            }
            if (!changed) return;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        internal static void FitToStand(Transform holder, GameObject rex)
        {
            // Align the actual FBX skeleton before measuring it, independent of FBX axes.
            var bones = rex.GetComponentsInChildren<Transform>();
            var head = bones.FirstOrDefault(t => t.name.StartsWith("bn_Head", StringComparison.Ordinal));
            var tail = bones.FirstOrDefault(t => t.name.StartsWith("bn_Tail06", StringComparison.Ordinal));
            holder.rotation = Quaternion.identity;
            if (head && tail)
            {
                var forward = Vector3.ProjectOnPlane(head.position - tail.position, Vector3.up);
                if (forward.sqrMagnitude > 1e-8f)
                    holder.rotation = Quaternion.Inverse(Quaternion.LookRotation(forward, Vector3.up));
            }
            var bounds = DinoPlacement.WorldBounds(rex);
            if (bounds.size.z < 1e-5f) throw new InvalidOperationException("티라노 길이를 계산하지 못했습니다.");
            float scale = 12f / bounds.size.z;
            var floorCenter = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            // Measurements were taken in world axes. Apply the anchor yaw only after centering.
            var delta = (floorCenter - holder.position) * scale;
            var correction = holder.rotation;
            holder.localScale = Vector3.one * scale;
            holder.localRotation = correction;
            holder.localPosition = -delta;
        }

        // The provided roar take briefly drives the left toes below the platform.
        // Sample the imported clip once in the editor instead of skinning on the CPU in Play.
        internal static float[] MeasureLift(GameObject rex, SkinnedMeshRenderer body, AnimationClip roar, float floor)
        {
            int frames = Mathf.Max(1, Mathf.RoundToInt(roar.frameRate * roar.length));
            var lift = new float[frames + 1];
            var vertices = new System.Collections.Generic.List<Vector3>(body.sharedMesh.vertexCount);
            var mesh = new Mesh();
            try
            {
                for (int i = 0; i <= frames; ++i)
                {
                    roar.SampleAnimation(rex, roar.length * i / frames);
                    body.BakeMesh(mesh, false);
                    mesh.GetVertices(vertices);
                    var world = Matrix4x4.TRS(body.transform.position,body.transform.rotation,Vector3.one);
                    float lowest = floor;
                    foreach (var point in vertices)
                        lowest = Mathf.Min(lowest, world.MultiplyPoint3x4(point).y);
                    lift[i] = floor - lowest;
                }
            }
            finally { Object.DestroyImmediate(mesh); }
            return lift;
        }

        static Texture2D Map(string name, bool srgb, bool normal = false)
        {
            string path = Root + "Textures/TRex_" + name + ".png";
            var t = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!t) throw new FileNotFoundException(path);
            var kind = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (t.textureType != kind || t.sRGBTexture != srgb || (normal && t.convertToNormalmap))
            {
                t.textureType = kind;
                t.sRGBTexture = srgb;
                if (normal) t.convertToNormalmap = false;
                t.SaveAndReimport();
            }
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!map) throw new FileNotFoundException(path);
            return map;
        }

        static Material MakeMaterial(string folder)
        {
            var shader = Shader.Find("Standard (Specular setup)");
            if (!shader) throw new InvalidOperationException("Built-in Standard (Specular setup) 셰이더가 필요합니다.");
            var diffuse = Map("Diffuse", true);
            var normal = Map("Normal", false, true);
            var gloss = Map("SpecGloss", true);
            var occlusion = Map("Occlusion", false);
            var mat = new Material(shader) { name = "T-Rex Skin" };
            mat.SetTexture("_MainTex", diffuse);
            mat.SetTexture("_BumpMap", normal);
            mat.SetTexture("_SpecGlossMap", gloss);
            mat.SetTexture("_OcclusionMap", occlusion);
            mat.SetFloat("_GlossMapScale", .72f);
            mat.EnableKeyword("_NORMALMAP");
            mat.EnableKeyword("_SPECGLOSSMAP");
            AssetDatabase.CreateAsset(mat, AssetDatabase.GenerateUniqueAssetPath(folder + "/TrexSkin.mat"));
            return mat;
        }

        static AnimatorController MakeController(string folder, AnimationClip idle, AnimationClip roar)
        {
            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/Trex.controller");
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Roar", AnimatorControllerParameterType.Trigger);
            var sm = controller.layers[0].stateMachine;
            var rest = sm.AddState("Idle", new Vector3(240, 60, 0));
            var call = sm.AddState("Roar", new Vector3(490, 60, 0));
            sm.defaultState = rest;
            rest.motion = idle;
            call.motion = roar;
            var enter = rest.AddTransition(call);
            enter.hasExitTime = false;
            enter.hasFixedDuration = true;
            enter.duration = .16f;
            enter.AddCondition(AnimatorConditionMode.If, 0f, "Roar");
            var back = call.AddTransition(rest);
            back.hasExitTime = true;
            back.exitTime = .98f;
            back.hasFixedDuration = true;
            back.duration = .18f;
            EditorUtility.SetDirty(controller);
            return controller;
        }
    }
}

