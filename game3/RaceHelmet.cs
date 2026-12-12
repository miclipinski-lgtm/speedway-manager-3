using Godot;
using Speedway.Core;

namespace Speedway.Game;

// Coordinates in the rider's head space. A zero azimuth points down the track.
internal sealed class RaceHelmet(Node3D head, StandardMaterial3D shell, TeamKit kit)
{
    readonly StandardMaterial3D paint = Finish(shell.AlbedoColor, .27f, .08f);
    readonly StandardMaterial3D seal = Finish(new("10151d"), .70f);
    readonly StandardMaterial3D alloy = Finish(new("bbc5cd"), .29f, .78f);
    readonly StandardMaterial3D ivory = Finish(new("f5f4e9"), .4f);
    readonly StandardMaterial3D accent = Finish(new(kit.Secondary), .36f);
    readonly StandardMaterial3D carbon = Finish(new("272f39"), .42f, .13f);
    readonly StandardMaterial3D mirror = Finish(new("277fa1"), .095f, .78f);

    static StandardMaterial3D Finish(Color color, float roughness, float metallic=0) => new()
    {
        AlbedoColor=color, Roughness=roughness, Metallic=metallic,
        CullMode=BaseMaterial3D.CullModeEnum.Disabled
    };

    // The front half of each section has its own depth. This gives a projecting
    // jaw, a recessed eye port and a low rear edge that clears the neck roll.
    static readonly Vector4[] Profile =
    [
        new(-.124f, .077f, .165f, .062f), new(-.116f, .096f, .194f, .084f),
        new(-.100f, .110f, .213f, .109f), new(-.075f, .123f, .216f, .137f),
        new(-.054f, .127f, .195f, .150f), new(-.042f, .128f, .157f, .156f),
        new(-.025f, .130f, .132f, .161f), new( .005f, .132f, .131f, .164f),
        new( .035f, .132f, .137f, .161f), new( .055f, .130f, .155f, .155f),
        new( .083f, .122f, .144f, .142f), new( .107f, .106f, .122f, .125f),
        new( .127f, .080f, .094f, .098f), new( .142f, .049f, .059f, .062f),
        new( .148f, .026f, .031f, .033f), new( .151f, 0, 0, 0)
    ];

    static Vector3 Dome(float angle, float row, float offset=0)
    {
        int i=Math.Clamp((int)row,0,Profile.Length-2);
        var q=Profile[i].CubicInterpolate(Profile[i+1],Profile[Math.Max(0,i-1)],Profile[Math.Min(i+2,Profile.Length-1)],row-i);
        float c=Mathf.Cos(angle), s=Mathf.Sin(angle);
        float jaw=Mathf.SmoothStep(6,2,row);
        float rim=Mathf.SmoothStep(5,0,row);
        float y=q.X + rim*(.022f-.022f*c) + jaw*.011f*Mathf.Pow(Math.Max(0,c),8);
        float depth=c<0?q.W:q.Z;
        // The chin guard narrows toward the intake and the temple curves in.
        float x=(q.Y+offset)*s*(1-jaw*.16f*Math.Max(c,0));
        return new(x,y,-c*(depth+offset));
    }

    // Indexed curved patch with shared vertex normals. Build in an indexed grid
    // once, so the finished helmet remains one rigid part in the merged rig.
    void Patch(Material material, int columns, int rows, Func<float,float,Vector3> point)
    {
        int stride=columns+1;
        var grid=new Vector3[stride*(rows+1)];
        var surface=new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        for(int y=0;y<=rows;y++)
        for(int x=0;x<=columns;x++)
            grid[y*stride+x]=point((float)x/columns,(float)y/rows);
        for(int y=0;y<=rows;y++)
        for(int x=0;x<=columns;x++)
        {
            int i=y*stride+x;
            Vector3 du=grid[x<columns?i+1:i]-grid[x>0?i-1:i];
            Vector3 dv=grid[y<rows?i+stride:i]-grid[y>0?i-stride:i];
            Vector3 normal=dv.Cross(du).Normalized();
            surface.SetNormal(normal.IsZeroApprox()?Vector3.Up:normal);
            surface.AddVertex(grid[i]);
            if(x==0||y==0)continue;
            surface.AddIndex(i-stride-1);surface.AddIndex(i-stride);surface.AddIndex(i);
            surface.AddIndex(i-stride-1);surface.AddIndex(i);surface.AddIndex(i-1);
        }
        Geo.Mesh(head,surface.Commit(),material);
    }

