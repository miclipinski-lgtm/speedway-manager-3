using Godot;
using Speedway.Core;

namespace Speedway.Game;

internal sealed class ArenaV2
{
    public ShaderMaterial Vinyl {get;private set;}=null!;
    public int AirModules { get; }
    public int Seats { get; }
    readonly TrackState track;
    readonly Node3D bowl = new() { Name = "Grandstands" };
    readonly Color home, trim;
    readonly int rows;
    readonly float firstRow, terrace;
    const float Rise = .43f, Tread = .84f;
    const int Sectors = 22;
    const int Bays = 14;
    const int Segments = Sectors * Bays;

    public ArenaV2(Node3D world, TrackState track, TeamKit kit, bool firstLeague = false, int year = 2027)
    {
        this.track = track;
        world.AddChild(bowl);
        home = new Color(kit.Primary);
        trim = new Color(kit.Secondary);
        rows = firstLeague ? 16 : 11;
        firstRow = 4.2f + (float)(Math.Max(track.Width, Math.Max(track.BendWidth, track.SecondBendWidth)) - track.Width) * .5f;
        terrace = (float)(track.Bank * track.Width) + 1.28f;
        AirModules = Math.Max(102, (int)Math.Round((track.Length + Math.PI * track.Width) / 2.85));
        var structure = new Node3D { Name = "Steelwork" };
        bowl.AddChild(structure);
        BuildFurniture(structure, kit, firstLeague, year);
        GrandstandDetails.Build(structure, (float)track.Straight, (float)(track.Radius + track.Width / 2) + firstRow,
            rows * Tread, terrace + rows * Rise, kit, firstLeague);
        Geo.MergeStaticTree(structure);
        BuildFences();
        Seats = BuildTerraces();
        StadiumScenery.Grow(bowl, track, firstRow + rows * Tread);
    }

    // Frenet coordinates at a constant radius keep the concrete bowl independent of the widening track.
    Vector3 Rim(double d, double extra, float height)
    {
        var p = track.Position(d, .5 * (track.WidthAt(d) + track.Width) + extra, false);
        return new(p.X, height, p.Z);
    }

    Vector3 Wall(double d, double offset)
    {
        double width = track.WidthAt(d);
        var p = track.Position(d, width + offset, false);
        return new(p.X, (float)(width * track.Bank) + .015f, p.Z);
    }

    // Equally spaced bays on the outer oval, including the two enlarged bend radii.
    double At(double fraction, double outer)
    {
        double arc = Math.PI * (track.Radius + track.Width / 2 + outer);
        double total = 2 * (track.Straight + arc);
        double s = (fraction * total + track.Straight / 2 + total) % total;
        double half = s >= total * .5 ? 1 : 0;
        s -= half * total * .5;
        if (s > track.Straight) s = track.Straight + (s - track.Straight) * track.Arc / arc;
        return s - track.Straight / 2 + half * track.Length / 2;
    }

    static void Quad(SurfaceTool mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint)
    {
        mesh.SetColor(tint);
        mesh.AddVertex(a); mesh.AddVertex(c); mesh.AddVertex(b);
        mesh.AddVertex(a); mesh.AddVertex(d); mesh.AddVertex(c);
    }

