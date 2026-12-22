using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif
namespace HanbitMuseum
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class HanbitWalk : MonoBehaviour
    {
        public Transform eyes;
        [Range(0.8f, 1.9f)] public float eyeHeight = 1.16f;
        public float moveSpeed = 3.6f;
        public float dragSensitivity = 0.16f;
        private CharacterController cc;
        private Vector3 spawn;
        private Vector2 previous, padOrigin;
        private int pad = -1, look = -1;
        private float yaw, pitch, fall;
        private bool wasDown;
        private Vector2 stick;
        private void Awake()
        {
            cc = GetComponent<CharacterController>();
            spawn = transform.position;
            yaw = transform.eulerAngles.y;
            pitch = Mathf.DeltaAngle(0f,eyes.localEulerAngles.x);
        }
        FirstEncounter arrival;
        bool restoreFov;
        public void BeginArrival(FirstEncounter guide,Vector3 entrance)
        {
            arrival=guide;
            spawn=new Vector3(FirstEncounter.Axis,.02f,FirstEncounter.ViewZ);
            cc.enabled=false;
            transform.SetPositionAndRotation(entrance,Quaternion.identity);
            cc.enabled=true;
            yaw=0;
            pitch=-2;
            eyes.localPosition=Vector3.up*eyeHeight;
            eyes.localRotation=Quaternion.Euler(pitch,0,0);
            eyes.GetComponent<Camera>().fieldOfView=58;
        }

        float HallFov()
        {
            var camera=eyes.GetComponent<Camera>();
            // Keep a child's perspective. Tall screens favour the head over the tip of the tail.
            return Mathf.Clamp(Camera.HorizontalToVerticalFieldOfView(90,Mathf.Max(.4f,camera.aspect)),61,88);
        }
        public void ReturnToHall()
        {
            pad=look=-1;
            wasDown=false;
            stick=Vector2.zero;
            ResetView();
            transform.rotation=Quaternion.Euler(0,yaw,0);
            eyes.localRotation=Quaternion.Euler(pitch,0,0);
        }
        private void ResetView()
        {
            if(arrival) arrival.Manual();
            restoreFov=false;
            cc.enabled = false;
            transform.position = spawn;
            eyes.GetComponent<Camera>().fieldOfView=arrival?HallFov():58;
            cc.enabled = true;
            yaw = arrival ? -1f : -11f;
            pitch = arrival ? FirstEncounter.RevealPitch : -14f;
            fall = 0;
        }
        private void Alternate(int spot=2)
        {
            if(arrival) arrival.Manual();
            restoreFov=false;
            cc.enabled=false;
            transform.position=new Vector3(8.5f,.02f,-6.6f);
            cc.enabled=true;
            yaw=-43; pitch=-21; fall=0;
            float fov=58;
            if(spot==3 || spot==4)
            {
                cc.enabled=false;
                transform.position=spot==3?new Vector3(2.5f,.02f,18.4f):new Vector3(-.5f,.02f,20.5f);
                cc.enabled=true;
                yaw=spot==3?-72:84;
                pitch=spot==3?-26:-7;
                fov=spot==3?73:47;
            }
            eyes.GetComponent<Camera>().fieldOfView=fov;
        }
        private void MouseLook(bool down, Vector2 screen, ref Vector2 delta)
        {
            if (down && wasDown) delta = screen - previous;
            previous = screen;
            wasDown = down;
        }
        private void TouchInput(int id, Vector2 p, Vector2 d, bool began, ref Vector2 delta, ref bool l, ref bool r)
        {
            if (began)
            {
                if (p.x < Screen.width*.5f && pad < 0) {pad = id; padOrigin = p;}
                else if (p.x >= Screen.width*.5f && look < 0) look = id;
            }
            if (id == pad) {l = true; stick = Vector2.ClampMagnitude((p-padOrigin)/Mathf.Max(1f,Screen.height*.13f),1);}
            if (id == look) {r = true; delta = d * 950f / Mathf.Max(1f,Screen.height);}
        }
        public bool ToolMode { get; set; }
        void Update()
        {
            if(ToolMode) { pad=look=-1; stick=Vector2.zero; wasDown=false; return; }
            bool l=false, r=false;
            Vector2 axes=Vector2.zero, delta=Vector2.zero;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var kb=Keyboard.current;
            if (kb!=null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) axes.y++;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) axes.y--;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) axes.x--;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) axes.x++;
                if (kb.rKey.wasPressedThisFrame) ResetView();
                if (kb.digit1Key.wasPressedThisFrame) ResetView();
                if (kb.digit2Key.wasPressedThisFrame) Alternate();
                if (kb.digit3Key.wasPressedThisFrame) Alternate(3);
                if (kb.digit4Key.wasPressedThisFrame) Alternate(4);
            }
            if (Touchscreen.current!=null)
                foreach(var t in Touchscreen.current.touches)
                    if(t.press.isPressed) TouchInput(t.touchId.ReadValue(),t.position.ReadValue(),t.delta.ReadValue(),t.press.wasPressedThisFrame,ref delta,ref l,ref r);
            if (!l && !r && Mouse.current!=null) MouseLook(Mouse.current.leftButton.isPressed,Mouse.current.position.ReadValue(),ref delta);
