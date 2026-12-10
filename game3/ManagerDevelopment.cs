using Godot;
using Speedway.Core;

namespace Speedway.Game;

public partial class Main
{
    void ShowCareerDevelopment(string? selectedId=null)
    {
        if(career!.State.ActiveFixtureId is not null)throw new InvalidOperationException("Trening i zakup silnika są dostępne między meczami.");
        var popup=ManagerPopup("Kadra · treningi i silniki",out var box,970,740);
        var riders=career.Squad("player").OrderBy(x=>x.Rider.Name).ToArray();
        box.AddChild(Text("ROZWÓJ ZAWODNIKA / SPRZĘT",23,Accent));
        var choose=new OptionButton();foreach(var p in riders)choose.AddItem(p.Rider.Name);
        int selected=Array.FindIndex(riders,x=>x.Rider.Id==selectedId);choose.Select(Math.Max(0,selected));box.AddChild(choose);
        void Reopen(){string id=riders[choose.Selected].Rider.Id;popup.QueueFree();ShowCareerSquad();ShowCareerDevelopment(id);}
        var detail=new VBoxContainer();box.AddChild(detail);
        void Populate()
        {
            foreach(var child in detail.GetChildren()){detail.RemoveChild(child);child.QueueFree();}
            var r=riders[choose.Selected].Rider;string id=r.Id;var gain=career.Development(id);
            ManagerText(detail,$"Gotówka klubu: {Money(career.Cash)}\nSiła {r.Ability:0.00} · start {r.StartSkill:0.00} · dystans {r.DistanceSkill:0.00}\nPrzyrost z treningów: +{gain.Ability:0.00} / +{gain.Start:0.00} / +{gain.Distance:0.00}",17,Ink);
            detail.AddChild(ActionButton("Doświadczenie na poszczególnych torach",()=>Notice(string.Join("\n",career.State.TrackExperiences.Where(x=>x.RiderId==id).OrderByDescending(x=>x.Laps).Select(x=>(career.State.Clubs.FirstOrDefault(c=>c.Id==x.TrackId)?.Name??x.TrackId)+$": {x.Laps:0.0} okrążeń · znajomość ostatnich warunków {x.Familiarity:P0}\n{x.Evidence}")))));
            bool used=career.State.TrainingSessions.Any(x=>x.Round==career.State.CompletedRound&&x.Kind!=TrainingKind.TrackTeam&&x.Gains.Any(g=>g.RiderId==id));
            ManagerText(detail,used?"Trening indywidualny wykorzystany — kolejna sesja po rozliczeniu kolejki.":"Możesz opłacić jedną sesję indywidualną tego zawodnika przed kolejną kolejką.");
            var training=Buttons(detail);
            foreach(var kind in new[]{TrainingKind.Starts,TrainingKind.Distance,TrainingKind.General})
            {var k=kind;string title=k==TrainingKind.Starts?"Starty":k==TrainingKind.Distance?"Jazda na dystansie":"Trening ogólny";var b=ActionButton(title+" / "+Money(Career.TrainingCost(k)),()=>{career.TrainRider(id,k);SaveCareer();Reopen();});b.Disabled=used;training.AddChild(b);}
            ManagerText(detail,"Rozwój jest stopniowy; młodsi uczą się szybciej. Trening zespołu na własnym torze: 12 000 zł, maks. dwie sesje na kolejkę, rozwija umiejętności oraz znajomość aktualnych warunków.");
            detail.AddChild(ActionButton("Trening całej drużyny / 12 000 zł",()=>{career.PrepareBetweenMatches(TrackWork.Train,TrackZone.All);SaveCareer();Reopen();}));
            var engines=career.EnginesFor(id).ToArray();var selectedEngine=career.RaceEngine(id);bool manual=career.State.EngineSelection.ContainsKey(id);
            detail.AddChild(Text($"SILNIKI: {engines.Length} · wybór {(manual?"ręczny":"automatyczny")}",18,Accent));
            var table=ManagerTable(detail,["Silnik","Cena przygotowania","Moc","Moment","Trwałość","Stan","Starty"],185);
            for(int i=0;i<engines.Length;i++)
            {var e=engines[i];var row=TableRow(table,[$"{i+1}"+(e.Id==selectedEngine?.Id?" · wybrany":""),Money(e.Price),$"{e.Power:0.0}",$"{e.Torque:0.0}",$"{e.Reliability:0.0}",$"{e.Condition:0.0}%",$"{e.Starts}"],e.Id);if(e.Id==selectedEngine?.Id)row.SetCustomColor(0,Accent);}
            var selection=Buttons(detail);
            selection.AddChild(ActionButton("Użyj zaznaczonego",()=>{var item=table.GetSelected()??throw new InvalidOperationException("Zaznacz silnik w tabeli.");career.SelectEngine(id,(string)item.GetMetadata(0));SaveCareer();Reopen();}));
            selection.AddChild(ActionButton("Wybieraj najlepszy automatycznie",()=>{career.SelectEngine(id,null);SaveCareer();Reopen();}));
            var buy=Buttons(detail);
            foreach(var grade in Enum.GetValues<EngineGrade>())
            {var g=grade;string name=g==EngineGrade.Standard?"Standard":g==EngineGrade.Sport?"Sport":"Premium";buy.AddChild(ActionButton("Kup "+name+" / "+Money(Career.EnginePrice(g)),()=>{career.BuyEngine(id,g);SaveCareer();Reopen();}));}
            ManagerText(detail,"Na sezon zawodnik przygotowuje 4 silniki w ramach własnego zaplecza — bez dodatkowej opłaty klubu. Lepsi zawodnicy inwestują więcej w ich jakość. Nowy silnik klubu: od 30 000 zł. Parametry mają losowy rozrzut. Moc i moment wpływają na jazdę, trwałość na zużycie; stan spada po każdym odjechanym biegu. Automatyczny wybór następuje przed meczem. Wszystkie ceny i parametry są założeniami gry.",12);
        }
        choose.ItemSelected+=_=>Populate();Populate();popup.PopupCentered();
    }
}
