using Godot;
using Speedway.Core;

namespace Speedway.Game;

public partial class Main
{
    void ShowHeatResult()
    {
        if(session.Results.Count==0)return;
        var heat=session.Results[^1];int home=session.HomeScore,away=session.AwayScore,beforeHome=home-heat.Home,beforeAway=away-heat.Away;
        var popup=ManagerPopup("Wynik biegu "+heat.Number,out var box,840,610);popup.Exclusive=true;
        void Continue(){popup.QueueFree();if(careerMatch)ShowManagerProgram(null,true);else {UpdateStats();view?.BeginMaintenance();}}
        popup.CloseRequested+=()=>{if(careerMatch)ShowManagerProgram(null,true);};
        box.AddChild(Text($"META / BIEG {heat.Number}",14,Accent));
        box.AddChild(Text($"Wynik biegu: {heat.Home} : {heat.Away}",30));
        string TeamName(bool ownHome)
        {
            if(!careerMatch)return ownHome?ClubVenues.Find(session.Track.VenueId)?.Mark??"Twój klub":"Goście";
            var fixture=career!.State.Fixtures.Single(x=>x.Id==career.State.ActiveFixtureId);return career.Club(ownHome?fixture.HomeId:fixture.AwayId).Name;
        }
        ManagerText(box,TeamName(true)+"  —  "+TeamName(false),17,Ink);
        var score=Text($"{beforeHome} : {beforeAway}",44,Accent);score.HorizontalAlignment=HorizontalAlignment.Center;box.AddChild(score);
        var change=Text($"MECZ: {beforeHome}:{beforeAway}  →  {home}:{away}",14,Muted);change.HorizontalAlignment=HorizontalAlignment.Center;box.AddChild(change);
        foreach(var finish in heat.Finishes.OrderBy(x=>x.Place==0?99:x.Place))
        {
            var row=Card(box);var line=Buttons(row);var lineup=finish.Number>=9?session.Home:session.Away;
            line.AddChild(Text(finish.Place>0?$"{finish.Place}.":"—",22,Accent));
            var name=Text($"#{finish.Number}  {lineup.At(finish.Number).Name}",18);name.SizeFlagsHorizontal=SizeFlags.ExpandFill;line.AddChild(name);
            string status=finish.Status=="medical_withdrawal"?"wycofany medycznie":finish.Status=="finished"?$"{finish.Points} pkt":finish.Status=="W"?"wykluczenie":"upadek / nie ukończył";
            line.AddChild(Text(status,18,finish.Status=="finished"?Accent:Muted));
            if(finish.Time is {} time)line.AddChild(Text($"{time:0.00} s",15,Muted));
        }
        foreach(var incident in heat.Incidents??[])ManagerText(box,incident.Cause+" · "+incident.Decision,13);
        box.AddChild(ActionButton(careerMatch?session.Finished?"Przejdź do podsumowania meczu":"Dalej — program i zmiany":"Dalej — wróć na tor",Continue,true));
        popup.PopupCentered();
        var tween=popup.CreateTween();tween.TweenMethod(Callable.From<double>(progress=>
        {if(IsInstanceValid(score))score.Text=$"{beforeHome+(int)Math.Round(heat.Home*progress)} : {beforeAway+(int)Math.Round(heat.Away*progress)}";}),0.0,1.0,.85);
    }
}
