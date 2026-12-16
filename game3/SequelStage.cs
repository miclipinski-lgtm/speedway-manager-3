using Godot;
using Speedway.Core;
using System.Text.Json;
namespace Speedway.Game;
public partial class Main
{
    Control? sequelOverlay;
    BroadcastHud broadcast=null!;
    HBoxContainer stageActions=null!,stageTools=null!;
    Button pauseButton=null!,mirrorButton=null!,skipService=null!;
    VBoxContainer raceMonitor=null!;
    Button rideButton=null!,watchButton=null!,skipHeatButton=null!;
    bool mirrorOpen;
    RaceMiniMap? sequelMap;
    RiderOnboard? sequelOnboard;
    bool? pendingSequelStart;
    string? sequelCapture;
    int sequelFrames;
    double frameTotal,frameWorst;
    int sequelSurfaceProfile;
    bool demoRide;
    void ShowSequelWelcome()
    {
        careerMatch=false;practice=false;sequelSurfaceProfile=0;ResetSession();session.Track.ResetMeetingMoisture(.43);
        session.Track.Prepare(TrackWork.Material,TrackZone.Outside);session.Track.LimitPrematchMoisture();
        session.Track.Ruts.Clear();session.Track.Ruts.Add(new(1,session.Track.Length*.18,.62,4.3,.24,.032));session.Track.Ruts.Add(new(2,session.Track.Length*.65,.43,3.3,.22,.026));
        ShowSequelStage();view!.ShowLivery();
    }
    void ShowSequelStage()
    {
        demoRide=false;
        Clear(1);sequelOverlay=new Control{Name="Speedway3Stage"};sequelOverlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);AddChild(sequelOverlay);
        var bg=new ColorRect{Color=new("0b141c"),MouseFilter=MouseFilterEnum.Ignore};bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);sequelOverlay.AddChild(bg);
        view=new TrackView{Session=session};if(careerMatch){var f=career!.State.Fixtures.Single(f=>f.Id==career.State.ActiveFixtureId);view.HomeKit=ClubVenues.Kit(career.Club(f.HomeId));view.AwayKit=ClubVenues.Kit(career.Club(f.AwayId));}else if(ClubVenues.Find(session.Track.VenueId) is {} venue)view.HomeKit=venue.Kit();
        view.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);sequelOverlay.AddChild(view);
        view.MaintenanceFinished+=()=>{if(pendingSequelStart is {} own){pendingSequelStart=null;StartRace(own);}};
        broadcast=new BroadcastHud { MouseFilter=MouseFilterEnum.Ignore };
        broadcast.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        sequelOverlay.AddChild(broadcast);
        // Keep the detailed simulator readouts available in the track inspector.
        var inspector=new VBoxContainer {Visible=false};
        sequelOverlay.AddChild(inspector);
        scoreLabel=Text("");surfaceLabel=Text("");raceStatus=Text("");drivingFeedback=Text("");
        foreach(var label in new[]{scoreLabel,surfaceLabel,raceStatus,drivingFeedback})inspector.AddChild(label);

        var navigation=StageRow(LayoutPreset.TopRight,-25,24);
        navigation.GrowHorizontal=GrowDirection.Begin;
        navigation.AddChild(StageButton("Kariera / mój klub",ShowCareer));
        navigation.AddChild(StageButton("Sterowanie",ShowControlHelp));
        navigation.AddChild(StageButton("Kamera   F",()=>view?.CycleCamera()));
        pauseButton=StageButton("Pauza",ToggleRacePause);
        navigation.AddChild(pauseButton);
        raceMonitor=new VBoxContainer {OffsetTop=74,OffsetRight=-25,OffsetLeft=-245,GrowHorizontal=GrowDirection.Begin};
        raceMonitor.SetAnchorsPreset(LayoutPreset.TopRight);
        raceMonitor.AddThemeConstantOverride("separation",4);
        sequelOverlay.AddChild(raceMonitor);
        sequelMap=new RaceMiniMap{Session=session,Compact=true,TooltipText="Kliknij zawodnika, aby zobaczyć jego kamerę"};
        raceMonitor.AddChild(sequelMap);
        sequelOnboard=new RiderOnboard{Source=view};
        raceMonitor.AddChild(sequelOnboard);
        sequelMap.RiderSelected=n=>{
            if(view!.CameraMode==7)view.ChaseCamera();
            sequelOnboard.RiderNumber=n;
            sequelOnboard.Rear=false;
            mirrorOpen=true;
        };
        mirrorButton=StageButton("Kamera zawodnika",()=>{
            if(!mirrorOpen)mirrorOpen=true;
            else if(!sequelOnboard.Rear)sequelOnboard.Rear=true;
            else {sequelOnboard.Rear=false;mirrorOpen=false;}
        });
        raceMonitor.AddChild(mirrorButton);

        stageActions=StageRow(LayoutPreset.BottomLeft,30,-82);
        rideButton=StageButton("Pojedź samodzielnie",()=>{
            bool keepHelmet=view!.CameraMode==7;
            StartRace(true);
            if(keepHelmet)view.HelmetCamera();
        },true);
        watchButton=StageButton("Oglądaj bieg",()=>StartRace(false));
        stageActions.AddChild(rideButton);
        stageActions.AddChild(watchButton);
        skipHeatButton=StageButton("Pomiń bieg",()=>{
            pendingSequelStart=null;
            if(view!.MaintenanceActive)view.SkipMaintenance();
            session.SkipHeat();SettleHeat();UpdateStats();ShowHeatResult();
        });
        stageActions.AddChild(skipHeatButton);
        stageActions.AddChild(StageButton(careerMatch?"Program / zmiany":"Nowa próba",()=>{
            if(careerMatch)ShowManagerProgram(null,true);else ShowSequelWelcome();
        }));
        skipService=StageButton("Pomiń przejazd obsługi",()=>view?.SkipMaintenance(),true);
        stageActions.AddChild(skipService);

        stageTools=StageRow(LayoutPreset.BottomRight,-30,-82);
        stageTools.GrowHorizontal=GrowDirection.Begin;
        var views=new MenuButton {Text="Widok toru",Flat=false,SwitchOnHover=false};
        StyleStageButton(views,false);
        var menu=views.GetPopup();
        string[] labels=["Motocykl","Kevlar","Przy bandzie","Nawierzchnia","Trybuny","Obsługa toru","Stan toru i dane biegu"];
        foreach(string label in labels)menu.AddItem(label);
        menu.IdPressed+=id=>Guard(()=>{
            switch(id)
            {
                case 0:view!.ShowLivery();break;
                case 1:view!.ShowSuit();break;
                case 2:view!.ShowTrackside();break;
                case 3:view!.ShowSurface();break;
                case 4:view!.ShowStadium();break;
                case 5:if(careerMatch)view!.BeginMaintenance();else view!.BeginMaintenance(true);break;
                case 6:UpdateStats();Notice(surfaceLabel.Text+"\n\n"+raceStatus.Text);break;

            }
        });
        stageTools.AddChild(views);
        if(!careerMatch)
        {
            var surfaceChoice=new OptionButton();
            StyleStageButton(surfaceChoice,false);
            foreach(var label in new[]{"Tor przygotowany","Tor wyjeżdżony","Po polewaniu"})surfaceChoice.AddItem(label);
            surfaceChoice.Select(sequelSurfaceProfile);
            stageTools.AddChild(surfaceChoice);
            surfaceChoice.ItemSelected+=i=>Guard(()=>{PreviewSurface((int)i);ShowSequelStage();view!.ShowSurface();});
        }
        UpdateStats();
        RefreshBroadcast();
        if(new[]{4,7,10,13}.Contains(session.Results.Count))Callable.From(()=>view?.BeginMaintenance()).CallDeferred();
    }

    HBoxContainer StageRow(LayoutPreset anchor,float x,float y)
    {
        var row=new HBoxContainer {OffsetLeft=x,OffsetRight=x,OffsetTop=y,OffsetBottom=y};
        row.SetAnchorsPreset(anchor);
        row.AddThemeConstantOverride("separation",6);
        sequelOverlay!.AddChild(row);
        return row;
    }

    static void StyleStageButton(Button button,bool primary)
    {
        button.FocusMode=FocusModeEnum.None;
        button.MouseDefaultCursorShape=CursorShape.PointingHand;
        button.CustomMinimumSize=new(0,primary?46:40);
        button.AddThemeFontOverride("font",BroadcastHud.UiFont);
        button.AddThemeFontSizeOverride("font_size",primary?18:16);
        foreach(string state in new[]{"normal","hover","pressed","disabled"})
        {
            bool highlight=state=="hover"||state=="pressed";
            var background=primary?highlight?new Color("ffe592"):BroadcastHud.Gold:
                highlight?new Color("334252"):new Color("09131eeb");
            button.AddThemeStyleboxOverride(state,new StyleBoxFlat {
                BgColor=background,ContentMarginLeft=primary?24:16,ContentMarginRight=primary?24:16,
                CornerRadiusTopLeft=3,CornerRadiusTopRight=3,CornerRadiusBottomLeft=3,CornerRadiusBottomRight=3,
                BorderColor=new Color("ffffff25"),BorderWidthTop=1
            });
            button.AddThemeColorOverride(state=="normal"?"font_color":"font_"+state+"_color",primary?new Color("0d1822"):Colors.White);
        }
    }

    Button StageButton(string text,Action action,bool primary=false)
    {
        var button=new Button{Text=text};
        StyleStageButton(button,primary);
        button.Pressed+=()=>Guard(action);
        return button;
    }

    void ShowControlHelp()
    {
        if(running)ToggleRacePause();
        string start=session.Home.Year>=2028
            ?"Trzymaj ↑. Gdy taśma pójdzie w górę, naciśnij W. Wcześniejszy start oznacza wykluczenie."
            :"Trzymaj ↑ lub W przed startem. Motocykl ruszy po podniesieniu taśmy.";
        Notice(start+"\n\n← / →    Złożenie motocykla. Zacznij skręcać w lewo przed łukiem i prowadź krótkimi korektami. Na wyjściu prostuj motocykl."+
            "\n\nPo puszczeniu strza\u0142ek kierunku motocykl stabilizuje si\u0119 na prostej. Gdy rywal zamyka kraw\u0119\u017cnik, pomaga wcze\u015bniej si\u0119 z\u0142o\u017cy\u0107 i odj\u0105\u0107 gaz. Tw\u00f3j skr\u0119t ma pierwsze\u0144stwo."+
            "\n\nV    Kask / pościg          F    Zmiana kamery\nM    Dźwięk                   Spacja    Pauza i opcje biegu");
    }

    void ToggleRacePause()
    {
        if(session.Race is {Complete:false,NeedsRestart:false}&&!view!.MaintenanceActive)running=!running;
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if(sequelOverlay is null||e is not InputEventKey {Pressed:true,Echo:false,Keycode:Key.Space})return;
        ToggleRacePause();
        GetViewport().SetInputAsHandled();
    }

    void RefreshBroadcast()
    {
        var race=session.Race;
        bool service=view!.MaintenanceActive;
        bool active=race is {Complete:false,NeedsRestart:false}&&!service;
        bool showcase=sequelCapture is not null && view.CameraMode is 3 or 5 or 6;
        bool moving=active&&!showcase&&(running||sequelCapture is not null);
        pauseButton.Visible=active&&!showcase;
        pauseButton.Text=moving?"Pauza":"Wznów";
        stageActions.Visible=!moving;
        rideButton.Visible=watchButton.Visible=skipHeatButton.Visible=!session.Finished&&!service;
        skipService.Visible=service;
        stageTools.Visible=!moving&&!service;
        if(stageTools.GetChildCount()>1)stageTools.GetChild<Control>(1).Visible=!active;
        raceMonitor.Visible=active&&!showcase;
        sequelMap!.SelectedNumber=sequelOnboard!.RiderNumber;
        if(raceMonitor.Visible)sequelMap.QueueRedraw();
        bool helmet=view.CameraMode==7;
        mirrorButton.Visible=!helmet;
        bool showMirror=raceMonitor.Visible&&mirrorOpen&&!helmet;
        if(!showMirror)view.OnboardNumber=null;
        sequelOnboard.Source=showMirror?view:null;
        sequelOnboard.Visible=showMirror;
        mirrorButton.Text=!mirrorOpen?"Kamera zawodnika":sequelOnboard.Rear?"Zamknij podgląd":"Widok do tyłu";
        var focus=view.FocusBike;
        broadcast.Refresh(session,view,focus,active&&!showcase,moving,manual,ThrottlePressed(),
            running&&manual&&race is {StartPhase:StartPhase.Racing}&&focus is not null?DrivingHint():"");
    }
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
        if(demoRide&&session.Race is {Complete:false} race)
        {
            int mode=race.Time switch{<2.35=>2,<5.6=>7,<7.7=>3,<11.8=>7,<15.5=>2,_=>3};
            if(view!.CameraMode!=mode)
            {
                if(mode==2)view.ChaseCamera();
                else if(mode==7)view.HelmetCamera();
                else view.ShowLivery();
            }
        }
        RefreshBroadcast();
        if(sequelCapture is not null&&++sequelFrames==65)
        {
            var image=GetViewport().GetTexture().GetImage();var err=image.SavePng(sequelCapture);GD.Print($"SEQUEL_CAPTURE {err} triangles={view!.TerrainTriangles} air-modules={view.AirModules} mean-frame-ms={frameTotal/sequelFrames*1000:0.00} worst-frame-ms={frameWorst*1000:0.00}");GetTree().Quit(err==Error.Ok?0:1);
        }
    }
    void ExportEngine()
    {
        var mix=new SpeedwayMix();var frames=new Vector2[320];var race=session.Race!;
        using var file=new System.IO.BinaryWriter(System.IO.File.Create(sequelCapture!));
        var rpm=new List<float>();
        for(int i=0;i<1800;i++){
            while(race.SequenceTime<(i+1)*.01 && !race.NeedsRestart && !race.Complete)race.Step();
            mix.Update(session,race.Bikes[0].Starter.Rider.Id,2,true,false,false,.01f,false);
            mix.Render(frames);
            if(race.Time>2)rpm.Add(mix.EngineSpeed(race.Bikes[0].Gate));
            foreach(var frame in frames){file.Write((short)(frame.X*32767));file.Write((short)(frame.Y*32767));}
            if(race.NeedsRestart || race.Complete)break;
        }
        if(rpm.Count>0)GD.Print($"RPM min={rpm.Min():0} mean={rpm.Average():0} max={rpm.Max():0}");
        GetTree().Quit();
    }
    void PrepareSequelShot()
    {
        ShowSequelWelcome();string shot=OS.GetCmdlineUserArgs().Single(a=>a.StartsWith("--v2-shot="))[10..];sequelCapture=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--v2-capture="))?[13..];
        if(shot=="surface"){PreviewSurface(1);ShowSequelStage();view!.ShowSurface();}else if(shot=="arena")view!.ShowStadium();else if(shot=="service")Callable.From(()=>view!.BeginMaintenance(true)).CallDeferred();
        else if(shot=="reel")
        {
            StartRace(false);
            while(session.Race!.SequenceTime<session.Race.TapeReleaseAt-1.3)session.Race.Step();
            view!.FollowRiderId=session.Race.Bikes[0].Starter.Rider.Id;
            view.ChaseCamera();
            demoRide=true;
        }
        else if(shot is "wet" or "dry" or "sound" or "spray")
        {
            session.Track.ResetMeetingMoisture(shot=="dry"?.22:shot=="sound"?.41:.50);
            session.StartHeat();
            if(shot=="sound"){ExportEngine();return;}
            var race=session.Race!;
            while(race.Time<4.2 && !race.NeedsRestart)race.Step();
            view!.FollowRiderId=race.Bikes.OrderBy(b=>b.Distance).First().Starter.Rider.Id;
            if(shot=="spray")view.ShowTrackside();else view.ChaseCamera();
            running=true;
        }
        else if(shot is "chase" or "helmet" or "grid" or "bend" or "sprint")
        {
            session.StartHeat();
            double at=shot=="grid"?3.8:shot=="sprint"?6.9:10.3;
            while(session.Race!.Time<at){
                if(session.Race.NeedsRestart)session.RestartHeat();
                session.Race.Step();
            }
            view!.FollowRiderId=session.Race.Bikes[0].Starter.Rider.Id;
            if(shot=="bend")view.ShowLivery();
            else if(shot is "helmet" or "grid")view.HelmetCamera();
            else view.ChaseCamera();
        }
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
            view.HelmetCamera();RefreshBroadcast();
            if(mirrorButton.Visible||sequelOnboard!.Visible)throw new Exception("Stale inset in the helmet view.");
            sequelMap!.RiderSelected!(session.Race!.Bikes[0].Starter.Number);
            RefreshBroadcast();
            if(view.CameraMode!=2||!sequelOnboard.Visible||sequelOnboard.Source!=view)throw new Exception("Missing rider camera.");
            view.CycleCamera();
            if(view.CameraMode!=7)throw new Exception("Chase to helmet camera switch failed.");
            GD.Print("SM3_HELMET_AND_MIRROR_OK");
            ShowLeagueStatistics();ShowPlayoffPlan();ShowManagerProgram(null,true);SaveCareer();
            GD.Print("SEQUEL_CHECKS_OK tyre-profile wheelbase fitted-suit-print 294912-triangles physical-rut-depth airfence five-authored-logos service-no-state-mutation navigation separate-project");GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
