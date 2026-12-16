using Godot;
using Speedway.Core;

namespace Speedway.Game;

public partial class Main
{
    void ShowCareerFixtures()
    {
        Clear(14);managerPage=3;Heading("SEZON / TERMINARZ I TABELE","Każdy punkt ma znaczenie","Runda zasadnicza: mecz i rewanż, bonus za dwumecz. KLŻ: następnie półfinały i finał. Tabele PGEE/M2E są dostępne poniżej.");ManagerNav();
        var league=new OptionButton();foreach(var l in Enum.GetValues<League>())league.AddItem(LeagueName(l));league.Select((int)career!.Player.League);content.AddChild(league);
        var standings=ManagerTable(content,["Klub","M","Z","R","P","B","Pkt","Biegowe"],200);
        var fixtures=ManagerTable(content,["Kolejka / etap","Gospodarze","Wynik","Goście"],210);fixtures.SetColumnExpand(1,true);fixtures.SetColumnExpand(3,true);
        void Populate()
        {
            standings.Clear();standings.CreateItem();fixtures.Clear();fixtures.CreateItem();
            foreach(var s in career!.Table((League)league.Selected))TableRow(standings,[career.Club(s.ClubId).Name,$"{s.Matches}",$"{s.Wins}",$"{s.Draws}",$"{s.Losses}",$"{s.Bonus}",$"{s.Points}",$"{s.For}:{s.Against}"]);
            foreach(var f in career.State.Fixtures.Where(x=>x.League==(League)league.Selected).OrderBy(x=>x.Round))
            {
                var result=career.State.Matches.FirstOrDefault(x=>x.FixtureId==f.Id);
                string score=result is null?"—":$"{result.Heats.Sum(x=>x.Home)}:{result.Heats.Sum(x=>x.Away)}";
                var row=TableRow(fixtures,[$"{f.Round} · {f.Stage}",career.Club(f.HomeId).Name,score,career.Club(f.AwayId).Name],f.Id);
                if(f.HomeId=="player"||f.AwayId=="player")row.SetCustomColor(0,Accent);
            }
        }
        league.ItemSelected+=_=>Populate();Populate();
        content.AddChild(ActionButton("Program wybranego rozegranego meczu",()=>{var item=fixtures.GetSelected()??throw new InvalidOperationException("Wybierz spotkanie.");string id=(string)item.GetMetadata(0);var m=career!.State.Matches.FirstOrDefault(x=>x.FixtureId==id)??throw new InvalidOperationException("Mecz nie został jeszcze rozegrany.");ShowManagerProgram(m);}));
        ManagerText(content,"PGEE/M2E: w tej wersji uproszczony play-off pierwszej czwórki, bez play-down, baraży i awansów. Remis dwumeczu play-off rozstrzyga miejsce po rundzie zasadniczej (reguła gry). Tabela: punkty, bezpośrednia minitabela, różnica biegowa.",12);
    }
    void ShowCareerFinance()
    {
        Clear(15);managerPage=4;Heading("PŁYNNOŚĆ / KONTRAKTY","Finanse klubu","Podpis: pierwsza rata przy zawarciu, pozostałe przy rozliczeniu kolejek 1, 5 i 9. Kontrakty zawarte później nadrabiają raty do końca sezonu (reguła gry).");ManagerNav();
        var cards=Buttons(content);foreach(var pair in new[]{("Gotówka",career!.Cash),("Zobowiązania",career.Liabilities),("Przychody",career.State.Incomes.Sum(x=>x.Amount)),("Koszty",career.Costs)})
        {var box=Card(cards);box.AddChild(Text(pair.Item1,12,Muted));box.AddChild(Text(Money(pair.Item2),21,Accent));}
        ManagerText(content,$"Pożyczka sezonowa • odsetki {Career.SeasonLoanRate:P0} • pozostało do spłaty {Money(career.LoanBalance)}. Spłata po ostatniej kolejce play-off do wysokości gotówki klubu.",14);
        if (!career.SeasonFinished)
        {
            var loanRow=Buttons(content);
            var amount=new SpinBox {CustomMinimumSize=new(170,0),MinValue=1,MaxValue=100_000_000,AllowGreater=true,Step=1,Value=(double)Math.Max(1,decimal.Ceiling(800_000-career.AvailableBudget)),Suffix="zł"};
            loanRow.AddChild(amount);
            var borrow=ActionButton("",()=>{amount.Apply();career.BorrowForSeason((decimal)amount.Value);SaveCareer();ShowCareerFinance();});
            loanRow.AddChild(borrow);
            void PreviewLoan(double value) => borrow.Text=$"Pożycz • do zwrotu {Money((decimal)value+Career.LoanInterest((decimal)value))}";
            amount.ValueChanged+=PreviewLoan;PreviewLoan(amount.Value);
        }
        var t=ManagerTable(content,["Kontrakt / operacja","Koszt","Zapłacono","Pozostało"],290);
        foreach(var e in career.State.Expenses)TableRow(t,[e.Description,Money(e.Cost),Money(e.Paid),Money(e.Cost-e.Paid)],e.Id);
        var row=Buttons(content);row.AddChild(ActionButton("Zapłać następną ratę wybranej pozycji",()=>
        {var selected=t.GetSelected()??throw new InvalidOperationException("Wybierz pozycję.");var e=career.State.Expenses.Single(x=>x.Id==(string)selected.GetMetadata(0));decimal amount=Math.Min(e.Cost-e.Paid,e.Id.StartsWith("sign-")?e.Cost/4:e.Cost-e.Paid);career.Pay(e.Id,amount);SaveCareer();ShowCareerFinance();},true));
        if(career.State.Year==2028)ManagerText(content,"Awans: 1,1 mln zł z praw TV i od sponsora ligi łącznie, 2,5 mln zł od sponsora klubowego."+ (career.State.Incomes.Any(i=>i.Id=="cardhorizon-2028")?" Dodatkowo 1,2 mln zł od CardHorizon.":"")+" Kwoty na 2028 są prognozą scenariusza.",13);
        var audience=career.RevenueForecast();
        ManagerText(content,$"Prognoza meczu u siebie: {audience.Attendance} kibiców, w tym {audience.Loyal} stałych · bilet {Money(audience.TicketPrice)} · bilety {Money(audience.Tickets)} · sponsor meczu {Money(audience.MatchSponsor)}. Transza po kolejce: {Money(audience.RoundSponsor)}.",15,Accent);
        row.AddChild(ActionButton("Przychody / założenia kosztów",()=>Notice("Kibice: stała baza 1 000 osób + frekwencja zależna od ostatnich pięciu wyników i miejsca w tabeli. Prognoza widowni jest ustalana przed meczem; wpływy trafiają do klubu po spotkaniu u siebie. Sponsor meczu i transza po kolejce rosną z wynikami; zwycięstwo u siebie dodaje 10 tys. zł premii.\nKoszty: sztab/toromistrz/administracja 420 tys. za sezon; mecz u siebie 48 tys. stadion/ochrona/medycy + 12 tys. tor i sędziowanie; wyjazd 18 tys.\n\nPodpis i punktowe zależą od zawodnika. Bonusy są płatne. Treningi i sprzęt rozliczane osobno. To estymacje balansu, a nie rzeczywiste budżety klubów.\n\nPrzychody:\n"+string.Join("\n",career.State.Incomes.TakeLast(16).Select(x=>x.Description+": "+Money(x.Amount))))));
        ManagerText(content,$"Prognoza sezonu: {Money(career.ForecastSeason)}. To porównanie kontraktów przy umownych 90 pkt seniora / 40 pkt juniora i 8 bonusach, plus 1 mln kosztów operacyjnych. Nie jest gwarancją wyniku ani salda. Niezapłacona część kosztu pozostaje zobowiązaniem.",12);
    }
    string ManagerMatchNames()
    {var f=career!.State.Fixtures.Single(x=>x.Id==career.State.ActiveFixtureId);return career.Club(f.HomeId).Name+" — "+career.Club(f.AwayId).Name;}
    void ApplyCareerKits()
    {
        var f=career!.State.Fixtures.Single(x=>x.Id==career.State.ActiveFixtureId);
        TeamKit Kit(string id)=>ClubVenues.Kit(career.Club(id));
        view!.HomeKit=Kit(f.HomeId);view.AwayKit=Kit(f.AwayId);
    }
    void OpenManagerMatch()
    {
        if(career!.State.ActiveFixtureId is null||!careerMatch)session=career.BeginMatch();
        practice=false;careerMatch=true;SaveCareer();ShowManagerProgram(null,true);
    }
    void FinishManagerMatch()
    {career!.FinishPlayerMatch(session);SaveCareer();careerMatch=false;ShowCareer();}
    async void AdvanceManagerRound()
    {
        if(managerBusy)return;managerBusy=true;
        Clear(10);Heading("SYMULACJA KOLEJKI","Trwają pozostałe mecze","Wszystkie biegi korzystają z tego samego modelu jazdy. Po rozliczeniu pojawią się wyniki, wpływy i ewentualne okno transferowe.");
        var progress=Text("Rozliczanie spotkań…",22,Accent);content.AddChild(progress);
        try{await System.Threading.Tasks.Task.Run(()=>career!.CompleteRound((done,total)=>Callable.From(()=>{if(IsInstanceValid(progress))progress.Text=$"Zakończone mecze: {done} / {total}";}).CallDeferred()));SaveCareer();}
        catch(Exception e){Notice(e.Message);}
        finally{managerBusy=false;ShowCareer();}
    }
    Window ManagerPopup(string title,out VBoxContainer box,int width=1080,int height=740)
    {
        var popup=new Window {Title=title,Size=new(width,height),Transient=true};AddChild(popup);popup.CloseRequested+=popup.QueueFree;
        var scroll=new ScrollContainer();scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);popup.AddChild(scroll);
        box=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new(width-32,0)};box.AddThemeConstantOverride("separation",10);scroll.AddChild(box);return popup;
    }
    void ShowManagerChanges()
    {
        if(session.Finished)throw new InvalidOperationException("Mecz jest zakończony.");
        if(session.Race is {Complete:false})throw new InvalidOperationException("Zakończ obecny bieg; zmiany dotyczą następnego startu.");
        var popup=ManagerPopup("Zmiany taktyczne i nominacje",out var box,1080,760);
        popup.CloseRequested+=()=>ShowManagerProgram(null,true);
        box.AddChild(Text($"Przed biegiem {session.Heat} · {session.HomeScore}:{session.AwayScore}",24,Accent));
        var lineup=PlayerIsHome?session.Home:session.Away;var gates=session.Preview(session.Heat).Where(x=>(x.Number>=9)==PlayerIsHome).ToArray();
        int deficit=PlayerIsHome?session.AwayScore-session.HomeScore:session.HomeScore-session.AwayScore;
        ManagerText(box,$"Strata: {Math.Max(0,deficit)} pkt · "+(session.Heat>=3&&deficit>=6?"RT dostępna — wybierz uprawnionego zawodnika.":"RT wymaga III biegu i straty co najmniej 6 pkt.")+" RZ uwzględnia numery, wiek i dostępne starty. Kafle pokazują wyłącznie legalne zmiany.");
        foreach(var c in session.Changes.Where(x=>x.Heat==session.Heat&&(x.OriginalNumber>=9)==PlayerIsHome))
            ManagerText(box,$"ZATWIERDZONO {ReserveName(c.Kind)}: {lineup.At(c.OriginalNumber).Name} → {lineup.At(c.RiderNumber).Name}"+(c.Medical?" · zastępstwo po kontuzji":""),16,Accent);
        if(managerReserveKind==ReserveKind.Tactical&&(session.Heat<3||deficit<6))managerReserveKind=ReserveKind.Ordinary;
        var kinds=Buttons(box);
        foreach(var value in Enum.GetValues<ReserveKind>())
        {var kind=value;var button=ActionButton(kind==ReserveKind.Ordinary?"Rezerwy zwykłe / RZ":kind==ReserveKind.Tactical?"Rezerwy taktyczne / RT":"Zastępstwo zawodnika / ZZ",()=>{managerReserveKind=kind;popup.QueueFree();ShowManagerChanges();},managerReserveKind==kind);button.Disabled=kind==ReserveKind.Tactical&&(session.Heat<3||deficit<6)||kind==ReserveKind.Replacing&&(!gates.Any(g=>session.IsReplacement(g.OriginalNumber))||session.Heat==2||session.Heat>13);kinds.AddChild(button);}
        if(managerReserveKind==ReserveKind.Replacing)ManagerText(box,"WYBIERZ JEDNEGO Z DOSTĘPNYCH KOLEGÓW · każdy może pojechać tylko jedną ZZ. Wykorzystali: "+(string.Join(", ",lineup.Entries.Where(e=>session.ReserveStarts(e.Number,ReserveKind.Replacing)>0).Select(e=>$"#{e.Number} {e.Rider.Name}")) is {Length:>0} usedZz?usedZz:"jeszcze nikt")+". Partner tabelowy nie może zastąpić ZZ w tym samym biegu.",16,Accent);
        var fields=Buttons(box);
        foreach(var gate in gates)
        {
            var card=Card(fields);card.CustomMinimumSize=new(450,0);
            card.AddChild(Text($"POLE {gate.Gate} / #{gate.Number}",16,Accent));
            card.AddChild(Text(lineup.At(gate.Number).Name,21));
            int starts=session.CountedStarts(gate.Number);
            ManagerText(card,$"{session.Points[gate.Number]} pkt + {session.Bonuses[gate.Number]} bonusów · {starts} startów"+(gate.Number!=gate.OriginalNumber?$" · jedzie za #{gate.OriginalNumber}":""));
            var choices=session.ReserveChoices(gate.OriginalNumber).Where(x=>x.Kind==managerReserveKind).ToArray();var legal=choices.Where(x=>x.Legal).ToArray();
            if(legal.Length==0)ManagerText(card,"Brak legalnej rezerwy w zgłoszonej ósemce.");
            foreach(var choice in legal.OrderBy(x=>x.Kind).ThenByDescending(x=>lineup.At(x.Number).Ability))
            {
                var c=choice;int used=session.CountedStarts(c.Number);
                string kind=ReserveName(c.Kind);int rt=session.ReserveStarts(c.Number,ReserveKind.Tactical),zz=session.ReserveStarts(c.Number,ReserveKind.Replacing);
                card.AddChild(ActionButton($"{kind} · #{c.Number} {lineup.At(c.Number).Name}\n{session.Points[c.Number]} pkt · zwykłe {used-rt-zz}/5 · RT {rt}/1 · ZZ {zz}/1",()=>{session.Substitute(gate.OriginalNumber,c.Number,c.Kind);career!.Checkpoint(session);SaveCareer();popup.QueueFree();ShowManagerChanges();},c.Kind!=ReserveKind.Tactical));
            }
            if(gate.Number!=gate.OriginalNumber)card.AddChild(ActionButton("Przywróć zawodnika tabelowego",()=>{session.CancelSubstitution(gate.OriginalNumber);career!.Checkpoint(session);SaveCareer();popup.QueueFree();ShowManagerChanges();}));
            card.AddChild(ActionButton("Dlaczego pozostali nie mogą jechać?",()=>Notice(string.Join("\n\n",choices.Where(c=>!c.Legal&&c.Number!=gate.OriginalNumber).Select(c=>$"#{c.Number} {lineup.At(c.Number).Name} ({ReserveName(c.Kind)}): {c.Reason}")))));
        }
        ManagerText(box,"Obsada: "+string.Join(" · ",session.Preview(session.Heat).Select(g=>$"{g.Gate}: #{g.Number} {(g.Number!=g.OriginalNumber?$"za {g.OriginalNumber}":"")}")),16,Accent);
        box.AddChild(ActionButton("Gotowe — wróć do programu",()=>{popup.QueueFree();ShowManagerProgram(null,true);},true));
        if(session.Heat==14&&lineup.Entries.Count(x=>x.Number<(PlayerIsHome?14:6)&&!session.IsUnavailable(x.Number))>=4)
        {
            ManagerText(box,"Nominacje po XIII: wybierz czterech seniorów. XV musi obsadzić dwóch najlepszych; przy równych punktach masz wybór.");
            var seniors=lineup.Entries.Where(e=>e.Number<(PlayerIsHome?14:6)&&!session.IsUnavailable(e.Number)).ToArray();var choices=new List<OptionButton>();
            for(int i=0;i<4;i++)
            {var row=Buttons(box);row.AddChild(Text(i<2?"XIV":"XV",15));var select=new OptionButton();foreach(var e in seniors)select.AddItem($"#{e.Number} {e.Rider.Name} / {session.Points[e.Number]} pkt");var predicted=session.Preview(i<2?14:15).Where(x=>(x.Number>=9)==PlayerIsHome).ToArray();select.Select(Array.FindIndex(seniors,x=>x.Number==predicted[i%2].OriginalNumber));row.AddChild(select);choices.Add(select);}
            box.AddChild(ActionButton("Zatwierdź nominacje",()=>{session.SetNominations(PlayerIsHome,seniors[choices[0].Selected].Number,seniors[choices[1].Selected].Number,seniors[choices[2].Selected].Number,seniors[choices[3].Selected].Number);career!.Checkpoint(session);SaveCareer();popup.QueueFree();ShowManagerProgram(null,true);},true));
        }
        popup.PopupCentered();
    }
    void ShowManagerProgram(CareerMatch? archived=null,bool mainPage=false)
    {
        var m=archived is null?session:MatchFromArchive(archived);
        var fixture=career!.State.Fixtures.Single(x=>x.Id==(archived?.FixtureId??career.State.ActiveFixtureId));
        Window? popup=null;VBoxContainer box;
        if(mainPage)
        {
            Clear(16);Heading("PANEL MENEDŻERA / PROGRAM ZAWODÓW",$"Kolejka {fixture.Round} · {fixture.Stage}","Podejmuj decyzje przed kolejnym biegiem. Wyniki, bonusy i zmiany wypełniają się automatycznie.");
            var nav=Buttons(content);nav.AddChild(ActionButton("Wróć do klubu",ShowCareer));nav.AddChild(ActionButton("Profil składu / statystyki",ShowCareerSquad));
            var scroll=new ScrollContainer {SizeFlagsVertical=SizeFlags.ExpandFill,SizeFlagsHorizontal=SizeFlags.ExpandFill};content.AddChild(scroll);
            box=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new(940,0)};box.AddThemeConstantOverride("separation",12);scroll.AddChild(box);
            void Jump(string name)
            {if(box.FindChild(name,true,false) is Control target)scroll.ScrollVertical+=(int)(target.GlobalPosition.Y-scroll.GlobalPosition.Y);}
            nav.AddChild(ActionButton("Biegi",()=>Jump("HeatCardsHeading")));
            nav.AddChild(ActionButton("Karty zawodników",()=>Jump("ProgramRostersHeading")));
        }
        else popup=ManagerPopup("Program zawodów · "+fixture.Round+". kolejka",out box,1130,780);
        box.AddChild(Text((handlingTest?"TEST JAZDY / KOPIA KARIERY   -   ":"")+$"PROGRAM MECZOWY / SEZON {m.Home.Year}",12,Accent));
        box.AddChild(Text(career.Club(fixture.HomeId).Name,24));box.AddChild(Text($"{m.HomeScore} : {m.AwayScore}     {career.Club(fixture.AwayId).Name}",25,Accent));
        ManagerText(box,$"{fixture.Stage} · kolejka {fixture.Round} · zestaw pól {m.Set} · model {archived?.SimulationVersion??m.SimulationVersion}. A przy krawężniku. KSM z ligi i sezonu wskazanego w profilu, bez przeliczników ligowych.");
        if(archived is null)ManagerText(box,$"STADION: {ClubVenues.Find(fixture.HomeId)?.Mark??career.Club(fixture.HomeId).Name} · {m.Track.Length:0.#} m · prosta {m.Track.Width:0.#} m / łuki {m.Track.BendWidth:0.#} i {m.Track.SecondBendWidth:0.#} m · twardość {m.Track.Compaction.Cast<double>().Average():P0} · koleiny: {m.Track.Ruts.Count}. Stan nawierzchni jest modelem gry.",14,Muted);
        if(archived is null&&mainPage)
        {
            var next=Card(box);
            if(m.Finished)next.AddChild(ActionButton("Zatwierdź wynik i wróć do klubu",FinishManagerMatch,true));
            else
            {
                next.AddChild(Text($"NASTĘPNY BIEG: {m.Heat} / 15",20,Accent));
                if(m.Results.Count==0&&m.Race is null&&PlayerIsHome)next.AddChild(ActionButton("Przygotowanie wilgotności przed pierwszym biegiem",ShowPrematchMoisture));
                foreach(var gate in m.Preview(m.Heat))
                    ManagerText(next,$"Pole {gate.Gate} · #{gate.Number} {(gate.Number>=9?m.Home:m.Away).At(gate.Number).Name}"+(gate.Number!=gate.OriginalNumber?$" (za {gate.OriginalNumber})":""),16,Ink);
                foreach(var c in m.Changes.Where(x=>x.Heat==m.Heat&&x.Medical))
                    ManagerText(next,$"Zastępstwo po kontuzji: #{c.OriginalNumber} → #{c.RiderNumber}. Możesz zmienić wybór w panelu zmian.",13,Accent);
                foreach(var c in m.Changes.Where(x=>x.Heat==m.Heat&&(x.OriginalNumber>=9)!=PlayerIsHome))
                {var opponent=PlayerIsHome?m.Away:m.Home;ManagerText(next,$"RYWAL · {ReserveName(c.Kind)}: {opponent.At(c.OriginalNumber).Name} → {opponent.At(c.RiderNumber).Name}",14,Accent);}
                bool technical=new[]{4,7,10,13}.Contains(m.Results.Count)&&m.Race is not {Complete:false};
                if(technical)
                {
                    ManagerText(next,$"PRZERWA PO {m.Results.Count}. BIEGU · "+(PlayerIsHome?"wykonano równanie + polewanie całego toru (3 000 zł)":"tor przygotowuje gospodarz"),15,Accent);
                    if(PlayerIsHome)next.AddChild(ActionButton("Dodatkowe polewanie wybranej strefy",ShowProgramTrackWork,true));
                    else ManagerText(next,"Gospodarz wykonał: "+string.Join(" · ",m.TrackWorks.Where(x=>x.AfterHeat==m.Results.Count).Select(x=>(x.Work==TrackWork.Level?"równanie":"polewanie")+" / "+ZoneName(x.Zone)))+". Przygotuj decyzje dotyczące składu.");
                }
                var actions=Buttons(next);actions.AddChild(ActionButton("Dokonaj zmian",ShowManagerChanges));
                actions.AddChild(ActionButton("Obejrzyj bieg",()=>{ShowMatch();StartRace(false);},true));
                actions.AddChild(ActionButton("Pojedź samodzielnie",()=>{ShowMatch();StartRace(true);}));
                actions.AddChild(ActionButton("Pomiń bieg",()=>{running=false;session.SkipHeat();SettleHeat();ShowHeatResult();}));
            }
        }
        AddReplacementStatus(box,m,archived is null&&mainPage);
        AddHeatProgramCards(box,m,archived is null&&mainPage);
        var rosterHeading=Text("KARTY ZAWODNIKÓW",21,Accent);rosterHeading.Name="ProgramRostersHeading";box.AddChild(rosterHeading);
        foreach(var lineup in new[]{m.Home,m.Away})
        {
            box.AddChild(Text(lineup.Home?"GOSPODARZE / kaski czerwony, niebieski":"GOŚCIE / kaski biały, żółty",16,Accent));
            int count=lineup.Entries.Max(e=>m.RiderCard(e.Number).Length);
            var t=ManagerTable(box,["Nr / zawodnik","KSM",..Enumerable.Range(1,count).Select(i=>i.ToString()),"Pkt","B"],250);
            for(int col=1;col<count+4;col++){t.SetColumnExpand(col,false);t.SetColumnCustomMinimumWidth(col,col is >=2&&col<count+2?60:42);}
            foreach(var e in lineup.Entries)
            {
                var cells=m.RiderCard(e.Number);var p=career.Profile(e.Rider.Id);
                var row=TableRow(t,[$"{e.Number}. {e.Rider.Name}"+(m.IsReplacement(e.Number)?" [ZZ]":""),p.HistoricalKsm?.ToString("0.00")??"—",..Enumerable.Range(0,count).Select(i=>i<cells.Length?cells[i].Text+(cells[i].Kind==ReserveKind.Tactical?" RT":cells[i].Kind==ReserveKind.Replacing?" ZZ":""):""),$"{m.Points[e.Number]}",$"{m.Bonuses[e.Number]}"],e.Rider.Id);
                for(int i=0;i<cells.Length;i++){row.SetTooltipText(i+2,cells[i].Detail);if(cells[i].Kind is ReserveKind.Tactical or ReserveKind.Replacing)row.SetCustomColor(i+2,Accent);}
            }
            t.ItemActivated+=()=>ShowRiderProfile((string)t.GetSelected().GetMetadata(0));
            ManagerText(box,"Wyniki od lewej w kolejności biegów, także RT i ZZ · -: zastąpiony · *: bonus. Najedź na wynik, aby zobaczyć numer biegu. Limity pozostają oddzielne: 5 zwykłych + 1 RT + 1 ZZ.",12);
            double sum=lineup.Entries.Select(x=>career.Profile(x.Rider.Id).HistoricalKsm??0).OrderByDescending(x=>x).Take(6).Sum();ManagerText(box,$"KSM sześciu najwyższych: {sum:0.00} (brak danych nie jest zerowym KSM; nie jest to limit regulaminowy gry). Dwuklik otwiera profil.",12);
        }
        var incidents=m.Results.SelectMany(h=>(h.Incidents??[]).Select(e=>(Heat:h.Number,Event:e))).ToArray();
        if(incidents.Length>0)
        {
            box.AddChild(Text("ZDARZENIA / DECYZJE SĘDZIEGO",18,Accent));
            foreach(var (heat,e) in incidents)ManagerText(box,$"Bieg {heat}: {e.Cause} · upadek #{e.Victim}, wykluczony #{e.Culprit} · {e.Decision}"+(e.InjuryMatches>0?$" · uraz: {e.InjuryMatches} meczów":" · bez urazu"),14,Ink);
        }
        ManagerText(box,"3, 2, 1, 0 — punkty · * — bonus · u — upadek · w — wykluczenie · RT/RZ/ZZ — rodzaj zmiany.");
        popup?.PopupCentered();UpdateStats();
    }
    void ShowProgramTrackWork()
    {
        if(!PlayerIsHome)throw new InvalidOperationException("Na wyjeździe tor przygotowuje gospodarz.");
        career!.Checkpoint(session);SaveCareer();
        var popup=ManagerPopup("Przerwa techniczna / dodatkowe polewanie",out var box,730,410);
        ManagerText(box,$"Po {session.Results.Count}. biegu gospodarz wykonał obowiązkowe równanie i polewanie CAŁEGO toru. Koszt 3 000 zł jest już rozliczony. Możesz dodatkowo polać jedną ze stref.",16,Ink);
        var zone=new OptionButton();foreach(string name in new[]{"Krawężnik","Środek","Zewnętrzna"})zone.AddItem(name);box.AddChild(zone);
        var waterAdvice=Text("",15,Accent);waterAdvice.AutowrapMode=TextServer.AutowrapMode.WordSmart;box.AddChild(waterAdvice);
        void Advice()
        {double moisture=session.Track.ZoneMoisture((TrackZone)(zone.Selected+1));waterAdvice.Text=$"Wilgoć tej strefy: {moisture:P0} → około {Math.Min(1,moisture+.14):P0}. "+(moisture+.14>.70?"Dużo wody: grozi utrata trakcji i wyraźnie wolniejsza jazda. Możesz zrezygnować z dodatkowego polewania.":"Umiarkowana wilgoć zwiększa przyczepność; ciemniejsze pasy będą stopniowo przesychać.");}
        zone.ItemSelected+=_=>Advice();Advice();
        box.AddChild(ActionButton("Dodatkowo polej strefę / 600 zł",()=>{DoWork(TrackWork.Water,(TrackZone)(zone.Selected+1));popup.QueueFree();ShowManagerProgram(null,true);},true));
        ManagerText(box,"Nieregularne mokre pasy dają przyczepność i przesychają w trakcie jazdy. Nadmiar wody może pogorszyć trakcję. Równanie usuwa koleiny. Obowiązkowy serwis po biegach 4, 7, 10 i 13 wykonuje się automatycznie.");
        box.AddChild(ActionButton("Bez dodatkowej wody — wróć do programu",()=>{popup.QueueFree();ShowManagerProgram(null,true);}));popup.PopupCentered();
    }
    void ShowBetweenMatchTrack()
    {
        if(career!.State.ActiveFixtureId is not null)throw new InvalidOperationException("Zakończ mecz. W trakcie spotkania prace planuje się w programie po 4., 7., 10. i 13. biegu.");
        var popup=ManagerPopup("Przygotowanie stadionu między meczami",out var box,760,680);
        AddPrematchWaterControls(box,null,()=>{popup.QueueFree();ShowBetweenMatchTrack();});
        var state=career.HomeTrackState();ManagerText(box,$"Twój tor · {state.Length:0.#} m · prosta {state.Width:0.#} m / łuki {state.BendWidth:0.#} i {state.SecondBendWidth:0.#} m · średnia wilgotność {state.AverageMoisture:P0} · nierówności {state.AverageRoughness:P0}. Trening znajomości aktualnych warunków: {career.State.HomeTraining:P0}.",16,Ink);
        var zone=new OptionButton();foreach(string name in new[]{"Cały tor","Krawężnik","Środek","Zewnętrzna"})zone.AddItem(name);box.AddChild(zone);
        foreach(var work in new[]{TrackWork.Harrow,TrackWork.Compact,TrackWork.Level,TrackWork.Water,TrackWork.Material,TrackWork.Train})
        {var kind=work;string label=kind switch{TrackWork.Harrow=>"Bronowanie",TrackWork.Compact=>"Ubijanie",TrackWork.Level=>"Równanie",TrackWork.Water=>"Dodatkowe polewanie",TrackWork.Material=>"Dosypka",_=>"Trening drużyny"};box.AddChild(ActionButton(label+" / "+Money(kind==TrackWork.Train?Career.TeamTrainingCost:TrackState.Cost(kind)),()=>{career.PrepareBetweenMatches(kind,(TrackZone)zone.Selected);SaveCareer();popup.QueueFree();ShowBetweenMatchTrack();}));}
        ManagerText(box,$"Trening drużyny: umiejętności i znajomość toru wszystkich zdrowych zawodników, maks. 2 sesje między kolejkami. Wykorzystano {career.State.TrainingSessions.Count(x=>x.Round==career.State.CompletedRound&&x.Kind==TrainingKind.TrackTeam)}/2. Treningi indywidualne i silniki znajdziesz w kadrze.");
        ManagerText(box,"To zawsze Twój domowy tor. Dosypka tworzy luźną warstwę i niewielką burtę w łuku: zmienia lokalne pochylenie, opór, przyczepność i szprycę. Ubijanie stabilizuje warstwę. Każdy przejazd daje doświadczenie na tym stadionie; zmiana warunków ogranicza bieżące dopasowanie. Woda i równanie podczas meczu: tylko gospodarz w przerwach programu.");popup.PopupCentered();
    }
    static MatchSession MatchFromArchive(CareerMatch archive)
    {
        var initial=new MatchSession(archive.Home,archive.Away,archive.Seed);var snap=initial.Snapshot();var points=new Dictionary<int,int>(snap.Points);var bonuses=new Dictionary<int,int>(snap.Bonuses);
        foreach(var h in archive.Heats)
        {
            foreach(var f in h.Finishes)points[f.Number]+=f.Points;
            var order=h.Finishes.Where(x=>x.Status=="finished").OrderBy(x=>x.Place).ToArray();for(int i=1;i<order.Length;i++)if(order[i].Points>0&&(order[i-1].Number>=9)==(order[i].Number>=9))bonuses[order[i].Number]++;
        }
        return MatchSession.Restore(snap with {Results=archive.Heats,Points=points,Bonuses=bonuses,Changes=archive.Changes,Nominated=archive.Nominated,Replacements=archive.Replacements});
    }
}
