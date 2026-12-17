using UnityEngine;
using static DinoPark.T3;

namespace DinoPark
{
    // Walking on its own, roaring, and everything that makes a sound.
    public partial class Park
    {
        class Patrol { public float phase, speed, span, yaw, sign, power; public Vector3 target; public bool track = true; }
        class Call { public float at, duration; }

        Patrol patrol;
        Call call;
        AudioSource voice;
        AudioSource[] steps;
        int nextStep;
        float impact, impactTime;

        public bool Walking => patrol != null;
        public bool Calling => call != null;

        // Per animal: rex, diplodocus, whale, Argentinosaurus
        static readonly float[] CallLength = { 3.25f, 3.9f, 5, 4.25f };
        static readonly float[] WalkSpeed = { .89f, .76f, 1.64f, .69f };
        static readonly float[] StepForce = { .78f, .87f, 0, 1 };
        static readonly float[] StepPitch = { 1.12f, .94f, 1, .82f };
        static readonly Vector3[] LookAt = { new Vector3(1.4f, 2.23f, 0), new Vector3(1, 3.25f, 0), new Vector3(3, 0, 0), new Vector3(2.3f, 4.95f, 0) };

        void SetupAudio()
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            steps = new AudioSource[4];
            for (int i = 0; i < steps.Length; i++)
            {
                steps[i] = gameObject.AddComponent<AudioSource>();
                steps[i].playOnAwake = false;
                steps[i].clip = clips[4];
            }
        }

        void CancelAction() { StopPatrol(); StopCall(); }

        // ---- calls

        public void ToggleCall()
        {
            if (feeding != null || BonesOn) return;
            if (call != null) { StopCall(); return; }
            call = new Call { at = Time.time, duration = CallLength[Index] };
            if (!Quiet)
            {
                voice.clip = clips[Index];
                voice.volume = Index == Animal.Whale ? .32f : .53f;
                voice.Play();
            }
            Changed?.Invoke();
        }

        void StopCall()
        {
            if (voice) voice.Stop();
            if (call == null) return;
            call = null;
            Changed?.Invoke();
        }

        void CallTick(float t)
        {
            float u = (t - call.at) / call.duration;
            if (u >= 1) { StopCall(); return; }
            float e = Smooth(u, .035f, .185f) * (1 - Smooth(u, .64f, .98f));
            var a = Current;
            if (a.Wet) { a.roll += .083f * e; a.position.y += .34f * e; return; }
            bool rex = a.id == Animal.Rex;
            a.headZ += e * ((rex ? .29f : .22f) + .029f * Mathf.Sin(t * 18));
            a.headY += .13f * Mathf.Sin(u * 7) * e;
            a.jawZ = Mathf.Lerp(a.jawZ, (rex ? -.59f : -.34f) + .039f * Mathf.Sin(31 * t), e);
            a.bodyScaleY += .019f * e;
        }

        public void ToggleSound()
        {
            Quiet = !Quiet;
            if (Quiet) { voice.Stop(); foreach (var s in steps) s.Stop(); }
            Changed?.Invoke();
        }

        // ---- footsteps: louder and shakier the closer the foot lands

        void Footfall(Vector3 local, bool fore, float power)
        {
            var a = Current;
            float dist = Vector3.Distance(Ry(a.yaw) * local + a.position, camPos), force = StepForce[Index] * power;
            if (!Quiet)
            {
                var s = steps[nextStep = (nextStep + 1) % steps.Length];
                s.volume = force * .6f / (1 + dist * .12f);
                s.pitch = StepPitch[Index] * (fore ? 1.08f : 1);
                s.Play();
            }
            impact = force * (1 - Smooth(dist, 2.5f, 17));
            impactTime = Time.time;
        }

        // ---- patrol

