using System.Collections.Generic;
using UnityEngine;

namespace HikingWorld
{
    /// <summary>A continuous rounded cloth basin. Visual only; packing uses its own local plane.</summary>
    public static class HikingPackLining
    {
        public static Mesh Build()
        {
            const int segments=64, rings=9;
            var vertices=new List<Vector3>();
            var uv=new List<Vector2>();
            var triangles=new List<int>();
            vertices.Add(new Vector3(0,-.048f,0)); uv.Add(new Vector2(.5f,.5f));
            for(int r=1;r<=rings;r++)
            {
                float t=(float)r/rings;
                for(int i=0;i<segments;i++)
                {
                    float angle=i*Mathf.PI*2/segments;
                    float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                    float x=Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),.48f)*.27f*t;
                    float z=Mathf.Sign(s)*Mathf.Pow(Mathf.Abs(s),.48f)*.19f*t;
                    float fold=Mathf.Sin(angle*12+t*5)*.0035f*t*t;
                    float y=-.048f+Mathf.Pow(t,6)*.092f+fold;
                    vertices.Add(new Vector3(x,y,z)); uv.Add(new Vector2(x*8,z*8));
                }
            }
            for(int i=0;i<segments;i++)
            { triangles.Add(0); triangles.Add(1+(i+1)%segments); triangles.Add(1+i); }
            for(int r=0;r<rings-1;r++)
                for(int i=0;i<segments;i++)
                {
                    int a=1+r*segments+i,b=1+r*segments+(i+1)%segments,c=a+segments,d=b+segments;
                    triangles.Add(a); triangles.Add(b); triangles.Add(c);
                    triangles.Add(b); triangles.Add(d); triangles.Add(c);
                }
            var mesh=new Mesh { name="Rounded woven pack basin" };
            mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }

        public static Texture2D Weave()
        {
            const int size=64;
            var texture=new Texture2D(size,size,TextureFormat.RGB24,true) { name="Pack canvas weave",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4 };
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                float thread=((x%4<2) == (y%4<2)) ? 1.08f : .92f;
                pixels[y*size+x]=new Color(.23f,.27f,.19f)*thread;
            }
            texture.SetPixels(pixels); texture.Apply(true,true); return texture;
        }
    }
}
