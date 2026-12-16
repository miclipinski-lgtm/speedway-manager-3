using Godot;
using Speedway.Core;

namespace Speedway.Game;

// A single sleeve/leg runs through each joint. The shader deforms its rings
// along the three tracked points, including the folds inside a flexed joint.
internal sealed class RacingKit
{
    readonly ShaderMaterial jersey;
    float lastMud=-1;
    public void Soil(float amount)
    {
        if(Math.Abs(amount-lastMud)<.004f)return;
        jersey.SetShaderParameter("mud_load",amount);
        foreach(var limb in limbs)limb.SetShaderParameter("mud_load",amount);
        lastMud=amount;
    }
    readonly ShaderMaterial[] limbs = new ShaderMaterial[4];
    readonly Node3D[] boots = [new(), new()];
    readonly Node3D torso, head;
    readonly Node3D[] hands = [new(), new()];
    float tuck, drive, turn;
    readonly float style;
    static ArrayMesh? sleeve, trousers;

    public RacingKit(Node3D parent, Node3D chest, Node3D helmet, Starter starter, TeamKit kit)
    {
        torso = chest;
        style = Mathf.Sin(2.4f * starter.Number + .52f);
        head = helmet;
        var print = jersey = SuitMarkings.CreateMaterial(parent, starter, kit);
        var ink = Geo.Paint("141a23", .6f);
        var piping = Geo.Paint(kit.Secondary, .4f);
        Geo.Loft(chest, [
            (-.238f,0.0481f,0.0501f,.015f),(-.222f,0.1155f,0.0839f,.019f),
            (-.195f,0.1374f,0.1032f,.02f),(-.157f,0.1435f,0.1078f,.02f),
            (-.10f,0.1300f,0.0986f,.01f),(-.07f,0.1209f,0.0986f,.01f),
            (-.055f,0.1234f,0.1009f,.01f),(-.04f,0.1192f,0.0939f,.012f),
            (-.018f,0.1217f,0.0970f,.015f),(.03f,0.1250f,0.1001f,.01f),
            (.08f,0.1374f,0.1063f,.005f),(.14f,0.1699f,0.1249f,-.004f),
            (.185f,0.1815f,0.1241f,-.009f),(.223f,0.1851f,0.1150f,-.006f),
            (.25f,0.1815f,0.1041f,-.002f),(.275f,0.1645f,0.0900f,.005f),
            (.29f,0.1350f,0.0741f,.006f),(.308f,0.0930f,0.0658f,0),
            (.319f,0.0733f,0.0633f,0)],print,56);
        Geo.Loft(chest,[(.291f,.11f,.103f,0),(.316f,.102f,.093f,0),
            (.326f,.098f,.089f,0),(.35f,.078f,.074f,0),(.409f,.072f,.071f,0)],ink);
        Geo.Loft(chest,[(.315f,.103f,.095f,0),(.32f,.102f,.094f,0)],piping);
        Geo.Merge(chest);
        for(int i=0;i<4;i++)
        {
            bool leg=i>=2;
            var cloth=new ShaderMaterial{Shader=GD.Load<Shader>("res://Shaders/race_fabric.gdshader")};
            cloth.SetShaderParameter("base_tone",new Color(kit.Primary));
            cloth.SetShaderParameter("flash",new Color(kit.Secondary));
            cloth.SetShaderParameter("leg",leg);
            cloth.SetShaderParameter("side",i%2==0?-1f:1f);
            limbs[i]=cloth;
            var skin=Geo.Mesh(parent,leg ? trousers??=TubeSkin(true) : sleeve??=TubeSkin(false),cloth);
            skin.CustomAabb=new Aabb(new(-1,-.2f,-1),new(2,2,2));
        }
        for(int i=0;i<2;i++)
        {
            parent.AddChild(boots[i]);parent.AddChild(hands[i]);
            Boot(boots[i],i==0,kit);
            boots[i].Scale=new(.92f,.97f,.945f);
            hands[i].Scale=Vector3.One*.937f;
            Glove(hands[i],i==0?-1:1,kit);
        }
    }

