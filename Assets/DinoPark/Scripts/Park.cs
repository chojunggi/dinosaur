using System;
using System.Collections.Generic;
using UnityEngine;

using static DinoPark.T3;

namespace DinoPark
{
    /// <summary>
    /// Runs the park: which animal is on show, where the visitor stands, and the frame order.
    /// Feeding, walking and calling live in the other Park.*.cs files.
    /// All positions here are three-space metres (see T3).
    /// </summary>
    public partial class Park : MonoBehaviour
    {
        public enum View { Start, Feet, Whole, Face }

        [Header("Animals: rex, diplodocus, blue whale, Argentinosaurus")]
        public Animal[] animals = new Animal[4];
        public GameObject[] fossils = new GameObject[4];
        public ModelVariant[] variants = Array.Empty<ModelVariant>();
        [Header("Scene")]
        public ParkEnvironment environment;
        public Transform ranger, diveKit;
        public List<GameObject> landGear = new List<GameObject>();
        public Transform water, motes, school;
        public List<GameObject> streetNear = new List<GameObject>(), streetFar = new List<GameObject>();
        public List<GameObject> wallsNear = new List<GameObject>(), wallsFar = new List<GameObject>();
        public Transform meal;
        public GameObject[] foods = new GameObject[3];
        [Header("Visitor")]
        public Camera cam;
        public Camera handCamera;
        public Transform[] hands = new Transform[2];
        [Header("Sound: rex, diplodocus, whale, Argentinosaurus, footstep")]
        public AudioClip[] clips = new AudioClip[5];
        [Tooltip("Turns off the camera shake when a foot lands")] public bool reduceMotion;

        public int Index { get; private set; }
        public bool Adult { get; private set; }
        public bool BonesOn { get; private set; }
        public bool Urban => Habitat==Place.City;
        public Place Habitat {get; private set;} = Place.Museum;
        // Nonzero only while looking through the aquarium window.
        public bool AquariumMode { get; set; }
        public float TankFront { get; private set; }
        public bool FaceView { get; private set; }
        public bool Quiet { get; private set; }
        public Animal Current => animals[Index];
        public bool CityVisible => Urban && Index != Animal.Whale && !BonesOn;
        /// <summary>Raised when anything the buttons show has changed.</summary>
        public event Action Changed;

        readonly Dictionary<int, int> choice = new Dictionary<int, int>();   // animal -> index in variants, -1 = sculpted
        float EyeHeight => Adult ? 1.6f : 1.2f;
        Vector3 camPos;
        float yaw, pitch, step;
        Vector2 stick;

        static readonly Vector3[] RangerSpot = { new Vector3(2.64f, 0, 1.45f), new Vector3(4.3f, 0, 1.45f), new Vector3(8.6f, 0, 2.3f), new Vector3(5.7f, 0, 1.45f) };

        public void Prepare()
        {
            foreach (var a in animals) a.Init();
            SetupAudio();
            SetupOffer();
        }

        // ---------------------------------------------------------------- choices made from the UI

        public int VariantChoice => choice.TryGetValue(Index, out int i) ? i : -1;

        public ModelVariant ActiveVariant => !BonesOn && VariantChoice >= 0 ? variants[VariantChoice] : null;

        public void ChooseVariant(int i)
        {
            if(HallOwnsRex && i>=0 && (Index!=Animal.Titan || i!=2)) return;
            CancelAction();
            EndFeed();
            choice[Index] = i;
            if (FaceView) GoTo(View.Face);
            Refresh();
        }

        // The museum keeps its only T-Rex in the main hall.
        public bool HallOwnsRex { get; set; }

        public void EnterRoom(bool ocean)
        {
            Habitat=Place.Museum;
            BonesOn=false;
            SetStick(Vector2.zero);
            int firstDinosaur=HallOwnsRex ? Animal.Diplodocus : Animal.Rex;
            Choose(ocean ? Animal.Whale : firstDinosaur);
            RenderPose();
        }

