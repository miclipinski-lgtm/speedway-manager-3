using Speedway.Core;
using System.Text.Json;
namespace Speedway.Checks;
public static class CareerBalanceAudit
{
    public static int Run(string root)
    {
        try
        {
            string path=Path.Combine(root,"work/appdata/Godot/app_userdata/Speedway Manager 2027 — prototyp/career-2027.json");
            var c=new Career(CareerFiles.Load(path));var matches=c.State.Matches.Where(m=>c.State.Fixtures.Any(f=>f.Id==m.FixtureId&&(f.HomeId==c.Player.Id||f.AwayId==c.Player.Id))).ToArray();
            Console.WriteLine($"CAREER_AUDIT club={c.Player.Name} matches={matches.Length} completed-round={c.State.CompletedRound} league-riders={c.LeagueStatistics(c.Player.League).Length}");
            if(c.State.ActiveFixtureId is not null){Console.WriteLine("AUDIT_ACTIVE_MATCH no simulation");return 0;}
            if(c.NextPlayerFixture is null&&!c.SeasonFinished)c.CompleteRound();
            Console.WriteLine("AI_PREPARATION "+string.Join(" | ",c.State.AiInvestments.Where(i=>i.RiderId is not null&&i.Description.StartsWith("Kontrakt")).Select(i=>c.Club(i.ClubId).Name+": "+i.Description)));
            if(c.NextPlayerFixture is not {} fixture)return 0;string state=JsonSerializer.Serialize(c.State,World.Json);
            foreach(string mode in new[]{"AI","clean-inside","clean-outside","curb-rail"})
            {
                var copy=new Career(JsonSerializer.Deserialize<CareerState>(state,World.Json)!);var m=copy.BeginMatch();bool home=fixture.HomeId==copy.Player.Id;
                while(!m.Finished)
                {
                    if(mode=="AI"){m.SkipHeat();continue;}
                    m.StartHeat();int limit=0;
                    while(!m.Race!.Complete)
                    {
                        if(m.Race.NeedsRestart)m.RestartHeat();var race=m.Race;var b=race!.Bikes.FirstOrDefault(b=>(b.Starter.Number>=9)==home&&!b.Fell&&!b.Excluded&&!b.RemovedFromTrack);
                        if(b is null)race.Step();else
                        {
                            double fraction=mode=="clean-outside"?.70:.14;
                            double desired=Math.Clamp((fraction*m.Track.WidthAt(b.Distance)-b.Lane)*.13,-.32,.32);
                            double radius=m.Track.LocalRadius(b.Distance,b.Lane),yaw=(m.Track.InCorner(b.Distance)?b.Speed/radius:0)-(desired-b.Heading)*2.8;
                            if(!m.Track.InCorner(b.Distance)&&m.Track.InCorner(b.Distance+b.Speed*.18))yaw+=b.Speed/radius*.55;
                            double steer=mode=="curb-rail"?-1:-Math.Atan(yaw*Math.Max(4,b.Speed)/9.81)/RaceSimulation.MaxLean;
                            race.Step(b.Starter.Rider.Id,new(1,steer));
                        }
                        if(++limit>60000)throw new Exception("Limit symulacji audytu.");
                    }
                    m.Collect();
                }
                Console.WriteLine($"AUDIT_NEXT {mode} {copy.Club(fixture.HomeId).Name} {m.HomeScore}:{m.AwayScore} {copy.Club(fixture.AwayId).Name} incidents={m.Results.Sum(h=>h.Incidents?.Length??0)}");
            }
            Console.WriteLine("AUDIT_ORIGINAL_NOT_WRITTEN scripted controllers are comparisons, not reconstructed human inputs");return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
