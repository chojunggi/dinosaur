using System.Collections.Generic;
using UnityEngine;

namespace HanbitMuseum
{
    // All geometry lives under the main hall, outside the folders cloned for the annex.
    public sealed class FirstEncounter : MonoBehaviour
    {
        const float Axis=1.35f;
        const float DoorZ=-14.1f;
        readonly List<Material> materials=new List<Material>();
        readonly List<HallGuest> guests=new List<HallGuest>();
        readonly Transform[] doors=new Transform[2];
        HanbitWalk walk;
        TrexExhibit rex;
        AudioSource thump;
        float seconds,age,opening,progress;
        int beats;
        bool greeted;
        public bool Guided { get; private set; }

        Material Finish(int rgb,float glow=0)
        {
            var m=new Material(Shader.Find("Standard"));
            materials.Add(m);
            m.color=DinoPark.ParkEnvironment.Hex(rgb);
            m.SetFloat("_Glossiness",.23f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",m.color*glow);
            return m;
        }
        Transform Box(string label,Material m,float x,float y,float z,float w,float h,float d,bool solid=false)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name=label;
            o.transform.SetParent(transform,false);
            o.transform.localPosition=new Vector3(x,y,z);
            o.transform.localScale=new Vector3(w,h,d);
            o.GetComponent<Renderer>().sharedMaterial=m;
            o.GetComponent<Collider>().enabled=solid;
            return o.transform;
        }
        public void Build(HanbitWalk player,TrexExhibit animal,Font font)
        {
            walk=player;
            rex=animal;
            var oak=Finish(0xb97945,.28f);
            var stone=Finish(0xe0d1b6,.33f);
            var green=Finish(0x10474a,.32f);
            var ink=Finish(0x173235,.24f);
            var gold=Finish(0xd79f56,.43f);
            var strip=Finish(0xffdd9c,1.45f);
            Box("Low ceiling",stone,Axis,3.26f,-12.63f,4.94f,.22f,10.74f);
            Box("Gallery lintel",green,Axis,2.79f,-7.38f,4.86f,1.16f,.28f);
            Box("Warm cove",strip,Axis,2.24f,-7.56f,4.58f,.032f,.054f);
            Box("Entrance header",ink,Axis,2.8f,DoorZ,4.6f,.73f,.32f);
            var sign=new GameObject("Hanbit entrance").AddComponent<TextMesh>();
            sign.transform.SetParent(transform,false);
            sign.transform.localPosition=new Vector3(Axis,2.77f,DoorZ-.18f);
            sign.font=font;
            sign.GetComponent<Renderer>().sharedMaterial=font.material;
            sign.text="한 빛   공 룡 박 물 관";
            sign.anchor=TextAnchor.MiddleCenter;
            sign.fontSize=90;
            sign.characterSize=.038f;
            sign.color=new Color(1,.87f,.59f);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                float x=Axis+s*2.39f;
                Box("Gallery wall",stone,x,1.65f,-12.63f,.18f,3.3f,10.74f,true);
                Box("Dado",green,x-s*.105f,.44f,-12.63f,.05f,.88f,10.73f);
                Box("Trim",gold,x-s*.13f,.9f,-12.63f,.05f,.035f,10.73f);
                Box("Guide light",strip,Axis+s*1.6f,3.135f,-12.6f,.063f,.035f,10.49f);
                for(int j=0;j<9;j++)
                    Box("Oak slat",oak,x-s*.135f,1.99f,-13.74f+j*.17f,.085f,2.065f,.106f);
                Box("Jamb",oak,Axis+s*2.03f,1.24f,DoorZ,.54f,2.48f,.34f,true);
                var leaf=doors[i]=Box("Sliding panel",green,Axis+s*.89f,1.22f,DoorZ,1.78f,2.44f,.11f,true);
                var trim=Box("Brass edge",gold,Axis+s*.04f,1.22f,DoorZ-.068f,.04f,2.44f,.025f);
                trim.SetParent(leaf,true);
                var band=Box("Stripe",oak,Axis+s*.89f,.74f,DoorZ-.066f,1.7f,.047f,.025f);
                band.SetParent(leaf,true);
            }
            for(int i=0;i<10;i++)
            {
                float x=Axis+(i%2==0?-.16f:.16f), z=-16.52f+i*.91f;
                for(int j=-1;j<=1;j++)
                {
                    var toe=Box("Track",oak,x+j*.056f,.013f,z,.049f,.005f,.166f);
                    toe.localRotation=Quaternion.Euler(0,j*36,0);
                }
                Box("Track pad",oak,x,.013f,z-.091f,.103f,.005f,.082f);
            }
            var fabric=new Material(Resources.Load<Shader>("HanbitGuests"));
            materials.Add(fabric);
            void Guest(HallGuest.Action a,float x,float z,float h,int color) =>
                guests.Add(new HallGuest(transform,fabric,a,x,z,h,color,guests.Count));
            Guest(HallGuest.Action.Parent,-.17f,-15.44f,1.64f,0x217875);
            Guest(HallGuest.Action.Child,.49f,-15.43f,1.09f,0xffb330);
            Guest(HallGuest.Action.Photo,5.66f,-5.92f,1.78f,0x466277);
            Guest(HallGuest.Action.Watch,5.01f,-5.62f,1.27f,0xe77648);
            Guest(HallGuest.Action.Point,-3.16f,-4.07f,1.15f,0xc45c64);
            Guest(HallGuest.Action.Watch,-3.9f,-4.17f,1.72f,0xc0a37b);
            Guest(HallGuest.Action.Watch,-6.4f,-3.08f,1.61f,0x375b75);
            Guest(HallGuest.Action.Stroll,-8,-6.65f,1.69f,0x599282);
            Guest(HallGuest.Action.Stroll,9.65f,-5.6f,1.55f,0x9a5961);
            Guest(HallGuest.Action.Watch,8.23f,-1.25f,1.71f,0x996338);
            Guest(HallGuest.Action.Point,8.3f,-.56f,1.04f,0x44a9bd);
            var prefab=Resources.Load<GameObject>("MuseumTour");
            var park=prefab?prefab.GetComponent<DinoPark.Park>():null;
            if(park && park.clips.Length>4 && park.clips[4])
            {
                thump=gameObject.AddComponent<AudioSource>();
                thump.playOnAwake=false;
                thump.clip=park.clips[4];
                thump.pitch=.81f;
                thump.volume=.31f;
                thump.spatialBlend=.45f;
                thump.minDistance=9;
            }
            Guided=true;
            rex.WelcomeMode=true;
            walk.BeginArrival(this,new Vector3(Axis,.02f,-17.32f));
        }