    static ArrayMesh TubeSkin(bool leg)
    {
        float[] radii=leg
            ? [0,.070f,.091f,.098f,.099f,.096f,.093f,.088f,.081f,.077f,.077f,.073f,.069f,.068f,.070f,.069f,.063f,.059f,.053f,.045f,0]
            : [0,.057f,.079f,.081f,.077f,.073f,.068f,.063f,.063f,.061f,.060f,.061f,.059f,.060f,.057f,.052f,.047f,.042f,.038f,.035f,0];
        var st=new SurfaceTool();st.Begin(Mesh.PrimitiveType.Triangles);
        const int slices=24, rings=48;
        for(int j=0;j<=rings;j++)
        {
            float t=(float)j/rings;
            int k=Math.Min(19,(int)(t*20));
            float radius=Mathf.Lerp(radii[k],radii[k+1],t*20-k);
            for(int i=0;i<=slices;i++)
            {
                float u=(float)i/slices;
                var radial=new Vector3(Mathf.Cos(u*Mathf.Tau),0,Mathf.Sin(u*Mathf.Tau));
                st.SetUV(new(u,t));st.SetNormal(radial);st.AddVertex(radial*(radius*(leg?.851f:.828f))+Vector3.Up*t);
                if(i==slices||j==rings)continue;
                int a=j*(slices+1)+i,b=a+slices+1;
                st.AddIndex(a);st.AddIndex(a+1);st.AddIndex(b);
                st.AddIndex(b);st.AddIndex(a+1);st.AddIndex(b+1);
            }
        }
        return st.Commit();
    }

    static void Boot(Node3D boot,bool steel,TeamKit kit)
    {
        var leather=Geo.Paint("191d24",.54f);
        var welt=Geo.Paint("090d11",.87f);
        var trim=Geo.Paint("e6e3d8",.48f);
        var strap=Geo.Paint(kit.Secondary,.56f);
        Geo.Loft(boot,[(-.061f,.053f,.133f,-.060f),(-.046f,.059f,.146f,-.065f),
            (-.02f,.06f,.145f,-.064f),(.003f,.058f,.138f,-.058f),
            (.02f,.057f,.105f,-.03f),(.053f,.056f,.075f,.003f),
            (.105f,.061f,.073f,.006f),(.144f,.067f,.077f,.007f),
            (.185f,.072f,.08f,.006f),(.192f,.069f,.078f,.006f)],leather);
        Geo.Loft(boot,[(-.077f,.048f,.126f,-.058f),(-.071f,.058f,.145f,-.064f),
            (-.06f,.061f,.149f,-.064f),(-.048f,.059f,.148f,-.065f)],steel?Geo.Paint("939896",.32f,.8f):welt);
        foreach(float h in new[]{.042f,.09f,.138f,.18f})
        {
            float radius=.058f+h*.08f;
            Geo.Loft(boot,[(h-.011f,radius,.083f,0),(h+.007f,radius,.083f,0)],h>.17f?strap:welt);
            Geo.Box(boot,new(.041f,.016f,.012f),new(.025f,h,.077f),trim,.004f);
        }
        Geo.Merge(boot);
    }

    static void Glove(Node3D hand,int sign,TeamKit kit)
    {
        var leather=Geo.Paint("15191f",.74f);
        var print=Geo.Paint(kit.Secondary,.42f);
        var kevlar=Geo.Paint(kit.Primary,.55f);
        var white=Geo.Paint("e1e4dc",.44f);
        Geo.Sphere(hand,new(.056f,.032f,.058f),new(0,.026f,.018f),leather);
        Geo.Sphere(hand,new(.054f,.022f,.046f),new(0,.044f,.017f),kevlar);
        Geo.Sphere(hand,new(.024f,.021f,.046f),new(-sign*.043f,.009f,.034f),leather);
        Geo.Sphere(hand,new(.018f,.016f,.034f),new(-sign*.054f,.016f,.031f),kevlar);
        Geo.Tube(hand,new(-sign*.047f,.006f,.038f),new(-sign*.048f,-.024f,.007f),.015f,leather);
        for(int i=0;i<4;i++)
        {
            float x=sign*(i-1.5f)*.023f;
            float z=-.029f+Math.Abs(i-1)*.003f;
            Geo.Tube(hand,new(x,.031f,-.009f),new(x,.015f,z),.0125f,print,10);
            Geo.Tube(hand,new(x,.015f,z),new(x,-.017f,z),.0118f,leather,10);
            Geo.Sphere(hand,new(.011f,.012f,.021f),new(x,.051f,-.009f),leather);
            Geo.Sphere(hand,new(.0085f,.009f,.015f),new(x,.058f,-.011f),i==0?white:print);
            Geo.Tube(hand,new(x,.04f,-.027f),new(x,.025f,z-.013f),.0105f,leather,12);
            Geo.Sphere(hand,new(.010f,.006f,.009f),new(x,.035f,z-.009f),kevlar);
        }
        for(int i=0;i<3;i++)
            Geo.Box(hand,new(.012f,.004f,.029f),new(sign*(i-1)*.017f,.065f,.021f),i==0?white:print,.002f).Rotation=new(0,sign*.47f,0);
        Geo.Merge(hand);
    }

    void Bend(int index,Vector3 start,Vector3 joint,Vector3 end)
    {
        var skin=limbs[index];
        skin.SetShaderParameter("start",start);
        skin.SetShaderParameter("joint",joint);
        skin.SetShaderParameter("end_point",end);
    }

