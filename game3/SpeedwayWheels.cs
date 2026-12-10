using Godot;
namespace Speedway.Game;

// Reference: Mitas 2026 catalogue, p.74. Dimensions in model metres before the shared game display scale.
internal static class SpeedwayWheels
{
    public const float RearRadius=.3485f,FrontRadius=.3575f,RearWidth=.099f,FrontWidth=.075f;
    public const float RearRim=.2413f,FrontRim=.2921f;
    public static readonly Vector3 RearAxle=new(0,RearRadius+.003f,.680f),FrontAxle=new(0,FrontRadius+.003f,-.650f);
    public static ArrayMesh Tyre(bool front)
    {
        float outer=front?FrontRadius:RearRadius-.004f,rim=front?FrontRim:RearRim,width=(front?FrontWidth:RearWidth)*.5f;
        float section=outer-rim;
        (float X,float R)[] profile=[(-.54f,0),(-.78f,.11f),(-.97f,.34f),(-1,.57f),(-.93f,.78f),(-.72f,.94f),(-.40f,.994f),(0,1),(.40f,.994f),(.72f,.94f),(.93f,.78f),(1,.57f),(.97f,.34f),(.78f,.11f),(.54f,0)];
        const int sides=128;int stride=profile.Length;var vertices=new Vector3[(sides+1)*stride];var uv=new Vector2[vertices.Length];var indices=new int[sides*(stride-1)*6];
        for(int a=0;a<=sides;a++)for(int p=0;p<stride;p++){float angle=Mathf.Tau*a/sides,r= rim+section*profile[p].R;vertices[a*stride+p]=new(profile[p].X*width,Mathf.Sin(angle)*r,Mathf.Cos(angle)*r);uv[a*stride+p]=new(a/(float)sides,p/(float)(stride-1));}
        int at=0;for(int a=0;a<sides;a++)for(int p=0;p<stride-1;p++){int x=a*stride+p,y=x+stride;foreach(int i in new[]{x,y,x+1,x+1,y,y+1})indices[at++]=i;}
        var arrays=new Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);arrays[(int)Mesh.ArrayType.Vertex]=vertices;arrays[(int)Mesh.ArrayType.TexUV]=uv;arrays[(int)Mesh.ArrayType.Index]=indices;
        var source=new ArrayMesh();source.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);var st=new SurfaceTool();st.CreateFrom(source,0);st.GenerateNormals();return st.Commit();
    }
}
