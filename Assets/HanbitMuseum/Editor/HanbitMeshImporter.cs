using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace HanbitMuseum.EditorTools
{
    // Decompress the Blender export only in the editor. Players load native Unity meshes.
    [ScriptedImporter(1, "hbm")]
    public sealed class HanbitMeshImporter : ScriptedImporter
    {
        static Vector3 Point(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        public override void OnImportAsset(AssetImportContext ctx)
        {
            using var file = File.OpenRead(ctx.assetPath);
            using var stream = new GZipStream(file, CompressionMode.Decompress);
            using var r = new BinaryReader(stream);
            if (r.ReadInt32() != 1) throw new InvalidDataException("Unsupported Hanbit mesh version");
            int count = r.ReadInt32(), indices = r.ReadInt32(), frames = r.ReadInt32();
            if (count < 1 || count > 1000000 || indices <= 0 || indices > 3000000 ||
                indices % 3 != 0 || frames < 0 || frames > 60 || count * frames > 5000000)
                throw new InvalidDataException(ctx.assetPath);

            var p = new Vector3[count];
            var n = new Vector3[count];
            var uv = new Vector2[count];
            var colors = new Color32[count];
            for (int i=0; i<count; i++)
            {
                p[i]=Point(r);
                n[i]=Point(r);
                uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                colors[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
            }
            var solid = new List<int>(indices);
            var river = new List<int>();
            for (int i=0; i<indices; i+=3)
            {
                int a=r.ReadInt32(), b=r.ReadInt32(), c=r.ReadInt32();
                if ((uint)a>=count || (uint)b>=count || (uint)c>=count)
                    throw new InvalidDataException("Triangle index outside mesh");
                bool water=frames==0 && p[a].y==-4.5f && p[b].y==-4.5f && p[c].y==-4.5f;
                var sub=water ? river : solid;
                sub.Add(a); sub.Add(b); sub.Add(c);
            }
            var mesh=new Mesh { name=Path.GetFileNameWithoutExtension(ctx.assetPath),
                indexFormat=IndexFormat.UInt32, vertices=p, normals=n, uv=uv, colors32=colors };
            mesh.subMeshCount=river.Count==0 ? 1 : 2;
            mesh.SetTriangles(solid,0);
            if (river.Count>0) mesh.SetTriangles(river,1);
            if (frames>0)
            {
                mesh.RecalculateTangents();
                var delta=new Vector3[count];
                for (int j=0; j<frames; j++)
                {
                    for (int i=0; i<count; i++)
                        delta[i]=new Vector3(r.ReadInt16(),r.ReadInt16(),r.ReadInt16())*.001f;
                    mesh.AddBlendShapeFrame("Idle "+j,100,delta,null,null);
                }
            }
            if (stream.ReadByte()!=-1) throw new InvalidDataException("Trailing mesh data");
            mesh.RecalculateBounds();
            ctx.AddObjectToAsset("Mesh",mesh);
            ctx.SetMainObject(mesh);
        }
    }
}
