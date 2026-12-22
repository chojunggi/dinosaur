using System.Collections.Generic;
using UnityEngine;

namespace HanbitMuseum
{
    // A third exhibit in the existing museum scene. No scene switch or persistent camera.
    public sealed class RiverVisit : MonoBehaviour
    {
        const string Folder="RiverVisit/";
        readonly List<Material> materials=new List<Material>();
        public Camera View => view;
        public SkinnedMeshRenderer Specimen => rex;
        public bool ToolMode { get; set; }
        Camera view;
        SkinnedMeshRenderer rex;
        bool savedFog, dragging;
        float yaw,pitch;
        int previous=-1;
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
        internal Aquarium Aquarium { get; private set; }
        public bool AtEntrance => Aquarium.InReach(view.transform);
        public void EntranceView() => Spot(new Vector3(-20,1.2f,10.75f),new Vector3(-20,2.82f,14));
        public void Build()
        {
            Aquarium=new Aquarium(transform,Load<Font>("NotoSansKR-Bold"),materials);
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

            var skin=Copy("OliveSkin");
            skin.mainTexture=Load<Texture2D>(Folder+"Olive");
            skin.SetTexture("_BumpMap",Load<Texture2D>(Folder+"Relief"));
            skin.EnableKeyword("_NORMALMAP");
            skin.SetFloat("_Glossiness",.32f);
            rex=Part("티라노사우루스 • 12 m").AddComponent<SkinnedMeshRenderer>();
            rex.sharedMesh=Load<Mesh>(Folder+"OliveRex");
            rex.sharedMaterial=skin;
            rex.localBounds=new Bounds(new Vector3(0,2.5f,0),new Vector3(13,5.4f,5));
            rex.transform.localPosition=new Vector3(-7,.029f,14.85f);
            rex.transform.localRotation=Quaternion.Euler(0,-13,0);
        }
        void OnEnable()
        {
            savedFog=RenderSettings.fog;
            RenderSettings.fog=false;
        }
        void OnDisable()
        {
            RenderSettings.fog=savedFog;
            ClearInput();
        }
        void OnDestroy()
        {
            foreach(var m in materials) if(m) Destroy(m);
        }
        void Spot(Vector3 eye,Vector3 target)
        {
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
            var target=new Vector3(-7.85f,2.65f,14.85f);
            float distance=8.45f;
            Spot(new Vector3(-7.35f,1.2f,14.85f-distance),target);
            view.fieldOfView=Mathf.Max(62, Camera.HorizontalToVerticalFieldOfView(85,Mathf.Max(.3f,view.aspect)));
        }
        public void Near() => Spot(new Vector3(-7.8f,1.2f,12.15f),new Vector3(-10,3.1f,14.3f));
        public void Deck() => Spot(new Vector3(-25,6.4f,7.8f),new Vector3(-7,1.6f,17.2f));

        public bool Measuring { get; set; }
        float idleClock, petUntil;
        public void Pet() => petUntil=Time.time+1.15f;
        void Update()
        {
            if(Measuring) { ClearInput(); return; }
            idleClock+=Time.deltaTime*(Time.time<petUntil ? 1.45f : 1f);
            int count=rex.sharedMesh.blendShapeCount;
            if(count>0)
            {
                float f=Mathf.Repeat(idleClock*2,count);
                int i=(int)f;
                if(previous!=i && previous>=0)
                {
                    rex.SetBlendShapeWeight(previous,0);
                    rex.SetBlendShapeWeight((previous+1)%count,0);
                }
                rex.SetBlendShapeWeight(i,100*(1-(f-i)));
                rex.SetBlendShapeWeight((i+1)%count,100*(f-i));
                previous=i;
            }
            if(ToolMode || Aquarium.Opening) ClearInput(); else MoveVisitor();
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
            var step=Quaternion.Euler(0,yaw,0)*new Vector3(axes.x,0,axes.y)
                *(3.25f*Mathf.Min(Time.deltaTime,.08f));
            var pos=view.transform.position;
            pos.y=Mathf.MoveTowards(pos.y,1.2f,Time.deltaTime*4);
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
            if(Aquarium.Blocks(p)) return false;
            var q=rex.transform.InverseTransformPoint(p);
            if(Mathf.Abs(q.x)<5.95f && Mathf.Abs(q.z)<(Mathf.Abs(q.x)<2.1f?2.15f:1.05f))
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