    public void Fall(float amount,float roll)
    {
        torso.Transform=torso.Transform.InterpolateWith(new Transform3D(Basis.Identity,new Vector3(0,.153f,0)),amount);
        head.Rotation=head.Rotation.Lerp(new Vector3(.21f,.31f,-.15f),amount);
        for(int i=0;i<2;i++){
            int side=i*2-1;
            var arm=new Vector3(side*.31f,.52f,.035f);
            var leg=new Vector3(side*(.21f+.12f*roll),-.77f,.04f);
            for(int j=0;j<2;j++){
                int k=i+2*j;
                var skin=limbs[k];
                Vector3 Blend(string key,Vector3 dest)=>skin.GetShaderParameter(key).AsVector3().Lerp(dest,amount);
                Bend(k,Blend("start",j==0?new(.145f*side,.36f,0):new(.075f*side,0,0)),
                    Blend("joint",j==0?new(.395f*side,.25f,.04f):new(side*.19f,-.38f,-.09f)),Blend("end_point",j==0?arm:leg));
            }
            hands[i].Position=hands[i].Position.Lerp(arm,amount);
            boots[i].Position=boots[i].Position.Lerp(leg,amount);
        }
    }

    public void Pose(Bike? bike,float lean,float dt,float steering,bool helmetView)
    {
        float response=1-Mathf.Exp(-dt*8f);
        float speed=(float)(bike?.Speed??0);
        float corner=Mathf.SmoothStep(.04f,.64f,Math.Abs(lean));
        drive=Mathf.Lerp(drive,(float)(bike?.Throttle??0),response);
        turn=Mathf.Lerp(turn,corner,response);
        tuck=Mathf.Lerp(tuck,Mathf.Clamp(speed/26f+drive*.26f,0,1)*(1-turn*.82f),response);
        float skid=Mathf.Clamp((float)Math.Abs(bike?.SlipAngle??0),0,.7f);
        float pitch=.61f+tuck*.285f-turn*.144f+drive*.055f+style*.05f-.085f*skid;
        var hips=new Vector3(-turn*(.073f+style*.023f)-.025f*skid,.915f+.018f*turn,.197f-.052f*drive+.05f*tuck+.019f*style);
        torso.Rotation=new(-pitch,.13f*turn,-lean*.48f);
        torso.Position=hips+torso.Basis*new Vector3(0,.153f,0);
        head.Scale=Vector3.One*.938f;
        head.Position=new(0,.413f,-.071f);
        head.Rotation=new(pitch-.085f-.035f*drive,.21f*turn,-lean*.44f);
        for(int i=0;i<2;i++)
        {
            int side=i==0?-1:1;
            var shoulder=torso.Transform*new Vector3(.147f*side,.205f,0);
            var grip=new Vector3(.333f*side,1.008f,-.492f);
            var hand=grip.Rotated(Vector3.Up,steering);
            var elbow=(shoulder+hand)*.5f+new Vector3(side*(.094f+.032f*tuck+style*.018f),.046f+.073f*tuck+side*.046f*turn+.037f*style,.101f);
            // In the helmet view keep upper sleeves behind the near plane.
            if(helmetView)
            {
                shoulder=new Vector3(side*.48f,1.22f,.13f);
                elbow=new Vector3(side*.50f,1.10f,-.21f);
            }
            Bend(i,shoulder,elbow,hand+new Vector3(0,.025f,.034f));
            hands[i].Position=hand;
            hands[i].Rotation=new(i==1?drive*.36f:0,steering-.34f*side,-.13f*side);
            var hip=hips+new Vector3(.075f*side,0,0);
            var ankle=i==0?new Vector3(-.198f,.315f,.206f).Lerp(new(-.522f-.05f*skid,.11f,-.386f+.068f*style),turn):new(.19f,.426f,.296f);
            if(i==0)
            {
                float lift=(.083f-ankle.X*Mathf.Sin(lean))/Math.Max(.24f,Mathf.Cos(lean));
                ankle.Y=Mathf.Lerp(ankle.Y,Mathf.Clamp(lift,.08f,.85f),Mathf.SmoothStep(.01f,.55f,turn));
            }
            const float length=.425f;
            var axis=(ankle-hip).Normalized();
            float reach=Math.Min(hip.DistanceTo(ankle),2*length-.01f);
            ankle=hip+axis*reach;
            var pole=new Vector3(side*(.23f+.14f*turn),0,-1);
            var knee=hip+axis*(reach*.5f)+(pole-axis*pole.Dot(axis)).Normalized()*Mathf.Sqrt(length*length-reach*reach*.25f);
            Bend(i+2,hip,knee,ankle);
            boots[i].Position=ankle;
            boots[i].Rotation=new(i==0?-.04f:.04f,i==0?.14f+turn*.28f:-.04f,i==0?-lean:0);
        }
    }
}

