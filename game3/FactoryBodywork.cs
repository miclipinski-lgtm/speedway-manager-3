using Godot;
using Speedway.Core;
namespace Speedway.Game;

public partial class FactoryBodywork : Node2D
{
    string bib="";
    Color paint,accent;
    readonly SystemFont typeface=new(){FontNames=["Bahnschrift","Arial"],FontWeight=850,FontStretch=82,FontItalic=true};
    public static void Build(Node3D bike,Node3D bars,Node3D fork,TeamKit kit, Starter starter)
    {
        var paper=new SubViewport{Size=new(1024,320),Disable3D=true,RenderTargetUpdateMode=SubViewport.UpdateMode.Once};
        bike.AddChild(paper);
        paper.AddChild(new FactoryBodywork{bib=starter.Number.ToString(),paint=new Color(kit.Primary),accent=new Color(kit.Secondary)});
        var vinyl=new StandardMaterial3D{AlbedoTexture=paper.GetTexture(),Roughness=.55f,Metallic=.065f,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled,ClearcoatEnabled=true,Clearcoat=.16f,ClearcoatRoughness=.49f};
        var trim=Geo.Paint(kit.Secondary,.38f);
        var carbon=Geo.Paint("161b21",.43f);
        var nickel=Geo.Paint("bcc4c4",.28f,.83f);
        var enamel=Geo.Paint(kit.Primary,.32f,.28f);
        // The narrow shield has its own radius and stays fixed to the frame.
        // Leave daylight between the saddle supports and the rear wheel.
        var caps=new Node3D();bike.AddChild(caps);
        var guard=(StandardMaterial3D)enamel.Duplicate();
        guard.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
        var edge=(StandardMaterial3D)trim.Duplicate();
        edge.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
        Vector3 Fender(float u,float v)
        {
            float a=Mathf.Lerp(-1.27f,.565f,u);
            float s=2*v-1, r=.382f-.012f*s*s;
            return SpeedwayWheels.RearAxle+new Vector3(.068f*s,r*Mathf.Cos(a)+.045f*Mathf.Pow(u,9),r*Mathf.Sin(a)+.025f*Mathf.Pow(u,7));
        }
        Patch(caps,Fender,52,14,guard,(u,v)=>new(u,v));
        Patch(caps,(u,v)=>Fender(u,.42f+.16f*v)+Vector3.Up*.0015f,42,3,edge,(u,v)=>new(u,v));
        foreach(int side in new[]{-1,1})
        {
            Vector3 V(float x,float y,float z)=>new(side*x,y,z);
            var border=Enumerable.Range(0,39).Select(i=>Fender(i/38f,side>0?1:0)).ToArray();
            Geo.Curve(caps,border,.0045f,carbon);
            Geo.Curve(caps,[V(.076f,.353f,.68f),V(.079f,.71f,.756f),V(.077f,.743f,.76f),V(.052f,.753f,.762f),V(0,.753f,.762f)],.008f,nickel);
            Geo.Tube(caps,V(.082f,.352f,.68f),V(.115f,.352f,.68f),.021f,nickel,6);
            Geo.Tube(caps,V(.067f,.628f,.32f),V(.067f,.805f,.308f),.010f,nickel);
            Geo.Tube(caps,V(.067f,.685f,.22f),V(.067f,.798f,.14f),.011f,nickel);
            Geo.Tube(caps,V(.079f,.345f,.674f),V(.085f,.626f,.30f),.014f,enamel);
            // Small triangular tank, top and bottom seam. The fins and fuel
            // line below remain completely exposed.
            Vector3 Tank(float u,float v)
            {
                float z=Mathf.Lerp(-.409f+.130f*v,-.014f-.201f*v,u);
                return V(.084f+.016f*Mathf.Sin(u*Mathf.Pi)+.006f*Mathf.Sin(v*Mathf.Pi),
                    .911f-.089f*u-.185f*v+.063f*u*v,z);
            }
            Patch(caps,Tank,20,10,vinyl,(u,v)=>new(side>0?1-u:u,v));
            foreach(float v in new[]{0f,1f})Geo.Curve(caps,Enumerable.Range(0,16).Select(i=>Tank(i/15f,v)).ToArray(),.006f,nickel);
            foreach(float u in new[]{0f,1f})Geo.Tube(caps,Tank(u,0),Tank(u,1),.006f,carbon);
            Geo.Curve(caps,[V(.065f,.767f,-.21f),V(.113f,.712f,-.19f),V(.121f,.709f,.074f),V(.06f,.65f,.125f)],.005f,carbon);
            // Folded flats at the front spindle.
            Geo.Curve(fork,[V(.062f,0,0),V(.065f,.038f,.099f),V(.065f,.148f,.108f),V(.065f,.25f,.074f)],.012f,nickel);
            Geo.Tube(fork,V(.066f,.01f,0),V(.083f,.01f,0),.021f,carbon,6);
            Geo.Tube(fork,V(.083f,.01f,0),V(.088f,.01f,0),.012f,nickel,6);
        }
        // Short separate saddle, rolled vinyl with continuous contrast welt.
        var saddle=new Node3D{Position=new(0,.803f,.17f),Rotation=new(-.066f,0,0)};
        caps.AddChild(saddle);
        Geo.Loft(saddle,[(-.021f,.064f,.151f,0),(-.012f,.082f,.17f,0),(.002f,.086f,.177f,0),(.031f,.086f,.174f,0),(.044f,.079f,.169f,0),(.051f,.071f,.159f,0),(.055f,.040f,.11f,0),(.056f,.001f,.002f,0)],carbon,48);
        Geo.Loft(saddle,[(.030f,.087f,.175f,0),(.035f,.086f,.174f,0)],trim,48);
        Geo.Merge(saddle);
        Geo.Merge(caps);
        Patch(fork,(u,v)=>{
            float angle=-.95f+1.66f*u;
            float width=(v-.5f)*.104f;
            float r=.408f-width*width*4f;
            return new(width,r*Mathf.Cos(angle),r*Mathf.Sin(angle));
        },40,12,guard,(u,v)=>new(u,v));
        // Padded crossbar, machined clamps, throttle housing and clutch perch.
        var cast=Geo.Paint("333d46",.38f,.62f);
        var brass=Geo.Paint("bd8b46",.38f,.64f);
        void Bolt(float x,float z,float r,float y)
        {
            Geo.Tube(fork,new(x,y,z),new(x,y+.005f,z),r*1.35f,carbon,24);
            Geo.Tube(fork,new(x,y+.004f,z),new(x,y+.009f,z),r*1.17f,nickel,24);
            Geo.Tube(fork,new(x,y+.009f,z),new(x,y+.019f,z),r,brass,6);
            Geo.Tube(fork,new(x,y+.019f,z),new(x,y+.0197f,z),r*.48f,carbon,6);
        }
        Bolt(0,.204f,.0235f,.653f);
        foreach(float side in new[]{-1f,1f})
        {
            float x=.076f*side;
            Geo.Box(fork,new(.046f,.024f,.085f),new(x,.658f,.189f),cast,.008f);
            Bolt(x,.164f,.0105f,.67f);
            Bolt(x,.214f,.0105f,.67f);
            Geo.Tube(fork,new(x-.024f,.663f,.189f),new(x+.024f,.663f,.189f),.0125f,nickel);
            Geo.Curve(fork,[new(x,.655f,.16f),new(x,.681f,.139f),new(.112f*side,.655f,.106f)],.009f,cast);
        }
        Geo.Curve(bars,[new(-.242f,1.036f,-.532f),new(-.26f,1.042f,-.573f),
            new(-.289f,1.042f,-.577f),new(-.357f,1.037f,-.55f),new(-.408f,1.027f,-.545f)],.007f,nickel);
        Geo.Sphere(bars,new(.013f,.012f,.013f),new(-.408f,1.027f,-.545f),nickel);
        Geo.Tube(bars,new(-.248f,1.012f,-.547f),new(-.248f,1.054f,-.547f),.011f,brass,6);
        // Contoured front apron with bound edges, leaving the upper yoke exposed.
        var white=Geo.Paint("f2f1e7",.56f);
        var red=Geo.Paint("eb3816",.39f);
        var black=Geo.Paint("101418",.76f);
        Geo.Box(bars,new(.212f,.061f,.047f),new(0,1.017f,-.557f),carbon,.016f);
        Geo.Box(bars,new(.22f,.008f,.041f),new(0,1.046f,-.556f),trim,.003f);
        Geo.Text(bars,"ŻUŻELEK",new(0,1.026f,-.53f),.032f,new("fffbec"),new(-.45f,0,0));
        foreach(int side in new[]{-1,1})
        {
            float x=side*.144f;
            var wing=Geo.Box(bars,new(.115f,.080f,.024f),new(x,.994f,-.566f),enamel,.011f);
            wing.Rotation=new(.18f,.15f*side,-.34f*side);
            Geo.Curve(bars,[new(.08f*side,1.045f,-.547f),new(.116f*side,1.036f,-.545f),new(.185f*side,1.009f,-.557f),new(.193f*side,.937f,-.557f),new(.143f*side,.943f,-.547f),new(.093f*side,.978f,-.536f)],.003f,white);
            for(int j=0;j<3;j++)
                Geo.Box(bars,new(.009f,.041f,.004f),new((.126f+j*.018f)*side,.995f-.007f*j,-.548f),trim,.001f).Rotation=new(.12f,.15f*side,-.69f*side);
            Geo.Box(bars,new(.043f,.068f,.063f),new(side*.078f,.974f,-.487f),cast,.008f);
            foreach(float z in new[]{-.508f,-.467f}){
                Geo.Tube(bars,new(side*.078f,1.007f,z),new(side*.078f,1.016f,z),.0105f,nickel,6);
                Geo.Tube(bars,new(side*.078f,1.016f,z),new(side*.078f,1.017f,z),.005f,black,6);
            }
            Vector3 Grip(float u)=>new(side*(.21f+u*.195f),1.013f-.013f*u,-.537f+.083f*u);
            Geo.Tube(bars,Grip(-.17f),Grip(.36f),.014f,enamel);
            Geo.Tube(bars,Grip(.12f),Grip(.29f),.028f,cast);
            Geo.Tube(bars,Grip(.29f),Grip(.98f),.021f,black);
            for(int j=0;j<28;j++)Geo.Tube(bars,Grip(.30f+j*.024f),Grip(.31f+j*.024f),.022f,carbon,18);
            Geo.Tube(bars,Grip(.29f),Grip(.31f),.037f,trim);
            Geo.Tube(bars,Grip(.98f),Grip(1),.023f,nickel);
            foreach(float u in new[]{.12f,.24f})Geo.Tube(bars,Grip(u),Grip(u+.014f),.029f,nickel);
            var cable=Enumerable.Range(0,25).Select(i=>{
                float t=i/24f;
                return new Vector3(side*(.245f-.282f*t),1.032f+(.089f+.017f*side)*Mathf.Sin(Mathf.Pi*t)-.108f*t,-.55f-.106f*t);
            }).ToArray();
            Geo.Curve(bars,cable,.004f,black);
            Geo.Tube(bars,cable[0],cable[2],.008f,nickel,8);
            for(int j=2;j<5;j++)Geo.Tube(bars,cable[j],cable[j+1],.0058f,j==3?carbon:brass,12);
        }
        Geo.Box(bars,new(.037f,.031f,.04f),new(.235f,1.036f,-.522f),black,.006f);
        Geo.Tube(bars,new(.235f,1.049f,-.522f),new(.235f,1.063f,-.522f),.014f,red,20);
        Geo.Curve(bars,Enumerable.Range(0,85).Select(i=>{
            float t=i/84f;
            return new Vector3(.231f+.085f*t+.007f*Mathf.Cos(68*t),1.06f-.052f*t-.05f*Mathf.Sin(3.14f*t)+.007f*Mathf.Sin(68*t),-.516f+.122f*t);
        }).ToArray(),.0022f,red);
        // Hinge arms and a flexible rubber skirt behind the rear contact patch.
        foreach(float side in new[]{-.065f,.065f})
        {
            Geo.Curve(bike,[new(side,.352f,.68f),new(side,.285f,.946f),new(side,.218f,1.09f)],.011f,nickel);
            Geo.Tube(bike,new(side,.32f,.845f),new(side,.28f,1.037f),.015f,carbon);
        }
        Geo.Tube(bike,new(-.087f,.215f,1.09f),new(.087f,.215f,1.09f),.015f,nickel);
        var flap=Geo.Box(bike,new(.164f,.19f,.018f),new(0,.127f,1.12f),carbon,.008f);
        flap.Rotation=new(-.31f,0,0);
        for(int i=-3;i<=3;i++)
            Geo.Box(bike,new(.009f,.136f,.007f),new(i*.021f,.118f,1.135f),Geo.Paint("33383c",.86f),.002f).Rotation=new(-.31f,0,0);
    }

