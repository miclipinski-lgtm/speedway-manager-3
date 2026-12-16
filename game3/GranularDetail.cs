using Godot;
using Speedway.Core;
namespace Speedway.Game;

internal static class GranularDetail
{
    // Coarse visible aggregate is geometry. Finer mineral grains remain in the soil material.
    // Spatial batches keep distant millimetre geometry out of the draw list.
    public static void Build(Node3D world,TrackState track)
    {
        var random=new RaceRandom(track.SurfaceSeed^0x749abe91);var mesh=new SphereMesh{Radius=1,Height=2,RadialSegments=6,Rings=3};
        var mat=new StandardMaterial3D{VertexColorUseAsAlbedo=true,Roughness=.91f,EmissionEnabled=true,Emission=new Color("a97d58"),EmissionEnergyMultiplier=.27f};
        for(int patch=0;patch<48;patch++)
        {
            var centre=ReliefSurface.Position(track,(patch+.5)*track.Length/48,track.Width*.65);
            var mm=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,Mesh=mesh,InstanceCount=768};
            for(int i=0;i<768;i++)
            {
                double d=(patch+random.Next())*track.Length/48,f=.10+.87*Math.Sqrt(random.Next()),lane=f*track.WidthAt(d);var soil=track.Sample(d,lane);
                float scale=(float)(.003+Math.Pow(random.Next(),3)*.009)*(float)(.5+soil.Loose*2.2);var p=ReliefSurface.Position(track,d,lane)-centre;
                p.Y+=scale*.30f;var basis=Basis.FromEuler(new((float)random.Next()*2,(float)random.Next()*6,(float)random.Next()*3)).Scaled(new(scale,scale*.60f,scale*.8f));
                mm.SetInstanceTransform(i,new(basis,p));float shade=(float)(.24+random.Next()*.19-soil.Moisture*.14);mm.SetInstanceColor(i,new(shade,shade*.86f,shade*.70f));
            }
            world.AddChild(new MultiMeshInstance3D{Name="Kruszywo_"+patch,Multimesh=mm,MaterialOverride=mat,Position=centre,VisibilityRangeEnd=32,VisibilityRangeEndMargin=8});
        }
    }
}
