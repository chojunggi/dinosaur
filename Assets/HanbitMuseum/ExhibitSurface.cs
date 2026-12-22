using System.Collections.Generic;
using UnityEngine;

namespace HanbitMuseum
{
    // Capture the visible pose when the tool opens, including deforming meshes.
    // Museum walls, labels and the invisible alternate-model collision rig are excluded.
    internal sealed class ExhibitSurface
    {
        sealed class Surface
        {
            public Bounds bounds;
            public Vector3[] points;
            public int[] triangles;
        }

        readonly List<Surface> surfaces=new List<Surface>();
        public void Clear() => surfaces.Clear();

        public void Capture(MuseumExpansion museum)
        {
            Clear();
            if(museum.AtRiver) Add(museum.River.Specimen);
            else if(!museum.Inside)
            {
                if(museum.HallRex) Add(museum.HallRex.body);
            }
            else
            {
                var t=museum.Tour;
                var root=t.BonesOn ? t.fossils[t.Index] :
                    t.ActiveVariant ? t.ActiveVariant.gameObject : t.Current.gameObject;
                if(root)
                    foreach(var r in root.GetComponentsInChildren<Renderer>()) Add(r);
            }
        }

        void Add(Renderer renderer)
        {
            if(!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy) return;
            Mesh temp=null;
            try
            {
                Mesh m;
                if(renderer is SkinnedMeshRenderer skin)
                {
                    if(!skin.sharedMesh) return;
                    temp=new Mesh();
                    skin.BakeMesh(temp,false);
                    m=temp;
                }
                else if(renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var mf))
                    m=mf.sharedMesh;
                else return;
                if(!m || !m.isReadable || m.vertexCount==0) return;
                var p=m.vertices;
                var world=renderer.transform.localToWorldMatrix;
                var box=new Bounds(world.MultiplyPoint3x4(p[0]),Vector3.zero);
                for(int i=0;i<p.Length;i++)
                {
                    p[i]=world.MultiplyPoint3x4(p[i]);
                    box.Encapsulate(p[i]);
                }
                surfaces.Add(new Surface{bounds=box,points=p,triangles=m.triangles});
            }
            finally { if(temp) Object.Destroy(temp); }
        }

        // Double-sided ray/triangle intersection in metres. Do this on point selection only.
        public bool Hit(Ray ray,out Vector3 point)
        {
            float nearest=float.PositiveInfinity;
            point=Vector3.zero;
            foreach(var s in surfaces)
            {
                if(!s.bounds.IntersectRay(ray,out var entry) || entry>nearest) continue;
                var v=s.points;
                var index=s.triangles;
                for(int i=0;i+2<index.Length;i+=3)
                {
                    var a=v[index[i]];
                    var e1=v[index[i+1]]-a;
                    var e2=v[index[i+2]]-a;
                    var h=Vector3.Cross(ray.direction,e2);
                    float det=Vector3.Dot(e1,h);
                    if(Mathf.Abs(det)<1e-8f) continue;
                    var offset=ray.origin-a;
                    float u=Vector3.Dot(offset,h)/det;
                    if(u<0 || u>1) continue;
                    var q=Vector3.Cross(offset,e1);
                    float w=Vector3.Dot(ray.direction,q)/det;
                    if(w<0 || w+u>1) continue;
                    float d=Vector3.Dot(e2,q)/det;
                    if(d>.001f && d<nearest) nearest=d;
                }
            }
            if(float.IsInfinity(nearest)) return false;
            point=ray.GetPoint(nearest);
            return true;
        }
    }
}