#else
            if (Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)) axes.y++;
            if (Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)) axes.y--;
            if (Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)) axes.x--;
            if (Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)) axes.x++;
            if (Input.GetKeyDown(KeyCode.R)||Input.GetKeyDown(KeyCode.Alpha1)) ResetView();
            if (Input.GetKeyDown(KeyCode.Alpha2)) Alternate();
            if (Input.GetKeyDown(KeyCode.Alpha3)) Alternate(3);
            if (Input.GetKeyDown(KeyCode.Alpha4)) Alternate(4);
            for(int i=0; i<Input.touchCount; i++)
            {
                var t=Input.GetTouch(i);
                if (t.phase!=TouchPhase.Ended && t.phase!=TouchPhase.Canceled)
                    TouchInput(t.fingerId,t.position,t.deltaPosition,t.phase==TouchPhase.Began,ref delta,ref l,ref r);
            }
            if (!l && !r) MouseLook(Input.GetMouseButton(0),Input.mousePosition,ref delta);
#endif
            if(!l){pad=-1; stick=Vector2.zero;}
            if(!r)look=-1;
            if(l||r)wasDown=false;
            if(arrival && arrival.Guided && (axes.sqrMagnitude>.001f || delta.sqrMagnitude>1))
                arrival.Manual();
            bool guided=arrival && arrival.Guided;
            float pace=0;
            if(guided)
            {
                arrival.Guide(Mathf.Min(.07f,Time.deltaTime),out pace,out yaw,out pitch);
                var cam=eyes.GetComponent<Camera>();
                float wide=HallFov();
                float reveal=Mathf.Lerp(58,wide,Mathf.SmoothStep(0,1,(transform.position.z+10)/3));
                cam.fieldOfView=Mathf.Lerp(reveal,wide*.74f,arrival.CloseUp);
                restoreFov=true;
            }
            else if(restoreFov)
            {
                var cam=eyes.GetComponent<Camera>();
                float wide=HallFov();
                cam.fieldOfView=Mathf.MoveTowards(cam.fieldOfView,wide,Time.deltaTime*14);
                if(Mathf.Approximately(cam.fieldOfView,wide)) restoreFov=false;
            }
            yaw+=delta.x*dragSensitivity;
            pitch=Mathf.Clamp(pitch-delta.y*dragSensitivity,-84,80);
            transform.rotation=Quaternion.Euler(0,yaw,0);
            eyes.localPosition=new Vector3(0,eyeHeight,0);
            eyes.localRotation=Quaternion.Euler(pitch,0,0);
            axes=Vector2.ClampMagnitude(axes+stick,1f);
            fall=cc.isGrounded?-1f:Mathf.Max(fall-19f*Time.deltaTime,-30f);
            var velocity=transform.forward*axes.y*moveSpeed+transform.right*axes.x*moveSpeed+Vector3.up*fall;
            if(guided) velocity=Vector3.forward*pace+Vector3.up*fall;
            cc.Move(velocity*(guided?Mathf.Min(.07f,Time.deltaTime):Time.deltaTime));
            if(transform.position.y < -4) ResetView();
        }
    }
}
