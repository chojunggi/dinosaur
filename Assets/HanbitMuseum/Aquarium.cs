using UnityEngine;
using System.Collections.Generic;

namespace HanbitMuseum
{
    // Local +Z points into the lobby. The tank faces +Z in the ocean exhibit.
    internal sealed class Aquarium
    {
        static readonly Vector3 Entrance = new Vector3(-20, .03f, 14);
        readonly Material navy, teal, light, brass, tile, glass;
        readonly Transform[] leaves = new Transform[2];
        Transform gallery;
        public bool Opening { get; private set; }
        float start;
        public float Fade => Opening ? Mathf.SmoothStep(0,1,(Time.unscaledTime-start-.62f)/.32f) : 0;

        public Aquarium(Transform park, Font font, List<Material> owned)
        {
            Material Finish(int rgb, float glow=0)
            {
                var m = new Material(Shader.Find("Standard"));
                owned.Add(m);
                m.color = DinoPark.ParkEnvironment.Hex(rgb);
                m.SetFloat("_Glossiness", .62f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor",m.color*glow);
                return m;
            }
            navy=Finish(0x092136,.26f);
            teal=Finish(0x07647a,.42f);
            tile=Finish(0x224052,.32f);
            light=Finish(0x70eeff,1.5f);
            brass=Finish(0xe2b773,.65f);
            glass=new Material(Resources.Load<Shader>("HanbitTankGlass"));
            owned.Add(glass);
            var lobby=new GameObject("한강 아쿠아리움").transform;
            lobby.SetParent(park,false);
            lobby.localPosition=Entrance;
            Box(lobby,navy,0,3,4,10,6,6);
            Box(lobby,teal,0,1.6f,.95f,3.4f,3.2f,.05f);
            Box(lobby,navy,0,4.6f,.5f,10,2.8f,1);
            Box(lobby,brass,0,6,3.5f,10.3f,.13f,7.3f);
            Box(lobby,teal,0,3.24f,-.45f,9.8f,.18f,1.25f);
            Box(lobby,light,0,3.15f,-1.05f,9.7f,.05f,.06f);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                Box(lobby,teal,s*3.3f,1.6f,.6f,3.4f,3.2f,1);
                for(int j=0;j<5;j++)
                    Box(lobby,navy,s*(1.7f+j*.8f),1.6f,.04f,.12f,3.2f,.22f);
                Box(lobby,light,s*1.6f,1.56f,-.08f,.06f,3.12f,.06f);
                var leaf=new GameObject("Sliding door").transform;
                leaf.SetParent(lobby,false);
                leaves[i]=leaf;
                Box(leaf,navy,0,1.55f,0,1.58f,3.1f,.08f);
                Box(leaf,teal,0,1.8f,-.05f,1.4f,2.38f,.03f);
                Box(leaf,brass,-s*.65f,1.28f,-.1f,.05f,.85f,.08f);
                Box(leaf,light,0,.65f,-.08f,1.42f,.04f,.02f);
            }
            Slide(0);
            void Sign(string title,float y,float size)
            {
                var t=new GameObject(title).AddComponent<TextMesh>();
                t.transform.SetParent(lobby,false);
                t.transform.localPosition=new Vector3(0,y,-.05f);
                t.font=font;
                t.GetComponent<Renderer>().sharedMaterial=font.material;
                t.anchor=TextAnchor.MiddleCenter;
                t.fontSize=96;
                t.characterSize=size;
                t.text=title;
            }
            Sign("한강 아쿠아리움",4.98f,.105f);
            Sign("BLUE  WHALE     /     흰수염고래",4.04f,.044f);
        }

        static void Box(Transform root, Material finish,float x,float y,float z,float w,float h,float d)
        {
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.GetComponent<Collider>().enabled=false;
            part.transform.SetParent(root,false);
            part.transform.localPosition=new Vector3(x,y,z);
            part.transform.localScale=new Vector3(w,h,d);
            part.GetComponent<Renderer>().sharedMaterial=finish;
        }

        public bool Blocks(Vector3 p)
        {
            var v=p-Entrance;
            return Mathf.Abs(v.x)<5.3f && v.z>-.5f && v.z<7.3f;
        }

        public bool InReach(Transform eye)
        {
            var v=Entrance-eye.position;
            v.y=0;
            return !Opening && eye.position.y<2.2f && v.z>0 && Mathf.Abs(v.x)<1.85f &&
                v.sqrMagnitude<=12.25f && Vector3.Dot(eye.forward,v.normalized)>.4f;
        }

        void Slide(float t)
        {
            leaves[1].localPosition=Vector3.right*(.8f+t*1.57f);
            leaves[0].localPosition=-leaves[1].localPosition;
        }
        public void Open() { Opening=true; start=Time.unscaledTime; }
        public bool Tick()
        {
            Slide(Mathf.SmoothStep(0,1,(Time.unscaledTime-start)/.64f));
            if(Time.unscaledTime-start<.96f) return false;
            Opening=false;
            Slide(0);
            return true;
        }

        public void ShowGallery(Transform ocean,float front)
        {
            if(!gallery)
            {
                gallery=new GameObject("흰수염고래 · 파노라마 수조").transform;
                gallery.SetParent(ocean,false);
                Box(gallery,tile,0,-.09f,38,40,.18f,76);
                Box(gallery,navy,0,15,38,40,.3f,76);
                Box(gallery,navy,0,7.5f,76,40,15,.3f);
                Box(gallery,glass,0,7.5f,0,40,15,.025f);
                Box(gallery,navy,0,.24f,.1f,40,.48f,.35f);
                Box(gallery,light,0,.48f,.26f,40,.04f,.06f);
                Box(gallery,brass,0,.78f,.84f,40,.06f,.08f);
                for(int i=-9;i<=9;i+=2)
                {
                    Box(gallery,navy,i*2,.39f,.84f,.06f,.78f,.06f);
                    Box(gallery,navy,i*2,.003f,38,.024f,.006f,76);
                }
                for(int i=1;i<38;i++)
                    Box(gallery,navy,0,.003f,i*2,40,.006f,.025f);
                foreach(int s in new[]{-1,1})
                {
                    Box(gallery,navy,s*19.7f,7.5f,38,.6f,15,76);
                    Box(gallery,navy,s*8.6f,7.5f,.13f,.28f,15,.38f);
                    Box(gallery,light,s*8.6f,7.5f,.33f,.055f,15,.03f);
                    Box(gallery,teal,s*18,2.6f,38,.15f,.14f,76);
                }
            }
            gallery.localPosition=Vector3.forward*front;
            if(!gallery.gameObject.activeSelf) gallery.gameObject.SetActive(true);
        }
        public void HideGallery() { if(gallery && gallery.gameObject.activeSelf) gallery.gameObject.SetActive(false); }
    }
}