    static void Patch(Node3D node,Func<float,float,Vector3> surface,int rows,int cols,Material mat,Func<float,float,Vector2> uv)
    {
        var st=new SurfaceTool();st.Begin(Mesh.PrimitiveType.Triangles);
        for(int i=0;i<=rows;i++)for(int j=0;j<=cols;j++)
        {
            float u=(float)i/rows,v=(float)j/cols;
            st.SetUV(uv(u,v));st.AddVertex(surface(u,v));
            if(i==rows||j==cols)continue;
            int a=i*(cols+1)+j,b=a+cols+1;
            st.AddIndex(a);st.AddIndex(b);st.AddIndex(a+1);
            st.AddIndex(a+1);st.AddIndex(b);st.AddIndex(b+1);
        }
        st.GenerateNormals();Geo.Mesh(node,st.Commit(),mat);
    }

    public override void _Draw()
    {
        var dark=new Color("101825");var white=new Color("f5f1e4");
        DrawRect(new(0,0,1024,320),paint);
        void Slash(float x,float y,float width,float height,Color c)
        {
            DrawColoredPolygon([new(x,y),new(x+width,y),new(x+width-100,y+height),new(x-100,y+height)],c);
        }
        Slash(0,0,1024,55,dark);
        Slash(365,33,645,254,dark);
        Slash(390,52,589,207,accent);
        Slash(382,77,554,154,white);
        for(int i=0;i<5;i++)Slash(950+i*36,30,17,260,i==0?white:accent);
        Slash(82,52,280,208,dark);
        DrawString(typeface,new(43,218),bib,HorizontalAlignment.Center,238,172,white);
        DrawString(typeface,new(312,192),"GRAVIX",HorizontalAlignment.Center,505,118,dark);
        DrawString(typeface,new(294,305),"TORQ    /    RACING",HorizontalAlignment.Center,424,43,white);
    }
}

