using Godot;
using Speedway.Core;

namespace Speedway.Game;
public partial class Main
{
    void ShowCareerRosters()
    {
        var popup=ManagerPopup("Składy kariery i założenia prognozy",out var box,1060,760);
        var projection=career!.State.RosterProjection;
        box.AddChild(Text(projection is null?"Składy według zapisu 2026":"PGEE / PROGNOZA SKŁADÓW 2027",23,Accent));
        ManagerText(box,projection is null?"Ten zapis pozostaje na poprzedniej bazie. Nowe kariery korzystają z zaakceptowanej prognozy 2027.":$"{projection.SourceTitle}\nPublikacja: {projection.SourceDate}; przyjęcie do gry: {projection.DecisionDate}. To zatwierdzony scenariusz kariery, a nie oficjalny rejestr kontraktów 2027. Statystyki: 2025–2026; przepisy bazowe: 2026.");
        foreach(var club in career.State.Clubs.Where(x=>x.League==League.Pgee))
        {
            var card=Card(box);card.AddChild(Text(club.Name,21,Accent));
            var primary=career.State.ProjectedLineups.TryGetValue(club.Id,out var ids)?ids.Select(id=>career.Profile(id).Rider).ToArray():career.Squad(club.Id).Select(x=>x.Rider).Take(7).ToArray();
            for(int i=0;i<primary.Length;i++)
            {
                var rider=primary[i];bool injured=career.IsInjured(rider.Id);
                ManagerText(card,$"{i+1}. {rider.Name} · {rider.Age(career.State.Year)} lat · {(i>=5?"junior":rider.Age(career.State.Year)<=24?"U24 / senior":"senior")}"+(injured?" · kontuzja":""),16,Ink);
            }
            var starters=primary.Select(x=>x.Id).ToHashSet();
            ManagerText(card,"Pozostała kadra: "+string.Join(", ",career.Squad(club.Id).Where(x=>!starters.Contains(x.Rider.Id)).Select(x=>x.Rider.Name)));
            if(projection?.Clubs.FirstOrDefault(x=>x.ClubId==club.Id) is { } source)
                foreach(string decision in source.Decisions)ManagerText(card,"Założenie: "+decision,13);
        }
        if(projection is not null)
        {foreach(var decision in projection.LeagueDecisions)ManagerText(box,decision.Reason,14,Accent);}
        popup.PopupCentered();
    }
}
