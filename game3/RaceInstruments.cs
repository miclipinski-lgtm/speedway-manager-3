using Godot;
using Speedway.Core;
using System.Text.Json;
namespace Speedway.Game;
public partial class Main
{
    RaceMiniMap? miniMap;RiderOnboard? onboard;RiderVisor? visor;Label? onboardStatus,weatherStatus;
    OptionButton? onboardRider;RaceSimulation? instrumentRace;
    void AddRaceInstruments(VBoxContainer sidebar)
    {
        var box=new VBoxContainer();box.AddThemeConstantOverride("separation",6);sidebar.AddChild(box);
        box.AddChild(Text("POZYCJE NA TORZE",11,Accent));miniMap=new RaceMiniMap();box.AddChild(miniMap);
        miniMap.RiderSelected=n=>{onboard!.RiderNumber=n;int i=onboardRider!.GetItemIndex(n);if(i>=0)onboardRider.Select(i);};
        var choice=new HBoxContainer();choice.AddThemeConstantOverride("separation",4);box.AddChild(choice);
        onboardRider=new OptionButton{CustomMinimumSize=new(112,28),SizeFlagsHorizontal=SizeFlags.ExpandFill};choice.AddChild(onboardRider);
        onboardRider.AddItem("Zawodnik");onboardRider.ItemSelected+=i=>{onboard!.RiderNumber=onboardRider.GetItemId((int)i);miniMap.SelectedNumber=onboard.RiderNumber;};
        var direction=new OptionButton();direction.AddItem("Przód");direction.AddItem("Tył");choice.AddChild(direction);direction.ItemSelected+=i=>onboard!.Rear=i==1;
        var cameraBox=new Control{CustomMinimumSize=new(220,136)};box.AddChild(cameraBox);
        onboard=new RiderOnboard();onboard.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);cameraBox.AddChild(onboard);
        visor=new RiderVisor{MouseFilter=MouseFilterEnum.Ignore};visor.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);cameraBox.AddChild(visor);
        onboardStatus=Text("Kamera aktywna podczas biegu",11,Muted);onboardStatus.AutowrapMode=TextServer.AutowrapMode.WordSmart;box.AddChild(onboardStatus);
        weatherStatus=Text("Pogoda i tor w panelu meczu",11,Muted);weatherStatus.AutowrapMode=TextServer.AutowrapMode.WordSmart;box.AddChild(weatherStatus);
    }
    void UpdateRaceInstruments()
    {
        if(miniMap is null||onboard is null)return;
        bool active=currentPage==1&&view is not null&&sequelOverlay is null;
        miniMap.Session=active?session:null;miniMap.QueueRedraw();onboard.Source=active?view:null;
        var race=active?session.Race:null;
        onboard.Visible=race is not null;visor!.Visible=race is not null;
        if(instrumentRace!=race)
        {
            instrumentRace=race;onboardRider!.Clear();
            foreach(var b in race?.Bikes??[])onboardRider.AddItem("#"+b.Starter.Number+" "+b.Starter.Rider.Name.Split(' ')[^1],b.Starter.Number);
            var first=race?.Bikes.FirstOrDefault(b=>b.Starter.Rider.Id==controlledId&&!b.RemovedFromTrack&&!b.Excluded&&!b.Fell)??race?.Bikes.FirstOrDefault(b=>!b.RemovedFromTrack&&!b.Excluded&&!b.Fell);
            onboard.RiderNumber=first?.Starter.Number;
            if(onboard.RiderNumber is int n)onboardRider.Select(onboardRider.GetItemIndex(n));else onboardRider.AddItem("Zawodnik");
        }
        var focus=race?.Bikes.FirstOrDefault(b=>b.Starter.Number==(onboard.ShownNumber??onboard.RiderNumber));
        if(focus is not null&&onboardRider!.GetSelectedId()!=focus.Starter.Number)onboardRider.Select(onboardRider.GetItemIndex(focus.Starter.Number));
        miniMap.SelectedNumber=focus?.Starter.Number;
        visor!.Bike=focus;visor.Rain=active?session.Track.Weather?.Current.Rain??0:0;visor.QueueRedraw();
        onboardStatus!.Text=focus is null?"Kliknij zawodnika na mapce podczas biegu":$"#{focus.Starter.Number} · {focus.Speed*3.6:0} km/h · uślizg {Math.Abs(focus.SlipAngle)*180/Math.PI:0}°";
        weatherStatus!.Text=active&&session.Track.Weather is {} weather?$"{weather.Current.Description} · {weather.Current.Temperature:0}°C\nWiatr {weather.Current.Wind:0.0} m/s · opad {weather.Current.Rain:0.0} mm/h\n{session.Track.Material.Name} · parametry gry":"Pogoda i tor w panelu meczu";
    }
    void ExportRaceTelemetry()
    {
        if(session.Race is null)throw new InvalidOperationException("Najpierw rozpocznij bieg.");
        string folder=System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"../outputs/telemetria"));System.IO.Directory.CreateDirectory(folder);
        string path=System.IO.Path.Combine(folder,$"bieg-{DateTime.Now:yyyyMMdd-HHmmss-fff}.json");
        System.IO.File.WriteAllText(path,JsonSerializer.Serialize(session.Race.ExportTelemetry(),new JsonSerializerOptions(World.Json){WriteIndented=true}));
        Notice("Zapisano analizę biegu:\n"+path+"\n\nTo dane symulacji gry, przeznaczone do porównań z nagraniami.");
    }
}
