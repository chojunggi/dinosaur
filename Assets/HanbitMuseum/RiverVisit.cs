using System.Collections.Generic;
using UnityEngine;

namespace HanbitMuseum
{
    // A third exhibit in the existing museum scene. No scene switch or persistent camera.
    public sealed partial class RiverVisit : MonoBehaviour
    {
        const string Folder="RiverVisit/";
        readonly List<Material> materials=new List<Material>();
        public Camera View => view;
        public SkinnedMeshRenderer Specimen => rex;
        public bool ToolMode { get; set; }
        Camera view;
        SkinnedMeshRenderer rex;
        Mesh motionMesh, originalMesh;
        Material riverSkin, originalSkin;
        Transform originalParent, originalRoot;
        Transform[] originalBones;
        Bounds originalBounds;
        Vector3 originalPosition, originalScale;
        Quaternion originalRotation;
        int originalSibling;
        bool savedFog, dragging;
        float yaw,pitch;
        Vector2 last, touchStart, stick;
        int moveFinger=-1, lookFinger=-1;

        void ClearInput()
        {
            moveFinger=lookFinger=-1;
            stick=Vector2.zero;
            dragging=false;
        }

        static T Load<T>(string key) where T: Object
        {
            var item=Resources.Load<T>(key);
            if(!item) throw new System.InvalidOperationException("Missing exhibit resource "+key);
            return item;
        }
        Material Copy(string key)
        {
            var m=new Material(Load<Material>(Folder+key));
            materials.Add(m);
            return m;
        }
        GameObject Part(string label)
        {
            var part=new GameObject(label);
            part.transform.SetParent(transform,false);
            return part;
        }
        public void Build()
        {
            var park=Copy("Park");
            foreach(var key in new[]{"Surfaces","Zelkova","Signs"})
                park.SetTexture("_"+key,Load<Texture2D>("HanbitBank/"+key));
            park.SetTexture("_Market",Load<Texture2D>(Folder+"Guide"));
            var ground=Part("한강 산책로 • 100 m");
            ground.AddComponent<MeshFilter>().sharedMesh=Load<Mesh>(Folder+"HanbitPark");
            ground.AddComponent<MeshRenderer>().sharedMaterials=new[]{park,Copy("Water")};

            var sky=Copy("Sky");
            sky.SetTexture("_Clouds",Load<Texture2D>("HanbitBank/Clouds"));
            view=Part("River camera").AddComponent<Camera>();
            view.tag="MainCamera";
            view.gameObject.AddComponent<AudioListener>();
            view.clearFlags=CameraClearFlags.Skybox;
            view.gameObject.AddComponent<Skybox>().material=sky;
            view.fieldOfView=62;
            view.nearClipPlane=.08f;
            view.farClipPlane=2600;
            view.useOcclusionCulling=false;
            view.allowHDR=false;

            var sun=Part("한강 햇빛").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.transform.rotation=Quaternion.LookRotation(new Vector3(.57f,-.76f,.32f));
            sun.intensity=1.15f;
            sun.color=new Color(1,.97f,.89f);
            sun.shadows=LightShadows.Soft;
            var fill=Part("Sky fill").AddComponent<Light>();
            fill.type=LightType.Directional;
            fill.transform.rotation=Quaternion.Euler(32,215,0);
            fill.intensity=.37f;
            fill.color=new Color(.75f,.86f,1);

            riverSkin=Load<Material>(Folder+"OliveSkin");
            motionMesh=Load<Mesh>(Folder+"OliveRex");
            if(motionMesh.blendShapeCount!=weights.Length)
                throw new System.InvalidOperationException("Unexpected river animation frame count");
            BuildActions();
        }

        // Borrow the hall renderer while both roots are inactive. Restore its skin on return.
        internal void Borrow(SkinnedMeshRenderer body)
        {
            if(rex || !body || body.gameObject.activeInHierarchy)
                throw new System.InvalidOperationException("Expected one inactive hall T-Rex");
            var t=body.transform;
            originalParent=t.parent;
            originalSibling=t.GetSiblingIndex();
            originalPosition=t.localPosition;
            originalRotation=t.localRotation;
            originalScale=t.localScale;
            originalMesh=body.sharedMesh;
            originalSkin=body.sharedMaterial;
            originalRoot=body.rootBone;
            originalBones=body.bones;
            originalBounds=body.localBounds;
            rex=body;
            t.SetParent(transform,false);
            t.localScale=Vector3.one;
            body.rootBone=null;
            body.bones=System.Array.Empty<Transform>();
            body.sharedMesh=motionMesh;
            body.sharedMaterial=riverSkin;
            body.localBounds=new Bounds(new Vector3(0,3,0),new Vector3(14,6.4f,7));
        }

        internal void Restore()
        {
            if(!rex) return;
            var t=rex.transform;
            t.SetParent(originalParent,false);
            t.SetSiblingIndex(originalSibling);
            t.localPosition=originalPosition;
            t.localRotation=originalRotation;
            t.localScale=originalScale;
            rex.sharedMesh=originalMesh;
            rex.sharedMaterial=originalSkin;
            rex.bones=originalBones;
            rex.rootBone=originalRoot;
            rex.localBounds=originalBounds;
            rex=null;
            originalBones=null;
        }