    public void Build()
    {
        paint.ClearcoatEnabled=true;
        paint.Clearcoat=.55f;
        paint.ClearcoatRoughness=.23f;
        Patch(paint,64,42,(u,v)=>Dome(Mathf.Tau*u,15*v));
        Patch(seal,56,3,(u,v)=>Dome(Mathf.Tau*u,.50f*v,.002f));
        Patch(seal,56,2,(u,v)=>Dome(Mathf.Tau*u,0).Lerp(new(0,-.077f,0),1-v));
        Patch(seal,52,10,(u,v)=>Dome((u-.5f)*2.70f,4.83f+4.29f*v,.0024f));
        Graphics();
        Goggles();
        Peak();
        Vents();
    }

    void Graphics()
    {
        // Sweep across the nape, wrapping naturally with the crown of the shell.
        foreach(int side in new[]{-1,1})
        {
            float Angle(float t)=>Mathf.Pi+side*t*2.28f;
            float Sweep(float t)=>2.22f+2.35f*Mathf.Sin(t*2.2f)-1.9f*t;
            Patch(carbon,40,9,(u,v)=>Dome(Angle(u),.42f+Sweep(u)*v,.0016f));
            Patch(ivory,40,2,(u,v)=>Dome(Angle(u),.48f+Sweep(u)+v*.42f,.002f));
            Patch(accent,40,2,(u,v)=>Dome(Angle(u),.50f+Sweep(u)+.54f+v*.20f,.002f));
            Patch(paint,28,2,(u,v)=>Dome(Angle(u),.90f+Sweep(u)*.37f+v*.54f*(1-u),.002f));
            // Tapered ridges on both sides of the crown expose dark vent slots.
            Patch(carbon,32,4,(u,v)=>Dome(Angle(.09f+u*.95f),9.2f+1.6f*u+v*.77f*(1-u),.0014f));
            Patch(ivory,32,2,(u,v)=>Dome(Angle(.09f+u*.95f),9.18f+1.6f*u+v*.17f,.002f));
            Patch(paint,32,3,(u,v)=>Dome(Angle(.09f+u*.95f),9.96f+.83f*u+v*.6f*(1-u),.005f*(1-u)*(1-v)));
            // Winged badge between the rear extractors.
            Patch(seal,12,4,(u,v)=>Dome(Mathf.Pi+side*(.018f+u*.21f),8.56f+u*.68f+v*(1.60f-.70f*u),.003f));
            Patch(ivory,10,3,(u,v)=>Dome(Mathf.Pi+side*(.021f+u*.18f),8.81f+u*.54f+v*(.95f-.46f*u),.004f));
            Patch(seal,8,2,(u,v)=>Dome(Mathf.Pi+side*(.023f+u*.15f),9.16f+.33f*u+v*.18f,.005f));
        }
    }

    void Goggles()
    {
        // Continuous elastic band over the temples and occipital bulge.
        Vector3 Band(float angle,float height,float radial)=>
            Dome(angle,6.70f+.52f*Mathf.Cos(angle)+height,radial);
        Patch(seal,56,5,(u,v)=>Band(1+u*(Mathf.Tau-2),-.79f+1.58f*v,.004f));
        foreach(int side in new[]{-1,1})
        {
            Patch(ivory,52,1,(u,v)=>Band(1+u*(Mathf.Tau-2),side*.67f+v*.06f,.0047f));
            for(int k=0;k<3;k++)
            {
                float start=1.48f+.18f*k;
                Patch(k==0?accent:ivory,4,3,(u,v)=>Band(side*(start+u*.11f+v*.22f),-.45f+.9f*v,.005f));
            }
            Patch(carbon,6,3,(u,v)=>Band(side*(2.61f+.17f*u),-.85f+1.7f*v,.007f));
            Patch(seal,4,2,(u,v)=>Band(side*(2.64f+.11f*u),-.62f+1.24f*v,.0075f));
            Patch(ivory,6,2,(u,v)=>Band(Mathf.Pi+side*(.02f+.20f*u),-.34f+.46f*u+.28f*v,.005f));
        }
        // Nested layers follow a convex lens with a raised bridge and clipped corners.
        void Glass(Material material,float scale,float offset)
        {
            Patch(material,40,9,(u,v)=>{
                float t=2*u-1, a=t*1.14f*scale;
                float edge=Mathf.SmoothStep(.77f,1,Math.Abs(t));
                float bridge=.023f*Mathf.Exp(-t*t*36f);
                float high=.040f-.010f*edge-.005f*t*t;
                float low=-.040f+.013f*edge+bridge;
                float y=Mathf.Lerp(low,high,v)*scale;
                float r=offset+.004f*Mathf.Sin(Mathf.Pi*v);
                return new Vector3((.132f+r)*Mathf.Sin(a),y,-(.166f+r)*Mathf.Cos(a)-.006f);
            });
        }
        Glass(seal,1.19f,.002f);
        Glass(ivory,1.12f,.006f);
        Glass(seal,1.035f,.008f);
        Glass(mirror,1,.009f);
        for(int side=-1;side<=1;side+=2)
        {
            var tab=Geo.Box(head,new(.009f,.044f,.030f),new(side*.135f,.002f,-.062f),ivory,.004f);
            tab.Rotation=new(0,side*.38f,0);
            Geo.Tube(head,new(side*.133f,.004f,-.066f),new(side*.142f,.004f,-.066f),.006f,alloy,14);
        }
    }

