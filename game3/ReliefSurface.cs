using Godot;
using Speedway.Core;
namespace Speedway.Game;

// A real triangle surface. Centimetre relief is derived from the shared soil and physical rut records.
// Micrograin is shading; it is deliberately not added as another random collision/injury source.
internal sealed class ReliefSurface
{
    public const int Along=1792,Across=144;
    public const int TriangleCount=Along*Across*2;
    public readonly MeshInstance3D Node=new();
    readonly TrackState track;
    public TrackState? Previous {get;set;}
    public double SweepProgress {get;set;}=1;
    public ReliefSurface(TrackState t)
    {
        track=t;var material=new ShaderMaterial{Shader=GD.Load<Shader>("res://Shaders/aggregate.gdshader")};
        material.SetShaderParameter("aggregate_albedo",RuntimeAssets.Texture("aggregate-albedo.jpg"));material.SetShaderParameter("aggregate_normal",RuntimeAssets.Texture("aggregate-normal.jpg",true));material.SetShaderParameter("aggregate_roughness",RuntimeAssets.Texture("aggregate-roughness.jpg"));
        Node.MaterialOverride=material;Rebuild();
    }
    public static float Height(TrackState track,double distance,double lane)
    {
        var soil=track.Sample(distance,lane);double s=track.Phase(distance),f=Math.Clamp(lane/track.WidthAt(distance),0,1);
        double seed=track.SurfaceSeed%8191*.017;
        // Periodic, wandering furrows and displaced shale. The tyre contact
        // samples the same height as the mesh, including across the lap seam.
        double a=Math.Tau*s/track.Length;
        double path=lane+.24*Math.Sin(4*a+seed+lane*.18)+.09*Math.Sin(11*a-lane*.3);
        double ridges=.44*Math.Sin(path*12.7+1.7*Math.Sin(17*a+lane))+.27*Math.Sin(path*21.1+2*Math.Cos(7*a+lane*2));
        double broken=Math.Sin(68*a+lane*2.7+seed)*Math.Sin(23*a-lane*5.2);
        double relief=(.004+soil.Loose*.014+soil.Roughness*.026)*ridges*(.63+.32*broken);
        relief+=(.009+soil.Roughness*.055)*broken+soil.Roughness*.032*Math.Sin(a*131-lane*3.1);
        relief+=Math.Pow(Math.Max(0,f-.68)/.32,2)*soil.Loose*.115*(.72+.28*Math.Sin(a*9+seed));
        foreach(var rut in track.Ruts)
        {
            double along=track.Gap(distance,rut.Distance)/(rut.Length*.5);if(Math.Abs(along)>1.15)continue;
            double centre=rut.LaneFraction*track.WidthAt(distance)+.025*Math.Sin(a*130);
            double across=(lane-centre)/rut.HalfWidth;
            double end=Math.Pow(Math.Max(0,1-along*along),2);
            relief-=rut.Depth*Math.Exp(-across*across*3)*end;
            // Material displaced from the groove remains at its shoulders.
            relief+=rut.Depth*.28*Math.Exp(-Math.Pow((Math.Abs(across)-1.05)*3,2))*end;
        }
        // Small parallel tyre furrows appear as the existing model works and displaces its loose top layer.
        relief-=Math.Max(0,.18-soil.Loose)*.035*Math.Pow(Math.Max(0,Math.Sin(path*21+Math.Sin(a*3))),12);
        return track.Position(distance,lane,false).Y+(float)relief;
    }
    public static Vector3 Position(TrackState t,double d,double lane)
    {var p=t.Position(d,lane,false);return new(p.X,Height(t,d,lane),p.Z);}
    public void Rebuild()
    {
        int stride=Across+1,count=(Along+1)*stride;var vertices=new Vector3[count];var normals=new Vector3[count];var uv=new Vector2[count];var laneUv=new Vector2[count];var colors=new Color[count];var tangents=new float[count*4];
        for(int s=0;s<=Along;s++)for(int l=0;l<=Across;l++)
        {
            double d=s*track.Length/Along,lane=l*track.WidthAt(d)/Across;int i=s*stride+l;var soil=track.Sample(d,lane);
            var p=Position(track,d,lane);var color=new Color((float)soil.Moisture,(float)soil.Loose,(float)soil.Compaction,(float)soil.Roughness);
            if(Previous is {} before)
            {
                float graded=(float)Math.Clamp((SweepProgress*track.Length-d)/4+.5,0,1);var old=before.Sample(d,lane);
                p.Y=Mathf.Lerp(Height(before,d,lane),p.Y,graded);color=new Color((float)old.Moisture,(float)old.Loose,(float)old.Compaction,(float)old.Roughness).Lerp(color,graded);
            }
            vertices[i]=p;laneUv[i]=new(0,l/(float)Across);uv[i]=new((float)d,(float)lane);colors[i]=color;
        }
        for(int s=0;s<=Along;s++)for(int l=0;l<=Across;l++)
        {
            int i=s*stride+l;var forward=vertices[(s==Along?1:s+1)*stride+l]-vertices[(s==0?Along-1:s-1)*stride+l];
            var across=vertices[s*stride+Math.Min(Across,l+1)]-vertices[s*stride+Math.Max(0,l-1)];
            var n=across.Cross(forward).Normalized();if(n.Y<0)n=-n;normals[i]=n;var tangent=forward.Normalized();tangents[i*4]=tangent.X;tangents[i*4+1]=tangent.Y;tangents[i*4+2]=tangent.Z;tangents[i*4+3]=1;
        }
        var indices=new int[TriangleCount*3];int at=0;
        for(int s=0;s<Along;s++)for(int l=0;l<Across;l++){int a=s*stride+l,b=a+stride,c=b+1,d=a+1;indices[at++]=a;indices[at++]=b;indices[at++]=c;indices[at++]=a;indices[at++]=c;indices[at++]=d;}
        var arrays=new Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);arrays[(int)Mesh.ArrayType.Vertex]=vertices;arrays[(int)Mesh.ArrayType.Normal]=normals;arrays[(int)Mesh.ArrayType.Tangent]=tangents;arrays[(int)Mesh.ArrayType.TexUV]=uv;arrays[(int)Mesh.ArrayType.TexUV2]=laneUv;arrays[(int)Mesh.ArrayType.Color]=colors;arrays[(int)Mesh.ArrayType.Index]=indices;
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);var oldMesh=Node.Mesh;Node.Mesh=mesh;oldMesh?.Dispose();
    }
}
