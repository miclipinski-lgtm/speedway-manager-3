using Godot;
using Speedway.Core;
namespace Speedway.Game;

// Two single-channel atlases in circuit coordinates. Retained when the match view is rebuilt.
internal sealed class TrackImprints
{
    const int W=2048,H=256,F=48;
    readonly byte[] tread=new byte[W*H],wall=new byte[W*F];
    readonly Dictionary<Bike,(double x,double y)> last=new();
    ImageTexture? grooves,stains;
    bool changed,dirty;
    double clock;
    static ImageTexture Upload(byte[] data,int height,ImageTexture? texture)
    {
        using var img=Image.CreateFromData(W,height,false,Image.Format.R8,data);
        if(texture==null)return ImageTexture.CreateFromImage(img);
        texture.Update(img);return texture;
    }
    public void Bind(ShaderMaterial soil,ShaderMaterial vinyl,float length)
    {
        grooves=Upload(tread,H,grooves);stains=Upload(wall,F,stains);
        soil.SetShaderParameter("tyre_passes",grooves);
        soil.SetShaderParameter("circuit_length",length);
        vinyl.SetShaderParameter("impacts",stains);
    }
    public void Grade(){Array.Clear(tread);last.Clear();changed=true;}
    public void ResetPath()=>last.Clear();
    public void Wheel(Bike b,TrackState t,double d,double lane)
    {
        double x=d/t.Length*W,y=lane/t.WidthAt(d)*H;
        if(last.TryGetValue(b,out var a)&&x>a.x&&x-a.x<65){
            double radius=1.35+Math.Min(2,Math.Abs(b.SlipAngle)*3);
            for(int i=(int)Math.Floor(a.x)+1;i<=x;i++){
                double v=a.y+(y-a.y)*(i-a.x)/(x-a.x);
                for(int j=Math.Max(0,(int)v-4);j<Math.Min(H,(int)v+5);j++){
                    double p=(j+.5-v)/radius;
                    int at=j*W+(i&(W-1));
                    tread[at]=(byte)Math.Min(255,tread[at]+(80+80*b.Throttle)*Math.Exp(-p*p*1.6));
                }
                changed=true;
            }
        }
        last[b]=(x,y);
    }
    public void Hit(double fraction,float height,float strength)
    {
        int x=(int)Math.Floor(fraction*W),y=(int)(height*F/1.3);
        for(int j=Math.Max(y-3,0);j<=Math.Min(y+2,F-1);j++)
        for(int i=x-1;i<=x+1;i++){
            int k=j*W+(i&(W-1));
            wall[k]=(byte)Math.Min(255,wall[k]+strength*160*Math.Exp(-1.6*(i-x)*(i-x)-.45*(j-y)*(j-y)));
        }
        dirty=true;
    }
    public void Flush(double dt)
    {
        clock+=dt;if(clock<.066)return;clock=0;
        if(changed)Upload(tread,H,grooves);
        if(dirty)Upload(wall,F,stains);
        dirty=changed=false;
    }
}