        void Slide(float amount)
        {
            opening=amount;
            for(int i=0;i<2;i++)
                doors[i].localPosition=new Vector3(Axis+(2*i-1)*(.89f+1.8f*Mathf.SmoothStep(0,1,amount)),1.22f,DoorZ);
        }
        public void Skip()
        {
            if(!Guided) return;
            Guided=false;
            progress=1;
            Slide(1);
            greeted=true;
            rex.WelcomeMode=false;
            walk.ReturnToHall();
        }
        public void Manual()
        {
            Guided=false;
        }
        public void Guide(float dt,out float forward,out float yaw,out float pitch)
        {
            seconds+=dt;
            float z=walk.transform.position.z;
            float target=Mathf.Min(-6.84f,-17.32f+Mathf.Max(0,seconds-1.15f)*.81f);
            forward=Mathf.Clamp((target-z)/Mathf.Max(.001f,dt),0,1.05f);
            float reveal=Mathf.SmoothStep(0,1,(z+9.14f)/2.25f);
            float face=Mathf.SmoothStep(0,1,(seconds-14.7f)/2.35f);
            yaw=Mathf.Lerp(-3, -1,reveal)+face*22;
            pitch=Mathf.Lerp(-2,-14,reveal)-face*11;
            if(seconds>=18) Guided=false;
        }
        void Update()
        {
            if(!walk || !rex || walk.ToolMode) return;
            float dt=Mathf.Min(.07f,Time.deltaTime);
            age+=dt;
            float z=walk.transform.position.z;
            bool near=Mathf.Abs(z-DoorZ)<3.05f;
            bool open=Guided?seconds>.35f:near || progress<1;
            Slide(Mathf.MoveTowards(opening,open?1:0,dt*1.1f));
            if(opening>.75f) progress=Mathf.Min(1,progress+dt*.077f);
            foreach(var guest in guests) guest.Tick(age,progress);
            if(beats<2 && z>(beats==0?-12.8f:-10.45f))
            {
                if(thump && !greeted) thump.Play();
                beats++;
            }
            if(!greeted && ((Guided && seconds>=15) || (!Guided && z>=-7.15f)))
            {
                greeted=true;
                rex.WelcomeMode=false;
                if(Mathf.Abs(walk.transform.position.x)<7 && z<0) rex.Greet(walk.eyes);
            }
        }
        void OnDisable()
        {
            if(!walk || !rex) return;
            Guided=false;
            greeted=true;
            rex.WelcomeMode=false;
            progress=1;
        }

        void OnDestroy()
        {
            foreach(var guest in guests) if(guest.mesh) Destroy(guest.mesh);
            foreach(var m in materials) if(m) Destroy(m);
        }
    }
}
