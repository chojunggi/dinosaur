using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using DinoPark;

namespace HanbitMuseum
{
    // Keep the original scene intact. Each annex uses the exhibit's own metre-based camera.
    public sealed class MuseumExpansion : MonoBehaviour
    {
        public Park Tour { get; private set; }
        public bool Inside => Tour && Tour.gameObject.activeSelf;
        public bool Marine => Inside && Tour.Index==Animal.Whale;
        public int Nearby { get; private set; } = -1;
        public Font Letters { get; private set; }
        readonly List<GameObject> hall = new List<GameObject>();
        readonly List<Material> finishes = new List<Material>();
        readonly Transform[] gates = new Transform[3];
        internal Aquarium Aquarium { get; private set; }
        HanbitWalk visitor;
        float cooldown;
        Transform rexLabel;
        Camera hallView;
        public bool UsingTools { get; private set; }
        public Camera ToolCamera => AtRiver ? River.View : Inside ? Tour.cam : hallView;
        public FirstEncounter Arrival { get; private set; }
        public TrexExhibit HallRex { get; private set; }

        public void SetToolMode(bool active)
        {
            UsingTools=active;
            if(visitor) visitor.ToolMode=active;
            if(HallRex) HallRex.ToolMode=active;
            if(River) River.ToolMode=active;
            if(Tour) Tour.ToolMode=active;
            Nearby=-1;
            cooldown=Time.unscaledTime+.25f;
        }


