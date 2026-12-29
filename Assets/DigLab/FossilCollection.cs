using UnityEngine;
using System.Collections.Generic;
namespace DigLab {
public static class FossilCollection {
    public static readonly string[] Names={"넓적다리뼈","갈비뼈","척추뼈"};
    // One catalogued specimen per site. The upper three bits mark mounted bones.
    static string Key="Hanbit.Fossils.v1";
    static int State=>PlayerPrefs.GetInt(Key,0);
    public static bool Has(int id)=>(State&(1<<id))!=0;
    public static bool Mounted(int id)=>Has(id)&&(State&(8<<id))!=0;
    public static int InBag {
        get {int n=0;for(int i=0;i<3;i++)if(Has(i)&&!Mounted(i))n++;return n;}
    }
    static bool Save(int state){
        int previous=State;
        try{PlayerPrefs.SetInt(Key,state);PlayerPrefs.Save();return true;}
        catch(PlayerPrefsException){PlayerPrefs.SetInt(Key,previous);return false;}
    }
    public static bool Add(int id)=>Has(id)||Save(State|(1<<id));
    public static bool Toggle(int id)=>Has(id)&&Save(State^(8<<id));
    public static Mesh Build(int id,Transform root,Material ivory,List<Vector3> samples=null){
            Mesh result=null;
            if(id==0){
                Tube(id,1.54f,.093f,.042f,true);
                Bulb(id,-.63f,.1f,.34f,.32f);
                Bulb(id,.68f,-.081f,.28f,.21f);
            }else if(id==1)Tube(id,1.52f,.075f,.48f,false);
            else{
                Tube(id,1.06f,.081f,.21f,true);
                Bulb(id,0,-.1f,.52f,.46f);
                Bulb(id,0,.24f,.185f,.68f);
                Bulb(id,0,.5f,.22f,.18f);
            }
            return result;
        void Bulb(int id,float x,float y,float w,float h){
            var t=new GameObject("Joint").transform;t.SetParent(root,false);t.localPosition=new Vector3(x,y,0);
            var m=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            t.localScale=new Vector3(w,h,w*.8f)/m.bounds.size.x;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=ivory;
            samples?.Add(t.position);
        }
        void Tube(int id,float length,float radius,float arc,bool both){
            var m=result=new Mesh();
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterial=ivory;
            const int rings=41, sides=18;
            var verts=new Vector3[rings*sides];var faces=new List<int>();
            for(int j=0;j<rings;j++){
                float u=j/20f-1;
                var p=new Vector3(length*u*.5f,arc*(.5f-u*u),.045f*Mathf.Sin(3*u));
                samples?.Add(root.TransformPoint(p));
                float r=radius*(both?1+.96f*Mathf.Pow(Mathf.Abs(u),5):1-.56f*u);
                if(j==0||j==rings-1)r=.001f;
                for(int k=0;k<sides;k++){
                    float a=k*2*Mathf.PI/sides;
                    int n=j*sides+k,b=j*sides+(k+1)%sides;
                    verts[n]=p+new Vector3(0,r*Mathf.Cos(a),r*Mathf.Sin(a)*.86f);
                    if(j==0)continue;
                    faces.Add(n-sides);faces.Add(b-sides);faces.Add(n);
                    faces.Add(n);faces.Add(b-sides);faces.Add(b);
                }
            }
            m.vertices=verts;m.triangles=faces.ToArray();m.RecalculateNormals();
        }
    
    }
}
}
