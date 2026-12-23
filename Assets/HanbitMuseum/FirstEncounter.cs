using System.Collections.Generic;
using UnityEngine;

namespace HanbitMuseum
{
    // All geometry lives under the main hall, outside the folders cloned for the annex.
    public sealed class FirstEncounter : MonoBehaviour
    {
        internal const float Axis=1.35f;
        internal const float ViewZ=-5.9f;
        internal const float GateX=13.52f;
        internal const float RevealPitch=-20f;
        Transform head;
        public float CloseUp { get; private set; }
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
        // Frame the first exhibit independently. Keep the original tall atrium,
        // the two rear specimens and the architecture copied by ExtendHall intact.
        void FrameGallery(Material oak,Material stone,Material green,Material gold,Material strip)
        {
            var hall=transform.parent;
            var island=hall.Find("Exhibition/Island 1");
            var anchor=hall.Find("DinoAnchor1");
            if(island && anchor)
            {
                const float ratio=.60f;
                var basePos=island.localPosition;
                island.localScale=Vector3.Scale(island.localScale,new Vector3(1,ratio,1));
                island.localPosition=Vector3.Scale(basePos,new Vector3(1,ratio,1));
                anchor.localPosition-=Vector3.up*(basePos.y*(1-ratio));
            }
            var desk=hall.Find("Foyer/Reception");
            if(desk) desk.localPosition+=Vector3.right*2.15f;
            if(HanbitInterior.Install(transform,false))
            {
                // The source model includes the island and railing. Keep the live animal and label.
                if(island && anchor)
                {
                    island.gameObject.SetActive(false);
                    anchor.localPosition=new Vector3(anchor.localPosition.x,.36f,anchor.localPosition.z);
                }
                // Retain the legacy hall shell and collision, including the rear gallery.
                // Hide only the old front ceiling and decorative objects that overlap the new meshes.
                var roof=hall.Find("Roof");
                if(roof)
                    foreach(Transform part in roof)
                        if(part.localPosition.z<13)
                            foreach(var renderer in part.GetComponentsInChildren<Renderer>())
                                renderer.enabled=false;
                var flight=hall.Find("Flight");
                if(flight)
                    foreach(Transform part in flight)
                        if(part.localPosition.z<14)
                            foreach(var renderer in part.GetComponentsInChildren<Renderer>())
                                renderer.enabled=false;
                var graphics=hall.Find("Graphics");
                if(graphics)
                    foreach(Transform part in graphics)
                        if(part.name.StartsWith("Suspended wayfinding") && part.localPosition.z<13)
                            foreach(var renderer in part.GetComponentsInChildren<Renderer>())
                                renderer.enabled=false;
                // Invisible boundaries match the two existing passageways.
                Box("Exhibit backdrop",stone,0,4.5f,12.8f,18,9,.28f,true).GetComponent<Renderer>().enabled=false;
                foreach(int side in new[]{-1,1})
                {
                    Box("Side lining",stone,side*13.55f,4.5f,-2.5f,.28f,9,31,true).GetComponent<Renderer>().enabled=false;
                    Box("Oak backing",oak,side*14.18f,4,0,.24f,8,26);
                }
                return;
            }
            // Open ends of the back screen leave 5 m aisles on each side.
            Box("Exhibit backdrop",stone,0,4.5f,12.8f,18,9,.28f,true);
            Box("Backdrop base",green,0,1.1f,12.62f,18,2.2f,.1f);
            Box("Brass course",gold,0,2.23f,12.61f,18,.055f,.12f);
            for(int side=-1;side<=1;side+=2)
            {
                var furniture=hall.Find("Foyer/Courtyard furniture "+side);
                if(furniture) furniture.localPosition+=Vector3.right*(side*1.05f);
                Box("Side lining",stone,side*14.14f,4.5f,-2.5f,.28f,9,31,true);
                Box("Wall base",green,side*13.96f,1.1f,-2.5f,.09f,2.2f,31);
                Box("Brass course",gold,side*13.94f,2.23f,-2.5f,.14f,.055f,31);
                Box("Oak cornice",oak,side*13.77f,8.66f,-2.5f,.53f,.68f,31);
                Box("Cove",strip,side*13.61f,8.3f,-2.5f,.14f,.05f,31);
                Box("Backdrop end",oak,side*8.89f,4.5f,12.77f,.24f,9,.58f);
                // The soffit on either side leaves a wide daylight opening over the animal.
                Box("Light well",stone,side*10.75f,9.14f,-2.5f,6.5f,.28f,31);
                Box("Light well rim",oak,side*7.5f,9,-2.5f,.21f,.42f,31);
            }
            foreach(float z in new[]{-16f,-11f,-6f,-1f,5f,10f,12.8f})
            {
                Box("Timber rib",oak,0,8.87f,z,28,.31f,.23f);
                for(int side=-1;side<=1;side+=2)
                    Box("Pier",oak,side*13.82f,4.38f,z,.32f,8.76f,.27f,true);
            }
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
            FrameGallery(oak,stone,green,gold,strip);
            if(rex.body)
                foreach(var bone in rex.body.bones)
                    if(bone && bone.name.StartsWith("bn_Head.")) { head=bone; break; }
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
            Guest(HallGuest.Action.Photo,5.66f,-5.54f,1.78f,0x466277);
            Guest(HallGuest.Action.Watch,4.91f,-5.21f,1.27f,0xe77648);
            Guest(HallGuest.Action.Point,.50f,-4.09f,1.15f,0xc45c64);
            Guest(HallGuest.Action.Watch,-1.31f,-3.94f,1.72f,0xc0a37b);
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
            // Preserve the first ten seconds, then close the last metre during the reveal.
            float target=Mathf.Min(ViewZ,-17.32f+Mathf.Max(0,seconds-1.15f)*.81f+
                Mathf.SmoothStep(0,.94f,(seconds-10)/4));
            forward=Mathf.Clamp((target-z)/Mathf.Max(.001f,dt),0,1.22f);
            float reveal=Mathf.SmoothStep(0,1,(z+9.14f)/2.25f);
            float face=Mathf.SmoothStep(0,1,(seconds-14.7f)/2.35f);
            CloseUp=face;
            var aim=(head ? head.position : new Vector3(3.9f,4.44f,-.95f))-walk.eyes.position;
            float heading=Mathf.Clamp(Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg,10,35);
            float elevation=Mathf.Atan2(aim.y,new Vector2(aim.x,aim.z).magnitude)*Mathf.Rad2Deg;
            yaw=Mathf.Lerp(Mathf.Lerp(-3,-1,reveal),heading,face);
            pitch=Mathf.Lerp(Mathf.Lerp(-2,RevealPitch,reveal),-Mathf.Clamp(elevation,17,36),face);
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
