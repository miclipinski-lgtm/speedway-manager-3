namespace Speedway.Core;

public record RiderEngine(string Id,string RiderId,int Year,decimal Price,double Power,double Torque,double Reliability,
    double Condition,int Starts,int BoughtRound,bool PreparedWithContract,string Evidence="Estymacja parametrów sprzętu gry 2026-10-20")
{
    public double Performance=>Math.Clamp(1+(Power*.65+Torque*.35-65)*.002-(100-Condition)*.0015,.80,1.08);
}
public record EngineUse(string FixtureId,int Heat,string RiderId,string EngineId,double Wear);
public enum EngineGrade { Standard,Sport,Premium }

public sealed partial class Career
{
    public IEnumerable<RiderEngine> EnginesFor(string riderId)=>State.Engines.Where(x=>x.RiderId==riderId&&x.Year==State.Year);
    static uint StableKey(string value){uint hash=2166136261;foreach(char c in value){hash^=c;hash*=16777619;}return hash;}
    public static decimal EnginePrice(EngineGrade grade)=>grade switch{EngineGrade.Standard=>30_000,EngineGrade.Sport=>45_000,_=>60_000};
    void EnsureEngines(string riderId)
    {
        if(EnginesFor(riderId).Any())return;
        decimal price=Math.Round((18_000+(decimal)Profile(riderId).Rider.Ability*500)/1000,0)*1000;
        for(int i=0;i<4;i++)AddEngine(riderId,price,true);
    }
    RiderEngine AddEngine(string riderId,decimal price,bool prepared)
    {
        int ordinal=State.Engines.Count(x=>x.RiderId==riderId)+1;string id=$"{State.Year}-{riderId}-motor-{ordinal}";
        var random=new RaceRandom(State.Seed^StableKey(id));double quality=38+(double)price/1000*.65;
        var engine=new RiderEngine(id,riderId,State.Year,price,Math.Clamp(quality+random.Next()*10-5,35,96),
            Math.Clamp(quality+random.Next()*12-6,35,96),Math.Clamp(70+(double)price/6000+random.Next()*14-7,55,95),100,0,State.CompletedRound,prepared);
        State.Engines.Add(engine);return engine;
    }
    public RiderEngine? RaceEngine(string riderId)
    {
        if(State.EngineSelection.TryGetValue(riderId,out string? selected)&&EnginesFor(riderId).FirstOrDefault(x=>x.Id==selected) is {Condition:>0} manual)return manual;
        return EnginesFor(riderId).OrderByDescending(x=>x.Performance).ThenByDescending(x=>x.Condition).ThenBy(x=>x.Id).FirstOrDefault();
    }
    public RiderEngine BuyEngine(string riderId,EngineGrade grade=EngineGrade.Standard)
    {
        BetweenMatches();if(!Squad(Player.Id).Any(x=>x.Rider.Id==riderId))throw new InvalidOperationException("Silnik kupuje się dla zawodnika własnej kadry.");
        decimal price=EnginePrice(grade);if(Cash<price)throw new InvalidOperationException("Brak gotówki na silnik.");
        if(EnginesFor(riderId).Count()>=16)throw new InvalidOperationException("Limit magazynu: 16 silników na zawodnika.");
        var engine=AddEngine(riderId,price,false);Expense("engine-"+engine.Id,"Silnik "+grade+": "+Profile(riderId).Rider.Name,price);return engine;
    }
    public void SelectEngine(string riderId,string? engineId)
    {
        BetweenMatches();if(!Squad(Player.Id).Any(x=>x.Rider.Id==riderId))throw new InvalidOperationException("Zawodnik spoza kadry.");
        if(engineId is null){State.EngineSelection.Remove(riderId);return;}
        if(!EnginesFor(riderId).Any(x=>x.Id==engineId&&x.Condition>0))throw new InvalidOperationException("Nieprawidłowy lub całkowicie zużyty silnik.");
        State.EngineSelection[riderId]=engineId;
    }
    void BetweenMatches()
    {if(State.ActiveFixtureId is not null)throw new InvalidOperationException("Ta decyzja jest dostępna między meczami.");}
    Lineup PrepareEquipment(CareerFixture fixture,Lineup lineup)
    {
        if(!State.FixtureEngines.TryGetValue(fixture.Id,out var assignments)){assignments=[];State.FixtureEngines[fixture.Id]=assignments;}
        var entries=lineup.Entries.Select(entry=>
        {
            EnsureEngines(entry.Rider.Id);var engine=RaceEngine(entry.Rider.Id)!;assignments[entry.Rider.Id]=engine.Id;
            return entry with {Rider=entry.Rider with {EnginePerformance=engine.Performance}};
        }).ToArray();return lineup with {Entries=entries};
    }
    void SettleEquipment(CareerFixture fixture,MatchSession match)
    {
        if(!State.FixtureEngines.TryGetValue(fixture.Id,out var assignments))return;
        foreach(var heat in match.Results)
        foreach(var finish in heat.Finishes)
        {
            if(State.EngineUses.Any(x=>x.FixtureId==fixture.Id&&x.Heat==heat.Number&&x.RiderId==finish.RiderId))continue;
            if(!assignments.TryGetValue(finish.RiderId,out string? id))continue;
            int i=State.Engines.FindIndex(x=>x.Id==id);var engine=State.Engines[i];double wear=2+(100-engine.Reliability)*.035;
            State.Engines[i]=engine with {Condition=Math.Max(0,engine.Condition-wear),Starts=engine.Starts+1};
            State.EngineUses.Add(new(fixture.Id,heat.Number,finish.RiderId,id,wear));
        }
        foreach(var lineup in new[]{match.Home,match.Away})
        for(int i=0;i<lineup.Entries.Length;i++)
        {
            var entry=lineup.Entries[i];if(!assignments.TryGetValue(entry.Rider.Id,out string? id))continue;
            var engine=State.Engines.Single(x=>x.Id==id);lineup.Entries[i]=entry with {Rider=entry.Rider with {EnginePerformance=engine.Performance}};
        }
    }
}
