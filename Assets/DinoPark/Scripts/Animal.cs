using System;
using System.Collections.Generic;
using UnityEngine;

namespace DinoPark
{
    /// <summary>One of the sculpted animals: root placement, head/jaw/body pose, leg stride and tail.</summary>
    public class Animal : MonoBehaviour
    {
        public const int Rex = 0, Diplodocus = 1, Whale = 2, Titan = 3;
        static readonly int BendId = Shader.PropertyToID("_Bend"), TailId = Shader.PropertyToID("_Tail"),
                            RigW2L = Shader.PropertyToID("_RigW2L");

        [Serializable] public class Part { public Transform t; [NonSerialized] public Vector3 start; [NonSerialized] public Quaternion rest; }
        [Serializable] public class Leg
        {
            public float x, z, h;
            public List<Part> parts = new List<Part>();
            [NonSerialized] public int previous = int.MinValue;
        }
        [Serializable] public class Back { public Transform t; [NonSerialized] public Vector3 start; }

        public int id;
        [Tooltip("Metres walked per full step cycle")] public float gaitLength = 2.19f;
        public Transform body, head, jaw;
        public Renderer bodySkin;
        public List<Leg> legs = new List<Leg>();
        [Tooltip("Pieces on the neck that follow the body when the head goes down")] public List<Back> back = new List<Back>();
        public List<Renderer> tail = new List<Renderer>();
        public List<SkinnedMeshRenderer> cheeks = new List<SkinnedMeshRenderer>();
        public Transform upperMouth, lowerMouth;
        public List<Collider> colliders = new List<Collider>();

        // three-space pose, written by Park every frame
        [NonSerialized] public Vector3 origin, position, headOrigin, bodyOffset, headDrop;
        [NonSerialized] public float yaw, roll, scale, headY, headZ, jawZ, bodyScaleY = 1, bodyRx, bodyRz, bend;
        public Vector3 HeadScale { get; private set; } = Vector3.one;

        Renderer[] renderers;
        Material bendMaterial;
        readonly List<Material> tailMaterials = new List<Material>(), rigMaterials = new List<Material>();
        float tailPower, tailPhase;

        public bool Wet => id == Whale;
        public float BendStart => id == Titan ? 3.5f : id == Diplodocus ? 1.62f : 1.32f;

        /// <summary>Called once by Park. Not Awake: animals that start hidden must be ready too.</summary>
        public void Init()
        {
            origin = position = T3.GetPos(transform);
            scale = transform.localScale.x;
            renderers = GetComponentsInChildren<Renderer>(true);
            if (head) { headOrigin = T3.GetPos(head); HeadScale = head.localScale; }
            foreach (var l in legs) foreach (var p in l.parts) { p.start = T3.GetPos(p.t); p.rest = T3.Q(p.t.localRotation); }
            foreach (var b in back) b.start = T3.GetPos(b.t);
            if (bodySkin) bendMaterial = bodySkin.material;
            foreach (var r in tail) tailMaterials.Add(r.material);
            if (id == Diplodocus)
                foreach (var r in renderers)
                    if (r.sharedMaterial && r.sharedMaterial.GetVector("_Skin").w > .5f) rigMaterials.Add(r.material);
        }

        public void SetRendered(bool on) { foreach (var r in renderers) r.enabled = on; }

        public void ResetPlacement() { position = origin; yaw = roll = 0; }

        /// <summary>Moves the legs (or the fluke). footfall(x, z in root space, isForeLeg) is raised when a foot lands.</summary>
        public void Stride(float phase, float power, Action<Vector3, bool> footfall = null)
        {
            if (Wet) { tailPower = power; tailPhase = phase; return; }
            foreach (var l in legs)
            {
                float cycle = phase / (2 * Mathf.PI) + (l.z < 0 ? .5f : 0) + (l.x > 1.1f ? .25f : 0);
                float u = cycle % 1, stance = id == Rex ? .58f : .66f, returning = Mathf.Max(0, (u - stance) / (1 - stance));
                float offset = gaitLength * power / scale * (stance * .5f - Mathf.Min(stance, u) + stance * T3.Smooth(returning, 0, 1));
                float swing = Mathf.Asin(Mathf.Clamp(offset / l.h, -.34f, .34f));
                float lift = power * (id == Titan ? .29f : id == Rex ? .21f : .17f) * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * returning)), 1.35f);
                int step = Mathf.FloorToInt(cycle);
                if (power > .18f && l.previous != int.MinValue && step > l.previous) footfall?.Invoke(new Vector3(l.x + offset, 0, l.z), l.x > 1.1f);
                l.previous = step;
                var pivot = new Vector3(l.x, l.h, l.z);
                var q = T3.Rz(swing);
                float y = lift - l.h * (1 - Mathf.Cos(swing)) - .19f * Mathf.Sin(swing);
                foreach (var p in l.parts)
                {
                    var pos = q * (p.start - pivot) + pivot;
                    pos.y += y;
                    T3.SetPos(p.t, pos);
                    T3.SetRot(p.t, p.rest * q);
                }
            }
        }

        public void ClearStride()
        {
            Stride(0, 0);
            foreach (var l in legs) l.previous = int.MinValue;
        }

        public void Apply()
        {
            T3.SetPos(transform, position);
            T3.SetRot(transform, T3.YXZ(0, yaw, roll));
            if (Wet)
            {
                var v = new Vector4(tailPower, tailPhase, 0, 0);
                foreach (var m in tailMaterials) m.SetVector(TailId, v);
                return;
            }
            T3.SetPos(body, bodyOffset);
            T3.SetRot(body, T3.XYZ(bodyRx, 0, bodyRz));
            body.localScale = new Vector3(1, bodyScaleY, 1);
            T3.SetPos(head, headOrigin + new Vector3(0, -bend, 0));
            T3.SetRot(head, T3.XYZ(0, headY, headZ));
            T3.SetRot(jaw, T3.Rz(jawZ));
            if (bendMaterial) bendMaterial.SetVector(BendId, new Vector4(BendStart, headOrigin.x, bend, 0));
            float from = id == Titan ? 3.5f : 1.32f;
            foreach (var b in back) T3.SetPos(b.t, b.start + new Vector3(0, -bend * T3.Smooth(b.start.x, from, headOrigin.x), 0));
            foreach (var c in cheeks) c.SetBlendShapeWeight(0, CheekFull(c) * Mathf.Clamp01(1 + jawZ / .54f));
            if (rigMaterials.Count > 0) { var w = transform.worldToLocalMatrix; foreach (var m in rigMaterials) m.SetMatrix(RigW2L, Matrix4x4.Scale(Vector3.one * scale) * w); }
        }

        static float CheekFull(SkinnedMeshRenderer r) => r.sharedMesh.GetBlendShapeFrameWeight(0, r.sharedMesh.GetBlendShapeFrameCount(0) - 1);
    }
}