    static SurfaceTool StartSurface()
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        surface.SetSmoothGroup(uint.MaxValue);
        return surface;
    }

    void Finish(SurfaceTool surface, Material material)
    {
        surface.GenerateNormals();
        surface.Index();
        bowl.AddChild(new MeshInstance3D { Mesh = surface.Commit(), MaterialOverride = material });
    }

    void BuildFences()
    {
        var vinyl = StartSurface();
        var curb = StartSurface();
        var wire = StartSurface();
        var white = new Color("dfded1").SrgbToLinear();
        var dirt = new Color("9b8a73").SrgbToLinear();
        var wallSteel = new Color("40505a").SrgbToLinear();
        (float Depth, float Height)[] profile = [
            (.13f, -.06f), (.065f, .06f), (.03f, .16f), (.015f, .53f),
            (.02f, .97f), (.057f, 1.13f), (.13f, 1.22f), (.235f, 1.25f),
            (.64f, 1.25f), (.74f, 1.17f), (.75f, -.05f)
        ];
        for (int i = 0; i < AirModules; i++)
        {
            var color = ((i / 4) % 4 == 2 ? trim : home).SrgbToLinear();
            Vector3 Pad(float u, int k)
            {
                double d = At((i + u) / AirModules, 0);
                float seam = Mathf.Pow(Math.Abs(2 * u - 1), 6);
                return Wall(d, profile[k].Depth + seam * .075f) + Vector3.Up * (profile[k].Height - seam * .03f);
            }
            float[] knots = [0, .035f, .13f, .5f, .87f, .965f, 1];
            for (int j = 0; j + 1 < knots.Length; j++)
            {
                float u = knots[j], v = knots[j + 1];
                void Add(float x, int k)
                {
                    vinyl.SetColor(color);
                    vinyl.SetUV(new(i + x, profile[k].Height));
                    double dist=At((i+x)/AirModules,0);
                    dist+=Math.Round(((i+x)/AirModules-dist/track.Length))*track.Length;
                    vinyl.SetUV2(new((float)(dist/track.Length),profile[k].Height/1.3f));
                    vinyl.AddVertex(Pad(x, k));
                }
                for (int k = 0; k + 1 < profile.Length; k++)
                {
                    Add(u,k); Add(v,k); Add(v,k+1);
                    Add(u,k); Add(v,k+1); Add(u,k+1);
                }
            }

            double a = At((double)i / AirModules, 0), b = At((i+1d) / AirModules, 0);
            var p = Wall(a,.83f);
            var q = Wall(b,.83f);
            Quad(curb, p, q, q + Vector3.Up*1.28f, p + Vector3.Up*1.28f, wallSteel);
            Quad(curb, p, p+Vector3.Down*2, q+Vector3.Down*2, q, wallSteel);
            var top = Vector3.Up * 3.08f;
            var bottom = Vector3.Up * 1.25f;
            var rail = (q-p).Normalized() * .025f;
            Quad(curb, p-rail, p+rail, p+rail+top, p-rail+top, wallSteel);
            Quad(curb, p+top, q+top, q+top+Vector3.Up*.05f, p+top+Vector3.Up*.05f, wallSteel);
            void WireVertex(Vector3 point, float x, float y)
            {
                wire.SetUV(new(x, y));
                wire.AddVertex(point);
            }
            WireVertex(p+bottom,0,0); WireVertex(q+top,1,1); WireVertex(q+bottom,1,0);
            WireVertex(p+bottom,0,0); WireVertex(p+top,0,1); WireVertex(q+top,1,1);
        }
        for (int i=0; i<512; i++)
        {
            double a = i * track.Length / 512, b = (i+1)*track.Length/512;
            Vector3 Edge(double d, double lane) => ReliefSurface.Position(track,d,lane) + Vector3.Up*.025f;
            var p = Edge(a,-.29); var q = Edge(b,-.29);
            Quad(curb,p,q,Edge(b,.025),Edge(a,.025),i % 12 == 0 ? dirt : white);
            Quad(curb,p,p+Vector3.Down*.2f,q+Vector3.Down*.2f,q,dirt);
        }
        var pad = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/stadium_vinyl.gdshader") };
        Vinyl=pad;Finish(vinyl, pad);
        Finish(curb, new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness=.85f, CullMode=BaseMaterial3D.CullModeEnum.Disabled });
        Finish(wire, new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/stadium_fence.gdshader") });
    }

    int BuildTerraces()
    {
        var shell = StartSurface();
        var concrete = new Color("777776").SrgbToLinear();
        var ochre = new Color("cea340").SrgbToLinear();
        var charcoal = new Color("282e36").SrgbToLinear();
        var club = home.SrgbToLinear();
        var accent = trim.SrgbToLinear();
        var fans = new StadiumCrowd(bowl, home, trim);
        for (int sector=0; sector<Sectors; sector++)
        {
            var palette = sector % 3 == 1 ? accent : club;
            for (int bay=0; bay<Bays; bay++)
            {
                bool steps = bay == 0;
                int index = sector*Bays + bay;
                double start = At((double)index/Segments, firstRow);
                double end = At((index+1d)/Segments, firstRow);
                Vector3 A(float x,float y) => Rim(start,firstRow+x,y);
                Vector3 B(float x,float y) => Rim(end,firstRow+x,y);
                Quad(shell,A(0,-.15f),B(0,-.15f),B(0,terrace),A(0,terrace),charcoal);
                float back = rows*Tread, top = terrace+rows*Rise;
                Quad(shell,A(back,top),B(back,top),B(back,-.15f),A(back,-.15f),charcoal);
                Quad(shell,A(back,top),B(back,top),B(back,top+.95f),A(back,top+.95f),palette);
                Quad(shell,A(back,top+.95f),B(back,top+.95f),B(back,top+1f),A(back,top+1f),accent);
                Quad(shell,A(0,terrace),B(0,terrace),B(0,terrace+.95f),A(0,terrace+.95f),palette);
                Quad(shell,A(0,terrace+.95f),B(0,terrace+.95f),B(0,terrace+1),A(0,terrace+1),charcoal);
                Quad(shell,A(0,terrace-.06f),B(0,terrace-.06f),B(0,terrace),A(0,terrace),accent);
                for (int row=0; row<rows; row++)
                {
                    float depth = row*Tread, h = terrace + row*Rise;
                    if (steps)
                    {
                        for (int step=0; step<2; step++)
                        {
                            float u = depth+step*Tread*.5f, v=u+Tread*.5f, y=h+step*Rise*.5f;
                            Quad(shell,A(u,y),B(u,y),B(v,y),A(v,y),concrete);
                            Quad(shell,A(v,y),B(v,y),B(v,y+Rise*.5f),A(v,y+Rise*.5f),ochre);
                        }
                    }
                    else
                    {
                        float next = depth+Tread;
                        Quad(shell,A(depth,h),B(depth,h),B(next,h),A(next,h),concrete.Lerp(charcoal,.52f));
                        Quad(shell,A(next,h),B(next,h),B(next,h+Rise),A(next,h+Rise),charcoal);
                        var a = A(depth+.48f,h); var b = B(depth+.48f,h);
                        fans.Row(a, b, sector, row);
                    }
                }
            }
        }
        Finish(shell, new StandardMaterial3D { VertexColorUseAsAlbedo=true, Roughness=.92f, CullMode=BaseMaterial3D.CullModeEnum.Disabled });
        return fans.Finish();
    }

    void BuildFurniture(Node3D structure, TeamKit kit, bool firstLeague, int year)
    {
        float perimeter = (float)(track.Length + Math.PI * (track.Width + 2*firstRow));
        var steel = Geo.Paint("667681", .42f, .52f);
        for (int i=0; i<Sectors; i++)
        {
            double d = At((i+.5/Bays)/Sectors, firstRow);
            var low = Rim(d,firstRow+.3f,terrace);
            var high = Rim(d,firstRow+rows*Tread-.25f,terrace+rows*Rise);
            Geo.Tube(structure,low+Vector3.Up,high+Vector3.Up,.033f,steel,6);
            for (int j=0; j<5; j++)
            {
                var basePoint = low.Lerp(high,j*.25f);
                Geo.Tube(structure,basePoint,basePoint+Vector3.Up,.032f,steel,6);
            }
            if (i%2 == 0) StadiumScenery.Flag(bowl,high,kit,i);
            var screen = new Node3D { Position=Rim(At((i+.53)/Sectors,firstRow),firstRow-.19,terrace+.47f) };
            structure.AddChild(screen);
            screen.LookAt(Rim(At((i+.53)/Sectors,firstRow),0,terrace+.47f), Vector3.Up, true);
            SequelSponsors.Board(screen, SequelSponsors.All[(i*3)%5], Math.Min(8,perimeter/Sectors*.45f),.97f);
        }
        for (int i=0; i<6; i++)
        {
            double d = At((i+.5)/6, firstRow);
            var p = Rim(d,firstRow+rows*Tread+4,0);
            GrandstandDetails.Floodlight(structure, p, firstLeague ? 25 : 21);
        }

        for (int i=0; i<10; i++)
        {
            double d = At((i+.5)/10, -track.Width-3);
            float inside = (float)(track.Radius-track.WidthAt(d)*.5);
            if (inside < 11) continue;
            var p = track.Position(d,-4,false);
            var eye = track.Position(d,-.5,false);
            var sign = new Node3D { Position = new(p.X,.32f,p.Z) };
            structure.AddChild(sign);
            sign.LookAt(new(eye.X,.32f,eye.Z),Vector3.Up,true);
            sign.RotateObjectLocal(Vector3.Right,-.24f);
            SequelSponsors.Board(sign,SequelSponsors.All[i%5],4.6f,.87f);
        }
        var mat = Geo.Paint(kit.Primary,.97f);
        var edge = Geo.Paint(kit.Secondary,.97f);
        Geo.Mesh(structure,new BoxMesh{Size=new(34,.018f,9)},mat,new(0,-.071f,0));
        foreach(float z in new[]{-4.45f,4.45f})
            Geo.Mesh(structure,new BoxMesh{Size=new(34,.02f,.14f)},edge,new(0,-.065f,z));
        string name = kit.Mark.ToUpperInvariant();
        Geo.Text(structure,name,new(0,-.015f,-1f),Math.Min(3.2f,43f/Math.Max(1,name.Length)),trim,new(-Mathf.Pi/2,0,0));
        Geo.Text(structure,$"S P E E D W A Y    /    {year}",new(0,-.015f,2.1f),1.25f,Colors.White,new(-Mathf.Pi/2,0,0));
        if (firstLeague)
        {
            for (int i=0; i<10; i++)
            {
                var sign = new Node3D { Position=new((i%5-2)*10,.04f,i<5?-8:8), RotationDegrees=new(-90,i<5?0:180,0) };
                structure.AddChild(sign);
                SequelSponsors.Board(sign,SequelSponsors.All[i%5],8.5f,3.5f);
            }
        }
    }
}
