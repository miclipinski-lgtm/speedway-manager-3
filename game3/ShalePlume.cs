using Godot;
using Speedway.Core;
namespace Speedway.Game;

internal sealed class ShalePlume
{
    const int Cap=640;
    struct Fragment { public Vector3 P,V; public float Size,Wet,Shade,Age,Turn; }
    readonly Fragment[] chips=new Fragment[Cap];
    readonly MultiMesh mesh;
    readonly MultiMeshInstance3D node;
    readonly Random random;
    int count;
    float debt;
    Vector3 previous;
    bool active;
    float R()=>(float)random.NextDouble();
    public ShalePlume(Node3D world,int seed)
    {
        random=new Random(seed*401+19);
        var rock=new SphereMesh{Radius=1,Height=1.42f,RadialSegments=5,Rings=1};
        var material=new StandardMaterial3D{VertexColorUseAsAlbedo=true,Roughness=.73f,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
        mesh=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,Mesh=rock,InstanceCount=Cap,VisibleInstanceCount=0};
        node=new MultiMeshInstance3D{Multimesh=mesh,MaterialOverride=material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        world.AddChild(node);
    }
    public void Release()=>node.QueueFree();
    public void Step(TrackState t,Bike? b,Vector3 start,Vector3 back,float dt,float wet,TrackImprints marks)
    {
        dt=Math.Min(.066f,dt);
        if(b is {Speed:>4,Fell:false,Retired:false,Excluded:false,RemovedFromTrack:false,FinishTime:null}){
            float mass=Math.Clamp((float)b.RoostEmission,0,1.3f);
            float slip=Math.Clamp((float)(b.Slip+Math.Abs(b.SlipAngle)),0,1);
            if(!active||previous.DistanceSquaredTo(start)>16)previous=start;
            if(active && previous.DistanceSquaredTo(start)<.000001f)return;
            debt+=dt*(125+mass*950+325*slip+180*wet);
            var side=new Vector3(-back.Z,0,back.X);
            while(debt>=1){
                debt--;
                if(count>=Cap)continue;
                float age=dt*R(),chunk=R(),spread=R()-R();
                var v=back*((3+R()*9+7*slip)*(1-.24f*wet))+side*(spread*(2+3*slip))+Vector3.Up*(1.1f+R()*4.25f+slip*1.35f-wet*.65f);
                chips[count++]=new(){Turn=R()*6,P=start.Lerp(previous,age/Math.Max(.0001f,dt))+side*(R()-.5f)*.1f,V=v,
                    Size=.003f+chunk*chunk*chunk*(.009f+.012f*wet+.005f*mass),Wet=wet,Shade=(.115f+.185f*R())*(1-.36f*wet),Age=-dt+age};
            }
            previous=start;active=true;
        }else active=false;
        for(int i=0;i<count;i++){
            ref var c=ref chips[i];
            float step=dt+Math.Min(0,c.Age);c.Age+=dt;
            c.V*=1/(1+step*(.26f+.006f/c.Size)*(1-.54f*c.Wet));
            c.V.Y-=9.81f*step;c.P+=c.V*step;
            // Invert the oval centre line. The front face of the pads follows
            // the variable outside radius, even where the bends widen.
            double x=-c.P.X,z=c.P.Z,h=t.Straight*.5,dx=x-Math.Clamp(x,-h,h);
            double distance=dx>0?h+(Math.Atan2(z,dx)+Math.PI*.5)*t.Radius:
                dx<0?3*h+t.Arc+Math.Atan2(-dx,z)*t.Radius:z<0?x:t.Length*.5-x;
            double width=t.WidthAt(distance),lane=Math.Sqrt(dx*dx+z*z)-t.Radius+width*.5;
            double above=c.P.Y-t.Bank*lane;
            bool stop=lane<0||above<0||c.Age>1.45f;
            if(lane>=width){
                float height=c.P.Y-(float)(t.Bank*width);
                if(height>0&&height<1.25f)marks.Hit(distance/t.Length,height,(.1f+c.Wet*1.65f)*c.Size*59);
                stop=true;
            }
            if(stop){chips[i--]=chips[--count];continue;}
            float size=c.Size*(1-.57f*Mathf.SmoothStep(.35f,1.31f,c.Age));
            var basis=Basis.FromEuler(new(c.Turn+c.Age*12,c.Turn*.71f,c.Turn*2.7f+c.Age*9)).Scaled(new(size,size*.73f,size*1.3f));
            mesh.SetInstanceTransform(i,new(basis,c.P));
            mesh.SetInstanceColor(i,new(c.Shade,c.Shade*.65f,c.Shade*.39f));
        }
        mesh.VisibleInstanceCount=count;
    }
}
