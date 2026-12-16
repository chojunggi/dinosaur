using UnityEngine;
using UnityEditor;
using System.IO;

namespace HanbitMuseum.EditorTools
{
    // Rasterise static geometry along the custom shader's sun vector.
    public static class HanbitShadows
    {
        const int N=2048;
        [MenuItem("Tools/Hanbit Museum/Rebake museum shadows")]
        internal static void Bake()
        {
            var museum=GameObject.Find("Hanbit Museum");
            if(!museum){Debug.LogWarning("Open MuseumHall first.");return;}
            var target=new float[N*N];
            Material mat=null;
            foreach(var mf in museum.GetComponentsInChildren<MeshFilter>())
            {
                if(!mf.sharedMesh||!mf.sharedMesh.isReadable)continue;
                var mr=mf.GetComponent<MeshRenderer>();
                if(!mr || !mr.enabled || !mr.sharedMaterial || mr.sharedMaterial.shader.name!="HanbitMuseum/Daylight")continue;
                mat=mr.sharedMaterial;
                var vertices=mf.sharedMesh.vertices;var indices=mf.sharedMesh.triangles;var tint=mf.sharedMesh.colors32;
                for(int j=0;j<vertices.Length;j++)
                {
                    var v=mf.transform.TransformPoint(vertices[j]);
                    vertices[j]=new Vector3((v.x+.42f*v.y+24)*N/64-.5f,(v.z+.27f*v.y+19)*N/64-.5f,v.y);
                }
                for(int j=0;j<indices.Length;j+=3)
                {
                    var index=indices[j];
                    if(index<tint.Length && (tint[index].a==16 || tint[index].a==22)) continue;
                    Triangle(target,vertices[index],vertices[indices[j+1]],vertices[indices[j+2]]);
                }
            }
            if(!mat)return;
            var tex=new Texture2D(N,N,TextureFormat.RGB24,false,true);
            var px=new Color32[N*N];
            for(int y=0;y<N;y++)for(int x=0;x<N;x++)
            {
                int h=Mathf.Clamp((int)(1024*target[y*N+x]),0,65535);
                px[(N-y-1)*N+x]=new Color32((byte)(h>>8),(byte)(h&255),0,255);
            }
            tex.SetPixels32(px);tex.Apply();
            string path=Path.GetDirectoryName(AssetDatabase.GetAssetPath(mat)).Replace('\\','/')+"/SunMap.png";
            File.WriteAllBytes(path,tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.sRGBTexture=false;imp.filterMode=FilterMode.Point;imp.mipmapEnabled=false;imp.maxTextureSize=N;
            imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();
            mat.SetTexture("_Shade",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            EditorUtility.SetDirty(mat);AssetDatabase.SaveAssets();SceneView.RepaintAll();
            Debug.Log("Hall shadows updated.");
        }
        static void Triangle(float[] buffer,Vector3 p,Vector3 q,Vector3 r)
        {
            var a=q-p;var b=r-p;float area=a.x*b.y-a.y*b.x;
            if(Mathf.Abs(area)<1e-7f)return;
            int x0=Mathf.Max(0,Mathf.CeilToInt(Mathf.Min(p.x,Mathf.Min(q.x,r.x))));
            int x1=Mathf.Min(N-1,Mathf.FloorToInt(Mathf.Max(p.x,Mathf.Max(q.x,r.x))));
            int y0=Mathf.Max(0,Mathf.CeilToInt(Mathf.Min(p.y,Mathf.Min(q.y,r.y))));
            int y1=Mathf.Min(N-1,Mathf.FloorToInt(Mathf.Max(p.y,Mathf.Max(q.y,r.y))));
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
            {
                float u=((x-p.x)*b.y-(y-p.y)*b.x)/area;
                float v=((y-p.y)*a.x-(x-p.x)*a.y)/area;
                if(u>=0&&v>=0&&u+v<=1.000001f)buffer[y*N+x]=Mathf.Max(buffer[y*N+x],p.z+u*a.z+v*b.z);
            }
        }
    }
}
