using Godot;
using Speedway.Core;
namespace Speedway.Game;

internal sealed class ArenaV2
{
    public int AirModules {get;private set;}
    public int Seats {get;private set;}
    public ArenaV2(Node3D world,TrackState track,TeamKit kit,bool firstLeague=false,int year=2027)
    {
        var arena=new Node3D{Name="Arena / dmuchane moduły / trybuny"};world.AddChild(arena);
        StandardMaterial3D primary=Geo.Paint(kit.Primary,.63f),accent=Geo.Paint(kit.Secondary,.6f),concrete=Geo.Paint("656d72",.95f),steel=Geo.Paint("74828b",.34f,.75f),black=Geo.Paint("1b2229");
        Vector3 P(double d,double lane)=>ReliefSurface.Position(track,d,lane);
        Vector3 Forward(double d,double lane)=>(P(d+.05,lane)-P(d,lane)).Normalized();
        var homeColor=new Color(kit.Primary);
        var stripeColor=new Color(kit.Secondary);
        int rows=firstLeague?10:6;
        if(firstLeague)
        {
            for(int i=0;i<10;i++){
                var mat=new Node3D {Position=new Vector3((i%5-2)*10,.14f,i<5?-9:9),RotationDegrees=new(-90,i<5?0:180,0)};
                arena.AddChild(mat);
                SequelSponsors.Board(mat,SequelSponsors.All[i%5],8.5f,3.5f);
            }
        }
        int modules=(int)(track.Length/2.85);var chamber=Geo.Rounded(new(2.79f,1.28f,.80f),.22f,8);
        for(int i=0;i<modules;i++)
        {
            double d=(i+.5)*track.Length/modules;float lane=(float)track.WidthAt(d)+.39f;var p=P(d,lane);
            var module=new Node3D{Position=p+Vector3.Up*.64f};arena.AddChild(module);module.LookAt(module.Position+Forward(d,lane));
            Geo.Mesh(module,chamber,i%4==0?accent:primary,rotation:new(0,Mathf.Pi/2,0));
            // Visible weld seams, straps and valve caps identify padded vinyl rather than a concrete wall.
            foreach(float x in new[]{-1.30f,1.30f})Geo.Tube(module,new(-.412f,-.45f,x),new(-.412f,.45f,x),.009f,Geo.Paint("d1d8da",.65f));
            Geo.Sphere(module,new(.022f,.040f,.040f),new(.414f,-.35f,1.0f),black);
            Geo.Merge(module);AirModules++;
        }
        // Continuous retaining wall and an infield drainage curb.
        var st=new SurfaceTool();st.Begin(Mesh.PrimitiveType.Triangles);
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color){foreach(var q in new[]{a,c,b,a,d,c}){st.SetColor(color);st.AddVertex(q);}}
        for(int s=0;s<384;s++)
        {
            double d=s*track.Length/384,d2=(s+1)*track.Length/384;
            var a=P(d,track.WidthAt(d)+.85);var b=P(d2,track.WidthAt(d2)+.85);Quad(a,b,b+Vector3.Up*1.15f,a+Vector3.Up*1.15f,s%32<24?homeColor:stripeColor);
            Quad(P(d,-.24),P(d2,-.24),P(d2,0),P(d,0),s%10==0?new("817765"):new("d9d6c7"));
            for(int row=0;row<rows;row++)
            {
                double inner=track.WidthAt(d)+3+row*2.1,outer=inner+2.1,inner2=track.WidthAt(d2)+3+row*2.1,outer2=inner2+2.1;float h=.4f+row*.76f;
                var aa=P(d,inner);aa.Y=h;var bb=P(d2,inner2);bb.Y=h;var cc=P(d2,outer2);cc.Y=h;var dd=P(d,outer);dd.Y=h;
                Color sector=s%48<32?homeColor:stripeColor;
                Quad(aa,bb,cc,dd,sector.Lerp(new Color("62676b"),.46f));
                Quad(aa,aa-Vector3.Up*.75f,bb-Vector3.Up*.75f,bb,sector);
            }
        }
        st.GenerateNormals();arena.AddChild(new MeshInstance3D{Mesh=st.Commit(),MaterialOverride=new StandardMaterial3D{VertexColorUseAsAlbedo=true,Roughness=.96f,CullMode=BaseMaterial3D.CullModeEnum.Disabled}});
        var seats=new List<Transform3D>();var people=new List<Transform3D>();var seatColors=new List<Color>();var peopleColors=new List<Color>();
        for(int row=0;row<rows;row++)for(int s=0;s<310;s++)
        {
            if(s%31<3)continue;double d=s*track.Length/310,lane=track.WidthAt(d)+3.9+row*2.1;var p=P(d,lane);p.Y=.75f+row*.76f;
            var transform=new Transform3D(Basis.LookingAt(-Forward(d,lane).Cross(Vector3.Up)),p);seats.Add(transform);seatColors.Add(new(s%39>=26?kit.Secondary:kit.Primary));
            if((s*17+row*29)%5!=0){var t=transform;t.Origin+=Vector3.Up*.35f;people.Add(t);peopleColors.Add(new Color(((s+row)%5) switch {0=>"394958",1=>kit.Secondary,_=>kit.Primary}));}
        }
        var seatMat=new StandardMaterial3D{VertexColorUseAsAlbedo=true,Roughness=.75f};
        var seatMesh=Geo.Rounded(new(.53f,.20f,.54f),.065f);Instance(arena,seatMesh,seatMat,seats,seatColors);Seats=seats.Count;
        Instance(arena,new CapsuleMesh{Radius=.19f,Height=.66f,RadialSegments=8,Rings=2},seatMat,people,peopleColors);
        var heads=people.Select(p=>new Transform3D(p.Basis,p.Origin+Vector3.Up*.45f)).ToList();Instance(arena,new SphereMesh{Radius=.115f,Height=.23f,RadialSegments=8,Rings=4},Geo.Paint("bc9c80"),heads,null);
        // Authored sponsor system and club wayfinding.
        for(int i=0;i<30;i++)
        {
            double d=(i+.35)*track.Length/30,lane=track.WidthAt(d)+1.1;var p=P(d,lane)+Vector3.Up*1.9f;
            var board=new Node3D{Position=p};arena.AddChild(board);var inner=P(d,lane-4);inner.Y=p.Y;board.LookAt(inner,Vector3.Up,true);SequelSponsors.Board(board,SequelSponsors.All[i%5]);
        }
        var club=new Node3D{Position=P(track.Straight*.1,track.Width+4)+Vector3.Up*7};arena.AddChild(club);club.LookAt(new(0,7,0),Vector3.Up,true);
        Geo.Box(club,new(25,1.6f,.2f),Vector3.Zero,primary);Geo.Text(club,kit.Mark.ToUpperInvariant(),new(0,0,.12f),.7f,new(kit.Secondary));
        Geo.Text(arena,kit.Mark.ToUpperInvariant(),new(0,.03f,-2),2.2f,new(kit.Secondary),new(-Mathf.Pi/2,0,0));
        Geo.Text(arena,$"SPEEDWAY  /  {year}",new(0,.03f,2.5f),.8f,new(kit.Primary),new(-Mathf.Pi/2,0,0));
        // Covered home straight with exposed roof structure.
        float z=-(float)(track.Radius+track.Width/2+10);float len=(float)track.Straight+8;
        Geo.Box(arena,new(len,.22f,12),new(0,8,z),primary,.05f);
        for(float x=-len/2;x<=len/2;x+=8)
        {
            Geo.Tube(arena,new(x,0,z-5),new(x,8,z-5),.13f,steel);Geo.Tube(arena,new(x,7.9f,z-5),new(x,7.9f,z+5),.09f,steel);
            Geo.Tube(arena,new(x,6,z-5),new(x,7.9f,z+3),.06f,steel);
        }
        for(int i=0;i<6;i++)
        {
            double d=(i+.15)*track.Length/6;var p=P(d,track.WidthAt(d)+(firstLeague?28:19));p.Y=0;var tower=new Node3D{Position=p};arena.AddChild(tower);tower.LookAt(new(0,0,0),Vector3.Up,true);
            foreach(float x in new[]{-.38f,.38f})Geo.Tube(tower,new(x,0,0),new(x,23,0),.09f,steel);
            for(int y=0;y<23;y+=2){Geo.Tube(tower,new(-.38f,y,0),new(.38f,y+2,0),.035f,steel);Geo.Tube(tower,new(.38f,y,0),new(-.38f,y+2,0),.035f,steel);}
            var lamp=Geo.Paint("dcecf6",.3f);lamp.EmissionEnabled=true;lamp.Emission=new("b9cdd9");lamp.EmissionEnergyMultiplier=2;
            for(int l=0;l<6;l++)Geo.Box(tower,new(.6f,.45f,.22f),new((l%3-1)*.75f,23+(l/3)*.65f,0),lamp);
            Geo.Merge(tower);
        }
        GrandstandDetails.Build(arena,len,z,steel,primary,accent);
        Geo.MergeStaticTree(arena);
    }
    static void Instance(Node3D parent,Mesh mesh,Material mat,List<Transform3D> poses,List<Color>? colors)
    {
        var multi=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=colors is not null,Mesh=mesh,InstanceCount=poses.Count};
        for(int i=0;i<poses.Count;i++){multi.SetInstanceTransform(i,poses[i]);if(colors is not null)multi.SetInstanceColor(i,colors[i]);}
        parent.AddChild(new MultiMeshInstance3D{Multimesh=multi,MaterialOverride=mat});
    }
}
