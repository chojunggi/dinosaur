using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hanbit.City
{
    // Built-in pipeline. Only swap mesh references when crossing 200 m cell boundaries.
    [RequireComponent(typeof(Camera))]
    public sealed class HanbitWorld : MonoBehaviour
    {
        public TextAsset data;
        public Shader cityShader,riverShader,skyShader;
        public bool reflections=true;
        [Range(1,3)]public int nearRadius=2;
        const int Radius=11;
        const float WaterY=-4.5f, FlightY=588f, WalkY=1.16f;
        CityAtlas atlas;
        Material stone,water,sky,oldSky;
        Camera view,mirror;
        RenderTexture reflection;
        MeshRenderer river;
        Transform pool;
        readonly Dictionary<int,MeshFilter> loaded=new Dictionary<int,MeshFilter>(600);
        readonly Stack<MeshFilter> spare=new Stack<MeshFilter>(600);
        readonly List<int> remove=new List<int>(600);
        int lastX=-1000,lastZ=-1000;
        float yaw,pitch;
        bool flight,showMap,vista;
        Vector2 stick,start;
        int moveFinger=-1,lookFinger=-1;
        string location;
        void Start()
        {
            atlas=new CityAtlas(data);
            view=GetComponent<Camera>();
            view.nearClipPlane=.13f;view.farClipPlane=2450;
            view.fieldOfView=62;view.clearFlags=CameraClearFlags.Skybox;
            view.allowHDR=false;view.useOcclusionCulling=false;
            stone=new Material(cityShader){enableInstancing=SystemInfo.supportsInstancing};
            water=new Material(riverShader);sky=new Material(skyShader);
            foreach(string key in new[]{"Market","Zelkova","Surfaces","Signs"})
                stone.SetTexture("_"+key,Resources.Load<Texture2D>("HanbitBank/"+key));
            sky.SetTexture("_Clouds",Resources.Load<Texture2D>("HanbitBank/Clouds"));
            oldSky=RenderSettings.skybox;RenderSettings.skybox=sky;
            pool=new GameObject("Hanbit | streamed blocks").transform;
            var plane=GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name="Han River";plane.transform.SetParent(pool,false);
            plane.transform.position=new Vector3(0,WaterY,0);
            plane.transform.localScale=new Vector3(2500,1,60);
            Destroy(plane.GetComponent<Collider>());
            river=plane.GetComponent<MeshRenderer>();river.sharedMaterial=water;
            river.shadowCastingMode=ShadowCastingMode.Off;river.receiveShadows=false;
            if(Application.isMobilePlatform)nearRadius=1;
            Jump(0);
        }
        MeshFilter Acquire()
        {
            if(spare.Count>0)return spare.Pop();
            var o=new GameObject("City block");
            o.transform.SetParent(pool,false);
            var filter=o.AddComponent<MeshFilter>();
            var ren=o.AddComponent<MeshRenderer>();
            ren.sharedMaterial=stone;
            ren.lightProbeUsage=LightProbeUsage.Off;
            ren.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return filter;
        }
        void Stream()
        {
            const int h=CityAtlas.Half;
            int cx=CityAtlas.Cell(transform.position.x),cz=CityAtlas.Cell(transform.position.z);
            if(cx==lastX && cz==lastZ)return;
            lastX=cx;lastZ=cz;
            remove.Clear();
            foreach(var pair in loaded){
                int x=pair.Key%125-h,z=pair.Key/125-h;
                if(Mathf.Abs(x-cx)>Radius || Mathf.Abs(z-cz)>Radius){
                    pair.Value.gameObject.SetActive(false);spare.Push(pair.Value);remove.Add(pair.Key);
                }
            }
            foreach(int id in remove)loaded.Remove(id);
            for(int z=Mathf.Max(-h,cz-Radius);z<=Mathf.Min(h,cz+Radius);z++)
            for(int x=Mathf.Max(-h,cx-Radius);x<=Mathf.Min(h,cx+Radius);x++){
                var b=atlas.At(x,z);
                if(!b.detail)continue;
                int key=(z+h)*125+x+h;
                MeshFilter filter;
                if(!loaded.TryGetValue(key,out filter)){
                    filter=Acquire();loaded.Add(key,filter);
                    filter.transform.position=new Vector3(x*200,0,z*200);
                    filter.gameObject.SetActive(true);
                }
                bool detail=!flight && Mathf.Max(Mathf.Abs(x-cx),Mathf.Abs(z-cz))<=nearRadius;
                var mesh=detail?b.detail:b.skyline;
                if(filter.sharedMesh!=mesh){
                    filter.sharedMesh=mesh;
                    filter.GetComponent<MeshRenderer>().shadowCastingMode=detail?ShadowCastingMode.On:ShadowCastingMode.Off;
                }
            }
        }
        // Mirror once per frame near the river only. Keep the plane out of its own render.
        void LateUpdate()
        {
            bool active=reflections && Mathf.Abs(transform.position.z)<1050f;
            water.SetFloat("_Reflect",active?1:0);
            if(!active)return;
            if(!mirror){
                mirror=new GameObject("Han River | reflection").AddComponent<Camera>();
                mirror.transform.SetParent(pool,false);
                mirror.enabled=false;
                int width=Application.isMobilePlatform?384:768;
                reflection=new RenderTexture(width,width/2,16,RenderTextureFormat.ARGB32);
                reflection.wrapMode=TextureWrapMode.Clamp;
                water.SetTexture("_Mirror",reflection);
            }
            mirror.CopyFrom(view);mirror.enabled=false;
            mirror.targetTexture=reflection;mirror.allowMSAA=false;
            mirror.rect=new Rect(0,0,1,1);
            mirror.projectionMatrix=view.projectionMatrix;
            var flip=Matrix4x4.Scale(new Vector3(1,-1,1));flip.m13=WaterY*2;
            mirror.transform.position=flip.MultiplyPoint(transform.position);
            mirror.transform.rotation=transform.rotation;
            mirror.worldToCameraMatrix=view.worldToCameraMatrix*flip;
            bool old=GL.invertCulling;
            try{river.enabled=false;GL.invertCulling=!old;mirror.Render();}
            finally{GL.invertCulling=old;river.enabled=true;}
        }
        void Jump(int index)
        {
            var stop=atlas.stops[index];
            vista=index==0;flight=index==1;
            transform.position=new Vector3(stop.x,vista?63:flight?FlightY:WalkY,stop.z);
            yaw=stop.yaw;pitch=stop.pitch;location=stop.label;
            ApplyView();
        }
        void ApplyView()
        {
            showMap=false;moveFinger=lookFinger=-1;stick=Vector2.zero;
            view.nearClipPlane=(flight||vista)?1.5f:.13f;
            lastX=-1000;
            transform.rotation=Quaternion.Euler(pitch,yaw,0);Stream();
        }
        void LandOrFly()
        {
            var p=transform.position;
            if(vista){
                vista=false;p.y=WalkY;pitch=-4;transform.position=p;ApplyView();return;
            }
            if(flight && !atlas.Clear(p.x,p.z)){
                // Snap to an open street. Over open water, choose the nearest bank.
                if(Mathf.Abs(p.z)<302f)p.z=p.z<0?-316:316;
                p.x=CityAtlas.Cell(p.x)*200;
                if(!atlas.Clear(p.x,p.z))p.x+=84;
                if(!atlas.Clear(p.x,p.z)){Jump(0);return;}
            }
            flight=!flight;p.y=flight?FlightY:WalkY;pitch=flight?36:0;
            transform.position=p;ApplyView();
        }
        void FlyTo(Vector2 uv)
        {
            float x=Mathf.Clamp((uv.x-.5f)*25000,-CityAtlas.Limit,CityAtlas.Limit);
            float z=Mathf.Clamp((.5f-uv.y)*25000,-CityAtlas.Limit,CityAtlas.Limit);
            transform.position=new Vector3(x,FlightY,z);
            flight=true;vista=false;pitch=50;
            yaw=Mathf.Atan2(-x,-z)*Mathf.Rad2Deg;
            location="Custom";
            ApplyView();
        }
        void ToggleMap(){showMap=!showMap;moveFinger=lookFinger=-1;stick=Vector2.zero;}
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.M))ToggleMap();
            if(Input.GetKeyDown(KeyCode.R)){Jump(0);return;}
            if(showMap)return;
            if(Input.GetKeyDown(KeyCode.F))LandOrFly();
            var move=new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),
                                 (Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            Vector2 look=Vector2.zero;
            if(Input.touchCount==0 && Input.GetMouseButton(1))
                look=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*2.6f;
            for(int j=0;j<Input.touchCount;j++){
                var t=Input.GetTouch(j);
                if(t.phase==TouchPhase.Began && t.position.y<Screen.height-90*Scale){
                    if(t.position.x<Screen.width*.45f && moveFinger==-1){moveFinger=t.fingerId;start=t.position;}
                    else if(lookFinger==-1)lookFinger=t.fingerId;
                }
                bool end=t.phase==TouchPhase.Ended || t.phase==TouchPhase.Canceled;
                if(t.fingerId==moveFinger){
                    stick=Vector2.ClampMagnitude((t.position-start)/(66*Scale),1);
                    if(end){moveFinger=-1;stick=Vector2.zero;}
                }
                if(t.fingerId==lookFinger){
                    look=t.deltaPosition*120/Screen.height;
                    if(end)lookFinger=-1;
                }
            }
            if(Input.touchCount==0){stick=Vector2.zero;moveFinger=lookFinger=-1;}
            yaw+=look.x;pitch=Mathf.Clamp(pitch-look.y,-82,88);
            transform.rotation=Quaternion.Euler(pitch,yaw,0);
            move=Vector2.ClampMagnitude(move+stick,1);
            if(vista && move.sqrMagnitude>.01f)LandOrFly();
            float speed=flight?155:(Input.GetKey(KeyCode.LeftShift)?13:5.8f);
            Vector3 d=Quaternion.Euler(0,yaw,0)*new Vector3(move.x,0,move.y)*speed*Mathf.Min(.12f,Time.deltaTime);
            Vector3 p=transform.position;
            if(flight){
                p+=d;p.x=Mathf.Clamp(p.x,-CityAtlas.Limit,CityAtlas.Limit);
                p.z=Mathf.Clamp(p.z,-CityAtlas.Limit,CityAtlas.Limit);
            }else{
                int steps=Mathf.Max(1,Mathf.CeilToInt(d.magnitude/.3f));d/=steps;
                for(int i=0;i<steps;i++){
                    if(atlas.Clear(p.x+d.x,p.z))p.x+=d.x;
                    if(atlas.Clear(p.x,p.z+d.z))p.z+=d.z;
                }
            }
            transform.position=p;Stream();
        }
        float Scale => Mathf.Min(Screen.width/850f,Screen.height/540f);
        void OnGUI()
        {
            if(atlas==null)return;
            float s=Scale,w=Screen.width/s,h=Screen.height/s;
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
            if(GUI.Button(new Rect(w-152,20,128,48),showMap?"Close   M":"Map   M"))ToggleMap();
            if(!showMap){
                if(GUI.Button(new Rect(w-290,20,128,48),(flight || vista)?"Walk   F":"Fly   F"))LandOrFly();
                if(GUI.Button(new Rect(24,20,140,48),"Han River   R"))Jump(0);
                if(moveFinger!=-1){
                    GUI.Box(new Rect(start.x/s-66,h-start.y/s-66,132,132),"");
                    GUI.Box(new Rect(start.x/s-22+stick.x*55,h-start.y/s-22-stick.y*55,44,44),"");
                }
                if(Time.timeSinceLevelLoad<9)GUI.Box(new Rect(w/2-244,h-57,488,36),
                    Application.isMobilePlatform?"Left: move     Right: look":"WASD move     RMB drag to look     Shift run     M map");
            }else{
                Vector3 p=transform.position;
                float x=w/2-349,y=h/2-207;
                GUI.Box(new Rect(x-20,y-15,738,450),"");
                var rect=new Rect(x,y,412,412);
                GUI.DrawTexture(rect,atlas.overview);
                Vector2 cursor=Event.current.mousePosition;
                if(GUI.Button(rect,GUIContent.none,GUIStyle.none))
                    FlyTo((cursor-rect.position)/rect.width);
                GUI.Label(new Rect(x+424,y+390,260,26),"Select a point on the map to fly");
                GUI.Label(new Rect(x+424,y,272,40),"HANBIT    /    25 km   x   25 km     N ^");
                GUI.Label(new Rect(x+424,y+24,272,30),$"X {p.x:0} m    Z {p.z:0} m    /    {location}");
                var color=GUI.color;
                float mx=x+206+p.x*.01648f,my=y+206-p.z*.01648f;
                GUI.color=Color.white;
                GUI.DrawTexture(new Rect(mx-7,my-7,14,14),Texture2D.whiteTexture);
                GUI.color=new Color(.86f,.16f,.05f);
                GUI.DrawTexture(new Rect(mx-5,my-5,10,10),Texture2D.whiteTexture);
                GUI.color=color;
                for(int j=0;j<atlas.stops.Length;j++){
                    var a=atlas.stops[j];
                    if(GUI.Button(new Rect(x+424+(j%2)*139,y+61+53*(j/2),130,47),a.label))Jump(j);
                }
            }
            GUI.matrix=old;
        }
        void OnDestroy()
        {
            if(!stone)return;
            if(RenderSettings.skybox==sky)RenderSettings.skybox=oldSky;
            if(mirror)mirror.targetTexture=null;
            if(reflection){reflection.Release();Destroy(reflection);}
            if(pool)Destroy(pool.gameObject);
            atlas.Dispose();Destroy(stone);Destroy(water);Destroy(sky);
        }
    }
}
