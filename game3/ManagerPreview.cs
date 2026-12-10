using Godot;
using Speedway.Core;

namespace Speedway.Game;
public partial class Main
{
    void PrepareManagerPreview()
    {
        if(OS.GetCmdlineUserArgs().Contains("--capture-zz"))
        {
            career=Speedway.Checks.ReplacementChecks.Scenario();string id=career.SiClassification("player")[0].RiderId;
            career.State.RiderInjuries.Add(new(id,"player",3,"preview","Fikcyjny uraz podglądu"));career.SelectPlayerReplacement(id);OpenManagerMatch();
            for(int i=0;i<6;i++){session.SkipHeat();career.Checkpoint(session);}managerReserveKind=ReserveKind.Replacing;ShowManagerChanges();return;
        }
        career=Career.Create(world,registry,"KS Fioletowe Wilki","5421a0","ffd247",5_000_000);FillManagerSquad();
        var reserve=career.FreeAgents.Where(x=>x.Rider.Age(2027)<=21&&x.Rider.IsDomestic("POL")).OrderByDescending(x=>x.Rider.Ability).First();career.Buy(reserve.Rider.Id);
        if(OS.GetCmdlineUserArgs().Contains("--capture-market")){ShowCareerMarket();return;}
        career.StartSeason();ShowCareer();
        if(OS.GetCmdlineUserArgs().Contains("--capture-result"))
        {OpenManagerMatch();ShowMatch();session.SkipHeat();SettleHeat();ShowHeatResult();return;}
        if(OS.GetCmdlineUserArgs().Contains("--capture-program"))
        {OpenManagerMatch();var original=session.Preview(1).First(x=>(x.Number>=9)==PlayerIsHome).OriginalNumber;session.Substitute(original,PlayerIsHome?16:8,ReserveKind.Ordinary);for(int i=0;i<4;i++){session.SkipHeat();SettleHeat();}ShowManagerProgram(null,true);}
        if(OS.GetCmdlineUserArgs().Contains("--capture-rosters"))ShowCareerRosters();
        if(OS.GetCmdlineUserArgs().Contains("--capture-development")){ShowCareerSquad();ShowCareerDevelopment(career.Squad("player").OrderByDescending(x=>x.Rider.Ability).First().Rider.Id);}
        if(OS.GetCmdlineUserArgs().Contains("--capture-finance"))ShowCareerFinance();
        if(OS.GetCmdlineUserArgs().Contains("--capture-changes")){if(career.State.ActiveFixtureId is null)OpenManagerMatch();ShowManagerChanges();}
        if(OS.GetCmdlineUserArgs().Contains("--capture-away")){career.State.ActiveMatch=null;career.State.ActiveFixtureId=null;career.State.CompletedRound=1;OpenManagerMatch();for(int i=0;i<4;i++){session.SkipHeat();SettleHeat();}ShowManagerProgram(null,true);}
    }
    void RunManagerUiSmoke()
    {
        try
        {
            PrepareManagerPreview();career!.PrepareBetweenMatches(TrackWork.Train,TrackZone.All);decimal before=career.Cash;var promoted=career.PromoteAcademy();
            if(career.Cash!=before-50_000||career.Contract(promoted.Id).Quote.PerStart!=500||career.Contract(promoted.Id).Quote.PerPoint!=0)throw new Exception("Błędna promocja wychowanka.");
            if(career.State.HomeFamiliarity.GetValueOrDefault(promoted.Id)!=0||!career.State.HomeFamiliarity.Values.Any(x=>x>0))throw new Exception("Nowy zawodnik otrzymał znajomość toru bez treningu.");
            string riderId=career.Squad("player").First().Rider.Id;before=career.Cash;career.TrainRider(riderId,TrainingKind.General);career.BuyEngine(riderId);
            if(career.Cash!=before-38_000||career.EnginesFor(riderId).Count()!=5||career.Development(riderId).Ability<=0)throw new Exception("Brak płatnego rozwoju / silnika.");
            ShowCareerSquad();ShowCareerDevelopment(riderId);ShowBetweenMatchTrack();ShowLineupEditor();ShowCareerRosters();
            foreach(var window in GetChildren().OfType<Window>())window.QueueFree();
            ShowCareerFixtures();ShowCareerFinance();ShowCareerMarket();ShowCareer();OpenManagerMatch();
            var original=session.Preview(1).First(x=>(x.Number>=9)==PlayerIsHome).OriginalNumber;
            int reserve=PlayerIsHome?16:8;
            session.Substitute(original,reserve,ReserveKind.Ordinary);career!.Checkpoint(session);SaveCareer();
            ShowMatch();StartRace(true);if(view!.CameraMode!=2)throw new Exception("Brak kamery za motocyklem w karierze.");
            running=false;session.SkipHeat();SettleHeat();ShowManagerChanges();ShowManagerProgram();
            var restored=new Career(CareerFiles.Load(savePath));if(restored.BeginMatch().Results.Count!=1)throw new Exception("Brak zapisu biegu kariery.");
            // Transfer window stays closed after the first match of the next round, until the following opening.
            var policy=new Career(System.Text.Json.JsonSerializer.Deserialize<CareerState>(System.Text.Json.JsonSerializer.Serialize(career.State,World.Json),World.Json)!);
            policy.State.ActiveFixtureId=null;policy.State.ActiveMatch=null;policy.State.CompletedRound=3;policy.State.LastWindowClosedRound=-1;
            if(!policy.WindowOpen)throw new Exception("Brak okna po trzeciej kolejce.");
            policy.BeginMatch();policy.State.ActiveFixtureId=null;policy.State.ActiveMatch=null;
            if(policy.WindowOpen)throw new Exception("Okno ponownie otworzyło się po następnym meczu.");
            if(session.RiderCard(original)[0].Text!="-")throw new Exception("Brak kreski za zastąpienie w karcie zawodnika.");
            var savedCareer=career;var savedSession=session;career=policy;career.State.CompletedRound=1;career.State.ActiveFixtureId=null;career.State.ActiveMatch=null;career.State.RiderInjuries.Clear();session=career.BeginMatch();
            if(PlayerIsHome)throw new Exception("Sprawdzenie nie wybrało wyjazdu.");ShowMatch();
            bool blocked=false;try{career.PrepareDuringMatch(session,TrackWork.Water,TrackZone.All);}catch(InvalidOperationException){blocked=true;}if(!blocked)throw new Exception("Gość zmienia nawierzchnię.");
            for(int i=0;i<4;i++){session.SkipHeat();career.Checkpoint(session);}ShowManagerProgram(null,true);
            if(!session.TrackWorks.Any(x=>x.AfterHeat==4&&x.Work==TrackWork.Level))throw new Exception("Gospodarz nie wykonał równania.");
            career=savedCareer;session=savedSession;SaveCareer();
            RunTacticalUiRegression();
            RunReplacementUiRegression();
            RunPrematchUiRegression();
            GD.Print("MANAGER_UI_SMOKE_OK wizard shared-pool market squad training engines finance fixtures substitutions seven-start-card program manual save result-panel RT14");GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
    void RunTacticalUiRegression()
    {
        foreach(var w in GetChildren().OfType<Window>())w.QueueFree();
        session=Speedway.Checks.MatchControlChecks.Henriksson14();
        var state=new CareerState{Started=true,CompletedRound=1,OpeningCash=10_000_000,ActiveFixtureId="rt-ui-14"};
        state.Clubs.AddRange([new("speedway-krakow","Speedway Kraków",League.Klz,"POL","e9edee","252a31"),new("player","Klub testowy",League.Klz,"POL","5421a0","ffd247")]);
        state.Fixtures.Add(new("rt-ui-14",2,League.Klz,"speedway-krakow","player"));
        foreach(var lineup in new[]{session.Home,session.Away})foreach(var e in lineup.Entries)
        {
            state.Riders.Add(new(e.Rider,null,"Fikcyjny profil sprawdzenia interfejsu","Test","scenario://ui","2026-10-21","scenario"));
            state.Contracts.Add(new(e.Rider.Id,lineup.Home?"speedway-krakow":"player",Contracts.Estimate(e.Rider,League.Klz,2027),0));
        }
        career=new(state);careerMatch=true;managerReserveKind=ReserveKind.Tactical;ShowManagerChanges();
        var popup=GetChildren().OfType<Window>().Last();
        var button=popup.FindChildren("*","Button",true,false).OfType<Button>().First(b=>b.Text.StartsWith("RT · #2 "));
        button.EmitSignal(Button.SignalName.Pressed);
        if(!session.Preview(14).Any(g=>g.OriginalNumber==1&&g.Number==2))throw new Exception("Kafel RT nie zapisał podmiany Henrikssona.");
        popup=GetChildren().OfType<Window>().Last();
        popup.FindChildren("*","Button",true,false).OfType<Button>().Single(b=>b.Text=="Zatwierdź nominacje").EmitSignal(Button.SignalName.Pressed);
        if(!session.Preview(14).Any(g=>g.OriginalNumber==1&&g.Number==2))throw new Exception("Zatwierdzenie nominacji skasowało RT.");
        ShowMatch();StartRace(false);
        if(view!.MaintenanceActive)view.SkipMaintenance();
        running=false;
        if(session.Race!.Bikes.All(b=>b.Starter.Number!=2)||session.Race.Bikes.Any(b=>b.Starter.Number==1))throw new Exception("Wyścig nie użył wybranej RT.");
        session.SkipHeat();SettleHeat();ShowHeatResult();
        if(GetChildren().OfType<Window>().All(w=>w.Title!="Wynik biegu 14"))throw new Exception("Brak planszy wyniku XIV biegu.");
        GD.Print("RT_UI_CLICK_NOMINATE_START_RESULT_OK");
    }
    void RunReplacementUiRegression()
    {
        foreach(var w in GetChildren().OfType<Window>())w.QueueFree();
        career=Speedway.Checks.ReplacementChecks.Scenario();careerMatch=false;string id=career.SiClassification("player")[0].RiderId;
        career.State.RiderInjuries.Add(new(id,"player",3,"ui","Uraz testowy"));ShowReplacementRegistration();
        GetChildren().OfType<Window>().Last().FindChildren("*","Button",true,false).OfType<Button>().Single(b=>b.Text=="Zgłoś tego zawodnika jako ZZ").EmitSignal(Button.SignalName.Pressed);
        if(career.State.PlayerReplacementRiderId!=id)throw new Exception("Przycisk nie zgłosił ZZ.");
        OpenManagerMatch();
        foreach(int h in Enumerable.Range(1,15))if(content.FindChild("HeatCard"+h,true,false) is null)throw new Exception("Brak osobnej karty biegu "+h);
        int nominal=session.Replacements.Single().Number;
        while(!session.Preview(session.Heat).Any(g=>g.OriginalNumber==nominal)){session.SkipHeat();career.Checkpoint(session);}
        managerReserveKind=ReserveKind.Replacing;ShowManagerChanges();
        var popup=GetChildren().OfType<Window>().Last();popup.FindChildren("*","Button",true,false).OfType<Button>().First(b=>b.Text.StartsWith("ZZ · #")).EmitSignal(Button.SignalName.Pressed);
        int chosen=session.Changes.Single(c=>c.Heat==session.Heat&&c.OriginalNumber==nominal).RiderNumber;
        ShowMatch();StartRace(false);
        if(view!.MaintenanceActive)view.SkipMaintenance();
        running=false;
        if(session.Race!.Bikes.All(b=>b.Starter.Number!=chosen)||session.Race.Bikes.Any(b=>b.Starter.Number==nominal))throw new Exception("Wyścig nie użył wybranego ZZ.");
        session.SkipHeat();career.Checkpoint(session);
        while(!session.Preview(session.Heat).Any(g=>g.OriginalNumber==nominal)){session.SkipHeat();career.Checkpoint(session);}
        ShowManagerChanges();popup=GetChildren().OfType<Window>().Last();
        if(popup.FindChildren("*","Button",true,false).OfType<Button>().Any(b=>b.Text.StartsWith($"ZZ · #{chosen} ")))throw new Exception("Panel pozwala na drugą ZZ tego samego zawodnika.");
        if(!popup.FindChildren("*","Label",true,false).OfType<Label>().Any(l=>l.Text.StartsWith("WYBIERZ")&&l.Text.Contains($"#{chosen} ")))throw new Exception("Brak listy wykorzystanych ZZ.");
        SaveCareer();if(new Career(CareerFiles.Load(savePath)).BeginMatch().ReserveStarts(chosen,ReserveKind.Replacing)!=1)throw new Exception("Zapis zgubił licznik ZZ.");
        GD.Print("ZZ_UI_REGISTER_SELECT_START_USED_SAVE_OK HEAT_CARDS_15_OK");
    }
    void RunPrematchUiRegression()
    {
        foreach(var w in GetChildren().OfType<Window>())w.QueueFree();career=Speedway.Checks.ReplacementChecks.Scenario();careerMatch=false;
        ShowBetweenMatchTrack();var popup=GetChildren().OfType<Window>().Last();
        if(popup.FindChildren("*","HSlider",true,false).OfType<HSlider>().Single().MaxValue!=50)throw new Exception("Suwak przekracza 50%.");
        popup.FindChildren("*","Button",true,false).OfType<Button>().Single(b=>b.Text=="Przyczepny 50%").EmitSignal(Button.SignalName.Pressed);
        popup.FindChildren("*","Button",true,false).OfType<Button>().Single(b=>b.Text=="Zatwierdź przygotowanie wilgotności").EmitSignal(Button.SignalName.Pressed);
        if(career.State.PrematchMoisture!=.50)throw new Exception("Przycisk przygotowania nie zmienił wilgotności.");
        foreach(var w in GetChildren().OfType<Window>())w.QueueFree();OpenManagerMatch();
        if(!session.AiAway||session.AiHome||session.Track.AverageMoisture<.49)throw new Exception("Brak przygotowania lub sterowania rywala AI.");
        ShowPrematchMoisture();popup=GetChildren().OfType<Window>().Last();
        popup.FindChildren("*","Button",true,false).OfType<Button>().Single(b=>b.Text=="Suchszy 27%").EmitSignal(Button.SignalName.Pressed);
        popup.FindChildren("*","Button",true,false).OfType<Button>().Single(b=>b.Text=="Zatwierdź przygotowanie wilgotności").EmitSignal(Button.SignalName.Pressed);
        if(session.Track.AverageMoisture>.28)throw new Exception("Nie można poprawić przygotowania przed pierwszym startem.");
        var resumed=new Career(CareerFiles.Load(savePath)).BeginMatch();if(!resumed.AiAway||resumed.Track.AverageMoisture>.28)throw new Exception("Zapis utracił przygotowanie / AI.");
        GD.Print("PREMATCH_UI_PREPARE_ADJUST_SAVE_AI_OK");
    }
}