        public void TogglePatrol()
        {
            if (feeding != null || BonesOn) return;
            if (patrol != null) { StopPatrol(); return; }
            var a = Current;
            var f = new Patrol { speed = WalkSpeed[Index], span = a.Wet ? 16 : a.id == Animal.Titan ? 7 : 8, yaw = a.yaw };
            f.sign = Mathf.Cos(f.yaw) >= 0 ? 1 : -1;
            if (a.position.x * f.sign > f.span - 1) f.sign *= -1;
            f.target = new Vector3(f.sign * f.span, 0, 0);
            impact = 0;
            patrol = f;
            Changed?.Invoke();
        }

        void StopPatrol()
        {
            if (patrol == null) return;
            patrol = null;
            var a = Current;
            a.ClearStride();
            a.bodyOffset = Vector3.zero;
            a.bodyRx = a.bodyRz = 0;
            Changed?.Invoke();
        }

        void PatrolTick(float dt)
        {
            var f = patrol;
            var a = Current;
            float dist = Hypot(f.target.x - a.position.x, f.target.z - a.position.z);
            if (dist < .055f)
            {
                f.sign *= -1;
                f.target.x = f.sign * f.span;
                dist = Hypot(f.target.x - a.position.x, a.position.z);
            }
            float desired = Mathf.Atan2(a.position.z - f.target.z, f.target.x - a.position.x), diff = AngleDelta(f.yaw, desired);
            if (Mathf.Abs(diff) > 3.13f) diff = Mathf.Sign(Mathf.Cos(f.yaw)) * -Mathf.PI;
            float turn = dt * (a.Wet ? .39f : .56f), rotation = Mathf.Clamp(diff, -turn, turn);
            f.yaw += rotation;
            a.yaw = f.yaw;
            f.power = Mathf.Min(1, f.power + dt * .86f);
            float delta = Mathf.Min(dist, dt * f.speed * f.power * Mathf.Pow(Mathf.Max(0, Mathf.Cos(diff)), 4));
            a.position.x += delta * (f.target.x - a.position.x) / dist;
            a.position.z += delta * (f.target.z - a.position.z) / dist;
            f.phase += a.Wet ? dt * 1.48f : (delta + Mathf.Abs(rotation) * 1.42f) * 2 * Mathf.PI / a.gaitLength;
            a.Stride(f.phase, f.power, (p, fore) => Footfall(p, fore, f.power));
            if (a.Wet) a.position.y += .18f * Mathf.Sin(f.phase);
            else
            {
                bool titan = a.id == Animal.Titan;
                float shift = f.power * Mathf.Sin(f.phase - .68f);
                a.bodyOffset = new Vector3(0, -f.power * (titan ? .076f : .052f) * Mathf.Cos(f.phase * 2 - .48f), shift * (titan ? .104f : .056f));
                a.bodyRx = .016f * shift;
                a.bodyRz = .009f * f.power * Mathf.Sin(f.phase * 2 - .94f);
                a.headZ -= .049f * f.power * Mathf.Cos(f.phase * 2 - 1.3f);
                a.headY += .038f * shift;
            }
            if (f.track) Follow(a, f.yaw, dt);
        }

        // The visitor keeps watching the animal until they look or walk somewhere themselves.
        void Follow(Animal a, float heading, float dt)
        {
            Vector3 local = LookAt[Index];
            if (FaceView) local = a.Wet ? new Vector3(14.85f, 0, 0) : a.id == Animal.Rex ? new Vector3(4.1f, 3.45f, 0) : a.id==Animal.Diplodocus ? new Vector3(7.2f,6.3f,0) : new Vector3(14.9f, 10.6f, 0);
            var v = ActiveVariant;
            if (v && FaceView) local = v.nose;
            else if (v && a.id == Animal.Titan) local.y = 8.55f;
            var q = Ry(heading) * local + a.position - camPos;
            float blend = 1 - Mathf.Exp(-dt * 2.7f);
            yaw += AngleDelta(yaw, Mathf.Atan2(-q.x, -q.z)) * blend;
            pitch += (Mathf.Atan2(q.y, Hypot(q.x, q.z)) - pitch) * blend;
        }
    }
}

