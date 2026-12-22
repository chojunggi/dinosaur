using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace HanbitMuseum
{
    // The Animator returns to Idle at the end of the original, uncut roar clip.
    [DisallowMultipleComponent]
    public sealed class TrexExhibit : MonoBehaviour
    {
        public Animator animator;
        public SkinnedMeshRenderer body;
        [Min(0)] public float firstRoarDelay = 2f;

        [HideInInspector] public Transform leftFoot;
        [HideInInspector] public float[] roarLift;
        bool adjusted;
        Vector3 animatedFootPosition;

        static readonly int Roar = Animator.StringToHash("Roar");
        Vector2 pressedAt;
        float pressedTime;
        bool pressed;
        float firstRoarAt;
        bool hosted;
        bool welcoming;
        public bool WelcomeMode
        {
            get => welcoming;
            set
            {
                welcoming=value;
                hosted=true;
                firstRoarAt=float.PositiveInfinity;
            }
        }
        Transform guest;
        readonly Transform[] neck=new Transform[4];
        readonly Quaternion[] neckPose=new Quaternion[4];
        bool bowed;
        float greetingAt;

        Transform jaw, tongue;
        Quaternion jawRest;
        bool jawMoved;

        void FindRig()
        {
            if(neck[3] && jaw && tongue) return;
            foreach(var bone in body.bones)
            {
                if(!bone) continue;
                if(bone.name.StartsWith("bn_Neck.")) neck[0]=bone;
                if(bone.name.StartsWith("bn_Neck1.")) neck[1]=bone;
                if(bone.name.StartsWith("bn_Neck2.")) neck[2]=bone;
                if(bone.name.StartsWith("bn_Head.")) neck[3]=bone;
                if(bone.name.StartsWith("bn_Jaw.")) jaw=bone;
                if(bone.name.StartsWith("bn_Tongue3.")) tongue=bone;
            }
        }

        public void Greet(Transform eyes)
        {
            if(!body) return;
            firstRoarAt=float.PositiveInfinity;
            guest=eyes;
            greetingAt=Time.time;
            FindRig();
        }

        void RestoreBow()
        {
            if(jawMoved && jaw) jaw.localRotation=jawRest;
            jawMoved=false;
            if(!bowed) return;
            for(int i=0;i<neck.Length;i++) if(neck[i]) neck[i].localRotation=neckPose[i];
            bowed=false;
        }

        void Bow()
        {
            if(!guest || !neck[0] || !neck[3] || !animator || ToolMode) return;
            float t=Time.time-greetingAt;
            if(t>=3.8f) { guest=null; return; }
            if(!Feeding && !animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle")) return;
            float amount=Mathf.SmoothStep(0,1,Mathf.Min(t/1.4f,(3.8f-t)/1.1f));
            var direction=Vector3.ProjectOnPlane(neck[3].position-neck[0].position,Vector3.up).normalized;
            var toward=guest.position-neck[3].position;
            float turn=Mathf.Clamp(Vector3.SignedAngle(direction,Vector3.ProjectOnPlane(toward,Vector3.up),Vector3.up),-62,62);
            var right=Vector3.Cross(Vector3.up,direction);
            var tilt=Quaternion.AngleAxis(9*amount,right);
            var rotation=Quaternion.AngleAxis(turn*amount*.25f,Vector3.up)*tilt;
            for(int i=0;i<neck.Length;i++)
            {
                if(!neck[i]) continue;
                neckPose[i]=neck[i].localRotation;
                neck[i].rotation=rotation*neck[i].rotation;
            }
            bowed=true;
            if(Feeding)
            {
                float open=Mathf.SmoothStep(0,1,(t-.76f)/.53f)*(1-Mathf.SmoothStep(0,1,(t-1.97f)/.25f));
                float chew=Mathf.Sin(Mathf.PI*Mathf.Clamp01((t-2.27f)/.45f));
                var forward=Vector3.ProjectOnPlane(tongue.position-jaw.position,Vector3.up).normalized;
                jawRest=jaw.localRotation;
                jaw.rotation=Quaternion.AngleAxis(24*open+7*chew,Vector3.Cross(Vector3.up,forward))*jaw.rotation;
                jawMoved=true;
            }
        }

        public bool Feeding { get; private set; }
        public string FeedHint => Time.time-greetingAt<1.1f ? "티라노가 고개를 숙여요" :
            Time.time-greetingAt<2.18f ? "고기를 받아요!" : "냠냠! 잘 먹었어요";
        HanbitWalk feeder;
        Camera mealView;
        Vector3 savedPosition;
        Quaternion savedRotation;
        float savedFov;
        Transform meat;
        Material roast, boneEnd;

        void MakeFood()
        {
            meat=new GameObject("본관 티라노 먹이").transform;
            meat.SetParent(transform,false);
            roast=new Material(Shader.Find("Standard")) { color=new Color(.72f,.22f,.1f) };
            boneEnd=new Material(roast) { color=new Color(1,.88f,.68f) };
            void Piece(Material mat,float z,Vector3 size)
            {
                var piece=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                piece.GetComponent<Collider>().enabled=false;
                piece.GetComponent<Renderer>().sharedMaterial=mat;
                piece.transform.SetParent(meat,false);
                piece.transform.localPosition=Vector3.forward*z;
                piece.transform.localScale=size;
            }
            Piece(roast,.025f,new Vector3(.16f,.12f,.19f));
            Piece(boneEnd,-.087f,new Vector3(.044f,.044f,.13f));
            Piece(boneEnd,-.15f,new Vector3(.085f,.048f,.052f));
        }

        public void Feed(HanbitWalk player,Camera view)
        {
            if(Feeding || !body || !animator || !view || !player || !isActiveAndEnabled) return;
            FindRig();
            if(!jaw || !tongue || !neck[0] || !neck[3])
            {
                Debug.LogError("Missing T-Rex feeding bones",this);
                return;
            }
            if(!meat) MakeFood();
            RestoreBow();
            RestoreHead();
            RestoreFoot();
            petStart=-10;
            pressed=false;
            feeder=player;
            mealView=view;
            savedPosition=view.transform.localPosition;
            savedRotation=view.transform.localRotation;
            savedFov=view.fieldOfView;
            player.ToolMode=true;
            var eye=new Vector3(3.95f,player.eyeHeight,-6.65f);
            view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(new Vector3(4.15f,3.25f,-1.45f)-eye));
            view.fieldOfView=57;
            animator.ResetTrigger(Roar);
            if(!animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle") || animator.IsInTransition(0))
                animator.CrossFadeInFixedTime("Base Layer.Idle",.22f);
            WelcomeMode=false;
            Feeding=true;
            Greet(view.transform);
            meat.gameObject.SetActive(true);
            FeedTick();
        }

        void FeedTick()
        {
            float t=Time.time-greetingAt;
            if(!mealView || t>=3.85f) { EndFeed(); return; }
            var cam=mealView.transform;
            float toss=Mathf.SmoothStep(0,1,(t-1.08f)/.87f);
            var start=cam.TransformPoint(.08f,-.17f,.68f);
            // Follow the animated tongue through the bite, including the closing jaw.
            var target=tongue.position+Vector3.up*.14f;
            meat.position=Vector3.Lerp(start,target,toss)+Vector3.up*(3.2f*toss*(1-toss));
            meat.rotation=cam.rotation*Quaternion.Euler(-12+240*toss,35,0);
            meat.localScale=Vector3.one*((1+1.8f*toss)*(1-Mathf.SmoothStep(0,1,(t-1.94f)/.19f)));
        }

        public void EndFeed()
        {
            if(!Feeding) return;
            Feeding=false;
            guest=null;
            RestoreBow();
            if(meat) meat.gameObject.SetActive(false);
            if(mealView)
            {
                mealView.transform.localPosition=savedPosition;
                mealView.transform.localRotation=savedRotation;
                mealView.fieldOfView=savedFov;
            }
            if(feeder) feeder.ToolMode=false;
        }

        void OnDestroy()
        {
            if(roast) Destroy(roast);
            if(boneEnd) Destroy(boneEnd);
        }

        void OnEnable()
        {
            firstRoarAt = hosted ? float.PositiveInfinity : Time.time + firstRoarDelay;
            pressed = false;
        }

        Transform petHead;
        Quaternion restHead;
        float petStart=-10;
        bool headMoved;

        public void Pet()
        {
            if(!petHead && body)
                foreach(var bone in body.bones)
                    if(bone && bone.name.StartsWith("bn_Head")) { petHead=bone; break; }
            petStart=Time.time;
        }

        void RestoreHead()
        {
            if(headMoved && petHead) petHead.localRotation=restHead;
            headMoved=false;
        }

        void OnDisable() { EndFeed(); RestoreBow(); RestoreFoot(); RestoreHead(); guest=null; }

        void RestoreFoot()
        {
            if (adjusted && leftFoot) leftFoot.localPosition = animatedFootPosition;
            adjusted = false;
        }

        // Apply the per-frame toe clearance after animation, then remove it before
        // the next Animator evaluation. Never move the planted right foot.
        void LateUpdate()
        {
            Bow();
            if(Feeding) { FeedTick(); return; }
            float age=Time.time-petStart;
            if(ToolMode && petHead && age>=0 && age<1f)
            {
                restHead=petHead.localRotation;
                petHead.localRotation=restHead*Quaternion.Euler(5*Mathf.Sin(age*Mathf.PI),0,0);
                headMoved=true;
            }
            if (!animator || !animator.isActiveAndEnabled || !animator.runtimeAnimatorController ||
                !leftFoot || roarLift == null || roarLift.Length < 2 || animator.IsInTransition(0)) return;
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (!state.IsName("Base Layer.Roar")) return;
            float frame = Mathf.Clamp01(state.normalizedTime) * (roarLift.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(frame), roarLift.Length - 2);
            float lift = Mathf.Lerp(roarLift[i], roarLift[i + 1], frame - i);
            if (lift <= .0001f) return;
            animatedFootPosition = leftFoot.localPosition;
            leftFoot.position += Vector3.up * lift;
            adjusted = true;
        }

        public bool ToolMode { get; set; }
        void Update()
        {
            RestoreBow();
            RestoreHead();
            RestoreFoot();
            if(WelcomeMode || Feeding)
            {
                pressed=false;
                return;
            }
            if(ToolMode) { pressed=false; return; }
            if (!animator || !animator.isActiveAndEnabled || !animator.runtimeAnimatorController) return;
            bool play = Time.time >= firstRoarAt;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) play = true;
            var pointer = Pointer.current;
            if (pointer != null)
                play |= Tap(pointer.press.wasPressedThisFrame, pointer.press.wasReleasedThisFrame,
                            pointer.position.ReadValue());
#else
            play |= Input.GetKeyDown(KeyCode.Space);
            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                if (Input.touchCount != 1 || touch.phase == TouchPhase.Canceled) pressed = false;
                else play |= Tap(touch.phase == TouchPhase.Began, touch.phase == TouchPhase.Ended, touch.position);
            }
            else play |= Tap(Input.GetMouseButtonDown(0), Input.GetMouseButtonUp(0), Input.mousePosition);
#endif
            if (!play || animator.IsInTransition(0) || !animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle"))
                return;
            firstRoarAt = float.PositiveInfinity;
            animator.SetTrigger(Roar);
        }

        bool Tap(bool down, bool up, Vector2 position)
        {
            if (down)
            {
                pressed = true;
                pressedAt = position;
                pressedTime = Time.unscaledTime;
            }
            if (!pressed) return false;
            if (Time.unscaledTime - pressedTime > .4f ||
                Vector2.Distance(position, pressedAt) > Mathf.Max(8, Screen.height * .02f)) pressed = false;
            if (!up || !pressed) return false;
            pressed = false;
            var cam = Camera.main;
            return cam && body && body.bounds.IntersectRay(cam.ScreenPointToRay(position));
        }
    }
}
