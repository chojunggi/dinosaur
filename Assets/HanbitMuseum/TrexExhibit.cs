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

        void OnEnable()
        {
            firstRoarAt = Time.time + firstRoarDelay;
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

        void OnDisable() { RestoreFoot(); RestoreHead(); }

        void RestoreFoot()
        {
            if (adjusted && leftFoot) leftFoot.localPosition = animatedFootPosition;
            adjusted = false;
        }

        // Apply the per-frame toe clearance after animation, then remove it before
        // the next Animator evaluation. Never move the planted right foot.
        void LateUpdate()
        {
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
            RestoreHead();
            RestoreFoot();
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
