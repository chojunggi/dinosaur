using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;

namespace Hanbit.City
{
    // Positions in the block pack are local metres. Collision queries are independent
    // of the draw distance so flight, quick travel and walking share the same data.
    public sealed class CityAtlas : IDisposable
    {
        public const int Size=125, Half=62, Metres=200;
        public const float Limit=12499f;
        public sealed class Block { public Mesh detail, skyline; public Rect[] bounds; }
        public struct Stop { public string label; public float x,z,yaw,pitch; }
        public Stop[] stops;
        public Texture2D overview;
        readonly Block[] templates;
        readonly byte[] map;
        readonly List<Mesh> meshes=new List<Mesh>();

        public CityAtlas(TextAsset source)
        {
            using(var mem=new MemoryStream(source.bytes))
            using(var zip=new GZipStream(mem,CompressionMode.Decompress))
            using(var stream=new BufferedStream(zip,65536))
            using(var r=new BinaryReader(stream))
            {
                if(new string(r.ReadChars(4))!="HBC2" || r.ReadUInt16()!=Size)
                    throw new InvalidDataException("Expected Hanbit HBC2");
                templates=new Block[r.ReadUInt16()];
                for(int i=0;i<templates.Length;i++){
                    var block=templates[i]=new Block();
                    block.bounds=new Rect[r.ReadUInt16()];
                    for(int j=0;j<block.bounds.Length;j++)
                        block.bounds[j]=Rect.MinMaxRect(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    block.detail=ReadMesh(r,"Near "+i);
                    block.skyline=ReadMesh(r,"Far "+i);
                }
                map=r.ReadBytes(Size*Size);
                stops=new Stop[r.ReadByte()];
                for(int j=0;j<stops.Length;j++)
                    stops[j]=new Stop{label=r.ReadString(),x=r.ReadSingle(),z=r.ReadSingle(),
                                       yaw=r.ReadSingle(),pitch=r.ReadSingle()};
            }
            overview=new Texture2D(Size,Size,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            var pixels=new Color32[map.Length];
            for(int j=0;j<map.Length;j++){
                int t=map[j];
                if(t>=37){
                    int z=j/Size-Half,x=j%Size-Half;
                    t=z>=-1?(x==0?27:26):z==-2?22:6;
                }
                pixels[j]=t<6?new Color32(162,187,188,255):t<12?new Color32(83,116,148,255):
                    t<17?new Color32(219,215,193,255):t<19?new Color32(139,184,117,255):
                    t<22?new Color32(63,123,96,255):t<26?new Color32(142,188,121,255):
                    t==26?new Color32(32,139,193,255):new Color32(237,153,75,255);
            }
            overview.SetPixels32(pixels);
            overview.Apply(false,true);
        }

        Mesh ReadMesh(BinaryReader r,string title)
        {
            int count=r.ReadUInt16(),size=r.ReadInt32();
            if(count==0)return null;
            var p=new Vector3[count];var n=new Vector3[count];var c=new Color32[count];
            var uv=new Vector2[count];
            var indices=new int[size];
            for(int j=0;j<count;j++){
                p[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                n[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                c[j]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                uv[j]=new Vector2(r.ReadUInt16()/65535f,r.ReadUInt16()/65535f);
            }
            for(int j=0;j<size;j++)indices[j]=r.ReadUInt16();
            var mesh=new Mesh{name=title,vertices=p,normals=n,colors32=c,uv=uv,triangles=indices};
            mesh.UploadMeshData(true);
            meshes.Add(mesh);
            return mesh;
        }
        public static int Cell(float pos) => Mathf.FloorToInt((pos+100f)/Metres);
        public Block At(int x,int z) => templates[map[(z+Half)*Size+x+Half]];
        public bool Clear(float x,float z)
        {
            if(Mathf.Abs(x)>Limit || Mathf.Abs(z)>Limit)return false;
            int i=Cell(x),j=Cell(z);
            var block=At(i,j);
            float u=x-i*Metres,v=z-j*Metres;
            if(Mathf.Abs(z)<301f){
                if(!At(i,0).detail)return false;
                // Keep the walking route between the two bridge parapets.
                if(Mathf.Abs(u)>9.96f)return false;
            }
            foreach(var b in block.bounds)
                if(u>b.xMin-.34f && u<b.xMax+.34f && v>b.yMin-.34f && v<b.yMax+.34f)return false;
            return true;
        }
        public void Dispose(){
            foreach(var m in meshes)UnityEngine.Object.Destroy(m);
            UnityEngine.Object.Destroy(overview);
        }
    }
}