        public void Choose(int i)
        {
            if(HallOwnsRex && i==Animal.Rex) i=Animal.Diplodocus;
            CancelAction();
            EndFeed();
            Current.ResetPlacement();
            Index = i;
            if (Index == Animal.Whale) BonesOn = false;
            SetPos(ranger, RangerSpot[i]);
            Refresh();
            GoTo(View.Start);
        }

        public void ToggleEyeHeight()
        {
            if (FaceView) GoTo(View.Start);
            Adult = !Adult;
            Changed?.Invoke();
        }

        public void ToggleCity() { Habitat = Habitat==Place.Museum ? Place.City : Urban ? Place.Nature : Place.Museum; Refresh(); GoTo(View.Start); }

        public void ToggleBones()
        {
            if (Index == Animal.Whale) return;
            CancelAction();
            EndFeed();
            BonesOn = !BonesOn;
            Refresh();
        }

        void Refresh()
        {
            bool wet = Index == Animal.Whale;
            environment.Apply(wet ? Place.Ocean : BonesOn ? Place.Museum : Habitat, cam);
            diveKit.gameObject.SetActive(wet);
            foreach (var g in landGear) g.SetActive(!wet);
            var shown = ActiveVariant;
            for (int i = 0; i < animals.Length; i++)
            {
                animals[i].gameObject.SetActive(i == Index);   // stays active behind a variant: it carries the colliders
                animals[i].SetRendered(i == Index && !BonesOn && !shown);
            }
            foreach (var v in variants) v.gameObject.SetActive(v == shown);
            PlaceFossils();
            Changed?.Invoke();
        }

        void PlaceFossils()
        {
            for (int i = 0; i < fossils.Length; i++)
            {
                if (!fossils[i]) continue;
                fossils[i].SetActive(BonesOn && i == Index);
                SetPos(fossils[i].transform, new Vector3(animals[i].position.x, 0, animals[i].position.z));
                SetRot(fossils[i].transform, Ry(animals[i].yaw));
            }
        }

        // ---------------------------------------------------------------- camera spots

