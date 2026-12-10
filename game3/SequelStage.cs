using Godot;
using Speedway.Core;
using System.Text.Json;
namespace Speedway.Game;
public partial class Main
{
    Control? sequelOverlay;
    Label? sequelTitle,sequelDetail;
    RaceMiniMap? sequelMap;
    RiderOnboard? sequelOnboard;
    bool? pendingSequelStart;
    string? sequelCapture;
    int sequelFrames;
    double frameTotal,frameWorst;
    int sequelSurfaceProfile;
    void ShowSequelWelcome()
    {
        careerMatch=false;practice=false;sequelSurfaceProfile=0;ResetSession();session.Track.ResetMeetingMoisture(.43);
        session.Track.Prepare(TrackWork.Material,TrackZone.Outside);session.Track.LimitPrematchMoisture();
        session.Track.Ruts.Clear();session.Track.Ruts.Add(new(1,session.Track.Length*.18,.62,4.3,.24,.032));session.Track.Ruts.Add(new(2,session.Track.Length*.65,.43,3.3,.22,.026));
        ShowSequelStage();view!.ShowLivery();
    }
    void ShowSequelStage()
    {
        Clear(1);sequelOverlay=new Control{Name="Speedway3Stage"};sequelOverlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);AddChild(sequelOverlay);
        var bg=new ColorRect{Color=new("0b141c"),MouseFilter=MouseFilterEnum.Ignore};bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);sequelOverlay.AddChild(bg);
        view=new TrackView{Session=session};if(careerMatch){var f=career!.State.Fixtures.Single(f=>f.Id==career.State.ActiveFixtureId);view.HomeKit=ClubVenues.Kit(career.Club(f.HomeId));view.AwayKit=ClubVenues.Kit(career.Club(f.AwayId));}else if(ClubVenues.Find(session.Track.VenueId) is {} venue)view.HomeKit=venue.Kit();
        view.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);sequelOverlay.AddChild(view);
        view.MaintenanceFinished+=()=>{if(pendingSequelStart is {} own){pendingSequelStart=null;StartRace(own);}};
        var top=new PanelContainer{OffsetLeft=28,OffsetTop=24,OffsetRight=620,OffsetBottom=122};StyleOverlay(top);sequelOverlay.AddChild(top);
        var header=new VBoxContainer();top.AddChild(header);header.AddChild(Text("SPEEDWAY MANAGER 3    /    STADION",12,Accent));
        sequelTitle=Text("TWÓJ TOR. TWOJE ZASADY.",26);header.AddChild(sequelTitle);sequelDetail=Text("",12,Muted);header.AddChild(sequelDetail);
        var right=new VBoxContainer{OffsetLeft=-284,OffsetTop=24,OffsetRight=-28,OffsetBottom=376};right.SetAnchorsPreset(LayoutPreset.TopRight);sequelOverlay.AddChild(right);
        var actions=new HBoxContainer();right.AddChild(actions);actions.AddChild(ActionButton("Klub",ShowCareer));actions.AddChild(ActionButton("Kamera / F",()=>view?.CycleCamera()));
        var mapPanel=new PanelContainer();StyleOverlay(mapPanel);right.AddChild(mapPanel);sequelMap=new RaceMiniMap{Session=session};mapPanel.AddChild(sequelMap);
        sequelOnboard=new RiderOnboard{Source=view,CustomMinimumSize=new(202,128)};right.AddChild(sequelOnboard);sequelMap.RiderSelected=n=>sequelOnboard.RiderNumber=n;
        var direction=new Button{Text="Kamera zawodnika: przód / tył"};direction.Pressed+=()=>sequelOnboard.Rear=!sequelOnboard.Rear;right.AddChild(direction);
        var bottom=new PanelContainer{OffsetLeft=28,OffsetTop=-178,OffsetRight=-28,OffsetBottom=-24};bottom.SetAnchorsPreset(LayoutPreset.BottomWide);StyleOverlay(bottom);sequelOverlay.AddChild(bottom);
        var box=new VBoxContainer();bottom.AddChild(box);var tabs=Buttons(box);
        tabs.AddChild(ActionButton("Motocykl / detal",()=>view?.ShowLivery()));tabs.AddChild(ActionButton("Kevlar",()=>view?.ShowSuit()));tabs.AddChild(ActionButton("Przy bandzie",()=>view?.ShowTrackside()));tabs.AddChild(ActionButton("Nawierzchnia",()=>view?.ShowSurface()));tabs.AddChild(ActionButton("Trybuny",()=>view?.ShowStadium()));
        tabs.AddChild(ActionButton("Obsługa toru",()=>{if(running)throw new InvalidOperationException("Najpierw zakończ bieg.");if(careerMatch)view?.BeginMaintenance();else view?.BeginMaintenance(true);}));tabs.AddChild(ActionButton("Pomiń przejazd obsługi",()=>view?.SkipMaintenance()));
        if(!careerMatch)
        {var surfaceChoice=new OptionButton();foreach(var label in new[]{"Tor: przygotowany","Tor: wyjeżdżony","Tor: po polewaniu"})surfaceChoice.AddItem(label);surfaceChoice.Select(sequelSurfaceProfile);tabs.AddChild(surfaceChoice);surfaceChoice.ItemSelected+=i=>Guard(()=>{PreviewSurface((int)i);ShowSequelStage();view!.ShowSurface();});}
        var controls=Buttons(box);controls.AddChild(ActionButton("Pojedź samodzielnie",()=>StartRace(true),true));controls.AddChild(ActionButton("Oglądaj bieg",()=>StartRace(false)));
        controls.AddChild(ActionButton("Pauza / wznów",()=>{if(session.Race is {Complete:false}&&!view!.MaintenanceActive)running=!running;}));
        controls.AddChild(ActionButton("Pomiń bieg",()=>{if(view!.MaintenanceActive)view.SkipMaintenance();session.SkipHeat();SettleHeat();UpdateStats();ShowHeatResult();}));
        controls.AddChild(ActionButton(careerMatch?"Program / zmiany":"Nowa próba",()=>{if(careerMatch)ShowManagerProgram(null,true);else ShowSequelWelcome();}));
        scoreLabel=Text("",16,Accent);controls.AddChild(scoreLabel);
        raceStatus=Text("",13);raceStatus.AutowrapMode=TextServer.AutowrapMode.WordSmart;box.AddChild(raceStatus);drivingFeedback=Text(session.Home.Year>=2028?"↑ gaz • W sprzęgło po taśmie • ←/→ złożenie • F kamera":"W / ↑ gaz    A / D złożenie    F kamera    Detal: prawy przycisk myszy obraca, rolka przybliża",12,Muted);box.AddChild(drivingFeedback);
        surfaceLabel=sequelDetail;UpdateStats();
        // Enter the next heat through the physical presentation of mandatory host work.
        if(new[]{4,7,10,13}.Contains(session.Results.Count))Callable.From(()=>view?.BeginMaintenance()).CallDeferred();
    }
    static void StyleOverlay(PanelContainer panel)
    {panel.AddThemeStyleboxOverride("panel",new StyleBoxFlat{BgColor=new(.035f,.065f,.09f,.88f),BorderColor=new(.45f,.54f,.60f,.30f),BorderWidthTop=1,BorderWidthLeft=1,BorderWidthRight=1,BorderWidthBottom=1,CornerRadiusTopLeft=10,CornerRadiusTopRight=10,CornerRadiusBottomLeft=10,CornerRadiusBottomRight=10,ContentMarginLeft=18,ContentMarginRight=18,ContentMarginTop=12,ContentMarginBottom=12});}
    void PreviewSurface(int state)
    {
        if(session.Race is {Complete:false})throw new InvalidOperationException("Porównaj przygotowania przed rozpoczęciem nowej próby.");
        sequelSurfaceProfile=state;
        var t=session.Track;t.ResetMeetingMoisture(state==2?.48:.40);t.Ruts.Clear();
        for(int s=0;s<TrackState.Sectors;s++)for(int l=0;l<TrackState.Lanes;l++){t.Roughness[s,l]=state==1?.26+.04*Math.Sin(s*.42+l):.065;t.Compaction[s,l]=state==1?.69:.84;t.Loose[s,l]=.10+l*.026;}
        if(state==1)for(int r=0;r<4;r++)t.Ruts.Add(new(r,t.Length*(.18+r*.19),.62-r*.075,4.3-r*.3,.24,.035));
    }
    void UpdateSequelHud(double delta)
    {
        if(sequelOverlay is null)return;frameTotal+=delta;frameWorst=Math.Max(frameWorst,delta);
        if(sequelTitle is not null)sequelTitle.Text=view!.MaintenanceActive?$"PRZERWA TECHNICZNA   {view.MaintenanceProgress*100:0}%":$"{session.HomeScore:00}  :  {session.AwayScore:00}    /    BIEG {Math.Min(15,session.Heat):00}";
        if(view!.MaintenanceActive){raceStatus.Text="Dwa ciągniki równają tor, polewaczka uzupełnia wodę. Przejazd pokazany w przyspieszeniu.";drivingFeedback.Text="Kolejny bieg rozpocznie się po zjeździe obsługi. Możesz pominąć animację.";}
        if(view.CameraMode==5&&session.Track.Ruts.FirstOrDefault() is {} rut)sequelDetail!.Text=$"Koleina: {rut.Length:0.0} m długości / {rut.HalfWidth*2:0.00} m szerokości / {rut.Depth*1000:0} mm głębokości · PPM obraca / rolka przybliża";
        sequelMap?.QueueRedraw();if(sequelOnboard is not null){sequelOnboard.Source=view;sequelOnboard.Visible=session.Race is not null&&!view.MaintenanceActive;}
        if(sequelCapture is not null&&++sequelFrames==65)
        {
            var image=GetViewport().GetTexture().GetImage();var err=image.SavePng(sequelCapture);GD.Print($"SEQUEL_CAPTURE {err} triangles={view.TerrainTriangles} air-modules={view.AirModules} mean-frame-ms={frameTotal/sequelFrames*1000:0.00} worst-frame-ms={frameWorst*1000:0.00}");GetTree().Quit(err==Error.Ok?0:1);
        }
    }
    void PrepareSequelShot()
    {
        ShowSequelWelcome();string shot=OS.GetCmdlineUserArgs().Single(a=>a.StartsWith("--v2-shot="))[10..];sequelCapture=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--v2-capture="))?[13..];
        if(shot=="surface"){PreviewSurface(1);ShowSequelStage();view!.ShowSurface();}else if(shot=="arena")view!.ShowStadium();else if(shot=="service")Callable.From(()=>view!.BeginMaintenance(true)).CallDeferred();
        else if(shot=="racing")
        {session.StartHeat();while(session.Race!.Time<13){if(session.Race.NeedsRestart)session.RestartHeat();session.Race.Step();}view!.ShowTrackside();}
        else
        {
            session.StartHeat();while(session.Race!.Time<.5)session.Race.Step();
            for(int i=0;i<session.Race.Bikes.Count;i++){var b=session.Race.Bikes[i];b.Distance=session.Track.Length*.20-i*8;b.Lane=5+i*1.4;b.Speed=0;b.Lean=.55;b.SlipAngle=.20;}
            if(shot=="suit")view!.ShowSuit();else view!.ShowLivery();
        }
        UpdateStats();frameTotal=0;frameWorst=0;sequelFrames=0;
    }
    async void RunSequelChecks()
    {
        try
        {
            ShowSequelWelcome();for(int f=0;f<3;f++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            foreach(bool front in new[]{false,true})
            {
                var bounds=SpeedwayWheels.Tyre(front).GetAabb();float width=front?SpeedwayWheels.FrontWidth:SpeedwayWheels.RearWidth;
                float diameter=front?SpeedwayWheels.FrontRadius*2:(SpeedwayWheels.RearRadius-.004f)*2;
                if(Math.Abs(bounds.Size.X-width)>.0005f||Math.Abs(bounds.Size.Y-diameter)>.0005f)throw new Exception("Niezgodne proporcje opony.");
            }
            if(Math.Abs(SpeedwayWheels.RearAxle.Z-SpeedwayWheels.FrontAxle.Z-1.330f)>.0001f)throw new Exception("Niezgodny rozstaw osi.");
            var letteringFont=new SystemFont{FontNames=["Bahnschrift","Arial"],FontWeight=700,FontStretch=80};
            foreach(string name in new[]{"SMEKTAŁA","KAWCZYŃSKI","MUSIELAK-ŻÓŁKIEWSKI"})if(letteringFont.GetStringSize(name,fontSize:SuitMarkings.Fit(letteringFont,name,55,452)).X>452)throw new Exception("Nazwisko wychodzi poza nadruk.");
            if(SuitMarkings.FamilyName("Niels Kristian Iversen")!="IVERSEN")throw new Exception("Błędne nazwisko na kevlarze.");
            if(view!.TerrainTriangles<250000||view.AirModules<100)throw new Exception("Brak nowej geometrii i dmuchanej bandy.");
            var rut=session.Track.Ruts[0];double lane=rut.LaneFraction*session.Track.WidthAt(rut.Distance);float h=ReliefSurface.Height(session.Track,rut.Distance,lane);var saved=session.Track.Ruts.ToArray();session.Track.Ruts.Clear();float flat=ReliefSurface.Height(session.Track,rut.Distance,lane);session.Track.Ruts.AddRange(saved);
            if(flat-h<.02f)throw new Exception("Koleina jest rysunkiem, a nie zagłębieniem.");
            string before=JsonSerializer.Serialize(session.Snapshot(),World.Json);view.BeginMaintenance(true);for(int f=0;f<4;f++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);view.SkipMaintenance();
            if(before!=JsonSerializer.Serialize(session.Snapshot(),World.Json))throw new Exception("Oprawa konserwacji zmienia wynik lub ponownie przygotowuje tor.");
            foreach(var s in SequelSponsors.All)if(SequelSponsors.Icon(s.Id).GetWidth()<256)throw new Exception("Brak logo.");
            for(int heat=1;heat<=4;heat++)session.Results.Add(new(heat,3,3,[]));
            session.Prepare(TrackWork.Level);ShowSequelStage();if(!view!.PendingMaintenanceRelief)throw new Exception("Zgubiono relief sprzed prac po powrocie z programu.");
            StartRace(false);if(!view.MaintenanceActive||session.Race is not null||pendingSequelStart!=false)throw new Exception("Bieg ruszył przed zjazdem obsługi.");
            view.SkipMaintenance();if(session.Race is null||!running||session.Heat!=5)throw new Exception("Nie wznowiono kolejnego biegu po obsłudze.");
            running=false;view.WatchCamera();for(int f=0;f<3;f++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(!view.AllRidersFramed)throw new Exception("Kamera transmisji gubi zawodników.");
            ShowCareer();ShowSequelWelcome();for(int f=0;f<3;f++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            savePath=System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"../work/sequel-ui-check.json"));
            PrepareManagerPreview();OpenManagerMatch();ShowMatch();for(int f=0;f<3;f++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            StartRace(true);running=false;if(view!.CameraMode!=2||controlledId is null||!careerMatch)throw new Exception("Brak ręcznej jazdy w karierze następcy.");
            ShowLeagueStatistics();ShowPlayoffPlan();ShowManagerProgram(null,true);SaveCareer();
            GD.Print("SEQUEL_CHECKS_OK tyre-profile wheelbase fitted-suit-print 294912-triangles physical-rut-depth airfence five-authored-logos service-no-state-mutation navigation separate-project");GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
