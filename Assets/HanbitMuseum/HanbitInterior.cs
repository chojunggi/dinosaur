using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace HanbitMuseum
{
    // Blender surfaces are in room-local metres. The existing tour owns navigation.
    public sealed class HanbitInterior : MonoBehaviour
    {
        static readonly string[] Names = {"stone","oak","steel","brass","lamp","sky","water","navy","teak","sand","slat","blue","depth"};
        static readonly string[] Colors = {"C5B7A5","824222","322C28","D8A354","FFE6BC","D1ECFF","008FC9","102039","292639","E5CFAC","AF673A","57DFFF","FFFFFF"};
        readonly List<Object> owned = new List<Object>();

        internal static bool Install(Transform parent, bool marine, Material glass=null)
        {
            var asset=Resources.Load<TextAsset>(marine?"HanbitOcean":"HanbitAtrium");
            var shader=Resources.Load<Shader>("HanbitInterior");
            var sea=marine ? Resources.Load<Texture2D>("HanbitDepth") : null;
            if(!asset || !shader || !shader.isSupported || (marine && (!sea || !glass))) return false;
            var root=new GameObject(marine?"Ocean panorama":"Atrium skylight");
            root.transform.SetParent(parent,false);
            var room=root.AddComponent<HanbitInterior>();
            using(var reader=new BinaryReader(new MemoryStream(Unpack(asset.bytes))))
            {
                while(reader.BaseStream.Position<reader.BaseStream.Length)
                {
                    var label=reader.ReadString();
                    var vertices=new Vector3[reader.ReadInt32()];
                    var indices=new int[reader.ReadInt32()];
                    for(int i=0;i<vertices.Length;i++)
                        vertices[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    for(int i=0;i<indices.Length;i++) indices[i]=reader.ReadUInt16();
                    room.Surface(label,vertices,indices,shader,marine,glass,sea);
                }
            }
            if(marine)
            {
                // Stay behind the whale even when a portrait view pushes the window back.
                room.Surface("depth",new[]{new Vector3(-80,-18,-20),new Vector3(80,-18,-20),
                    new Vector3(80,54,-20),new Vector3(-80,54,-20)},new[]{0,1,2,0,2,3},shader,true,glass,sea);
            }
            return true;
        }

        static byte[] Unpack(byte[] data)
        {
            using(var input=new GZipStream(new MemoryStream(data),CompressionMode.Decompress))
            using(var output=new MemoryStream())
            {
                input.CopyTo(output);
                return output.ToArray();
            }
        }

        void Surface(string label,Vector3[] vertices,int[] indices,Shader shader,bool marine,Material glass,Texture2D sea)
        {
            var obj=new GameObject(label);
            obj.transform.SetParent(transform,false);
            var mesh=new Mesh {name=label,vertices=vertices,triangles=indices};
            owned.Add(mesh);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            if(label=="water") { renderer.sharedMaterial=glass; return; }
            bool island=label.StartsWith("island_");
            string finish=island?label.Substring(7):label;
            if(island && (finish=="brass" || finish=="stone" || finish=="sand"))
                obj.AddComponent<MeshCollider>().sharedMesh=mesh;
            int id=System.Array.IndexOf(Names,finish);
            var material=new Material(shader){name=label};
            owned.Add(material);
            ColorUtility.TryParseHtmlString("#"+Colors[id],out var tint);
            material.SetVector("_Tint",new Vector4(tint.r,tint.g,tint.b,1));
            material.SetFloat("_Kind",id);
            material.SetFloat("_Marine",marine?1:0);
            if(label=="depth") material.mainTexture=sea;
            renderer.sharedMaterial=material;
        }
        void OnDestroy() { foreach(var item in owned) if(item) Destroy(item); }
    }
}
