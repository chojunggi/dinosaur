using System.Collections.Generic;
using UnityEngine;

namespace DinoPark
{
    /// <summary>
    /// A swappable 3D model shown in place of the sculpted animal (the uploaded GLB/FBX files).
    /// To use a bought asset later, add another one of these and fill in the same fields.
    /// </summary>
    public class ModelVariant : MonoBehaviour
    {
        public string label;
        public int animalId;
        [Tooltip("0 photoreal rex (no skeleton), 1 low-poly rex, 2 textured Argentinosaurus. Selects camera framing.")] public int framing;
        [Tooltip("Mouth and nose in metres, animal facing +X (X mirrored from Unity)")] public Vector3 mouth, nose;
        [Tooltip("Along the body: where the neck starts and ends")] public Vector2 neck;
        public bool proceduralLegs;
        public float roarLift = .49f;
        public Transform model;
        public AnimationClip walk, idle;

        static readonly int Rig = Shader.PropertyToID("_Rig"), Range = Shader.PropertyToID("_RigRange"),
                            W2L = Shader.PropertyToID("_RigW2L"), L2W = Shader.PropertyToID("_RigL2W");
        struct Pose { public Vector3 p, s; public Quaternion r; }
        readonly List<Material> materials = new List<Material>();
        Transform[] bones;
        Pose[] bind, sample, mix;
        float idleTime;

        void Awake()
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.materials) { materials.Add(m); m.SetVector(Range, new Vector4(neck.x, neck.y, proceduralLegs ? 1 : 0, 0)); }
                if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true;
                else { var b = r.localBounds; b.Expand(b.size * .3f); r.localBounds = b; }   // the shader moves the neck and legs
            }
            if (!walk && !idle) return;
            bones = model.GetComponentsInChildren<Transform>(true);
            bind = new Pose[bones.Length]; sample = new Pose[bones.Length]; mix = new Pose[bones.Length];
            Read(bind);
        }

        public void Tick(Animal a, float time, float dt, float power, float phase, float rise, float bow, float eating)
        {
            transform.localPosition = T3.P(new Vector3(a.position.x, 0, a.position.z));
            transform.localRotation = T3.Q(T3.Ry(a.yaw));
            if (bones != null)
            {
                System.Array.Copy(bind, mix, bind.Length);
                float total = 0;
                idleTime += dt;
                if (idle) Blend(idle, idleTime % idle.length, (1 - power) * (1 - eating), ref total);
                if (walk) Blend(walk, Mathf.Repeat(phase / (2 * Mathf.PI), 1) * walk.length, power, ref total);
                for (int i = 0; i < bones.Length; i++) { bones[i].localPosition = mix[i].p; bones[i].localRotation = mix[i].r; bones[i].localScale = mix[i].s; }
            }
            var v = new Vector4(power, phase, Mathf.Sin(time * 1.61f), rise - bow);
            Matrix4x4 w2l = transform.worldToLocalMatrix, l2w = transform.localToWorldMatrix;
            foreach (var m in materials) { m.SetVector(Rig, v); m.SetMatrix(W2L, w2l); m.SetMatrix(L2W, l2w); }
        }

        // Weights below one fall back to the bind pose.
        void Blend(AnimationClip clip, float t, float weight, ref float total)
        {
            if (weight < .001f) return;
            clip.SampleAnimation(model.gameObject, t);
            Read(sample);
            for (int i = 0; i < mix.Length; i++)
            {
                float k = total > 0 ? weight / Mathf.Max(weight + total, 1e-4f) : weight;
                mix[i].p = Vector3.Lerp(mix[i].p, sample[i].p, k);
                mix[i].r = Quaternion.Slerp(mix[i].r, sample[i].r, k);
                mix[i].s = Vector3.Lerp(mix[i].s, sample[i].s, k);
            }
            total += weight;
        }

        void Read(Pose[] to)
        {
            for (int i = 0; i < bones.Length; i++) to[i] = new Pose { p = bones[i].localPosition, r = bones[i].localRotation, s = bones[i].localScale };
        }
    }
}
