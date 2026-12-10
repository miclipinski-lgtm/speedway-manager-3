using Godot;
using Speedway.Core;
namespace Speedway.Game;

// A small state map updates the moving racing line. The dense geometric relief
// is retained across race frames and rebuilt when track preparation is shown.
internal sealed class LiveSoil
{
    const int Columns=97, Rows=25;
    readonly byte[] pixels=new byte[Columns*Rows*4];
    ImageTexture? map;
    public void Update(TrackState track,ShaderMaterial material)
    {
        for(int x=0;x<Columns;x++)
        {
            double distance=track.Length*(x%(Columns-1))/(Columns-1);
            double width=track.WidthAt(distance);
            for(int y=0;y<Rows;y++)
            {
                var soil=track.Sample(distance,width*y/(Rows-1));
                int i=4*(y*Columns+x);
                pixels[i]=Channel(soil.Moisture); pixels[i+1]=Channel(soil.Loose);
                pixels[i+2]=Channel(soil.Compaction); pixels[i+3]=Channel(soil.Roughness);
            }
        }
        using var image=Image.CreateFromData(Columns,Rows,false,Image.Format.Rgba8,pixels);
        if(map is null) {
            map=ImageTexture.CreateFromImage(image);
            material.SetShaderParameter("live_soil",map);
            material.SetShaderParameter("circuit_length",(float)track.Length);
        } else map.Update(image);
        material.SetShaderParameter("live_enabled",true);
    }
    static byte Channel(double channel)=>(byte)Math.Round(Math.Clamp(channel,0,1)*255);
}