    void Peak()
    {
        // Moulded sun peak, with a central crease and a contrasting underside.
        Vector3 Lip(float u,float v,float rise)
        {
            float x=u*2-1;
            float edge=Math.Abs(x);
            float y=.105f-.041f*x*x-.021f*v+.008f*Mathf.Sin(v*Mathf.Pi)+.008f*Mathf.Exp(-15*x*x);
            float z=-.082f-.168f*v+.052f*edge*edge+.010f*Mathf.Abs(x)*v;
            return new(x*(.117f-.016f*v),y+rise,z);
        }
        Patch(paint,32,12,(u,v)=>Lip(u,v,0));
        Patch(seal,32,10,(u,v)=>Lip(u,1-v,-.005f));
        Patch(ivory,32,2,(u,v)=>Lip(u,1,-.005f*(1-v)));
        foreach(int side in new[]{-1,1})
        {
            float edge=side<0?0:1;
            Patch(seal,12,2,(u,v)=>Lip(edge,u,-.005f*(1-v)));
            Patch(ivory,10,5,(u,v)=>Lip(.5f+side*(.31f+u*.07f+v*.1f),.23f+.71f*v,.0008f));
            Patch(carbon,8,5,(u,v)=>Lip(.5f+side*(.10f+u*.12f+.07f*v),.16f+.34f*v,.001f));
            Patch(paint,12,4,(u,v)=>{
                var socket = new Vector3(side*.131f,.039f+.026f*v,-.034f);
                var brace = Lip(edge,.32f*v+.18f*u,0);
                return socket.Lerp(brace,u);
            });
            var hinge = new Vector3(side*.124f,.051f,-.033f);
            Geo.Tube(head,hinge-Vector3.Right*side*.012f,hinge+Vector3.Right*side*.008f,.016f,seal,24);
            Geo.Tube(head,hinge,hinge+Vector3.Right*side*.009f,.011f,alloy,24);
            Geo.Tube(head,hinge,hinge+Vector3.Right*side*.010f,.005f,carbon,6);
        }
    }

    void Vents()
    {
        Patch(seal,18,6,(u,v)=>Dome((u-.5f)*(.60f+.17f*v),1.25f+2.78f*v,.002f));
        for(int k=-2;k<=2;k++)
        {
            float azimuth=.119f*k;
            Patch(carbon,3,6,(u,v)=>Dome(azimuth+.043f*(u-.5f),1.4f+2.4f*v,.004f));
        }
        foreach(int side in new[]{-1,1})
        {
            for(int i=0;i<3;i++)
            {
                float start=.49f+.14f*i;
                Patch(seal,4,5,(u,v)=>Dome(side*(start+.068f*u+.103f*v),1.27f+1.70f*v,.003f));
            }
            Patch(seal,8,3,(u,v)=>Dome(side*(2.66f+.34f*u),8.08f+.25f*u+.38f*v,.001f));
            Patch(paint,8,3,(u,v)=>Dome(side*(2.63f+.41f*u),8.46f+.25f*u+.4f*v,.007f*(1-v)));
        }
    }
}
