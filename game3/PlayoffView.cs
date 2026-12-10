using Godot;
using Speedway.Core;
namespace Speedway.Game;
public partial class Main
{
    void ShowPlayoffPlan()
    {
        Clear(19);managerPage=6;Heading("FINAŁ SEZONU / "+LeagueName(career!.Player.League),"Droga do finału","Pierwsza czwórka po rundzie zasadniczej: 1–4 i 2–3. Półfinały oraz finał w dwumeczu; rewanż na torze wyżej sklasyfikowanej drużyny.");ManagerNav();
        var scroll=new ScrollContainer{SizeFlagsVertical=SizeFlags.ExpandFill,SizeFlagsHorizontal=SizeFlags.ExpandFill};content.AddChild(scroll);var body=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddThemeConstantOverride("separation",12);scroll.AddChild(body);
        var c=career!;var league=c.Player.League;var table=c.Table(league);int end=c.RegularRounds;
        var schedule=Card(body);schedule.AddChild(Text($"Liga do {end}. kolejki · półfinały {end+1}/{end+2} · finał {end+3}/{end+4}",18,Accent));
        ManagerText(schedule,$"Rozliczone kolejki: {c.State.CompletedRound}. Pary zostają zatwierdzone po rozegraniu wszystkich spotkań ostatniej kolejki. O zwycięstwie dwumeczu decydują kolejno punkty meczowe, biegowe i miejsce po rundzie zasadniczej.",13);
        var pairs=c.PlayoffPairs(league);
        if(pairs.Length==0&&table.Length>=4)
        {
            ManagerText(body,"PROWIZORYCZNA DRABINKA WEDŁUG BIEŻĄCEJ TABELI",13,Accent);
            foreach(var p in new[]{(0,3),(1,2)})
            {var card=Card(body);card.AddChild(Text($"{p.Item1+1}. {c.Club(table[p.Item1].ClubId).Name}  —  {p.Item2+1}. {c.Club(table[p.Item2].ClubId).Name}",18));}
            ManagerText(body,"Finał: zwycięzca półfinału 1–4 kontra zwycięzca 2–3. Poza czwórką sezon ligowy klubu kończy się po rundzie zasadniczej.");
        }
        foreach(var p in pairs)
        {
            var card=Card(body);card.AddChild(Text(p.Stage.ToUpperInvariant()+$" · kolejki {p.FirstRound}/{p.SecondRound}",12,Accent));
            card.AddChild(Text(c.Club(p.HigherId).Name+$"  {p.HigherPoints} : {p.LowerPoints}  "+c.Club(p.LowerId).Name,20));
            ManagerText(card,$"Rozegrano {p.CompletedLegs}/2 spotkań"+(p.WinnerId is null?"":$" · awans: {c.Club(p.WinnerId).Name}"),13);
            foreach(var f in c.State.Fixtures.Where(f=>f.TieId==p.Id).OrderBy(f=>f.Round))
            {var result=c.State.Matches.FirstOrDefault(m=>m.FixtureId==f.Id);ManagerText(card,$"{f.Round}. {c.Club(f.HomeId).Name} — {c.Club(f.AwayId).Name}: "+(result is null?"oczekuje":$"{result.Heats.Sum(h=>h.Home)}:{result.Heats.Sum(h=>h.Away)}"),13);}
        }
        if(pairs.Any(p=>p.Stage=="Półfinał")&&pairs.All(p=>p.Stage!="Finał"))ManagerText(body,"Finał zostanie wpisany po obu rewanżach półfinałowych.");
        var investments=c.State.AiInvestments.Where(i=>c.Club(i.ClubId).League==league).TakeLast(8).ToArray();
        if(investments.Length>0){var box=Card(body);box.AddChild(Text("PRZYGOTOWANIA RYWALI",15,Accent));foreach(var i in investments)ManagerText(box,c.Club(i.ClubId).Name+": "+i.Description,12);}
        if(league!=League.Klz)ManagerText(body,"Dla PGEE i M2E pozostaje wariant uproszczony gry: pierwsza czwórka, bez play-down i baraży.",12);
    }
}
