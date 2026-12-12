using Godot;
using Speedway.Core;
namespace Speedway.Game;

public partial class Main
{
    void RestoreHistory()
    {
        if(career is not {} c || c.State.Year!=2028 || c.State.History.Count!=0)return;
        var folder=System.IO.Path.GetDirectoryName(savePath)!;
        foreach(var file in System.IO.Directory.GetFiles(folder,"sezon-2027-*.json").OrderByDescending(System.IO.File.GetLastWriteTimeUtc))
        {
            try{
                var old=new Career(CareerFiles.Load(file));
                if(old.State.Year!=2027 || old.State.Seed+1!=c.State.Seed || !old.SeasonFinished ||
                   !c.Player.Name.EndsWith(old.Player.Name,StringComparison.OrdinalIgnoreCase))continue;
                c.ArchiveSeason(old);break;
            }catch(Exception e){GD.PushWarning("Historia 2027: "+e.Message);}
        }
    }

    void AllRiders()
    {
        var pop=ManagerPopup("Baza zawodników",out var box,790,590);
        var search=new LineEdit{PlaceholderText="Wpisz nazwisko lub klub"};
        box.AddChild(search);
        var table=ManagerTable(box,["Zawodnik","Klub","Start","Dystans"],395);
        table.SetColumnExpand(1,true);
        void Filter(string query){
            table.Clear();table.CreateItem();
            foreach(var p in career!.State.Riders.OrderBy(x=>x.Rider.Name)){
                var r=p.Rider;
                var id=career.State.Contracts.FirstOrDefault(x=>x.RiderId==r.Id)?.ClubId;
                var name=id==null?"Bez kontraktu":career.Club(id).Name;
                if((r.Name+" "+name).Contains(query.Trim(),StringComparison.CurrentCultureIgnoreCase))
                    TableRow(table,[r.Name,name,$"{r.StartSkill:0.0}",$"{r.DistanceSkill:0.0}"],r.Id);
            }
        }
        void Pick(){if(table.GetSelected() is {} item)ShowRiderProfile((string)item.GetMetadata(0));}
        search.TextChanged+=Filter;Filter("");table.ItemActivated+=Pick;
        var row=Buttons(box);
        row.AddChild(ActionButton("Profil i historia sezonów",Pick,true));
        row.AddChild(ActionButton("Zamknij",pop.QueueFree));pop.PopupCentered();
    }

    void HistoryPanel(string id,string details)
    {
        var c=career!;
        var pop=ManagerPopup(c.Profile(id).Rider.Name,out var box,960,735);
        var top=Buttons(box);
        top.AddChild(Text(c.Profile(id).Rider.Name,23,Accent));
        top.AddChild(ActionButton("Zamknij",pop.QueueFree));
        var home=c.State.Contracts.FirstOrDefault(x=>x.RiderId==id)?.ClubId;
        var venues=c.State.Clubs.OrderByDescending(x=>x.Id==home).ThenByDescending(x=>c.Experience(id,x.Id)?.Laps??0).ToArray();
        var pick=new OptionButton();
        foreach(var v in venues)pick.AddItem(v.Name+(v.Id==home?"  •  dom":""));
        box.AddChild(pick);
        var style=Text("",16,Ink);style.AutowrapMode=TextServer.AutowrapMode.WordSmart;box.AddChild(style);
        void UpdateStyle(long i){
            var v=venues[i];var traits=c.StyleAt(id,v.Id,home==v.Id);
            var prior=c.PastSeasons(id,v.Id);
            string bonus=home==v.Id?"staż domowy":"powrót gościa";
            style.Text=$"Zewnętrzna   {traits.Outside*100:0}/100       Suchy tor   {traits.Dry*100:0}/100       Twardy tor   {traits.Hard*100:0}/100\nDoświadczenie   {c.Experience(id,v.Id)?.Laps??0:0.0} okr.   •   poprzednie sezony w klubie   {prior}   •   {bonus}   +{traits.Venue:P1}";
        }
        pick.ItemSelected+=UpdateStyle;UpdateStyle(0);
        ManagerText(box,"Oceny w grze rosną z liczbą okrążeń na wybranym torze. Łączna premia do prędkości w łuku wynosi maksymalnie 2,4%.");
        var t=ManagerTable(box,["Sezon / źródło","Klub","M","Biegi","Pkt","Bonus","Śr. +B"],163);
        t.SetColumnExpand(1,true);
        void Season(int year,string club,RiderSeasonStats s)=>TableRow(t,[$"{year}   kariera",club,$"{s.Matches}",$"{s.Starts}",$"{s.Points}",$"{s.Bonuses}",s.Starts==0?"—":$"{s.Average:0.000}"]);
        Season(c.State.Year,home==null?"Bez kontraktu":c.Club(home).Name,c.Stats(id));
        foreach(var h in c.State.History.Where(h=>h.Stats.RiderId==id).OrderByDescending(h=>h.Year))Season(h.Year,h.ClubName,h.Stats);
        foreach(var h in world.Observations.Where(h=>h.RiderId==id&&h.Season<2027).OrderByDescending(h=>h.Season))
            TableRow(t,[$"{h.Season}   baza",h.ClubName,$"{h.Matches}",$"{h.Starts}",$"{h.Points}",$"{h.Bonuses}",h.Starts>0?$"{(h.Points+h.Bonuses)/(double)h.Starts:0.000}":"—"]);
        ManagerText(box,"Widoczne są tylko dostępne sezony. Przewiń w dół, aby zobaczyć kontrakt i formę.",13,Accent);
        ManagerText(box,details,15,Ink);pop.PopupCentered();
    }
}
