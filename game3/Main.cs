using Godot;
using Speedway.Core;
using System.Globalization;
using System.Text.Json;

namespace Speedway.Game;

public partial class Main : Control
{
    static readonly CultureInfo Polish=CultureInfo.GetCultureInfo("pl-PL");
    static readonly Color Ink=new("e7edf0"),Muted=new("93a4b0"),Accent=new("e8c87b"),Panel=new("16212b");
    private World world=null!;
    private VBoxContainer content=null!;
    private Label cashLabel=null!,scoreLabel=null!,raceStatus=null!,surfaceLabel=null!;
    private Tree? market;
    private RichTextLabel? detail;
    private LineEdit? query;
    private OptionButton? season,league;
    private readonly Dictionary<long,Observation> marketRows=[];
    private readonly ClubLedger ledger=new(4_500_000);
    private MatchSession session=null!;
    private TrackView? view;
    private bool running,manual;
    private string? controlledId;
    private double accumulator;
    private int workCounter;
    private int currentPage;
    private bool smoke;
    private int smokeFrame;
    private string? capturePath;
    private int captureFrame;
    private int sessionNumber;
    private readonly Dictionary<string,(Rider Rider,ContractQuote Quote)> plannedContracts=[];
    private readonly KeyboardSteering keyboardSteering=new();
    private Label drivingFeedback=null!;
    private bool practice;
    private DuelDrill practiceDrill;
    private string? labVenueId;

