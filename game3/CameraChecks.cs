using Godot;
using Speedway.Core;
using System.Text.Json;
namespace Speedway.Game;
public partial class Main
{
    async void RunInstrumentChecks()
    {
        try
        {
            careerMatch=false;ResetSession();ShowMatch();StartRace(true);running=false;
            for(int i=0;i<650;i++)session.Race!.Step();UpdateRaceInstruments();
            for(int frame=0;frame<12;frame++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(miniMap!.VisibleRiders!=4||miniMap.DotPositions.Length!=4||miniMap.DotPositions.Any(p=>!new Rect2(Vector2.Zero,miniMap.Size).HasPoint(p)))throw new Exception("Brak czterech pozycji na mapce.");
            string state=JsonSerializer.Serialize(session.Track.Snapshot(),World.Json);double clock=session.Race!.Time;
            onboard!.RiderNumber=1;for(int frame=0;frame<6;frame++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(onboard.ShownNumber!=1)throw new Exception("Zmiana zawodnika w kamerze nie działa.");
            var front=onboard.EyePosition;onboard.Rear=true;
            for(int frame=0;frame<8;frame++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(front.DistanceTo(onboard.EyePosition)<.2||!onboard.EyePosition.IsFinite())throw new Exception("Kamera tył bez zmiany punktu widzenia.");
            miniMap.RiderSelected!(9);for(int frame=0;frame<6;frame++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(onboard.ShownNumber!=9||view!.CameraMode!=2)throw new Exception("Mapka nie przełącza zawodnika lub zmienia kamerę jazdy.");
            if(session.Race.Time!=clock||state!=JsonSerializer.Serialize(session.Track.Snapshot(),World.Json))throw new Exception("Przyrządy zmieniły stan symulacji.");
            // A separate viewport must contain the actual scene, not a blank inherited world.
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            var img=onboard.GetChild<SubViewport>(0).GetTexture().GetImage();var colors=new HashSet<Color>();
            for(int y=0;y<img.GetHeight();y+=24)for(int x=0;x<img.GetWidth();x+=24)colors.Add(img.GetPixel(x,y));
            if(colors.Count<8)throw new Exception("Podgląd kamery jest pusty.");
            string folder=System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"../outputs/telemetria"));
            var before=System.IO.Directory.Exists(folder)?System.IO.Directory.GetFiles(folder).ToHashSet():new HashSet<string>();
            ExportRaceTelemetry();var saved=System.IO.Directory.GetFiles(folder).Single(p=>!before.Contains(p));
            var analysis=JsonSerializer.Deserialize<RaceTelemetryExport>(System.IO.File.ReadAllText(saved),World.Json)!;
            if(analysis.Starters.Length!=4||analysis.Controls.Length==0||analysis.Frames.Length==0||analysis.Version!=RaceSimulation.Version)throw new Exception("Niekompletny zapis analizy biegu.");
            foreach(var dialog in GetChildren().OfType<AcceptDialog>())dialog.QueueFree();
            session.Race.Bikes.First(b=>b.Starter.Number==9).RemovedFromTrack=true;
            for(int frame=0;frame<6;frame++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(miniMap.VisibleRiders!=3||onboard.ShownNumber==9)throw new Exception("Nie usunięto zawodnika z mapki/kamery.");
            ShowFinance();for(int frame=0;frame<4;frame++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(onboard.Source is not null||miniMap.Session is not null)throw new Exception("Panel nie zwalnia poprzedniego świata.");
            GD.Print("INSTRUMENTS_OK four-dots rider-selection front-rear rendered-world manual-camera-independent no-physics-steps export-json withdrawal navigation");GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
    async void RunCameraChecks()
    {
        try
        {
            ShowMatch();StartRace(true);running=false;if(view!.CameraMode!=2)throw new Exception("Brak kamery za motocyklem.");
            StartRace(false);running=false;if(view.CameraMode!=1)throw new Exception("Oglądanie nie przełączyło kamery po ręcznej jeździe.");
            foreach(var distances in new double[][]{[0,1,2,3],[30,34,40,47],[30,80,130,190],[330,345,360,375]})
            {
                for(int i=0;i<4;i++){session.Race!.Bikes[i].Distance=distances[i];session.Race.Bikes[i].Lane=3+i*2;}
                view.WatchCamera();for(int frame=0;frame<8;frame++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!view.AllRidersFramed)throw new Exception("Nie wszyscy zawodnicy w kadrze: "+string.Join(",",distances));
            }
            GD.Print("CAMERA_WIDE_ALL_4_OK manual-to-watch start pack split finish-line");GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