        public void GoTo(View n)
        {
            CancelAction();
            EndFeed();
            Current.ResetPlacement();
            PlaceFossils();
            FaceView = n == View.Face;
            float aspect = Aspect(), tan = Mathf.Tan(Fov(aspect) * Mathf.PI / 360);
            float x = 0, z = 0, tx = 0, ty = 0;
            void Set(float a, float b, float c, float d) { x = a; z = b; tx = c; ty = d; }
            switch (Index)
            {
                case Animal.Rex:
                    if (n == View.Whole) Set(-1, 6.8f / tan / aspect, -1, 2);
                    else if (n == View.Feet) Set(1.65f, 1.82f, 4, 3.45f);
                    else if (n == View.Face) Set(4.95f, aspect < .8f ? 3.5f : 2.35f, 4.15f, 3.36f);
                    else if (CityVisible && aspect > .9f) Set(6.55f, 6.35f, 2.67f, 2.48f);
                    else Set(6.45f, 4.65f, 3.22f, 2.48f);
                    break;
                case Animal.Diplodocus:
                    if (n == View.Whole) Set(-3, 13 / tan / aspect, -3, 3);
                    else if (n == View.Face) Set(8.4f, 3.2f, 7.2f, 6.3f);
                    else if (n == View.Feet) Set(2.7f, 2, 6.9f, 5.8f);
                    else Set(10.6f, 7.4f, 5.95f, 4.05f);
                    break;
                case Animal.Whale:
                    if (n == View.Face) Set(19.2f, 5.6f, 14.85f, 5.27f);
                    else if (n == View.Whole) Set(0, 18.3f / tan / aspect, 0, 4.8f);
                    else if (n == View.Feet) Set(10, 1, 10.4f, 5.7f);
                    else Set(17.3f, 10.6f, 8.9f, 4.6f);
                    break;
                default:
                    if (n == View.Face) Set(15.24f, aspect < .8f ? 3.2f : 2.02f, 14.94f, 10.66f);
                    else if (n == View.Whole) Set(-1.8f, 19.4f / tan / aspect, -1.8f, 5);
                    else if (n == View.Feet) Set(4.93f, 2.55f, 8.24f, 7.93f);
                    else Set(12.8f, 15.55f, 7.1f, 6.56f);
                    break;
            }
            var v = ActiveVariant;
            if (v)
            {
                if (n == View.Start && v.framing == 0) Set(7.95f, 6.65f, aspect < .85f ? 3.58f : 3.08f, 2.47f);
                if (n == View.Start && v.framing == 1) Set(8.43f, 7.74f, 3, 3.15f);
                if (n == View.Start && v.framing == 2) Set(15.67f, 20.6f, 5.46f, 10.06f);
                if (n == View.Whole)
                {
                    z *= 1.09f;
                    ty = v.framing == 2 ? 8.72f : v.framing == 1 ? 2.86f : 2.07f;
                    if (v.framing == 2) z = Mathf.Max(z, 24);
                }
                if (n == View.Face) Set(v.nose.x + 1.18f, aspect < .8f ? 4 : 2.76f, v.nose.x, v.nose.y);
                if (n == View.Feet && v.framing == 2) { tx = 11; ty = 14.9f; }
            }
            if (n == View.Start && aspect < .85f) { tx += Index == Animal.Titan ? 4.7f : Index != Animal.Rex ? 1.03f : .48f; ty += .12f; }
            if(environment.place==Place.Museum && z>31) z=31;
            TankFront = 0;
            if (AquariumMode && Index == Animal.Whale && n == View.Whole)
            {
                z = Mathf.Clamp(z, 15, 80);
                TankFront = z * .55f;
            }
            camPos = new Vector3(x, FaceView ? FaceHeight() : EyeHeight, z);
            yaw = Mathf.Atan2(x - tx, z);
            pitch = Mathf.Atan2(ty - camPos.y, Hypot(x - tx, z));
            Changed?.Invoke();
        }

        float FaceHeight()
        {
            var v = ActiveVariant;
            return v ? v.nose.y : Index == Animal.Rex ? 3.39f : Index == Animal.Whale ? 5.14f : Index==Animal.Diplodocus ? 6.3f : 10.5f;
        }

        static float Aspect() => Mathf.Max(.2f, (float)Screen.width / Mathf.Max(1, Screen.height));
        static float Fov(float aspect) => aspect < .85f ? 76 : 57;

        // Look and stick are supplied by the museum controls.

        /// <summary>Drag to look around, in reference pixels with Y pointing down.</summary>
        public void Look(Vector2 delta)
        {
            if (patrol != null) patrol.track = false;
            yaw -= delta.x * .004f;
            pitch = Mathf.Clamp(pitch - delta.y * .004f, -1.48f, 1.51f);
        }

        public void SetStick(Vector2 v) => stick = v;

        static float Held(KeyCode a, KeyCode b) => Input.GetKey(a)||Input.GetKey(b)?1:0;

        // ---------------------------------------------------------------- frame

        public bool ToolMode { get; set; }
        public void Pet() => petStart=Time.time;
        float petStart=-10;
        public bool Measuring { get; set; }
        void Update() { if(!Measuring) RenderPose(); }

