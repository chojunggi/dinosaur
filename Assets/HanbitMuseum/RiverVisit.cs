using System.Collections.Generic;
using UnityEngine;

namespace HanbitMuseum
{
    // A third exhibit in the existing museum scene. No scene switch or persistent camera.
    public sealed class RiverVisit : MonoBehaviour
    {
        const string Folder="RiverVisit/";
        readonly List<Material> materials=new List<Material>();
        Camera view;
        SkinnedMeshRenderer rex;
        bool savedFog, dragging;
        float yaw,pitch;
        int previous=-1;
        Vector2 last;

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
            dragging=false;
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
            dragging=false;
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

        void Update()
        {
            int count=rex.sharedMesh.blendShapeCount;
            if(count>0)
            {
                float f=Mathf.Repeat(Time.time*2,count);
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
            Vector2 p=Input.mousePosition;
            float ui=Mathf.Min(Screen.width/1080f,Screen.height/560f);
            if(Input.GetMouseButtonDown(0))
            {
                last=p;
                dragging=p.y>70*ui && p.y<Screen.height-72*ui;
            }
            if(!Input.GetMouseButton(0)) dragging=false;
            if(!dragging)return;
            Vector2 d=(p-last)*(104f/Mathf.Max(1,Screen.height));
            last=p;
            yaw+=d.x;
            pitch=Mathf.Clamp(pitch-d.y,-85,85);
            view.transform.rotation=Quaternion.Euler(pitch,yaw,0);
        }
    }
}