        public bool LabelPoint(out Vector3 screen)
        {
            screen=Vector3.zero;
            if((Arrival && Arrival.Guided) || Inside || AtRiver || !hallView || !rexLabel || !rexLabel.gameObject.activeInHierarchy)
                return false;
            var eye=hallView.transform.position;
            var pos=rexLabel.position;
            if(eye.z>pos.z+.15f || (eye-pos).sqrMagnitude>121) return false;
            screen=hallView.WorldToScreenPoint(pos+Vector3.right*.48f-Vector3.up*.17f);
            return screen.z>.05f && screen.x>0 && screen.x<Screen.width &&
                   screen.y>0 && screen.y<Screen.height;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartMuseum()
        {
            SceneManager.sceneLoaded -= SceneOpened;
            SceneManager.sceneLoaded += SceneOpened;
            Attach();
        }
        static void SceneOpened(Scene scene, LoadSceneMode mode) => Attach();
        static void Attach()
        {
            var walk=FindObjectOfType<HanbitWalk>();
            if(!walk || FindObjectOfType<MuseumExpansion>()) return;
            var host=new GameObject("Museum expansion");
            SceneManager.MoveGameObjectToScene(host,walk.gameObject.scene);
            host.AddComponent<MuseumExpansion>();
        }

        void Start()
        {
            visitor=FindObjectOfType<HanbitWalk>();
            if(!visitor) { enabled=false; return; }
            foreach(var root in visitor.gameObject.scene.GetRootGameObjects())
                if(root.activeSelf && (root==visitor.gameObject || root.name=="Hanbit Museum" ||
                   root.name=="Summer sky" || root.name=="Sun for added characters")) hall.Add(root);
            hallView=visitor.eyes.GetComponent<Camera>();
            var mainHall=hall.Find(x=>x.name=="Hanbit Museum");
            if(mainHall) HallRex=mainHall.GetComponentInChildren<TrexExhibit>(true);
            if(mainHall) rexLabel=mainHall.transform.Find("Graphics/Label 01");
            Letters=Resources.Load<Font>("NotoSansKR-Bold");
            foreach(var color in new[]{0x183042,0x125c65,0x284f44,0xdca850,0xfbe5ab})
            {
                var m=new Material(Shader.Find("Standard"));
                m.color=ParkEnvironment.Hex(color);
                m.SetFloat("_Glossiness",.32f);
                finishes.Add(m);
            }
            bool frame=mainHall && HallRex && Letters && Resources.Load<Shader>("HanbitGuests");
            float gateX=frame ? FirstEncounter.GateX : 20.65f;
            float gateZ=frame ? 6.4f : 2f;
            gates[0]=Door(new Vector3(-gateX,0,gateZ),-90,"공룡관","01    DINOSAURS",2);
            gates[1]=Door(new Vector3(gateX,0,gateZ),90,"아쿠아리움","02    AQUARIUM",1,true);
            Aquarium=new Aquarium(gates[1],finishes);
            gates[2]=Door(new Vector3(-11,0,43.4f),0,"본관","HANBIT    MUSEUM",2);
            gates[2].gameObject.SetActive(false);
            if(frame)
            {
                var arrival=new GameObject("First encounter");
                arrival.transform.SetParent(mainHall.transform,false);
                Arrival=arrival.AddComponent<FirstEncounter>();
                Arrival.Build(visitor,HallRex,Letters);
            }
            gameObject.AddComponent<MuseumAnimals>();
        }

        Transform Door(Vector3 position,float yaw,string title,string english,int color,bool sliding=false)
        {
            var gate=new GameObject(title+" · "+english).transform;
            gate.SetParent(transform,false);
            gate.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            void Panel(string label,float x,float y,float z,float w,float h,float depth,int index)
            {
                var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.name=label;
                part.transform.SetParent(gate,false);
                part.transform.localPosition=new Vector3(x,y,z);
                part.transform.localScale=new Vector3(w,h,depth);
                part.GetComponent<Renderer>().sharedMaterial=finishes[index];
                part.GetComponent<Collider>().enabled=label=="Frame";
            }
            void Sign(string line,float y,float size)
            {
                var text=new GameObject(line).AddComponent<TextMesh>();
                text.transform.SetParent(gate,false);
                text.transform.localPosition=new Vector3(0,y,-.32f);
                text.font=Letters;
                text.GetComponent<Renderer>().sharedMaterial=Letters.material;
                text.text=line;
                text.fontSize=96;
                text.characterSize=size;
                text.anchor=TextAnchor.MiddleCenter;
                text.color=finishes[4].color;
            }
            Panel("Frame",0,2.45f,0,4,4.9f,.32f,0);
            Panel("Crown",0,4.9f,-.04f,4.2f,.14f,.55f,3);
            Panel("Lintel",0,3.5f,-.2f,3.8f,.06f,.1f,3);
            for(int side=-1;side<=1;side+=2)
            {
                Panel("Brass",side*1.82f,1.75f,-.18f,.08f,3.5f,.1f,3);
                if(sliding) continue;
                Panel("Leaf",side*.84f,1.66f,-.17f,1.61f,3.3f,.09f,color);
                Panel("Inset",side*.84f,2.15f,-.23f,1.18f,1.74f,.03f,0);
                Panel("Handle",side*.2f,1.31f,-.28f,.07f,.77f,.13f,3);
            }
            Sign(title,4.38f,.051f);
            Sign(english,3.85f,.022f);
            return gate;
        }

        void ExtendHall()
        {
            // Reuse the daylight hall's meshes and materials without copying its exhibits.
            var source=hall.Find(x=>x.name=="Hanbit Museum");
            if(!source) return;
            var gallery=Tour.environment.gallery.transform;
            foreach(var renderer in gallery.GetComponentsInChildren<Renderer>(true)) renderer.enabled=false;
            var annex=new GameObject("Long gallery").transform;
            annex.SetParent(gallery,false);
            annex.localRotation=Quaternion.Euler(0,90,0);
            annex.localPosition=new Vector3(-14,0,0);
            annex.localScale=new Vector3(2.1f,1.55f,1.4f);
            foreach(string folder in new[]{"Architecture","Roof","Flight"})
            {
                var part=source.transform.Find(folder);
                if(!part)continue;
                var copy=Instantiate(part,annex,false);
                foreach(var collider in copy.GetComponentsInChildren<Collider>()) collider.enabled=false;
                foreach(var renderer in copy.GetComponentsInChildren<Renderer>()) renderer.enabled=true;
            }
            var sky=hall.Find(x=>x.name=="Summer sky");
            if(sky) Instantiate(sky,gallery,false).transform.localScale=Vector3.one*240;
        }

        public void UseDoor()
        {
            if(Nearby<0 || UsingTools || Aquarium.Opening) return;
            if(Nearby==1)
            {
                visitor.ToolMode=true;
                Aquarium.Open();
                Nearby=-1;
            }
            else Travel(Nearby);
        }

        void SyncWindow()
        {
            if(Tour.TankFront>0 && !Tour.IsFeeding && !Tour.Walking)
                Aquarium.ShowGallery(Tour.environment.ocean.transform,Tour.TankFront);
            else Aquarium.HideGallery();
        }
        void LateUpdate()
        {
            if(!Marine) return;
            SyncWindow();
            bool deck=Tour.TankFront>0 && !Tour.IsFeeding && !Tour.Walking;
            if(gates[2].gameObject.activeSelf!=deck) gates[2].gameObject.SetActive(deck);
            if(deck) gates[2].localPosition=new Vector3(17.5f,0,Tour.TankFront+5);
        }

        public void Travel(int destination)
        {
            if(FeedingInHall || destination<0 || destination>2 || AtRiver || Aquarium.Opening) return;
            if(Arrival && Arrival.Guided) Arrival.Skip();
            if(Marine)
            {
                Tour.AquariumMode=false;
                Aquarium.HideGallery();
            }
            if(destination<2)
            {
                if(!Tour)
                {
                    var asset=Resources.Load<GameObject>("MuseumTour");
                    if(!asset) { Debug.LogError("MuseumTour prefab missing"); return; }
                    Tour=Instantiate(asset,transform).GetComponent<Park>();
                    Tour.HallOwnsRex=true;
                    ExtendHall();
                    Tour.Prepare();
                }
                foreach(var root in hall) root.SetActive(false);
                Tour.gameObject.SetActive(true);
                Tour.AquariumMode=destination==1;
                Tour.EnterRoom(destination==1);
                var back=gates[2];
                back.SetParent(Marine?Tour.environment.ocean.transform:Tour.environment.gallery.transform,false);
                back.localRotation=Quaternion.Euler(0,Marine?90:0,0);
                back.localPosition=new Vector3(-11,0,43.4f);
                if(Marine)
                {
                    Tour.GoTo(Park.View.Whole);
                    Tour.RenderPose();
                    back.localPosition=new Vector3(17.5f,0,Tour.TankFront+5);
                    SyncWindow();
                }
            }
            else if(Inside)
            {
                Tour.GoTo(Park.View.Start);
                Tour.SetStick(Vector2.zero);
                Tour.gameObject.SetActive(false);
                foreach(var root in hall) root.SetActive(true);
                visitor.ReturnToHall();
            }
            for(int i=0;i<gates.Length;i++) gates[i].gameObject.SetActive(i<2?!Inside:Inside);
            Nearby=-1;
            cooldown=Time.unscaledTime+.5f;
        }

        public RiverVisit River { get; private set; }
        public bool AtRiver => River && River.gameObject.activeSelf;

        public bool FeedingInHall => HallRex && HallRex.Feeding;

        public void FeedInHall()
        {
            if(AtRiver || Inside || UsingTools || Aquarium.Opening || !HallRex ||
               (Arrival && Arrival.Guided)) return;
            Nearby=-1;
            HallRex.Feed(visitor,hallView);
        }

        public void OpenRiver()
        {
            if(FeedingInHall || Aquarium.Opening || AtRiver || Inside || !HallRex || !HallRex.body) return;
            if(Arrival && Arrival.Guided) Arrival.Skip();
            if(!River)
            {
                var root=new GameObject("광화문광장 · 실제크기");
                root.transform.SetParent(transform,false);
                root.SetActive(false);
                River=root.AddComponent<RiverVisit>();
                try { River.Build(); }
                catch(System.Exception error)
                {
                    Destroy(root);
                    River=null;
                    Debug.LogException(error);
                    return;
                }
            }
            Nearby=-1;
            foreach(var root in hall) root.SetActive(false);
            gates[0].gameObject.SetActive(false);
            gates[1].gameObject.SetActive(false);
            try
            {
                River.Borrow(HallRex.body);
                River.gameObject.SetActive(true);
            }
            catch(System.Exception error)
            {
                ReturnToExhibit();
                Debug.LogException(error);
                return;
            }
            River.Mute(Tour && Tour.Quiet);
            River.Overview();
        }

        public void CloseRiver()
        {
            if(!AtRiver) return;
            ReturnToExhibit();
        }

        void ReturnToExhibit()
        {
            River.gameObject.SetActive(false);
            River.Restore();
            foreach(var root in hall) root.SetActive(true);
            gates[0].gameObject.SetActive(true);
            gates[1].gameObject.SetActive(true);
            cooldown=Time.unscaledTime+.5f;
        }

        void Update()
        {
            Nearby=-1;
            if(Aquarium.Opening)
            {
                if(Aquarium.Tick())
                {
                    visitor.ToolMode=false;
                    Travel(1);
                }
                return;
            }
            if(FeedingInHall)
            {
                if(Input.GetKeyDown(KeyCode.Escape)) HallRex.EndFeed();
                return;
            }
            if(UsingTools) return;
            if(!Inside && !AtRiver && Input.GetKeyDown(KeyCode.F))
            {
                FeedInHall();
                return;
            }
            if(AtRiver)
            {
                if(River.Feeding)
                {
                    if(Input.GetKeyDown(KeyCode.Escape)) River.ToggleFood();
                    return;
                }
                if(Input.GetKeyDown(KeyCode.Escape)) CloseRiver();
                return;
            }
            if(Inside && (Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.R)||Input.GetKeyDown(KeyCode.Alpha1)))
            {
                Travel(2);
                return;
            }
            if(Inside && Tour.IsFeeding || Time.unscaledTime<cooldown) return;
            var pos=Inside?Tour.cam.transform.position:visitor.transform.position;
            for(int i=0;i<gates.Length;i++)
            {
                if(!gates[i].gameObject.activeInHierarchy) continue;
                var offset=pos-gates[i].position;
                offset.y=0;
                if(offset.sqrMagnitude<12.25f) Nearby=i;
            }
            if(Nearby>=0 && (Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Return))) UseDoor();
        }
        void OnDestroy()
        {
            foreach(var m in finishes) if(m) Destroy(m);
        }
    }
}