        public void RenderPose()
        {
            float t = Time.time, dt = Mathf.Min(.06f, Time.deltaTime);
            var a = Current;
            IdlePose(a, t);

            float right = stick.x + Held(KeyCode.D, KeyCode.RightArrow) - Held(KeyCode.A, KeyCode.LeftArrow);
            float fwd = stick.y + Held(KeyCode.W, KeyCode.UpArrow) - Held(KeyCode.S, KeyCode.DownArrow);
            if(ToolMode) right=fwd=0;
            float m = Hypot(right, fwd), speed = dt * 1.85f / Mathf.Max(1, m);
            bool moving = feeding == null && m > .03f;
            if (moving)
            {
                if (patrol != null) patrol.track = false;
                if (FaceView) GoTo(View.Start);
                step += dt * 9;
                Walk((right * Mathf.Cos(yaw) - fwd * Mathf.Sin(yaw)) * speed, (-fwd * Mathf.Cos(yaw) - right * Mathf.Sin(yaw)) * speed);
            }
            camPos.y = (FaceView ? FaceHeight() : EyeHeight) + (moving ? .016f * Mathf.Sin(step) : 0);

            float far = Mathf.Max(1, Mathf.Abs(camPos.z));
            environment.SetFogDensity(a.Wet ? Mathf.Min(.045f, .56f / far) : Mathf.Min(.021f, .32f / far));
            // Buildings and gallery walls step aside when the visitor backs into them.
            if (CityVisible) { Show(streetNear, camPos.z < 7.98f); Show(streetFar, -camPos.z < 7.98f); }
            if (environment.place==Place.Museum) { Show(wallsNear, camPos.z < 14.8f); Show(wallsFar, -camPos.z < 14.8f); }

            if (feeding != null) FeedTick(t);
            if (patrol != null) PatrolTick(dt);
            if (call != null) CallTick(t);
            if (a.Wet) WhaleMouth(a, t);
            float petAge=t-petStart;
            if(ToolMode && petAge>=0 && petAge<1.2f && !BonesOn && !Calling && !Walking)
            {
                float nod=Mathf.Sin(Mathf.PI*petAge/1.2f);
                if(a.Wet) a.roll+=.075f*nod;
                else a.headZ-=.12f*nod;
            }
            a.Apply();
            TickVariant(a, t, dt);

            float shake = 0;
            if (impact > 0 && !reduceMotion && (patrol != null || feeding != null))
            {
                float age = Mathf.Max(0, t - impactTime);
                shake = impact * Mathf.Sin(age * 42) * Mathf.Exp(-age * 9) * .009f;
            }
            float aspect = Aspect();
            cam.fieldOfView = Fov(aspect);
            SetPos(cam.transform, camPos);
            cam.transform.localRotation = Q(YXZ(pitch + shake, yaw, 0)) * Quaternion.Euler(0, 180, 0);
            DrawHands(t, moving, aspect);
            meal.gameObject.SetActive(feeding != null && feeding.mealShown);
        }

        static void Show(List<GameObject> list, bool on)
        {
            foreach (var g in list) if (g.activeSelf != on) g.SetActive(on);
        }

        void IdlePose(Animal a, float t)
        {
            if (a.Wet)
            {
                a.position.y = a.origin.y + .14f * Mathf.Sin(t * .56f);
                a.roll = .018f * Mathf.Sin(t * .55f);
                SetPos(water, camPos);
                Shader.SetGlobalFloat("_ParkWaterTime", t * .5f);
                SetPos(motes, new Vector3(0, Mathf.Sin(t * .17f), 0));
                SetPos(school, new Vector3(5 * Mathf.Sin(t * .18f), 0, 0));
                return;
            }
            bool rex = a.id == Animal.Rex;
            a.bodyScaleY = 1 + .009f * Mathf.Sin(t * 1.65f);
            a.headZ = (rex ? -.048f : -.067f) + .053f * Mathf.Sin(t * 1.2f);
            a.headY = (rex ? -.36f : -.16f) + .079f * Mathf.Cos(t * .7f);
            a.jawZ = a.id == Animal.Titan ? -.018f - .01f * Mathf.Sin(t * 1.3f)
                : rex ? -.31f - .11f * (1 + Mathf.Sin(t * 1.33f)) : -.035f - .055f * (1 + Mathf.Sin(t * 1.53f));
            a.bend = 0;
        }