        void OnEnable()
        {
            savedFog=RenderSettings.fog;
            RenderSettings.fog=false;
        }
        void OnDisable()
        {
            RenderSettings.fog=savedFog;
            if(food) StopActions();
            ClearInput();
        }
        void OnDestroy()
        {
            foreach(var m in materials) if(m) Destroy(m);
        }
        void Spot(Vector3 eye,Vector3 target)
        {
            height=verticalSpeed=0;
            view.fieldOfView=62;
            view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            var e=view.transform.eulerAngles;
            yaw=e.y;
            pitch=Mathf.DeltaAngle(0,e.x);
            ClearInput();
        }
        public void Overview()
        {
            // Keep a child's eye height. Widen the framing on tall displays.
            StopActions();
            rex.transform.SetPositionAndRotation(new Vector3(-7,.029f,14.85f),Quaternion.Euler(0,-13,0));
            var target=new Vector3(-7.85f,2.65f,14.85f);
            float distance=8.45f;
            Spot(new Vector3(-7.35f,1.2f,14.85f-distance),target);
            view.fieldOfView=Mathf.Max(62, Camera.HorizontalToVerticalFieldOfView(85,Mathf.Max(.3f,view.aspect)));
        }
        public void Near()
        {
            StopActions();
            var t=rex.transform;
            var offset=t.forward*2.95f;
            var eye=t.position-offset;
            eye.y=Eye;
            if(eye.x>10 || eye.x< -29 || !Clear(eye)) eye+=2*offset;
            Spot(eye,t.TransformPoint(-3,3.1f,0));
        }
        public void Deck() => Spot(new Vector3(-25,6.4f,7.8f),new Vector3(-7,1.6f,17.2f));

        public bool Measuring { get; set; }
        float idleClock, petUntil;
        public void Pet() => petUntil=Time.time+1.15f;
        void Update()
        {
            if(Measuring) { ClearInput(); UpdateHands(0); return; }
            float dt=Mathf.Min(Time.deltaTime,.08f);
            moving=false;
            Gravity(dt);
            if(ToolMode || Feeding) ClearInput();
            else
            {
                if(Input.GetKeyDown(KeyCode.Space)) Jump();
                if(Input.GetKeyDown(KeyCode.F)) ToggleFood();
                else if(Input.GetKeyDown(KeyCode.R)) ToggleRoar();
                else if(Input.GetKeyDown(KeyCode.G)) ToggleWalk();
                if(!Feeding) MoveVisitor();
            }
            AnimateRex(dt);
            UpdateHands(dt);
        }

        void MoveVisitor()
        {
            Vector2 axes=Vector2.zero, delta=Vector2.zero;
            if(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)) axes.y++;
            if(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)) axes.y--;
            if(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)) axes.x++;
            if(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)) axes.x--;
            float ui=Mathf.Min(Screen.width/1080f,Screen.height/560f);
            if(Input.touchCount==0)
            {
                moveFinger=lookFinger=-1;
                stick=Vector2.zero;
                Vector2 p=Input.mousePosition;
                if(Input.GetMouseButtonDown(0))
                {
                    last=p;
                    dragging=p.y>70*ui && p.y<Screen.height-72*ui;
                }
                if(!Input.GetMouseButton(0)) dragging=false;
                if(dragging) delta=p-last;
                last=p;
            }
            else
            {
                dragging=false;
                for(int j=0;j<Input.touchCount;j++)
                {
                    var t=Input.GetTouch(j);
                    Vector2 p=t.position;
                    if(t.phase==TouchPhase.Began && p.y>70*ui && p.y<Screen.height-72*ui)
                    {
                        if(p.x<Screen.width*.5f)
                        {
                            if(moveFinger<0) { moveFinger=t.fingerId; touchStart=p; }
                        }
                        else if(lookFinger<0) lookFinger=t.fingerId;
                    }
                    bool ended=t.phase==TouchPhase.Ended || t.phase==TouchPhase.Canceled;
                    if(t.fingerId==moveFinger)
                    {
                        stick=Vector2.ClampMagnitude((p-touchStart)/Mathf.Max(1,Screen.height*.13f),1);
                        if(ended) { moveFinger=-1; stick=Vector2.zero; }
                    }
                    if(t.fingerId==lookFinger)
                    {
                        if(ended) lookFinger=-1;
                        else delta=t.deltaPosition;
                    }
                }
            }
            delta*=104f/Mathf.Max(1,Screen.height);
            yaw+=delta.x;
            pitch=Mathf.Clamp(pitch-delta.y,-85,85);
            view.transform.rotation=Quaternion.Euler(pitch,yaw,0);
            axes=Vector2.ClampMagnitude(axes+stick,1);
            if(axes.sqrMagnitude<.001f) return;
            moving=true;
            var step=Quaternion.Euler(0,yaw,0)*new Vector3(axes.x,0,axes.y)
                *(3.25f*Mathf.Min(Time.deltaTime,.08f));
            var pos=view.transform.position;
            if(height==0) pos.y=Mathf.MoveTowards(pos.y,1.2f,Time.deltaTime*4);
            var next=pos;
            next.x=Mathf.Clamp(pos.x+step.x,-29,10);
            if(Clear(next)) pos.x=next.x;
            next=pos;
            next.z=Mathf.Clamp(pos.z+step.z,6.32f,23.8f);
            if(Clear(next)) pos.z=next.z;
            view.transform.position=pos;
        }

        bool Clear(Vector3 p)
        {
            // Route around the animal, information board, benches and deck furniture.
            var q=rex.transform.InverseTransformPoint(p);
            if(Overlaps(q))
                return false;
            if(Mathf.Abs(p.x+14.24f)<.52f && Mathf.Abs(p.z-7.87f)<1.84f) return false;
            if(Mathf.Abs(p.x+21.75f)<.98f && Mathf.Abs(p.z-7.58f)<1.08f) return false;
            if(p.z<7.04f && Mathf.Abs(p.x+9.88f)<1.2f) return false;
            if(p.z<6.92f && (Mathf.Abs(p.x+18.7f)<1.4f || Mathf.Abs(p.x+4.5f)<1.4f))
                return false;
            return true;
        }
    }
}
