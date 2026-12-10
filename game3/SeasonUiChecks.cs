using Godot;
using Speedway.Core;
namespace Speedway.Game;
public partial class Main
{
    void RunSeasonUiChecks()
    {
        try
        {
            savePath=System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"),"../work/season-ui-preview.json"));
            if(career is null)PrepareManagerPreview();
            ShowLeagueStatistics();var table=content.FindChild("LeagueStatisticsTable",true,false) as Tree??throw new Exception("Brak tabeli ligi.");
            int Rows(){int n=0;for(var i=table.GetRoot().GetFirstChild();i is not null;i=i.GetNext())n++;return n;}
            if(Rows()!=career!.LeagueStatistics(career.Player.League).Length)throw new Exception("Tabela nie obejmuje wszystkich zawodników.");
            var search=(LineEdit)content.FindChild("LeagueStatsSearch",true,false);search.Text="nieistniejący-żadenzawodnik";search.EmitSignal(LineEdit.SignalName.TextChanged,search.Text);
            if(Rows()!=0)throw new Exception("Filtr statystyk nie działa.");search.Text="";search.EmitSignal(LineEdit.SignalName.TextChanged,search.Text);
            var league=(OptionButton)content.FindChild("LeagueStatsLeague",true,false);league.Select(0);league.EmitSignal(OptionButton.SignalName.ItemSelected,0);
            if(Rows()!=career.LeagueStatistics(League.Pgee).Length)throw new Exception("Nie można wybrać PGEE.");
            ShowPlayoffPlan();if(!content.FindChildren("*","Label",true,false).OfType<Label>().Any(l=>l.Text.Contains("półfinały")))throw new Exception("Brak planu fazy finałowej.");
            if(career.State.Matches.FirstOrDefault() is {} match)
            {
                ShowManagerProgram(match);var cards=GetTree().Root.FindChildren("*","Tree",true,false).OfType<Tree>().Where(t=>t.Columns>=11).ToArray();
                if(cards.Length<2||cards.Any(t=>Enumerable.Range(0,t.Columns).Any(col=>t.GetColumnTitle(col) is "6 RT" or "7 ZZ")))throw new Exception("Brak kart albo pozostały stałe kolumny rezerw.");
            }
            GD.Print("SEASON_UI_OK all-riders search league-filter playoff-plan chronological-program");GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
