using UnityEngine;

namespace HanbitMuseum
{
    public sealed partial class RiverVisit
    {
        readonly Transform[] hands=new Transform[2];
        Transform food;
        float height,verticalSpeed,bob,reach;
        bool moving;
        const float Eye=1.2f;

        Material Finish(int rgb)
        {
            var m=new Material(Shader.Find("Standard"));
            materials.Add(m);
            m.color=DinoPark.ParkEnvironment.Hex(rgb);
            m.SetFloat("_Glossiness",.19f);
            return m;
        }

        static void Oval(Transform root, Material mat, Vector3 pos, Vector3 size, float angle=0)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            o.GetComponent<Collider>().enabled=false;
            var t=o.transform;
            t.SetParent(root,false);
            t.localPosition=pos;
            t.localScale=size;
            t.localRotation=Quaternion.Euler(0,angle,0);
            var r=o.GetComponent<Renderer>();
            r.sharedMaterial=mat;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void BuildHands()
        {
            var skin=Finish(0xf2b785);
            var coat=Finish(0x08737b);
            var cuff=Finish(0xeab041);
            for(int i=0;i<2;i++)
            {
                float side=2*i-1;
                var t=hands[i]=new GameObject(i==0?"Left hand":"Right hand").transform;
                t.SetParent(view.transform,false);
                Oval(t,coat,new Vector3(0,-.015f,-.155f),new Vector3(.115f,.115f,.26f));
                Oval(t,cuff,new Vector3(0,0,-.075f),new Vector3(.098f,.092f,.055f));
                Oval(t,skin,Vector3.zero,new Vector3(.102f,.057f,.14f));
                for(int j=0;j<4;j++)
                    Oval(t,skin,new Vector3(side*(j-1.5f)*.021f,0,.071f),
                        new Vector3(.023f,.027f,.095f-.013f*Mathf.Abs(j-1)),side*(j-1)*5);
                Oval(t,skin,new Vector3(-side*.048f,.009f,.026f),new Vector3(.036f,.033f,.087f),-side*34);
            }
            food=Part("티라노 먹이").transform;
            Oval(food,Finish(0xb74630),Vector3.zero,new Vector3(.126f,.087f,.15f));
            Oval(food,Finish(0xffe4bb),new Vector3(0,0,-.072f),new Vector3(.048f,.045f,.103f));
            food.gameObject.SetActive(false);
        }

        public void Jump()
        {
            if(!ToolMode && !Feeding && height<=0 &&
                view.transform.position.y<=Eye+.01f) verticalSpeed=4.6f;
        }

        void Gravity(float dt)
        {
            var p=view.transform.position;
            if(height<=0 && verticalSpeed<=0) return;
            height=Mathf.Max(0,height+verticalSpeed*dt-7.5f*dt*dt);
            verticalSpeed=height>0 ? verticalSpeed-15*dt : 0;
            p.y=Eye+height;
            view.transform.position=p;
        }

        void UpdateHands(float dt)
        {
            if(moving) bob+=dt*9;
            reach=Mathf.MoveTowards(reach,Feeding?1:0,dt*3);
            float half=.36f*Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f);
            for(int i=0;i<2;i++)
            {
                var t=hands[i];
                bool visible=!ToolMode;
                if(t.gameObject.activeSelf!=visible) t.gameObject.SetActive(visible);
                float side=2*i-1;
                float swing=moving ? side*Mathf.Sin(bob)*.014f : 0;
                float offer=i==1 ? reach : 0;
                t.localPosition=new Vector3(side*Mathf.Min(.235f,half*view.aspect*.63f),
                    -.69f*half+swing+.05f*height,.36f);
                t.localPosition=Vector3.Lerp(t.localPosition,new Vector3(.05f,-.11f,.52f),offer);
                t.localRotation=Quaternion.Euler(-15+verticalSpeed*2,-side*22,side*(30-27*offer));
            }
            if(!Feeding) return;
            float toss=Mathf.SmoothStep(0,1,(biteTime-.32f)/.68f);
            var palm=hands[1].TransformPoint(0,.061f,.042f);
            var mouth=rex.transform.TransformPoint(-5.55f,1.13f,0);
            food.position=Vector3.Lerp(palm,mouth,toss)+Vector3.up*(toss*(1-toss)*1.2f);
            food.localScale=Vector3.one*((1+toss)*Mathf.Clamp01((1.14f-biteTime)*8));
        }
    }
}
