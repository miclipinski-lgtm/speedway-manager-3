namespace Speedway.Core;

public enum DuelDrill { Inside, Outside, Outward }

// Deliberately staged training situations, not historical heats or career results.
public static class DuelPractice
{
    public static MatchSession Create(DuelDrill drill)
    {
        var teams=DemoTeams.Create();var session=new MatchSession(teams.Home,teams.Away,2027);
        session.Prepare(TrackWork.Water);session.StartHeat();var race=session.Race!;
        while(race.Time<1)race.Step();
        var positions=drill switch
        {
            DuelDrill.Inside=>new[]{(82d,3.0,18d),(80d,1.0,19d),(77d,8.0,18d),(74d,11.0,19d)},
            DuelDrill.Outside=>new[]{(82d,12.0,18d),(80d,13.0,19d),(77d,5.0,18d),(74d,8.0,19d)},
            _=>new[]{(82d,6.3,20d),(82.1,7.6,19d),(77d,2.5,18d),(74d,11.0,19d)}
        };
        int[] numbers=[9,1,11,3];
        for(int i=0;i<numbers.Length;i++)
        {
            var b=race.Bikes.Single(b=>b.Starter.Number==numbers[i]);var p=positions[i];
            b.Distance=p.Item1;b.Lane=p.Item2;b.Speed=p.Item3;b.Heading=drill==DuelDrill.Outward&&i==0?.20:0;
            b.Lean=.80;b.RollVelocity=0;b.SlipAngle=.28;b.FinishTime=null;b.Duel=DuelAction.None;
        }
        RacingSpace.Resolve(session.Track,race.Bikes);return session;
    }
}