    public override void _Ready()
    {
        if(OS.GetCmdlineUserArgs().FirstOrDefault(x=>x.StartsWith("--check-transition=")) is {} test){
            try{CheckSeasonTransition(test.Split('=',2)[1]);GetTree().Quit();}catch(Exception ex){GD.PrintErr(ex);GetTree().Quit(1);}return;
        }
        if(OS.GetCmdlineUserArgs().Contains("--handling-checks")){
            SetProcess(false);
            try{HandlingChecks();GetTree().Quit();}catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
            return;
        }
        if(OS.GetCmdlineUserArgs().Contains("--career-balance-audit"))
        {int result=Speedway.Checks.CareerBalanceAudit.Run(System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"..")));SetProcess(false);GetTree().Quit(result);return;}
        if(OS.GetCmdlineUserArgs().Contains("--race-core-checks"))
        {int result=Speedway.Checks.CoreChecks.Run(System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"..")),true);SetProcess(false);GetTree().Quit(result);return;}
        if(OS.GetCmdlineUserArgs().Contains("--season-upgrade-checks"))
        {int result=Speedway.Checks.SeasonUpgradeChecks.Quick(System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"..")));SetProcess(false);GetTree().Quit(result);return;}
        if(OS.GetCmdlineUserArgs().Contains("--line-balance-checks"))
        {int result=Speedway.Checks.LineBalanceChecks.Quick(System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"..")));SetProcess(false);GetTree().Quit(result);return;}
        if(OS.GetCmdlineUserArgs().Contains("--environment-checks"))
        {int result=Speedway.Checks.EnvironmentChecks.Quick(System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"..")));SetProcess(false);GetTree().Quit(result);return;}
        if(OS.GetCmdlineUserArgs().Contains("--meeting-management-checks"))
        {int result=Speedway.Checks.MeetingManagementChecks.Quick(System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"..")));SetProcess(false);GetTree().Quit(result);return;}
        if(OS.GetCmdlineUserArgs().Contains("--incident-balance-checks"))
        {int result=Speedway.Checks.IncidentBalanceChecks.Quick(System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"..")));SetProcess(false);GetTree().Quit(result);return;}
        if(OS.GetCmdlineUserArgs().Contains("--replacement-checks"))
        {int result=Speedway.Checks.ReplacementChecks.Quick(System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"..")));SetProcess(false);GetTree().Quit(result);return;}
        if(OS.GetCmdlineUserArgs().Contains("--match-control-checks"))
        {int result=Speedway.Checks.MatchControlChecks.Quick(System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"..")));SetProcess(false);GetTree().Quit(result);return;}
        if(OS.GetCmdlineUserArgs().Contains("--venue-checks"))
        {int result=Speedway.Checks.VenueChecks.Quick(System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"..")));SetProcess(false);GetTree().Quit(result);return;}
        if(OS.GetCmdlineUserArgs().Contains("--track-checks"))
        {int result=Speedway.Checks.TrackcraftChecks.Quick(System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"..")));SetProcess(false);GetTree().Quit(result);return;}
        CultureInfo.CurrentCulture=Polish;
        if(OS.GetCmdlineUserArgs().Contains("--checks"))
        {
            int status=Speedway.Checks.CoreChecks.Run(System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"..")));
            SetProcess(false);GetTree().Quit(status);return;
        }
        if(OS.GetCmdlineUserArgs().Contains("--laptop"))Engine.MaxFps=30;
        smoke=OS.GetCmdlineUserArgs().Contains("--smoke");
        capturePath=OS.GetCmdlineUserArgs().FirstOrDefault(x=>x.StartsWith("--capture="))?[10..];
        try
        {
            world=World.Load(ProjectSettings.GlobalizePath("res://Data/world.json"));
            GetTree().Root.GuiEmbedSubwindows=true;
            labVenueId=OS.GetCmdlineUserArgs().FirstOrDefault(x=>x.StartsWith("--venue="))?[8..];
            ResetSession();
            if(OS.GetCmdlineUserArgs().Contains("--ride-camera-checks")){
                CheckRideCamera();SetProcess(false);GetTree().Quit();return;
            }
            LoadCareer();BuildShell();
            if(handlingTest){
                GetWindow().Title="\u017bu\u017celek | TEST JAZDY - kopia kariery";
                if(career is null)throw new InvalidOperationException(loadError??"Brak testowego zapisu kariery");
                if(career.State.ActiveMatch!=null){
                    session=career.BeginMatch();practice=false;careerMatch=true;
                    ShowManagerProgram(null,true);
                    GD.Print($"TEST_RESUME {session.Heat} {session.HomeScore}-{session.AwayScore} {session.SimulationVersion}");
                }else ShowCareer();
            }else if(smoke)ShowMarket();else if(OS.GetCmdlineUserArgs().Length==0)ShowSequelWelcome();else ShowCareer();
            if(OS.GetCmdlineUserArgs().Contains("--v2-checks"))RunSequelChecks();
            if(OS.GetCmdlineUserArgs().Any(a=>a.StartsWith("--v2-shot=")))PrepareSequelShot();
            if(OS.GetCmdlineUserArgs().Contains("--capture-manager"))PrepareManagerPreview();
            if(OS.GetCmdlineUserArgs().Contains("--manager-smoke"))RunManagerUiSmoke();
            if(OS.GetCmdlineUserArgs().Contains("--camera-checks"))RunCameraChecks();
            if(OS.GetCmdlineUserArgs().Contains("--season-ui-checks"))RunSeasonUiChecks();
            if(capturePath!=null && career!=null && OS.GetCmdlineUserArgs().Contains("--capture-squad"))ShowCareerSquad();
            if(capturePath!=null && career!=null && OS.GetCmdlineUserArgs().Contains("--capture-profile")){
                ShowCareerSquad();ShowRiderProfile(career.Squad("player").OrderByDescending(x=>x.Rider.Ability).First().Rider.Id);
                GD.Print("Previous seasons ",career.State.History.Count);
            }
            if(OS.GetCmdlineUserArgs().Contains("--capture-league-stats"))ShowLeagueStatistics();
            if(OS.GetCmdlineUserArgs().Contains("--capture-playoff"))ShowPlayoffPlan();
            if(OS.GetCmdlineUserArgs().Contains("--instrument-checks"))RunInstrumentChecks();
            if(capturePath is not null&&OS.GetCmdlineUserArgs().Contains("--capture-match"))
            {
                bool duelCapture=OS.GetCmdlineUserArgs().Contains("--capture-duel");
                if(duelCapture){practice=true;practiceDrill=DuelDrill.Outward;session=DuelPractice.Create(practiceDrill);}
                ShowMatch();
                if(!duelCapture){if(OS.GetCmdlineUserArgs().Contains("--capture-roost"))session.Prepare(TrackWork.Material,TrackZone.Outside);session.Prepare(TrackWork.Water,TrackZone.Outside);session.StartHeat();}
                int steps=OS.GetCmdlineUserArgs().Contains("--capture-start")?45:OS.GetCmdlineUserArgs().Contains("--capture-green")?(int)((RaceSimulation.GreenLightAt+.35)/RaceSimulation.StepSeconds):840;
                if(duelCapture)steps=18;
                if(OS.GetCmdlineUserArgs().Contains("--capture-release"))steps=(int)((session.Race!.TapeReleaseAt+.6)/RaceSimulation.StepSeconds);
                for(int i=0;i<steps;i++){if(session.Race!.NeedsRestart)session.Race.Restart();session.Race.Step();}
                if(OS.GetCmdlineUserArgs().Contains("--capture-chase")){view!.FollowRiderId=session.Race!.Bikes[0].Starter.Rider.Id;view.ChaseCamera();}
                if(OS.GetCmdlineUserArgs().Contains("--capture-fall")){
                    var r=session.Race!;
                    var target=r.Bikes.First();
                    target.Speed=25;target.Lane=session.Track.WidthAt(target.Distance)-.2;target.Heading=.58;
                    r.Step();
                    GD.Print("FALL_TEST ",r.NeedsRestart," ",target.Fell);
                }
                if(OS.GetCmdlineUserArgs().Contains("--capture-kit"))view!.ShowLivery();
                if(OS.GetCmdlineUserArgs().Contains("--capture-stadium"))view!.ShowStadium();
                UpdateStats();raceStatus.Text=duelCapture?"TRENING WALKI · "+WatchDuelStatus():$"Bieg 1/15 · {session.Race!.Time:0.0} s · pokaz modelu 3D";
            }
            if(smoke)GD.Print($"SMOKE_READY riders={world.Riders.Length} observations={world.Observations.Length}");
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
    static string Money(decimal value)=>value.ToString("N0",Polish)+" zł";
    Label Text(string text,int size=16,Color? color=null)
    {var node=new Label {Text=text};node.AddThemeFontSizeOverride("font_size",size);node.AddThemeColorOverride("font_color",color??Ink);return node;}
    Button ActionButton(string text,Action action,bool primary=false)
    {
        var b=new Button {Text=text,CustomMinimumSize=new(0,40)};
        b.AddThemeColorOverride("font_color",primary?new Color("182016"):Ink);
        foreach(string state in new[]{"normal","hover","pressed"})b.AddThemeStyleboxOverride(state,new StyleBoxFlat
        {BgColor=primary?Accent:state=="hover"?new("304352"):new("20313e"),CornerRadiusTopLeft=7,CornerRadiusTopRight=7,CornerRadiusBottomLeft=7,CornerRadiusBottomRight=7,
            ContentMarginLeft=14,ContentMarginRight=14,ContentMarginTop=8,ContentMarginBottom=8});
        b.Pressed+=()=>Guard(action);return b;
    }
    void Guard(Action action){try{action();UpdateStats();}catch(Exception e){Notice(e.Message);}}
    void Notice(string message)
    {var d=new AcceptDialog {Title="Żużelek",DialogText=message,MinSize=new(540,180)};AddChild(d);d.Confirmed+=d.QueueFree;d.Canceled+=d.QueueFree;d.PopupCentered();}
    VBoxContainer Card(Control parent)
    {
        var panel=new PanelContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};
        panel.AddThemeStyleboxOverride("panel",new StyleBoxFlat {BgColor=Panel,ContentMarginLeft=20,ContentMarginRight=20,ContentMarginTop=17,ContentMarginBottom=17,
            CornerRadiusTopLeft=12,CornerRadiusTopRight=12,CornerRadiusBottomLeft=12,CornerRadiusBottomRight=12});
        parent.AddChild(panel);var box=new VBoxContainer();box.AddThemeConstantOverride("separation",10);panel.AddChild(box);return box;
    }
    void BuildShell()
    {
        Theme=new Theme {DefaultFont=new SystemFont {FontNames=["Segoe UI","Arial"]},DefaultFontSize=15};
        var backdrop=new ColorRect {Color=new("0b1219"),MouseFilter=MouseFilterEnum.Ignore};backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);AddChild(backdrop);
        var margin=new MarginContainer();margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach(string side in new[]{"left","right","top","bottom"})margin.AddThemeConstantOverride("margin_"+side,24);
        AddChild(margin);
        var shell=new HBoxContainer();shell.AddThemeConstantOverride("separation",26);margin.AddChild(shell);
        var sidebarScroll=new ScrollContainer{CustomMinimumSize=new(244,0),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,SizeFlagsVertical=SizeFlags.ExpandFill};shell.AddChild(sidebarScroll);
        var sidebar=new VBoxContainer {CustomMinimumSize=new(224,0),SizeFlagsHorizontal=SizeFlags.ExpandFill};sidebar.AddThemeConstantOverride("separation",10);sidebarScroll.AddChild(sidebar);
        sidebar.AddChild(Text("ŻUŻELEK",28,Accent));sidebar.AddChild(Text("TWÓJ KLUB",19));
        sidebar.AddChild(Text("TWÓJ KLUB. TWOJE DECYZJE.",11,Muted));sidebar.AddChild(new HSeparator());
        sidebar.AddChild(ActionButton("01   Twój klub / kariera",ShowCareer,true));
        sidebar.AddChild(ActionButton("02   Baza historyczna",ShowMarket));
        sidebar.AddChild(ActionButton("03   Nowa arena / jazda",ShowSequelWelcome));
        sidebar.AddChild(ActionButton("04   Budżet próbny",ShowFinance));
        AddRaceInstruments(sidebar);
        var spacer=new Control {SizeFlagsVertical=SizeFlags.ExpandFill};sidebar.AddChild(spacer);
        sidebar.AddChild(Text("GOTÓWKA W TYM TRYBIE",12,Muted));cashLabel=Text("",24,Accent);sidebar.AddChild(cashLabel);
        sidebar.AddChild(Text("Statystyki: 2025–2026\nPrzepisy bazowe: 2026\nKariera / zapis lokalny\nŻużelek 3.4",13,Muted));
        content=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};content.AddThemeConstantOverride("separation",16);shell.AddChild(content);UpdateStats();
    }
    void Clear(int page)
    {
        if(sequelOverlay is not null){RemoveChild(sequelOverlay);sequelOverlay.QueueFree();sequelOverlay=null;pendingSequelStart=null;}
        currentPage=page;running=false;view=null;market=null;detail=null;
        if(miniMap is not null)miniMap.Session=null;if(onboard is not null)onboard.Source=null;
        foreach(Node child in content.GetChildren()){content.RemoveChild(child);child.QueueFree();}
    }
    void Heading(string eyebrow,string title,string subtitle)
    {content.AddChild(Text(eyebrow,12,Accent));content.AddChild(Text(title,30));var sub=Text(subtitle,14,Muted);sub.AutowrapMode=TextServer.AutowrapMode.WordSmart;content.AddChild(sub);}
    void ShowMarket()
    {
        Clear(0);Heading("SCOUTING / DANE 2025–2026","Zacznij od dobrego składu","Prawdziwe wyniki zawodników. Kwoty kontraktów są szacunkami gry i uwzględniają poziom ligi oraz siłę sportową.");
        var filters=new HBoxContainer();filters.AddThemeConstantOverride("separation",12);content.AddChild(filters);
        query=new LineEdit {PlaceholderText="Szukaj zawodnika lub klubu…",SizeFlagsHorizontal=SizeFlags.ExpandFill};filters.AddChild(query);
        league=new OptionButton();foreach(string name in new[]{"Wszystkie ligi","Ekstraliga","Metalkas 2. Ekstraliga","Krajowa Liga Żużlowa"})league.AddItem(name);league.Select(3);filters.AddChild(league);
        season=new OptionButton();season.AddItem("Sezon 2026");season.AddItem("Sezon 2025");filters.AddChild(season);
        market=new Tree {Columns=7,ColumnTitlesVisible=true,HideRoot=true,SizeFlagsVertical=SizeFlags.ExpandFill,CustomMinimumSize=new(800,360),SelectMode=Tree.SelectModeEnum.Row};
        string[] columns=["Zawodnik","Klub","Śr./bieg","Starty","Podpis*","Za punkt*","Uwagi"];
        for(int i=0;i<columns.Length;i++){market.SetColumnTitle(i,columns[i]);market.SetColumnExpand(i,i<2);market.SetColumnCustomMinimumWidth(i,i==0?178:i==1?220:i==4?110:85);}
        content.AddChild(market);detail=new RichTextLabel {BbcodeEnabled=true,FitContent=true,CustomMinimumSize=new(0,88),SelectionEnabled=true};content.AddChild(detail);
        content.AddChild(ActionButton("Dodaj wybrany kontrakt do budżetu",PlanContract));
        var note=Text("* Wycena transferowa: podpis i punktowe, także dla juniora z innego klubu. W karierze wyłącznie własny wychowanek U21 kosztuje 500 zł za bieg. Status szkółki jest widoczny w profilu.",12,Muted);note.AutowrapMode=TextServer.AutowrapMode.WordSmart;content.AddChild(note);
        query.TextChanged+=_=>PopulateMarket();league.ItemSelected+=_=>PopulateMarket();season.ItemSelected+=_=>PopulateMarket();market.ItemSelected+=SelectMarket;
        PopulateMarket();
    }
    void PopulateMarket()
    {
        if(market is null)return;market.Clear();marketRows.Clear();var root=market.CreateItem();
        string? filterLeague=league!.Selected switch{1=>"pgee",2=>"m2e",3=>"klz",_=>null};
        int year=season!.Selected==0?2026:2025;string search=query!.Text.Trim();long index=0;
        foreach(var row in world.Observations.Where(o=>o.Season==year&&(filterLeague is null||o.League==filterLeague)).OrderByDescending(o=>o.DerivedAverage))
        {
            var identity=world.Riders.Single(r=>r.Id==row.RiderId);
            if(search.Length>0 && !Polish.CompareInfo.IsPrefix(identity.Name,search,CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)
                && !Polish.CompareInfo.IsPrefix(row.ClubName,search,CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)
                && Polish.CompareInfo.IndexOf(identity.Name+" "+row.ClubName,search,CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)<0)continue;
            var quote=Contracts.Estimate(Ratings.From(world,row.RiderId),ParseLeague(row.League),2027);
            var item=market.CreateItem(root);item.SetMetadata(0,index);marketRows[index++]=row;
            string[] values=[identity.Name,row.ClubName,row.Average.ToString("0.000"),row.Starts.ToString(),Money(quote.Signing),Money(quote.PerPoint),quote.Amateur?"Junior / amator":identity.BirthYear is null?"Wiek nieznany":row.ValidationIssues.Length>0?"Do sprawdzenia":"Senior"];
            for(int i=0;i<values.Length;i++){item.SetText(i,values[i]);item.SetCustomColor(i,i==0?Ink:i is 4 or 5?Accent:Muted);}
        }
        detail!.Text=$"[color=#d3e378]{index} rekordów w wybranym sezonie i lidze[/color]\nWybierz zawodnika, aby zobaczyć podstawę wyceny i koszt przykładowego sezonu.";
    }
    static League ParseLeague(string name)=>name switch{"pgee"=>League.Pgee,"m2e"=>League.M2e,_=>League.Klz};
    void SelectMarket()
    {
        var item=market?.GetSelected();if(item is null)return;
        var row=marketRows[(long)item.GetMetadata(0)];var rider=Ratings.From(world,row.RiderId);var quote=Contracts.Estimate(rider,ParseLeague(row.League),2027);
        detail!.Text=$"[b]{rider.Name}[/b]  /  {row.Points} pkt + {row.Bonuses} bonusów, {row.Starts} startów\n"+
            $"Kontrakt: {Money(quote.Signing)} za podpis + {Money(quote.PerPoint)}/pkt. Przykładowy sezon 100 pkt + 10 bonusów: [color=#d3e378]{Money(quote.Forecast(100,10))}[/color].\n"+
            (quote.Amateur?"Umowa amatorska: brak rat za podpis.":"Raty podpisu: "+string.Join(" · ",quote.Installments(2027).Select(x=>$"{x.Due:dd.MM}: {Money(x.Amount)}")))+
            $"\nWiek w 2027: {rider.Age(2027)?.ToString()??"nieznany"}. Siła/start/dystans i kwoty są estymacjami; płatność bonusów jest założeniem kontraktu.";
    }
    void PlanContract()
    {
        var item=market?.GetSelected();if(item is null)throw new InvalidOperationException("Najpierw wybierz zawodnika z tabeli.");
        var row=marketRows[(long)item.GetMetadata(0)];var rider=Ratings.From(world,row.RiderId);
        if(rider.BirthYear is null)throw new InvalidOperationException("Nie znamy rocznika tego zawodnika. Najpierw trzeba zweryfikować wiek i rodzaj umowy.");
        if(plannedContracts.ContainsKey(rider.Id))throw new InvalidOperationException("Ten kontrakt jest już w budżecie próbnym.");
        var quote=Contracts.Estimate(rider,ParseLeague(row.League),2027);plannedContracts.Add(rider.Id,(rider,quote));
        ledger.Commit("contract-"+rider.Id,"Podpis: "+rider.Name,quote.Signing,0,quote.Evidence);ShowFinance();
    }
    void ResetSession()
    {var teams=DemoTeams.Create();session=new(teams.Home,teams.Away,2027,labVenueId is null?ClubVenues.Track("player"):ClubVenues.Track(labVenueId));sessionNumber++;running=false;accumulator=0;practice=false;}
    void StartDuelPractice(DuelDrill drill)
    {
        practiceDrill=drill;session=DuelPractice.Create(drill);sessionNumber++;practice=true;
        ShowMatch();StartRace(true);
    }
    void ShowMatch()=>ShowSequelStage();
    void StartRace(bool own)
    {
        view?.BeginMaintenance();
        if(view?.MaintenanceActive==true){pendingSequelStart=own;return;}
        if(practice&&session.Race is {Complete:true}){session=DuelPractice.Create(practiceDrill);view!.Session=session;}
        if(session.Finished)throw new InvalidOperationException("Sparing zakończony. Możesz rozpocząć nowy.");
        if(session.Race is {NeedsRestart:true})session.RestartHeat();
        else if(session.Race is null||session.Race.Complete)session.StartHeat();
        manual=own;controlledId=own?session.Race!.Bikes.FirstOrDefault(b=>(b.Starter.Number>=9)==(!careerMatch||PlayerIsHome)&&!b.Fell&&!b.Excluded)?.Starter.Rider.Id:null;
        keyboardSteering.Reset();GetViewport().GuiGetFocusOwner()?.ReleaseFocus();
        if(own&&controlledId is null)throw new InvalidOperationException("W tym biegu nie ma dostępnego zawodnika Twojej drużyny. Wybierz oglądanie lub pominięcie.");
        if(view is not null){view.FollowRiderId=controlledId;if(own)view.ChaseCamera();else view.WatchCamera();}
        running=true;accumulator=0;if(careerMatch)SaveCareer();
    }
    void DrivingHelp()=>Notice(session.Home.Year>=2028?"Trzymaj ↑, aby dodać gazu. Po uniesieniu taśmy naciśnij W, aby puścić sprzęgło. Przedwczesne puszczenie oznacza wykluczenie. ←/→ reguluje złożenie, F zmienia kamerę.":"Start: trzymaj W / ↑ już przed uniesieniem taśmy. Zielone światło oznacza gotowość; ruszasz po taśmie. Kamera od razu jest za Twoim motocyklem.\n\nProsta: gaz i wyprostowany motocykl. A/D pogłębia złożenie stopniowo, a puszczenie klawiszy przywraca wyprost.\n\nŁuk: zacznij składać w lewo przed wejściem, krótkimi korektami utrzymuj ścieżkę. Pełne A przez cały łuk zwykle daje za duże wyłamanie. Gdy rośnie opór uślizgu, zmniejsz złożenie i ewentualnie krótko odpuść gaz. Na wyjściu prostuj i dodawaj gaz.\n\nSiła zawodnika wpływa na napęd, start na reakcję po taśmie, a nawierzchnia na przyspieszenie i tempo w łuku. Znajomość toru zmniejsza niedopasowanie. W tej wersji działa wspólna pomoc ograniczająca nadmierną prędkość przed łukiem. Sprzęt wybierasz w kadrze między meczami. Szpryca spowalnia jadącego z tyłu; mocny wjazd w bandę grozi upadkiem i wykluczeniem.");
    void ShowProtocol()
    {
        if(careerMatch){ShowManagerProgram();return;}
        var popup=new Window {Title="Protokół sparingu",Size=new(740,680),Transient=true};AddChild(popup);popup.CloseRequested+=popup.QueueFree;
        var scroll=new ScrollContainer();scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);popup.AddChild(scroll);
        var text=new RichTextLabel {BbcodeEnabled=true,FitContent=true,SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new(700,0)};
        scroll.AddChild(text);
        string Roster(Lineup lineup)=>string.Join("\n",lineup.Entries.Select(e=>$"{e.Number}. {e.Rider.Name}   [b]{session.Points[e.Number]}[/b] + {session.Bonuses[e.Number]}"));
        text.Text=$"[b]TWÓJ KLUB {session.HomeScore} : {session.AwayScore} GOŚCIE[/b]\n\n[b]Gospodarze[/b]\n{Roster(session.Home)}\n\n[b]Goście[/b]\n{Roster(session.Away)}\n\n[b]Biegi[/b]\n"+
            string.Join("\n",session.Results.Select(r=>$"{r.Number,2}.   {r.Home}:{r.Away}   "+string.Join(" / ",r.Finishes.OrderBy(f=>f.Place==0?99:f.Place).Select(f=>$"{f.Number}: {(f.Status=="finished"?f.Points.ToString():f.Status)}"))));
        popup.PopupCentered();
    }
    void DoWork(TrackWork work,TrackZone zone=TrackZone.All)
    {
        if(careerMatch)
        {
            career!.PrepareDuringMatch(session,work,zone);SaveCareer();UpdateStats();return;
        }
        decimal cost=TrackState.Cost(work,zone);if(ledger.Cash<cost)throw new InvalidOperationException("Brak gotówki na tę pracę.");
        session.Prepare(work,zone);ledger.Commit("work-"+(++workCounter),(work switch{TrackWork.Water=>"Polewanie toru",TrackWork.Harrow=>"Bronowanie toru",TrackWork.Compact=>"Ubijanie",TrackWork.Level=>"Równanie",TrackWork.Material=>"Dosypka nawierzchni",_=>"Trening drużyny"})+" / "+ZoneName(zone),cost,cost);
        UpdateStats();
    }
    static string ZoneName(TrackZone zone)=>zone switch{TrackZone.Inside=>"krawężnik",TrackZone.Middle=>"środek",TrackZone.Outside=>"zewnętrzna",_=>"cały tor"};
    void SettleHeat()
    {
        if(careerMatch){career!.Checkpoint(session);SaveCareer();return;}
        if(practice)return;
        var result=session.Results[^1];
        if(new[]{4,7,10,13}.Contains(result.Number))ledger.Commit($"mandatory-{sessionNumber}-{result.Number}","Obowiązkowe równanie i polewanie całego toru",3000,Math.Min(3000,ledger.Cash));
        foreach(var f in result.Finishes.Where(x=>x.Number>=9))
        {
            int bonus=0;var ordered=result.Finishes.Where(x=>x.Status=="finished").OrderBy(x=>x.Place).ToArray();int index=Array.IndexOf(ordered,f);
            if(index>0&&f.Points>0&&ordered[index-1].Number>=9)bonus=1;
            var quote=Contracts.Estimate(session.Home.At(f.Number),League.Klz,2027);
            decimal fee=(f.Points+bonus)*quote.PerPoint;
            ledger.Commit($"race-{sessionNumber}-{result.Number}-{f.Number}",$"Bieg {result.Number}: {session.Home.At(f.Number).Name}, {f.Points}+{bonus}",fee,Math.Min(fee,ledger.Cash),quote.Evidence);
        }
    }
    void ShowFinance()
    {
        Clear(2);Heading("KONTROLA BUDŻETU","Każda decyzja ma swoją cenę","Budżet próbny 4,5 mln zł. Rozliczenia toru są już połączone ze sparingiem; pełna ekonomia kariery powstanie w kolejnej iteracji.");
        var cards=new HBoxContainer();cards.AddThemeConstantOverride("separation",16);content.AddChild(cards);
        foreach(var pair in new[]{("Gotówka",ledger.Cash),("Poniesione koszty",ledger.Costs),("Pozostałe zobowiązania",ledger.Liabilities)})
        {var box=Card(cards);box.AddChild(Text(pair.Item1.ToUpperInvariant(),12,Muted));box.AddChild(Text(Money(pair.Item2),27,Accent));}
        foreach(var (id,planned) in plannedContracts)
        {
            var entry=ledger.Entries.Single(x=>x.Id=="contract-"+id);var quote=planned.Quote;
            var row=new HBoxContainer();content.AddChild(row);
            row.AddChild(Text(planned.Rider.Name+" / "+(quote.Amateur?"amator · "+Money(quote.PerPoint)+"/pkt":"podpis "+Money(quote.Signing)+" · "+Money(quote.PerPoint)+"/pkt"),15));
            if(entry.Paid<entry.Cost)
            {
                decimal next=quote.Installments(2027).First().Amount;
                row.AddChild(ActionButton("Zapłać ratę / "+Money(Math.Min(next,entry.Cost-entry.Paid)),()=>{ledger.Pay(entry.Id,Math.Min(next,entry.Cost-entry.Paid));ShowFinance();}));
            }
        }
        var tree=new Tree {Columns=4,HideRoot=true,ColumnTitlesVisible=true,SizeFlagsVertical=SizeFlags.ExpandFill};
        string[] names=["Operacja","Koszt","Zapłacono","Do zapłaty"];for(int i=0;i<4;i++)tree.SetColumnTitle(i,names[i]);
        content.AddChild(tree);var root=tree.CreateItem();
        foreach(var entry in ledger.Entries)
        {var item=tree.CreateItem(root);item.SetText(0,entry.Description);item.SetText(1,Money(entry.Cost));item.SetText(2,Money(entry.Paid));item.SetText(3,Money(entry.Cost-entry.Paid));}
        var financeNote=Text("Podpis: cztery raty w styczniu, marcu, maju i lipcu. Punktowe płatne osobno po biegu (w tej wersji także za bonus). Stawki są estymacjami według Twojej skali. Budżet resetuje się po zamknięciu gry.",13,Muted);financeNote.AutowrapMode=TextServer.AutowrapMode.WordSmart;content.AddChild(financeNote);
    }
    void UpdateStats()
    {
        if(cashLabel is not null)cashLabel.Text=currentPage>=10&&career is null?"Wybierz budżet":Money(career is not null&&(currentPage>=10||careerMatch&&currentPage==1)?career.Cash:ledger.Cash);
        if(currentPage!=1||scoreLabel is null)return;
        scoreLabel.Text=careerMatch?$"GOSPODARZE   {session.HomeScore} : {session.AwayScore}   GOŚCIE":$"TWÓJ KLUB   {session.HomeScore} : {session.AwayScore}   GOŚCIE";
        surfaceLabel.Text=$"{session.Track.Length:0.#} m · prosta {session.Track.Width:0.#} m / łuki {session.Track.BendWidth:0.#} i {session.Track.SecondBendWidth:0.#} m · wilgoć: {session.Track.ZoneMoisture(TrackZone.Inside):P0} / {session.Track.ZoneMoisture(TrackZone.Middle):P0} / {session.Track.ZoneMoisture(TrackZone.Outside):P0} · koleiny {session.Track.Ruts.Count} · {view?.CameraName}";
        raceStatus.Text=session.Finished?(careerMatch?"Mecz zakończony. Obejrzyj program i wybierz „Zatwierdź wynik”.":"Sparing zakończony. Wynik i punkty pochodzą z tego samego modelu, który oglądasz na torze."):
            session.Race?.NeedsRestart==true?session.Race.Incident+"  Naciśnij „Oglądaj bieg”, aby powtórzyć.":
            running&&session.Race?.StartPhase!=StartPhase.Racing?StartStatus():
            running&&manual?DrivingStatus():
            running?$"Bieg {session.Heat}/15 · {session.Race!.Time:0.00} s · okr. {Math.Min(4,1+(int)(session.Race.Bikes.Max(b=>b.Distance)/session.Track.Length))}/4 · "+WatchDuelStatus():
            session.Race is {Complete:false}?$"Bieg {session.Heat}/15 wstrzymany. Wybierz oglądanie, samodzielną jazdę albo pominięcie.":
            $"Przed biegiem {session.Heat}/15. "+(careerMatch&&!PlayerIsHome?"Na wyjeździe nawierzchnię przygotowuje gospodarz.":session.Results.Count==0?"Przygotowanie toru dostępne przed sparingiem.":new[]{4,7,10,13}.Contains(session.Results.Count)?"Przerwa techniczna: cały tor wyrównany i polany; można dodatkowo polać strefę.":"Kolejne prace podczas najbliższej przerwy technicznej.");
        if(drivingFeedback is not null)drivingFeedback.Text=running&&manual?DrivingHint():"Wybierz „Jak jechać?”, aby poznać sterowanie, parametry i przyczyny utraty prędkości.";
    }
    string DrivingStatus()
    {
        var b=session.Race!.Bikes.Single(x=>x.Starter.Rider.Id==controlledId);
        return $"#{b.Starter.Number} {b.Starter.Rider.Name} · {b.Speed*3.6:0} km/h · gaz {b.Throttle:P0} · wyłamanie {Math.Abs(b.SlipAngle)*180/Math.PI:0}° · szpryca wyrzucana {b.RoostEmission:P0} / otrzymana {b.RoostLoad:P0} · okr. {Math.Min(4,(int)(b.Distance/session.Track.Length)+1)}/4";
    }
    string DrivingHint()
    {
        var race=session.Race!;var b=race.Bikes.Single(x=>x.Starter.Rider.Id==controlledId);
        if(race.ClutchStart && race.StartPhase!=StartPhase.Racing)return ThrottlePressed()?"Gaz gotowy. Czekaj z W na uniesienie taśmy.":"↑ dodaje gazu. Poczekaj z W na taśmę.";
        if(race.StartPhase!=StartPhase.Racing)return $"#{b.Starter.Number} {b.Starter.Rider.Name} · siła {b.Starter.Rider.Ability:0}/100 · start {b.Starter.Rider.StartSkill:0}/100 · reakcja modelu {race.ReactionFor(b.Starter.Rider.Id):0.00} s · GAZ: {(ThrottlePressed()?"GOTOWY 100%":"0% — TRZYMAJ W / ↑")}";
        if(b.RoostLoad>.12)return "SZPRYCA · materiał spod tylnego koła rywala zabiera tempo. Poszukaj przesuniętej ścieżki, aby wyjść z jej zasięgu.";
        if(b.CurbScrub>.015)return "KOŁO ZA KRAWĘŻNIKIEM · kontakt z wewnętrzną krawędzią zabiera napęd. Zmniejsz złożenie i zostaw kołom trochę miejsca.";
        if(b.ContactSeconds>0||b.BlockedBy is not null)return DuelText(b)+(b.BlockedBy is int blocker?$" · rywal #{blocker} zajmuje linię. Otwórz inną ścieżkę albo odpuść gaz.":" · kontakt zabiera tempo i zmienia tor jazdy.");
        if(Math.Abs(b.SlipAngle)>.40)return "DUŻE WYŁAMANIE · ogranicz złożenie, pozwól motocyklowi się wyprostować; w razie potrzeby krótko odpuść gaz.";
        if(session.Track.InCorner(b.Distance))return "ŁUK · utrzymuj płynny łuk krótkimi korektami. Przyczepniejsza ścieżka pomaga, ale szeroki przejazd jest dłuższy.";
        double toCorner=session.Track.DistanceToCorner(b.Distance);
        return toCorner<20?$"WEJŚCIE W ŁUK ZA {toCorner:0} m · zacznij stopniowo składać w lewo.":"PROSTA · gaz i wyprostowany motocykl. Skręcaj tylko, gdy zmieniasz ścieżkę.";
    }
    static string DuelText(Bike b)=>b.Duel switch
    {
        DuelAction.SqueezedInside=>$"#{b.Starter.Number}: ZAMKNIĘCIE PRZY KRAWĘŻNIKU",
        DuelAction.SqueezedOutside=>$"#{b.Starter.Number}: ZAMKNIĘCIE POD BANDĄ",
        DuelAction.PushedOutside=>$"#{b.Starter.Number}: WYWIEZIENIE NA ZEWNĘTRZNĄ",
        DuelAction.DefendInside=>$"#{b.Starter.Number}: obrona krawężnika",
        DuelAction.DefendOutside=>$"#{b.Starter.Number}: zamykanie zewnętrznej",
        DuelAction.AttackInside=>$"#{b.Starter.Number}: atak przy krawężniku",
        DuelAction.AttackOutside=>$"#{b.Starter.Number}: atak po zewnętrznej",
        DuelAction.Following=>$"#{b.Starter.Number}: linia zajęta",
        _=>$"#{b.Starter.Number}: KONTAKT Z #{b.ContactWith}"
    };
    string WatchDuelStatus()
    {
        var b=session.Race!.Bikes.OrderByDescending(b=>b.ContactSeconds).FirstOrDefault(b=>b.Duel!=DuelAction.None);
        return b is null?"Szukaj wolnej ścieżki i przewagi na wyjściu z łuku.":DuelText(b);
    }
    bool ThrottlePressed()=>Input.IsPhysicalKeyPressed(Key.Up)||(session.Home.Year<2028&&Input.IsPhysicalKeyPressed(Key.W));
    string StartStatus()=>session.Race!.ClutchStart?"↑: gaz • W: puść sprzęgło po uniesieniu taśmy. Falstart = wykluczenie.":session.Race!.StartPhase switch
    {
        StartPhase.Grid=>"POD TAŚMĄ · Kierownik startu ustawia zawodników. Motocykle stoją.",
        StartPhase.MarshalClearing=>"GOTOWOŚĆ · Kierownik daje sygnał ramionami i cofa się między zawodnikami.",
        _=>"ZIELONE ŚWIATŁO · Czekaj na uniesienie taśmy. Możesz trzymać W / ↑, aby ruszyć po jej zwolnieniu."
    };
    public override void _Process(double delta)
    {
        UpdateRaceInstruments();UpdateSequelHud(delta);
        if(capturePath is not null&&captureFrame==5&&OS.GetCmdlineUserArgs().Contains("--capture-program"))
        {
            var scroll=content.FindChildren("*","ScrollContainer",true,false).OfType<ScrollContainer>().FirstOrDefault();
            if(scroll is not null&&content.FindChild("HeatCardsHeading",true,false) is Control title)scroll.ScrollVertical+=(int)(title.GlobalPosition.Y-scroll.GlobalPosition.Y);
        }
        if(capturePath is not null&&++captureFrame==(OS.GetCmdlineUserArgs().Contains("--capture-result")?90:35))
        {
            var error=GetViewport().GetTexture().GetImage().SavePng(capturePath);
            GD.Print("CAPTURE "+error+" "+capturePath);GetTree().Quit(error==Error.Ok?0:1);return;
        }
        if(smoke)
        {
            smokeFrame++;
            if(smokeFrame==2)
            {
                market!.GetRoot().GetFirstChild().Select(0);SelectMarket();
                if(!detail!.Text.Contains("Kontrakt:"))throw new Exception("Brak szczegółów wyceny.");
                var candidate=market.GetRoot().GetFirstChild();
                while(candidate is not null&&Ratings.From(world,marketRows[(long)candidate.GetMetadata(0)].RiderId).Age(2027) is not >21)candidate=candidate.GetNext();
                if(candidate is null)throw new Exception("Brak seniora do sprawdzenia rat.");
                candidate.Select(0);PlanContract();
                var contract=plannedContracts.Single();var scheduled=contract.Value.Quote.Installments(2027);
                ledger.Pay("contract-"+contract.Key,scheduled[0].Amount);ShowFinance();
                if(ledger.Liabilities!=contract.Value.Quote.Signing-scheduled[0].Amount)throw new Exception("Błędne raty w finansach.");
                GD.Print("SMOKE_CONTRACT_AND_INSTALLMENT_OK");
                ShowMatch();DoWork(TrackWork.Train);DoWork(TrackWork.Water);
                GD.Print("SMOKE_MARKET_DETAIL_AND_TRACK_COSTS_OK");GD.Print("SMOKE_MATCH_PAGE");
            }
            if(smokeFrame==3)
            {
                session.StartHeat();StartRace(true);
                if(view!.CameraMode!=2||view.UsesStartCamera)throw new Exception("Kamera nie jest za motocyklem od chwili kliknięcia.");
                for(int i=0;i<240;i++)session.Race!.Step();
                if(session.Race!.StartPhase!=StartPhase.GreenLight||session.Race.Bikes.Any(b=>b.Distance!=0))throw new Exception("Błąd oczekiwania na taśmę.");
                view!.ShowLivery();if(view.CameraMode!=3)throw new Exception("Brak podglądu kevlaru.");
                StartRace(true);if(view.CameraMode!=2||view.UsesStartCamera)throw new Exception("Kamera ręczna została przejęta przez procedurę startu.");
                GD.Print("SMOKE_START_GREEN_AND_KIT_CAMERA_OK");
                GD.Print("SMOKE_MANUAL_CAMERA_IMMEDIATE_OK");
                session.SkipHeat();running=false;SettleHeat();UpdateStats();GD.Print($"SMOKE_HEAT score={session.HomeScore}:{session.AwayScore}");
            }
            if(smokeFrame==4)
            {
                decimal before=ledger.Cash;
                foreach(var kind in Enum.GetValues<DuelDrill>())
                {
                    StartDuelPractice(kind);
                    if(!practice||view!.CameraMode!=2||view.UsesStartCamera)throw new Exception("Błędny start treningu walki.");
                    for(int i=0;i<90;i++)session.Race!.Step();running=false;
                }
                session.SkipHeat();SettleHeat();
                if(ledger.Cash!=before)throw new Exception("Trening walki obciążył budżet.");
                GD.Print("SMOKE_THREE_DUEL_DRILLS_AND_FREE_PRACTICE_OK");ShowFinance();GD.Print("SMOKE_FINANCE_PAGE");
            }
            if(smokeFrame==5){ShowMarket();GD.Print("SMOKE_ALL_PAGES_OK");GetTree().Quit();}
        }
        if(!running||session.Race is null)return;
        accumulator+=Math.Min(delta,.15);
        while(accumulator>=RaceSimulation.StepSeconds)
        {
            accumulator-=RaceSimulation.StepSeconds;
            double steer=(Input.IsPhysicalKeyPressed(Key.D)||Input.IsPhysicalKeyPressed(Key.Right)?1:0)-(Input.IsPhysicalKeyPressed(Key.A)||Input.IsPhysicalKeyPressed(Key.Left)?1:0);
            var control=manual?new RiderControl(ThrottlePressed()?1:0,keyboardSteering.Step(steer,RaceSimulation.StepSeconds),Input.IsPhysicalKeyPressed(Key.W)):null;
            session.Race.Step(controlledId,control);
            if(session.Race.NeedsRestart)
            {
                running=false;
                var incidentRace=session.Race;
                if(incidentRace.Bikes.Any(b=>b.Fell)){
                    GetTree().CreateTimer(SpeedwayMachine.FallDuration).Timeout+=()=>{
                        if(session.Race==incidentRace&&incidentRace.NeedsRestart&&GodotObject.IsInstanceValid(view)&&view!.IsVisibleInTree())
                            Notice(incidentRace.Incident+"\nWybierz jazd\u0119 lub ogl\u0105danie powt\u00f3rki.");
                    };
                    break;
                }
                Notice(session.Race.Incident+"\nPo zamknięciu komunikatu wybierz „Pojedź samodzielnie” lub „Oglądaj bieg”, aby wrócić pod taśmę.");
                break;
            }
            if(session.Race.Complete){session.Collect();SettleHeat();running=false;Callable.From(ShowHeatResult).CallDeferred();break;}
        }
        UpdateStats();
    }
}
