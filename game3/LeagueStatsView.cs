using Godot;
using Speedway.Core;
namespace Speedway.Game;
public partial class Main
{
    void ShowLeagueStatistics()
    {
        Clear(18);managerPage=5;Heading("STATYSTYKI SEZONU / "+career!.State.Year,"Wszyscy zawodnicy ligi","Wyniki Twojej kariery. Średnia z bonusami i bez bonusów, dom i wyjazd; zawodnicy bez startów również pozostają na liście.");ManagerNav();
        var filters=Buttons(content);var league=new OptionButton{Name="LeagueStatsLeague"};foreach(var l in Enum.GetValues<League>())league.AddItem(LeagueName(l));league.Select((int)career.Player.League);filters.AddChild(league);
        var phase=new OptionButton();phase.AddItem("Cały sezon");phase.AddItem("Tylko runda zasadnicza");filters.AddChild(phase);
        var search=new LineEdit{Name="LeagueStatsSearch",PlaceholderText="Szukaj zawodnika lub klubu…",SizeFlagsHorizontal=SizeFlags.ExpandFill};filters.AddChild(search);
        var minimum=new CheckButton{Text="Min. 10 startów"};filters.AddChild(minimum);
        var table=ManagerTable(content,["Zawodnik","Klub / występy","M","Biegi","Pkt","Bonus","Śr. +B","Śr. bez B","Dom","Wyjazd","3 pkt"],370);table.Name="LeagueStatisticsTable";
        table.SetColumnExpand(1,true);table.SetColumnCustomMinimumWidth(1,180);
        var status=Text("",13,Muted);content.AddChild(status);
        void Populate()
        {
            table.Clear();table.CreateItem();int count=0;var rows=career.LeagueStatistics((League)league.Selected,phase.Selected==1);
            foreach(var row in rows.Where(r=>(!minimum.ButtonPressed||r.Stats.Starts>=10)&&(search.Text.Length==0||Polish.CompareInfo.IndexOf(r.Name+" "+r.Clubs,search.Text,System.Globalization.CompareOptions.IgnoreCase|System.Globalization.CompareOptions.IgnoreNonSpace)>=0)))
            {
                var s=row.Stats;string A(double v,int starts)=>starts>0?v.ToString("0.000"):"—";
                var item=TableRow(table,[row.Name,row.Clubs,$"{s.Matches}",$"{s.Starts}",$"{s.Points}",$"{s.Bonuses}",A(s.Average,s.Starts),A(s.Starts>0?s.Points/(double)s.Starts:0,s.Starts),A(s.HomeAverage,s.HomeStarts),A(s.AwayAverage,s.AwayStarts),$"{s.Wins}"],row.RiderId);
                if(row.CurrentClubId==career.Player.Id)item.SetCustomColor(0,Accent);count++;
            }
            status.Text=$"{count} zawodników · Śr. +B = (punkty + bonusy) / starty. Filtr 10 startów służy porównaniu, nie jest oficjalnym progiem klasyfikacji.";
        }
        league.ItemSelected+=_=>Populate();phase.ItemSelected+=_=>Populate();search.TextChanged+=_=>Populate();minimum.Toggled+=_=>Populate();Populate();
        table.ItemActivated+=()=>ShowRiderProfile((string)table.GetSelected().GetMetadata(0));
        content.AddChild(ActionButton("Profil wybranego zawodnika",()=>{var selected=table.GetSelected()??throw new InvalidOperationException("Wybierz zawodnika.");ShowRiderProfile((string)selected.GetMetadata(0));}));
        ManagerText(content,"Punkty przypisujemy lidze i klubowi z rozegranego meczu, również po transferze. Wycofanie medyczne z przerwanej próby nie jest dodatkowym startem. Dane historyczne 2025–2026 są nadal oddzielnie w bazie historycznej.",12);
    }
}
