using UnityEngine;

namespace DinoPark
{
    /// <summary>
    /// The park was designed in a right-handed, metre-based space (animals face +X, +Y up).
    /// All gameplay maths stays in that space ("three-space") and is converted only when a Transform is written.
    /// Unity value = X-mirrored value, the same convention glTF import uses.
    /// </summary>
    public static class T3
    {
        public static Vector3 P(Vector3 v) => new Vector3(-v.x, v.y, v.z);
        public static Quaternion Q(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w);

        public static Quaternion Axis(Vector3 axis, float rad) => Quaternion.AngleAxis(rad * Mathf.Rad2Deg, axis);
        public static Quaternion Rx(float r) => Axis(Vector3.right, r);
        public static Quaternion Ry(float r) => Axis(Vector3.up, r);
        public static Quaternion Rz(float r) => Axis(Vector3.forward, r);
        public static Quaternion XYZ(float x, float y, float z) => Rx(x) * Ry(y) * Rz(z);
        public static Quaternion YXZ(float x, float y, float z) => Ry(y) * Rx(x) * Rz(z);

        public static Vector3 GetPos(Transform t) => P(t.localPosition);
        public static void SetPos(Transform t, Vector3 p) => t.localPosition = P(p);
        public static void SetRot(Transform t, Quaternion q) => t.localRotation = Q(q);

        public static float Smooth(float x, float a, float b)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3 - 2 * t);
        }

        public static float AngleDelta(float a, float b) => Mathf.Atan2(Mathf.Sin(b - a), Mathf.Cos(b - a));
        public static float Hypot(float x, float y) => Mathf.Sqrt(x * x + y * y);
    }
}
