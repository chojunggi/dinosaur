using UnityEngine;
using System.Collections.Generic;

namespace HanbitMuseum
{
    // One vertex-coloured mesh per visitor. Measurements below are fractions of standing height.
    internal sealed class HallGuest
    {
        public enum Action { Watch, Point, Photo, Parent, Child, Stroll }
        public readonly Transform root;
        public readonly Mesh mesh;
        readonly Transform head;
        readonly Transform[] arms=new Transform[2], thighs=new Transform[2], knees=new Transform[2];
        readonly Action action;
        readonly Vector3 start;
        readonly float phase;
        readonly float stature;

        sealed class Model
        {
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Color> colors=new List<Color>();
            readonly List<BoneWeight> skin=new List<BoneWeight>();
            readonly List<int> triangles=new List<int>();
            readonly List<Transform> bones=new List<Transform>();
            readonly Transform root;
            int index;
            public Model(Transform root) { this.root=root; bones.Add(root); }
            public Transform Joint(string name,Vector3 pivot,Transform parent=null)
            {
                var t=new GameObject(name).transform;
                t.SetParent(root,false);
                t.localPosition=pivot;
                if(parent) t.SetParent(parent,true);
                index=bones.Count;
                bones.Add(t);
                return t;
            }
            public void Shape(int color,float x,float y,float z,float width,float height,float depth,
                              float tilt=0,float taper=0)
            {
                const int sides=10, rings=7;
                var c=DinoPark.ParkEnvironment.Hex(color);
                if(QualitySettings.activeColorSpace==ColorSpace.Linear) c=c.linear;
                var rot=Quaternion.Euler(tilt,0,0);
                int offset=vertices.Count;
                for(int j=0;j<=rings;j++)
                {
                    float a=(j/(float)rings-.5f)*Mathf.PI;
                    float h=Mathf.Sin(a), r=Mathf.Pow(Mathf.Abs(Mathf.Cos(a)),.65f)*(1+taper*h);
                    for(int i=0;i<sides;i++)
                    {
                        float b=i*Mathf.PI*2/sides;
                        vertices.Add(new Vector3(x,y,z)+rot*new Vector3(width*r*Mathf.Sin(b),height*h,depth*r*Mathf.Cos(b))*.5f);
                        colors.Add(c);
                        skin.Add(new BoneWeight { boneIndex0=index,weight0=1 });
                        if(j==0) continue;
                        int l=offset+(j-1)*sides+i, n=offset+(j-1)*sides+(i+1)%sides;
                        triangles.Add(l); triangles.Add(n); triangles.Add(l+sides);
                        triangles.Add(n); triangles.Add(n+sides); triangles.Add(l+sides);
                    }
                }
            }
            public Mesh Finish(Material material)
            {
                var m=new Mesh { name="Museum visitor" };
                m.SetVertices(vertices);
                m.SetColors(colors);
                m.SetTriangles(triangles,0);
                m.boneWeights=skin.ToArray();
                m.bindposes=bones.ConvertAll(t=>t.worldToLocalMatrix*root.localToWorldMatrix).ToArray();
                m.RecalculateNormals();
                var r=root.gameObject.AddComponent<SkinnedMeshRenderer>();
                r.sharedMesh=m;
                r.sharedMaterial=material;
                r.bones=bones.ToArray();
                r.rootBone=root;
                r.localBounds=new Bounds(Vector3.up*.55f,new Vector3(1.35f,1.4f,1.35f));
                return m;
            }
        }

