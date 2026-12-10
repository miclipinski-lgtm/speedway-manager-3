namespace Speedway.Core;

public record AiClubInvestment(string Id,int Round,string ClubId,decimal Cost,decimal Paid,string Description,SkillGain[] Gains,string? RiderId=null,string Evidence="Budżet i decyzja przygotowania AI — estymacja gry 2026-11-05");
public sealed partial class Career
{
    public void PrepareAiContenders()
    {
        if(!State.Started||State.ActiveFixtureId is not null)return;
        bool window=State.CompletedRound==9,finals=State.CompletedRound>=RegularRounds;
        if(!window&&!finals)return;
        foreach(var row in Table(League.Klz).Take(4).Where(t=>t.ClubId!=Player.Id))
        {
            var club=Club(row.ClubId);string campaign=$"{State.Year}-{club.Id}-"+(window?"window9":"playoff");
            if(State.AiPreparationCampaigns.Contains(campaign))continue;
            if(State.Fixtures.Any(f=>(f.HomeId==club.Id||f.AwayId==club.Id)&&f.Round<=State.CompletedRound&&State.Matches.All(m=>m.FixtureId!=f.Id)))continue;
            decimal budget=window?300_000:180_000,spent=0;var notes=new List<string>();
            void Record(string key,decimal cost,decimal paid,string description,SkillGain[]? gains=null,string? rider=null)
            {State.AiInvestments.Add(new(campaign+"-"+key,State.CompletedRound,club.Id,cost,paid,description,gains??[],rider));spent+=cost;notes.Add(description);}
            if(window&&Squad(club.Id).Count()<12)
            {
                var owned=Squad(club.Id).Select(p=>p.Rider).Where(p=>!IsInjured(p.Id)).ToArray();double before;
                try{before=SelectSeven(owned,club).Sum(p=>p.Ability);}catch(InvalidOperationException){continue;}
                int remaining=Math.Max(2,State.Fixtures.Count(f=>f.Stage=="Liga"&&(f.HomeId==club.Id||f.AwayId==club.Id)&&State.Matches.All(m=>m.FixtureId!=f.Id)));
                var offers=new List<(Rider Rider,ContractQuote Quote,decimal Forecast,double Gain)>();
                foreach(var p in FreeAgents.Where(p=>!IsInjured(p.Rider.Id)&&AiCanTake(club,p.Rider)).ToArray())
                {
                    var q=QuoteFor(p.Rider.Id,club.Id);decimal forecast=q.Forecast(remaining*8,remaining);
                    if(forecast>budget-60_000)continue;
                    Rider[] seven;try{seven=SelectSeven(owned.Append(p.Rider),club);}catch(InvalidOperationException){continue;}
                    if(!seven.Any(x=>x.Id==p.Rider.Id)||seven.Sum(x=>x.Ability)<before+2)continue;
                    offers.Add((p.Rider,q,forecast,seven.Sum(x=>x.Ability)-before));
                }
                if(offers.OrderByDescending(o=>o.Gain).ThenBy(o=>o.Forecast).FirstOrDefault() is {Rider:not null} offer)
                {SignAi(club,offer.Rider);State.News.Add(new(State.CompletedRound,offer.Rider.Id,club.Id,false));Record("contract",offer.Forecast,offer.Quote.Signing/4,"Kontrakt i rezerwa na punktowe: "+offer.Rider.Name,rider:offer.Rider.Id);}
            }
            var healthy=Squad(club.Id).Select(p=>p.Rider).Where(p=>!IsInjured(p.Id)).ToArray();
            foreach(var p in healthy.OrderByDescending(p=>p.Ability).Take(2))
            {
                decimal price=EnginePrice(EngineGrade.Premium);if(spent+price>budget||EnginesFor(p.Id).Count()>=16)continue;
                AddEngine(p.Id,price,false);Record("engine-"+p.Id,price,price,"Silnik Premium: "+p.Name,rider:p.Id);
            }
            var track=ClubVenues.Track(club.Id,State.Seed);track.ResetMeetingMoisture(.38);
            for(int session=0;session<2&&spent+TeamTrainingCost<=budget;session++)
            {
                var gains=healthy.Select(p=>Develop(p.Id,TrainingKind.TrackTeam)).ToArray();
                foreach(var g in gains)LearnTrack(g.RiderId,club.Id,track,8);
                Record("training-"+session,TeamTrainingCost,TeamTrainingCost,"Trening na własnym torze",gains);
            }
            State.AiPreparationCampaigns.Add(campaign);
            if(notes.Count>0)State.Notices.Add(club.Name+": "+string.Join(" · ",notes)+$". Plan przed {(window?"końcówką ligi":"play-off")}: {spent:N0} zł zobowiązań (budżet gry).");
        }
    }
}
