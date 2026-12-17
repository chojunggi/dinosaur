using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace HanbitMuseum.EditorTools
{
    public sealed class DinoPlacement : EditorWindow
    {
        [SerializeField] GameObject asset;
        [SerializeField] float targetLength = 0;
        [SerializeField] float heading, lift;
        [SerializeField] int exhibit;
        [SerializeField] string status;

        [MenuItem("Tools/Hanbit Museum/Place dinosaur")]
        static void Launch()
        {
            var window=GetWindow<DinoPlacement>("공룡 배치");
            window.minSize=new Vector2(410,435);
            var sel=Selection.activeObject as GameObject;
            if(IsModel(sel))window.asset=sel;
            window.Show();
        }
        static bool IsModel(GameObject g)
        {
            return g && EditorUtility.IsPersistent(g) && PrefabUtility.IsPartOfPrefabAsset(g)
                && g.GetComponentsInChildren<Renderer>(true).Length>0;
        }
        void OnGUI()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("한빛 자연사박물관  /  공룡 배치",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Project 창에서 공룡 프리팹이나 FBX를 아래 칸으로 끌어오세요. 완성 프리팹을 권장합니다. 원본은 수정하지 않습니다.",MessageType.Info);
            asset=(GameObject)EditorGUILayout.ObjectField("공룡 모델",asset,typeof(GameObject),false);
            if(GUILayout.Button("Project 창에서 선택한 모델 사용") && IsModel(Selection.activeObject as GameObject))
                asset=Selection.activeObject as GameObject;
            exhibit=EditorGUILayout.Popup("전시대",exhibit,new[]{"01 티라노사우루스","02 브라키오사우루스","03 트리케라톱스"});
            heading=EditorGUILayout.Slider("추가 회전 (°)",heading,-180,180);
            targetLength=Mathf.Clamp(EditorGUILayout.FloatField("수평 길이 (m, 0 = 원본)",targetLength),0,32);
            lift=EditorGUILayout.Slider("바닥 높이 조정 (m)",lift,-1,1);
            var anchor=GameObject.Find("Hanbit Museum/DinoAnchor"+(exhibit+1));
            if(!anchor)
            {
                if(GUILayout.Button("한빛 자연사박물관 씬 열기")) {HanbitBuilder.Open();return;}
            }
            else
            {
                using(new EditorGUI.DisabledScope(!IsModel(asset)||EditorApplication.isPlayingOrWillChangePlaymode))
                {
                    if(GUILayout.Button("전시대에 배치 / 교체",GUILayout.Height(34)))Place(anchor.transform);
                }
            }
            if(anchor && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                var model=anchor.transform.Find("Dino Preview");
                var proxy=anchor.transform.parent.Find("Specimens/Specimen "+(exhibit+1));
                if(model && proxy && GUILayout.Button("선택한 전시대의 기본 골격으로 복원"))
                {
                    Undo.DestroyObjectImmediate(model.gameObject);
                    Undo.RecordObject(proxy.gameObject,"Restore skeleton");
                    proxy.gameObject.SetActive(true);
                    EditorSceneManager.MarkSceneDirty(anchor.scene);
                    status="기본 골격 복원 완료";
                }
            }
            EditorGUILayout.HelpBox("배치 또는 복원 후 Tools > Hanbit Museum > Rebake museum shadows로 기존 골격 그림자를 갱신하세요.",MessageType.Info);
            if(!string.IsNullOrEmpty(status))EditorGUILayout.HelpBox(status,MessageType.Info);
            EditorGUILayout.LabelField("배치 후 Ctrl+S로 씬 저장  ·  Ctrl+Z로 취소",EditorStyles.miniLabel);
        }
        internal static Bounds WorldBounds(GameObject go)
        {
            bool any=false;
            Bounds all=new Bounds();
            foreach(var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if(!r.enabled || !r.gameObject.activeInHierarchy || (!(r is MeshRenderer)&&!(r is SkinnedMeshRenderer)))continue;
                if(r is SkinnedMeshRenderer skin && skin.sharedMesh)
                {
                    var mesh=new Mesh();
                    try {
                        // In this editor BakeMesh(false) already includes the FBX transform scale.
                          skin.BakeMesh(mesh,false);
                        foreach(Vector3 local in mesh.vertices)
                        {
                            var p=skin.transform.position+skin.transform.rotation*local;
                            if(!any)all=new Bounds(p,Vector3.zero);else all.Encapsulate(p);
                            any=true;
                        }
                    } finally { DestroyImmediate(mesh); }
                }
                else
                {
                    if(!any)all=r.bounds;else all.Encapsulate(r.bounds);
                    any=true;
                }
            }
            if(!any || all.size.sqrMagnitude<0.000001f)
                throw new InvalidOperationException("활성화된 MeshRenderer 또는 SkinnedMeshRenderer가 있는 프리팹을 선택하세요.");
            return all;
        }
        void Place(Transform anchor)
        {
            var scene=anchor.gameObject.scene;
            var previous=anchor.Find("Dino Preview");
            Undo.IncrementCurrentGroup();
            int action=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("한빛 자연사박물관 공룡 배치");
            GameObject wrapper=null;
            try
            {
                wrapper=new GameObject("Dino Preview");
                SceneManager.MoveGameObjectToScene(wrapper,scene);
                wrapper.transform.SetParent(anchor,false);
                var g=(GameObject)PrefabUtility.InstantiatePrefab(asset,wrapper.transform);
                if(!g)throw new InvalidOperationException("이 파일을 프리팹으로 불러올 수 없습니다.");
                g.SetActive(true);
                g.transform.localPosition=Vector3.zero;
                wrapper.transform.rotation=Quaternion.identity;
                Bounds initial=WorldBounds(g);
                float length=Mathf.Max(initial.size.x,initial.size.z);
                if(targetLength>0 && length>.0001f)
                    wrapper.transform.localScale=Vector3.one*(targetLength/length);
                wrapper.transform.localRotation=Quaternion.Euler(0,heading,0);
                Bounds b=WorldBounds(g);
                Vector3 targetPoint=anchor.position+Vector3.up*lift;
                wrapper.transform.position+=targetPoint-new Vector3(b.center.x,b.min.y,b.center.z);
                if(previous)Undo.DestroyObjectImmediate(previous.gameObject);
                Undo.RegisterCreatedObjectUndo(wrapper,"공룡 배치");
                var skeleton=anchor.parent.Find("Specimens/Specimen "+(exhibit+1));
                if(skeleton)
                {
                    Undo.RecordObject(skeleton.gameObject,"Hide skeleton");
                    skeleton.gameObject.SetActive(false);
                }
                Undo.CollapseUndoOperations(action);
                Selection.activeGameObject=wrapper;
                EditorSceneManager.MarkSceneDirty(scene);
                var anim=g.GetComponentInChildren<Animator>(true);
                status=string.Format("배치 완료 · 가로 {0:F1}m / 높이 {1:F1}m / 깊이 {2:F1}m",b.size.x,b.size.y,b.size.z);
                if(!anim||!anim.runtimeAnimatorController)status+="\nAnimator Controller 미연결. 정지 자세로 보일 수 있습니다.";
                if(b.size.x>10f||b.size.z>10f)status+="\n전시대 끝과 천장 간격을 확인하세요.";
                if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.FrameSelected();
            }
            catch(Exception ex)
            {
                if(wrapper)DestroyImmediate(wrapper);
                Undo.RevertAllDownToGroup(action);
                status=ex.Message;
                Debug.LogException(ex);
            }
        }
    }
}