        public HallGuest(Transform room,Material fabric,Action role,float x,float z,float height,int coat,int id)
        {
            action=role;
            phase=id*1.72f;
            stature=height;
            bool small=height<1.45f;
            bool longHair=role==Action.Parent || id%4==2;
            root=new GameObject((small?"Child ":"Adult ")+role).transform;
            root.SetParent(room,false);
            start=new Vector3(x,.01f,z);
            root.localPosition=start;
            root.localScale=Vector3.one*height;
            var m=new Model(root);
            int skin=id%3==2?0xc58962:0xefba8e, hair=id%2==1?0x29232a:0x55372c;
            int pant=id%3==1?0x504c49:0x293d52;
            float hip=small ? .46f : .51f;
            m.Shape(pant,0,hip,0,.19f,.13f,.14f);
            m.Shape(skin,0,.815f,0,.075f,.13f,.079f);
            m.Shape(coat,0,(hip+.79f)/2,0,.217f,.85f-hip,.163f,0,-.08f);
            m.Shape(coat,0,.765f,-.018f,.23f,.105f,.168f);
            if(small || id%3==0)
            {
                m.Shape(0x694639,0,.666f,-.095f,.172f,.225f,.096f);
                m.Shape(0xaa6239,0,.637f,-.135f,.131f,.096f,.033f);
                for(int s=-1;s<=1;s+=2) m.Shape(0x704234,.068f*s,.745f,.013f,.024f,.16f,.172f);
            }
            head=m.Joint("Head",new Vector3(0,.812f,0));
            float size=small?1.19f:1;
            m.Shape(skin,0,.899f,.009f,.142f*size,.177f*size,.155f*size,0,.08f);
            m.Shape(hair,0,.953f,-.008f,.157f*size,.106f*size,.172f*size,-14);
            m.Shape(hair,0,.912f,-.048f,.154f*size,.128f,.107f);
            if(longHair) m.Shape(hair,0,.844f,-.092f,.096f,.19f,.076f,20);
            for(int s=-1;s<=1;s+=2)
            {
                m.Shape(skin,s*.071f*size,.893f,0,.026f,.042f,.031f);
                m.Shape(0x34282a,s*.029f*size,.903f,.082f*size,.011f,.014f,.01f);
            }
            m.Shape(skin,0,.882f,.084f*size,.02f,.022f,.022f);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                float leg=s*.055f, arm=s*.118f;
                thighs[i]=m.Joint("Hip",new Vector3(leg,hip,0));
                m.Shape(pant,leg,hip*.785f,0,.098f,hip*.59f,.119f,0,.1f);
                knees[i]=m.Joint("Knee",new Vector3(leg,hip*.54f,0),thighs[i]);
                m.Shape(pant,leg,hip*.31f,0,.082f,hip*.53f,.092f,0,.1f);
                m.Shape(0xece1cb,leg,.034f,.025f,.092f,.068f,.163f);
                m.Shape(0x433731,leg,.012f,.026f,.093f,.024f,.167f);
                arms[i]=m.Joint("Shoulder",new Vector3(arm,.766f,0));
                m.Shape(coat,arm,.688f,0,.082f,.222f,.095f);
                bool camera=role==Action.Photo;
                float bend=camera?-78:-12;
                var elbow=new Vector3(arm,.605f,0);
                var dir=Quaternion.Euler(bend,0,0)*Vector3.down;
                var mid=elbow+dir*.072f;
                var grip=elbow+dir*.155f;
                m.Shape(coat,mid.x,mid.y,mid.z,.069f,.185f,.081f,bend);
                m.Shape(skin,grip.x,grip.y,grip.z,.055f,.079f,.055f,bend);
                if(camera && i==1) m.Shape(0x172332,0,grip.y,grip.z,.221f,.025f,.106f);
            }
            mesh=m.Finish(fabric);
            Tick(0,0);
        }

        public void Tick(float time,float progress)
        {
            bool family=action==Action.Parent || action==Action.Child;
            float distance=0, gait=0;
            var p=start;
            var look=new Vector3(4.65f,5,-1)-p;
            look.y=0;
            float angle=Mathf.Atan2(look.x,look.z)*Mathf.Rad2Deg;
            if(family)
            {
                distance=progress*9.85f;
                p.z+=distance;
                p.x-=Mathf.SmoothStep(0,1.52f,(progress-.805f)/.195f);
                float turn=Mathf.SmoothStep(0,1,(progress-.78f)/.13f);
                angle=Mathf.Lerp(-3,-38,turn);
                angle=Mathf.Lerp(angle,Mathf.Atan2(4.65f-p.x,-1-p.z)*Mathf.Rad2Deg,Mathf.SmoothStep(0,1,(progress-.92f)/.08f));
                gait=Mathf.Clamp01(Mathf.Min(progress,1-progress)*16);
            }
            if(action==Action.Stroll)
            {
                float a=time*.29f+phase;
                p.x+=2.7f*Mathf.Sin(a);
                angle=90*Mathf.Clamp(Mathf.Cos(a)*5,-1,1);
                gait=Mathf.Abs(Mathf.Cos(a));
                distance=p.x;
            }
            float step=distance*2*Mathf.PI/(.83f*stature);
            float swing=Mathf.Sin(step)*gait;
            p.y+=.014f*gait*Mathf.Abs(Mathf.Sin(step));
            root.localPosition=p;
            root.localRotation=Quaternion.Euler(0,angle,0);
            head.localRotation=Quaternion.Euler(-24*(1-gait)+2*Mathf.Sin(time+phase),5*Mathf.Sin(.65f*time+phase),0);
            for(int i=0;i<2;i++)
            {
                float sign=i*2-1;
                thighs[i].localRotation=Quaternion.Euler(sign*swing*23,0,0);
                knees[i].localRotation=Quaternion.Euler(Mathf.Max(0,-sign*Mathf.Cos(step))*gait*31,0,0);
                float lift=sign*swing*16, outwards=5;
                if(action==Action.Photo) lift=-78;
                if((action==Action.Point || action==Action.Child) && i==1)
                    lift=Mathf.Lerp(lift,-121+3*Mathf.Sin(time+phase),family?Mathf.SmoothStep(0,1,(progress-.84f)/.16f):1);
                if((action==Action.Parent && i==1)||(action==Action.Child && i==0))
                {
                    lift=0;
                    outwards=action==Action.Parent?12:49;
                }
                arms[i].localRotation=Quaternion.Euler(lift,0,sign*outwards);
            }
        }
    }
}
