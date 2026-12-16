using Godot;
using Speedway.Core;

namespace Speedway.Game;

public partial class Main
{
    private Career? career;
    private RosterRegistry registry=null!;
    private bool careerMatch;
    private string savePath="";
    private string? loadError;
    private int managerPage;
    private string managerSearch="";
    private int managerFilter;
    private bool managerOnlyFree;
    private ReserveKind managerReserveKind;
    private bool managerBusy;
    bool PlayerIsHome=>career!.State.Fixtures.Single(x=>x.Id==career.State.ActiveFixtureId).HomeId==career.State.PlayerClubId;
    readonly bool handlingTest=OS.GetCmdlineUserArgs().Contains("--handling-test");
    void LoadCareer()
    {
        registry=RosterRegistry.Load(ProjectSettings.GlobalizePath("res://Data/rosters-2026.json"));
        savePath=ProjectSettings.GlobalizePath(handlingTest?"user://career-test.json":"user://career-2027.json");
        if(OS.GetCmdlineUserArgs().Contains("--manager-smoke")||OS.GetCmdlineUserArgs().Contains("--capture-manager"))
        {savePath=System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"../work/manager-preview.json"));return;}
        if(System.IO.File.Exists(savePath))
        {try{career=new(CareerFiles.Load(savePath));career.InitializeExperience(world);career.InitializeReplacementSi(world);RestoreHistory();}catch(Exception e){loadError=e.Message;}}
    }
    void SaveCareer()
    {if(career is not null)CareerFiles.Save(career.State,savePath);}
    void ManagerText(Control parent,string value,int size=14,Color? color=null)
    {var l=Text(value,size,color??Muted);l.AutowrapMode=TextServer.AutowrapMode.WordSmart;parent.AddChild(l);}
    static string LeagueName(League l)=>l==League.Pgee?"Ekstraliga":l==League.M2e?"Metalkas 2. Ekstraliga":"Krajowa Liga Żużlowa";
    Tree ManagerTable(Control parent,string[] names,int minimum=200)
    {
        var t=new Tree {Columns=names.Length,ColumnTitlesVisible=true,HideRoot=true,SelectMode=Tree.SelectModeEnum.Row,SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ExpandFill,CustomMinimumSize=new(0,minimum)};
        for(int i=0;i<names.Length;i++){t.SetColumnTitle(i,names[i]);t.SetColumnExpand(i,i==0);t.SetColumnCustomMinimumWidth(i,i==0?190:72);}
        parent.AddChild(t);t.CreateItem();return t;
    }
    TreeItem TableRow(Tree t,string[] values,string? id=null)
    {
        var row=t.CreateItem(t.GetRoot());if(id is not null)row.SetMetadata(0,id);
        for(int i=0;i<values.Length;i++){row.SetText(i,values[i]);row.SetTooltipText(i,values[i]);row.SetCustomColor(i,i==0?Ink:Muted);}return row;
    }
    HBoxContainer Buttons(Control parent)
    {var row=new HBoxContainer();row.AddThemeConstantOverride("separation",8);parent.AddChild(row);return row;}
    void ShowCareer()
    {
        if(managerBusy)return;
        if(career is null){ShowClubWizard();return;}
        if(!career.State.Started){ShowCareerMarket();return;}
        Clear(10);managerPage=0;
        Heading($"KARIERA {career.State.Year} / "+LeagueName(career.Player.League).ToUpperInvariant(),career.Player.Name,$"Rozegrane kolejki: {career.State.CompletedRound} · {SquadStatus()} · "+(career.WindowOpen?"OKNO TRANSFEROWE OTWARTE":"Rynek zamknięty · okna po 3., 6. i 9. kolejce"));
        ManagerNav();
        if(career.State.Year==2027 && career.State.RosterProjection is null)ManagerText(content,"Ten zapis ma bazę składów 2026. Aby rozpocząć z prognozą 2027, wybierz „Nowa kariera”.",12,Accent);
        var row=Buttons(content);
        foreach(var p in new[]{("Gotówka",career.Cash),("Zobowiązania",career.Liabilities),("Koszty dotychczas",career.Costs)})
        {var card=Card(row);card.AddChild(Text(p.Item1.ToUpperInvariant(),11,Muted));card.AddChild(Text(Money(p.Item2),23,Accent));}
        var next=Card(content);
        ManagerText(next,$"Play-off po {career.RegularRounds}. kolejce: półfinały {career.RegularRounds+1}/{career.RegularRounds+2}, finał {career.RegularRounds+3}/{career.RegularRounds+4}. Awansuje pierwsza czwórka.",12,Accent);
        if(career.State.ActiveFixtureId is not null)
        {next.AddChild(Text("Mecz w toku",20));next.AddChild(ActionButton("Wróć do panelu meczu",OpenManagerMatch,true));}
        else if(career.SeasonFinished)
        {
            next.AddChild(Text("Sezon zakończony",23,Accent));
            foreach(var league in Enum.GetValues<League>())ManagerText(next,LeagueName(league)+": mistrz — "+career.Champion(league));
            if(career.State.Year==2027)next.AddChild(ActionButton("Awans i okno transferowe 2028",OpenNextSeason,true));
        }
        else if(career.NextPlayerFixture is { } fixture)
        {
            next.AddChild(Text($"{fixture.Round}. kolejka · {fixture.Stage}",12,Accent));
            next.AddChild(Text(career.Club(fixture.HomeId).Name+"  —  "+career.Club(fixture.AwayId).Name,21));
            var actions=Buttons(next);actions.AddChild(ActionButton("Ustal skład",ShowLineupEditor));actions.AddChild(ActionButton("Zgłoś ZZ / ranking SI",ShowReplacementRegistration));actions.AddChild(ActionButton("Przejdź do meczu",OpenManagerMatch,true));
            if(fixture.HomeId==career.Player.Id)actions.AddChild(ActionButton("Przygotuj tor przed meczem",ShowBetweenMatchTrack));
        }
        else
        {next.AddChild(Text("Twój mecz w tej rundzie jest już rozliczony lub masz wolny termin.",17));next.AddChild(ActionButton("Rozegraj resztę kolejki i przejdź dalej",AdvanceManagerRound,true));}
        var table=ManagerTable(content,["Tabela "+LeagueName(career.Player.League),"M","Z","R","P","B","Pkt","+/−"],220);
        foreach(var s in career.Table(career.Player.League))
        {var item=TableRow(table,[career.Club(s.ClubId).Name,$"{s.Matches}",$"{s.Wins}",$"{s.Draws}",$"{s.Losses}",$"{s.Bonus}",$"{s.Points}",$"{s.For-s.Against:+0;-0;0}"]);if(s.ClubId=="player")item.SetCustomColor(0,Accent);}
        ManagerText(content,"Ostatnie transfery: "+string.Join(" · ",career.State.News.TakeLast(3).Select(n=>career.Profile(n.RiderId).Rider.Name+" → "+career.Club(n.ClubId).Name)),12);
        var bottom=Buttons(content);bottom.AddChild(ActionButton("Zapisz karierę",()=>{SaveCareer();Notice("Kariera zapisana. Gra zapisuje też automatycznie po decyzjach i zakończonych biegach.");}));
        bottom.AddChild(ActionButton("Stadion / prace między meczami",ShowBetweenMatchTrack));bottom.AddChild(ActionButton("Składy / założenia",ShowCareerRosters));bottom.AddChild(ActionButton("Nowa kariera",ConfirmNewCareer));UpdateStats();
    }
    string SquadStatus()
    {try{_=career!.LineupFor("player",true);return "Skład spełnia wymagania wariantu gry";}catch{return "Uzupełnij juniorów / krajowych / U24";}}
    void ManagerNav()
    {
        var nav=Buttons(content);nav.AddChild(ActionButton("Panel klubu",ShowCareer,managerPage==0));nav.AddChild(ActionButton("Kadra i statystyki",ShowCareerSquad,managerPage==1));
        nav.AddChild(ActionButton("Transfery",ShowCareerMarket,managerPage==2));nav.AddChild(ActionButton("Terminarz / tabele",ShowCareerFixtures,managerPage==3));nav.AddChild(ActionButton("Finanse",ShowCareerFinance,managerPage==4));
        nav.AddChild(ActionButton("Statystyki ligi",ShowLeagueStatistics,managerPage==5));
        nav.AddChild(ActionButton("Play-off",ShowPlayoffPlan,managerPage==6));
        nav.AddChild(ActionButton("Zawodnicy",AllRiders));
        if(managerPage!=0 && career is {State.Started:true} c){
            var route=Buttons(content);
            route.AddChild(ActionButton("← Wróć do klubu",ShowCareer));
            if(c.State.ActiveFixtureId!=null)route.AddChild(ActionButton("Wznów mecz →",OpenManagerMatch,true));
            else if(c.NextPlayerFixture is {} f){
                route.AddChild(ActionButton("Przejdź do meczu →",OpenManagerMatch,true));
                route.AddChild(Text($"{f.Round}. kolejka   •   "+c.Club(f.HomeId).Name+" – "+c.Club(f.AwayId).Name,13,Muted));
            }else route.AddChild(ActionButton("Rozliczenie kolejki →",ShowCareer,true));
        }
    }
    void ConfirmNewCareer()
    {
        var d=new ConfirmationDialog {Title="Nowa kariera",DialogText="Rozpoczęcie nowej kariery zastąpi aktualny zapis. Kontynuować?"};AddChild(d);d.Confirmed+=()=>{career=null;loadError=null;ShowClubWizard();d.QueueFree();};d.Canceled+=d.QueueFree;d.PopupCentered();
    }
    void ShowClubWizard()
    {
        Clear(10);Heading("KREATOR / 1 Z 3","Załóż własny klub","Dołączasz jako dodatkowy klub KLŻ. Wybierz tożsamość i budżet, a następnie skompletuj kadrę na alternatywny sezon 2027.");
        if(loadError is not null)ManagerText(content,"Nie odczytano istniejącego zapisu: "+loadError+". Oryginał i kopia .bak pozostają na dysku. Nowy klub zapisze nową karierę.",14,new Color("f1bc86"));
        var box=Card(content);box.AddChild(Text("Nazwa klubu",14));var name=new LineEdit {Text="KS Fioletowe Wilki",MaxLength=42};box.AddChild(name);
        var row=Buttons(box);row.AddChild(Text("Barwa główna",14));var primary=new ColorPickerButton {Color=new("5421a0"),CustomMinimumSize=new(90,44),EditAlpha=false};row.AddChild(primary);
        row.AddChild(Text("Barwa uzupełniająca",14));var secondary=new ColorPickerButton {Color=new("ffd247"),CustomMinimumSize=new(90,44),EditAlpha=false};row.AddChild(secondary);
        ManagerText(box,"Wybrane barwy trafią na kevlary Twojego zespołu. Kolory kasków nadal wynikają z pól startowych.");
        box.AddChild(Text("Kapitał na pierwszy sezon",14));var budget=new OptionButton();foreach(string value in new[]{"3 500 000 zł · wymagająco","5 000 000 zł · standard","7 000 000 zł · spokojny start"})budget.AddItem(value);budget.Select(1);box.AddChild(budget);
        ManagerText(box,"Z budżetu pokrywasz podpisy, punktowe, sztab, stadion i prace torowe. Bilety oraz sponsorzy przynoszą późniejsze wpływy. Wszystkie kwoty to estymacje gry.");
        box.AddChild(ActionButton("Dalej: rynek i budowanie drużyny",()=>
        {
            career=Career.Create(world,registry,name.Text,primary.Color.ToHtml(false),secondary.Color.ToHtml(false),new decimal[]{3_500_000,5_000_000,7_000_000}[budget.Selected]);SaveCareer();ShowCareerMarket();
        },true));
        var info=Card(content);info.AddChild(Text("Co czeka Cię w tym sezonie",20));
        ManagerText(info,"PGEE ma zamknięte kadry z prognozy PoBandzie na 2027. Pozostała wspólna pula służy budowie M2E, następnie KLŻ. Niższe ligi nie zachowują dawnych składów. Po każdym Twoim zakupie zawodnika kupuje też rywal KLŻ; pozostałe miejsca rywali zapełnią się przy rozpoczęciu sezonu. W oknach konkurują kluby obu niższych lig.");
        ManagerText(info,"Zaczynasz z dwoma fikcyjnymi wychowankami szkółki: 500 zł za start, bez podpisu i punktowego. Junior pozyskany z innego klubu ma zwykły kontrakt. Dla rzeczywistych klubów status miejscowej szkółki jest oznaczonym założeniem gry.");
        ManagerText(info,"Baza: pełny rejestr PZM 500cc z 15.10.2026 i statystyki ligowe 2025–2026. Status krajowego w karierze jest założeniem na podstawie FMN; nie stanowi audytu obywatelstw.");
    }
    void OpenNextSeason()
    {
        var next=career!.Open2028Market();
        string archive=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(savePath)!,"sezon-2027-archiwum.json");
        if(System.IO.File.Exists(archive))archive=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(savePath)!,$"sezon-2027-{DateTime.Now:yyyyMMdd-HHmmss-fff}.json");
        CareerFiles.Save(career.State,archive);
        CareerFiles.Save(next.State,savePath);
        career=next;careerMatch=false;ShowCareerMarket();
    }
    void ShowFirstLeagueBoard()
    {
        var popup=ManagerPopup("Pierwsza liga 2028",out var box);
        foreach(var club in career!.State.Clubs.Where(c=>c.League==League.M2e)){
            var venue=ClubVenues.Track(club.Id,career.State.Seed);
            var profile=ClubVenues.Find(club.Id);
            ManagerText(box,club.Name,20,Accent);
            ManagerText(box,string.Join(" • ",career.Squad(club.Id).Select(p=>p.Rider.Name)));
            ManagerText(box,$"Tor {venue.Length:0.#} m • szerokość prostej {venue.Width:0.#} m • łuki {venue.BendWidth:0.#} / {venue.SecondBendWidth:0.#} m • twardość modelu {profile?.Hardness??.82:P0}",13);
            if(profile!=null)ManagerText(box,$"Nachylenie modelu {profile.Banking:P1} • {(profile.DampPatches?"lokalne wilgotne fragmenty":"równomierniejsza wilgotność")} • {profile.DimensionsUrl}",12);
        }
        ManagerText(box,"Geometria rzeczywistych obiektów pochodzi z kart stadionowych. Twardość, tempo wysychania i kieszenie wilgoci to parametry symulacji. Stadion Krzyżaków jest fikcyjny.",13);
        ManagerText(box,"Ruchy w oknie",18,Accent);
        foreach(var n in career.State.News.TakeLast(40))ManagerText(box,career.Club(n.ClubId).Name+" — "+career.Profile(n.RiderId).Rider.Name);
        popup.PopupCentered();
    }
    void ShowCareerMarket()
    {
        if(career is null){ShowClubWizard();return;}
        Clear(12);managerPage=2;
        Heading(career.State.Year==2028?"RYNEK TRANSFEROWY 2028":career.State.Started?"RYNEK TRANSFEROWY":"KREATOR / 2 Z 3",career.State.Started?"Wzmocnij swój skład":"Zbuduj drużynę",$"Rynek: {career.TransferMarket.Count()} · wolni: {career.FreeAgents.Count()} · kadra {career.Squad("player").Count()}/12 · gotówka {Money(career.Cash)} · zobowiązania {Money(career.Liabilities)}");
        if(career.State.Started)ManagerNav();
        else content.AddChild(ActionButton("Finanse / pożyczka sezonowa",ShowCareerFinance));
        if(career.State.Year==2028)content.AddChild(ActionButton("I liga • potwierdzone składy i stadiony",ShowFirstLeagueBoard));
        var filters=Buttons(content);var search=new LineEdit {Text=managerSearch,PlaceholderText="Nazwisko, poprzedni klub…",SizeFlagsHorizontal=SizeFlags.ExpandFill};filters.AddChild(search);
        var filter=new OptionButton();foreach(var label in new[]{"Wszyscy","Krajowy (założenie gry)","Junior U21","U24","Senior > U21"})filter.AddItem(label);filter.Select(managerFilter);filters.AddChild(filter);
        var freeOnly=new CheckBox{Text="Tylko wolni",ButtonPressed=managerOnlyFree};filters.AddChild(freeOnly);
        var table=ManagerTable(content,["Zawodnik","Aktualny klub","Wiek","Rola*","Siła*","KSM baz.","Podpis*","Za pkt*"],270);table.SetColumnCustomMinimumWidth(1,180);
        var description=new RichTextLabel {BbcodeEnabled=true,FitContent=true,CustomMinimumSize=new(0,92)};content.AddChild(description);
        void Populate()
        {
            table.Clear();table.CreateItem();int count=0;
            foreach(var p in (managerOnlyFree?career.FreeAgents:career.TransferMarket).OrderByDescending(x=>x.Rider.Ability).ThenBy(x=>x.Rider.Name))
            {
                var r=p.Rider;int age=r.Age(career.State.Year)!.Value;
                if(managerFilter==1&&!r.IsDomestic("POL")||managerFilter==2&&age>21||managerFilter==3&&age>24||managerFilter==4&&age<=21)continue;
                if(managerSearch.Length>0&&Polish.CompareInfo.IndexOf(r.Name+" "+p.RegisteredClub,managerSearch,System.Globalization.CompareOptions.IgnoreCase|System.Globalization.CompareOptions.IgnoreNonSpace)<0)continue;
                var owner=career.State.Contracts.FirstOrDefault(x=>x.RiderId==r.Id);var q=career.Quote(r.Id);TableRow(table,[r.Name,owner is null?"Wolny":career.Club(owner.ClubId).Name,$"{age}",Role(r),$"{r.Ability:0}",p.HistoricalKsm?.ToString("0.00")??"—",Money(q.Signing),Money(q.PerPoint)],r.Id);count++;
            }
            description.Text=$"[color=#d3e378]{count} dostępnych[/color] · "+(career.WindowOpen?"Możesz podpisywać kontrakty.":"Okno zamknięte. Kolejne po 3., 6. lub 9. kolejce.")+"\nWybierz zawodnika, żeby sprawdzić profil i prognozę kosztów.";
        }
        search.TextChanged+=value=>{managerSearch=value;Populate();};filter.ItemSelected+=value=>{managerFilter=(int)value;Populate();};freeOnly.Toggled+=value=>{managerOnlyFree=value;Populate();};
        table.ItemSelected+=()=>{string id=(string)table.GetSelected().GetMetadata(0);var p=career.Profile(id);var q=career.Quote(id);description.Text=$"[b]{p.Rider.Name}[/b] · rejestr 2026: {p.RegisteredClub}\n{p.HistoricalBasis} · KSM = 4 × (pkt + bonusy) / starty w lidze źródłowej; bez przeliczania między ligami.\nPodpis {Money(q.Signing)} w 4 ratach + {Money(q.PerPoint)}/pkt i bonus. Prognoza 90+8: {Money(q.Forecast(90,8))}.\nKraj / role*: {p.Rider.Nationality} / {Role(p.Rider)}. * Status krajowego i siła to założenia gry.";};
        var actions=Buttons(content);var buy=ActionButton("Pozyskaj zawodnika",()=>
        {var item=table.GetSelected()??throw new InvalidOperationException("Wybierz zawodnika.");string id=(string)item.GetMetadata(0);int previousMoves=career.State.News.Count;career.Buy(id);SaveCareer();ShowCareerMarket();Notice("Podpisano kontrakt: "+career.Profile(id).Rider.Name+".\n"+string.Join("\n",career.State.News.Skip(previousMoves).Where(n=>!n.Player).Select(n=>career.Club(n.ClubId).Name+" — "+career.Profile(n.RiderId).Rider.Name)));},true);buy.Disabled=!career.WindowOpen;actions.AddChild(buy);
        actions.AddChild(ActionButton("Profil zawodnika",()=>{var item=table.GetSelected()??throw new InvalidOperationException("Wybierz zawodnika.");ShowRiderProfile((string)item.GetMetadata(0));}));
        if(!career.State.Started)
        {
            actions.AddChild(ActionButton("Uzupełnij legalną siódemkę",()=>{FillManagerSquad();SaveCareer();ShowCareerMarket();Notice("Uzupełniono podstawową siódemkę. Możesz dobrać rezerwowego U24 i zapasowego juniora. Każdy zakup wywołał jeden ruch konkurencji.");}));
            actions.AddChild(ActionButton("Dalej: sprawdzenie składu",ShowCareerReview));
        }
        else actions.AddChild(ActionButton("Twoja kadra",ShowCareerSquad));
        ManagerText(content,"* Tylko własny wychowanek U21: 500 zł za bieg, bez podpisu i punktowego. Pozostali juniorzy: podpis + punktowe według siły. Minimum: 5 miejsc seniorskich z U24, 2 krajowych juniorów i 4 krajowych w siódemce. Warto mieć 9–10 zawodników.",12);
        ManagerText(content,career.State.Year==2028&&!career.State.Started?"Ekstraliga zakończyła wybór. Wybierz wolnego zawodnika. Następnie kluby I ligi uzupełniają kadry. KLŻ wybiera na końcu.":"Pełny rynek pokazuje także seniorów i juniorów zatrudnionych w M2E/KLŻ, np. Smektałę. Transfer wymaga zabezpieczenia legalnego składu sprzedającego. Kadry PGEE są zamknięte. Lider M2E żąda około 600 tys. za podpis i 6 tys. za punkt, także przy ofercie z KLŻ (estymacja gry).",12);
        Populate();UpdateStats();
    }
    string Role(Rider r)=>r.Age(career?.State.Year??2027)<=21?"U21 / U24":r.Age(career?.State.Year??2027)<=24?"U24":"Senior";
    void FillManagerSquad()
    {for(int i=0;i<8;i++){string? id=career!.SuggestedPurchase();if(id is null)return;career.Buy(id);}throw new InvalidOperationException("Uzupełnij kadrę ręcznie.");}
    void ShowCareerReview()
    {
        var lineup=career!.LineupFor("player",true);
        Clear(13);Heading("KREATOR / 3 Z 3",$"Gotowi na sezon {career.State.Year}?","Sprawdź podstawowy skład i margines finansowy. Możesz zmieniać zgłoszoną ósemkę przed każdym meczem.");
        var box=Card(content);box.AddChild(Text(career.Player.Name,25,Accent));
        foreach(var e in lineup.Entries)box.AddChild(Text($"{e.Number}. {e.Rider.Name} · {Role(e.Rider)} · {e.Rider.Nationality}*",16));
        ManagerText(box,$"Podpisy i inne zobowiązania: {Money(career.Liabilities)} · gotówka: {Money(career.Cash)}\nPrognoza pełnego sezonu: {Money(career.ForecastSeason)} (orientacyjne starty i punktowe, bez przyszłych wpływów).\n* Uprawnienia krajowego są założeniem scenariusza; składy sprawdza silnik zasad 2026 z wiekiem na 2027.");
        var actions=Buttons(content);actions.AddChild(ActionButton("Wróć po wzmocnienia",ShowCareerMarket));actions.AddChild(ActionButton($"Rozpocznij sezon {career.State.Year}",()=>{career.StartSeason();SaveCareer();ShowCareer();},true));
    }
    void ShowCareerSquad()
    {
        Clear(11);managerPage=1;Heading("KADRA / STATYSTYKI",career!.Player.Name,"Wyniki kariery są oddzielone od danych bazowych 2025–2026. Średnie zawierają bonusy; KSM nie jest oceną siły.");ManagerNav();
        var table=ManagerTable(content,["Zawodnik","Rola","M","Biegi","Pkt+B","Śr.","Dom","Wyjazd","Silniki / stan","Zdrowie"],260);
        foreach(var p in career.Squad("player").OrderByDescending(x=>x.Rider.Ability))
        {
            var s=career.Stats(p.Rider.Id);int injury=career.InjuryRemaining(p.Rider.Id);
            TableRow(table,[p.Rider.Name,Role(p.Rider)+(p.AcademyClubId=="player"?" / wych.":""),$"{s.Matches}",$"{s.Starts}",$"{s.Points}+{s.Bonuses}",$"{s.Average:0.000}",$"{s.HomeAverage:0.000}",$"{s.AwayAverage:0.000}",$"{career.EnginesFor(p.Rider.Id).Count()} / {career.RaceEngine(p.Rider.Id)?.Condition:0}%",injury>0?$"{injury} meczów przerwy":"Zdrowy"],p.Rider.Id);
        }
        var row=Buttons(content);row.AddChild(ActionButton("Profil i forma",()=>{var item=table.GetSelected()??throw new InvalidOperationException("Wybierz zawodnika.");ShowRiderProfile((string)item.GetMetadata(0));}));
        table.ItemActivated+=()=>ShowRiderProfile((string)table.GetSelected().GetMetadata(0));
        if(career.State.ActiveFixtureId is null)row.AddChild(ActionButton("Edytuj skład na mecz",ShowLineupEditor,true));row.AddChild(ActionButton("Szukaj wzmocnień",ShowCareerMarket));
        if(career.State.ActiveFixtureId is null&&career.NextPlayerFixture is not null)row.AddChild(ActionButton("Zastępstwo zawodnika / ZZ",ShowReplacementRegistration));
        var development=Buttons(content);development.AddChild(ActionButton("Treningi i silniki",()=>ShowCareerDevelopment(table.GetSelected() is {} item?(string)item.GetMetadata(0):null),true));
        development.AddChild(ActionButton("Szkółka / junior za 50 000 zł",()=>{var rider=career.PromoteAcademy();SaveCareer();ShowCareerSquad();Notice("Do kadry dołączył fikcyjny wychowanek: "+rider.Name+". Szkolenie: 50 tys. zł. Kontrakt: 500 zł za start, bez podpisu i punktowego.");}));
        ManagerText(content,"KSM bazowe ma sezon i ligę źródłową w profilu. KSM bieżące = 4 × średnia w karierze. Brak startów oznacza brak KSM, a nie zerową umiejętność.");
    }
    void ShowRiderProfile(string id)
    {
        var p=career!.Profile(id);var r=p.Rider;var s=career.Stats(id);var q=career.State.Contracts.FirstOrDefault(x=>x.RiderId==id)?.Quote??career.Quote(id);
        var gain=career.Development(id);
        var home=career.Experience(id,career.Player.Id);string experience=$"Tor Twojego klubu: {home?.Laps??0:0.0} okrążeń doświadczenia · znajomość warunków {career.TrackKnowledge(id,career.Player.Id,career.HomeTrackState()):P0}.\n";
        HistoryPanel(id,experience+$"{r.Name} · {r.Age(career.State.Year)} lat · {Role(r)}\nSiła {r.Ability:0.00}/100, start {r.StartSkill:0.00}, dystans {r.DistanceSkill:0.00} (estymacje, nie dane GuruStats).\nRozwój z treningów: +{gain.Ability:0.00} siła / +{gain.Start:0.00} start / +{gain.Distance:0.00} dystans.\nSilniki w sezonie: {career.EnginesFor(id).Count()} · stan wybranego {career.RaceEngine(id)?.Condition:0}%.\n\nBaza KSM: {p.HistoricalKsm?.ToString("0.00")??"brak"} · {p.HistoricalBasis}\nKariera: {s.Matches} meczów, {s.Starts} biegów, {s.Points}+{s.Bonuses} pkt, {s.Wins} zwycięstw.\nŚrednia {s.Average:0.000} · KSM kariery {(s.Starts>0?(4*s.Average).ToString("0.00"):"brak")}\nOstatnie mecze: {s.LastPoints}\n\nPodpis {Money(q.Signing)} / 4 raty · punktowe {Money(q.PerPoint)} (także bonusy) · za start {Money(q.PerStart)}.\nSzkółka: {(p.AcademyClubId is null?"brak ustalenia":career.Club(p.AcademyClubId).Name)} · {p.AcademyEvidence}.\n\nRejestr 2026: {p.RegisteredClub} · {p.SourceDate}.\nFMN {r.Federation}; kraj scenariusza {r.Nationality} jest założeniem obywatelstwa.\n{p.SourceUrl}");
    }
    void ShowLineupEditor()
    {
        if(career!.State.ActiveFixtureId is not null)throw new InvalidOperationException("W trakcie meczu używaj zmian w zgłoszonej ósemce.");
        var popup=new Window {Title="Skład na najbliższy mecz",Size=new(700,650),Transient=true};AddChild(popup);popup.CloseRequested+=popup.QueueFree;
        var box=new VBoxContainer();box.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);popup.AddChild(box);
        ManagerText(box,"Numery 9–13: seniorzy z U24. 14–15: krajowi U21. 16: opcjonalny U24. Na wyjeździe numery zostaną przesunięte do 1–8. Kontuzjowanego seniora najpierw zgłoś jako ZZ w panelu rankingu SI.");
        var riders=career.Squad("player").ToArray();var options=new List<OptionButton>();
        string[] selected=[];try{selected=career.LineupFor("player",true).Entries.Select(x=>x.Rider.Id).ToArray();}catch{}
        for(int i=0;i<8;i++)
        {
            var row=Buttons(box);row.AddChild(Text((i+9)+". ",17));var o=new OptionButton {SizeFlagsHorizontal=SizeFlags.ExpandFill};row.AddChild(o);o.AddItem("— nie zgłaszaj (tylko 16)");
            foreach(var p in riders)o.AddItem(p.Rider.Name+" · "+Role(p.Rider)+" · "+p.Rider.Nationality+(p.Rider.Id==career.State.PlayerReplacementRiderId?" · ZZ":career.IsInjured(p.Rider.Id)?" · kontuzja":""));
            if(i<selected.Length)o.Select(Array.FindIndex(riders,x=>x.Rider.Id==selected[i])+1);options.Add(o);
        }
        void Confirm(bool play){var ids=options.Select((o,i)=>(o,i)).Where(x=>x.o.Selected>0||x.i<7).Select(x=>x.o.Selected<=0?throw new InvalidOperationException("Uzupełnij podstawową siódemkę."):riders[x.o.Selected-1].Rider.Id).ToArray();career.SetLineup(ids);SaveCareer();popup.QueueFree();if(play)OpenManagerMatch();else ShowCareer();}
        ManagerText(box,"Po zapisaniu możesz od razu przejść do programu meczu albo wrócić do panelu klubu.",14,Accent);
        var exits=Buttons(box);
        exits.AddChild(ActionButton("Anuluj",popup.QueueFree));
        exits.AddChild(ActionButton("Zapisz i wróć do klubu",()=>Confirm(false)));
        if(career.NextPlayerFixture!=null)exits.AddChild(ActionButton("Zapisz i przejdź do meczu →",()=>Confirm(true),true));
        popup.PopupCentered();
    }
}