        void WhaleMouth(Animal a, float t)
        {
            float amount = .035f + .019f * Mathf.Sin(t * 1.32f);
            if (FaceView && feeding == null) amount = .24f + .09f * Mathf.Sin(t * 1.18f);
            if (feeding != null)
            {
                float u = t - feeding.start - feeding.duration;
                amount = .025f + .975f * Smooth(u, .42f, 2.71f) * (1 - Smooth(u, 3.29f, 4.24f));
            }
            SetRot(a.upperMouth, Rz(.055f * amount));
            SetRot(a.lowerMouth, Rz(-.142f * amount));
        }

        void TickVariant(Animal a, float t, float dt)
        {
            var v = ActiveVariant;
            if (!v) return;
            float power = patrol?.power ?? feeding?.movePower ?? 0, phase = patrol?.phase ?? feeding?.moveBeat ?? 0;
            float up = call == null ? 0 : Smooth(t - call.at, .05f, .52f) * (1 - Smooth(t - call.at, call.duration * .55f, call.duration));
            float bow = feeding == null ? 0 : feeding.amount * (v.mouth.y - (feeding.home.y - .104f));
            v.Tick(a, t, dt, power, phase, up * v.roarLift, bow, feeding?.amount ?? 0);
        }

        void DrawHands(float t, bool moving, float aspect)
        {
            handCamera.enabled = !FaceView || feeding != null;
            bool narrow = aspect < .9f;
            float depth = narrow ? .86f : .59f;
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1, swing = moving ? s * Mathf.Sin(step * .5f) : 0;
                SetRot(hands[i], YXZ(-s * .17f, Mathf.PI / 2 + s * (narrow ? .10f : .23f), .04f + .05f * swing));
                SetPos(hands[i], new Vector3(s * depth * .445f * aspect * (narrow ? .59f : .48f),
                    -depth * .445f * (narrow ? .855f : .91f) + .005f * Mathf.Sin(t * 1.85f) + swing * .018f, -depth - swing * .046f));
            }
        }

        // ---------------------------------------------------------------- walking around

        void Walk(float x, float z)
        {
            var dir = new Vector3(x, 0, z);
            float l = dir.magnitude;
            if (l < 1e-6f) return;
            float nx = camPos.x + x, nz = camPos.z + z;
            if (CityVisible)
            {
                bool bus = nx > 1.36f && nx < 12.93f && Mathf.Abs(nz + 5.46f) < 1.62f;
                bool taxi = Mathf.Abs(nx + 11.4f) < 2.62f && Mathf.Abs(nz + 4.62f) < 1.23f;
                bool shops = Mathf.Abs(nx) > 7.45f && nz < -11.36f && nz > -21.6f;
                if (bus || taxi || shops) return;
            }
            if(environment.place==Place.Museum)
            {
                // Paired columns of the enlarged arcade, every 7.94 original metres.
                float column=Mathf.Repeat(nx+14+1.9f*1.4f+5.558f,11.116f)-5.558f;
                if(Mathf.Abs(nz)>43.2f || (Mathf.Abs(Mathf.Abs(nz)-34.08f)<1.7f && Mathf.Abs(column)<1.2f)) return;
            }
            var ray = new Ray(P(camPos), P(dir / l));
            foreach (var c in Current.colliders) if (c.Raycast(ray, out _, .32f + l)) return;
            var r = GetPos(ranger);
            if (Hypot(nx - r.x, nz - r.z) < .54f) return;
            if (TankFront > 0)
            {
                camPos.x = Mathf.Clamp(nx,-17,17);
                camPos.z = Mathf.Clamp(nz,TankFront+1.25f,Mathf.Min(89,TankFront+74));
                return;
            }
            if (Mathf.Abs(nx) < 20) camPos.x = nx;
            if (Mathf.Abs(nz) < 90) camPos.z = nz;
        }
    }
}
