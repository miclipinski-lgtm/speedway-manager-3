using Godot;
using Speedway.Core;
namespace Speedway.Game;

public partial class Main
{
    static void CheckFold()
    {
        static Bike Trial(double leadLane,double? input){
            var t=DemoTeams.Create();
            var race=new RaceSimulation(new TrackState(),[new Starter(9,t.Home.At(9),"red"),new Starter(1,t.Away.At(1),"white")],41);
            while(race.Time<.65)race.Step();
            var b=race.Bikes[0];var a=race.Bikes[1];
            b.Distance=28;b.Lane=2.3;b.Speed=22;b.Heading=b.Lean=b.RollVelocity=0;
            a.Distance=33;a.Lane=leadLane;a.Speed=22;a.Heading=-.12;a.Lean=.6;
            for(int i=0;i<13;i++){
                race.Step(input==null?null:b.Starter.Rider.Id,input==null?null:new RiderControl(1,input.Value));
                if(race.NeedsRestart)throw new Exception("Unsafe entry");
            }
            return b;
        }
        foreach(double? input in new double?[]{null,0}){
            var cover=Trial(3.14,input);var clear=Trial(10.2,input);
            GD.Print(FormattableString.Invariant($"FOLD {input} cover={cover.Lean:F3} free={clear.Lean:F3} response={cover.ClosingResponse:F3}"));
            if(cover.Lean<=clear.Lean+.055||clear.ClosingResponse>.001||cover.Throttle>=.99)throw new Exception("Missing or spurious cover");
        }
        if(Trial(3.14,.55).Lean>=0)throw new Exception("Assist overrode explicit steering");
    }
    static void HandlingChecks()
    {
        CheckFold();
        var stats=new double[48,13];
        Parallel.For(0,48,new ParallelOptions{MaxDegreeOfParallelism=6},k=>{
            var teams=DemoTeams.Create();
            var track=ClubVenues.Track(new[]{"ks-torun","start-gniezno","gkm-grudziadz","player"}[k%4]);
            track.ResetMeetingMoisture(k%8<4?.27:.45,false);
            var m=new MatchSession(teams.Home,teams.Away,(uint)(1927+k),track);m.StartHeat();
            var race=m.Race!;
            var last=new double[4];var sign=new int[4];
            while(!race.Complete&&!race.NeedsRestart&&race.SequenceTime<130){
                race.Step();
                foreach(var b in race.Bikes){
                    int i=b.Gate;
                    if(b.ClosingResponse>.35)stats[k,11]++;
                    if(b.ClosingResponse>.35&&!track.InCorner(b.Distance))stats[k,12]++;
                    double straight=track.DistanceToCorner(b.Distance);
                    if(b.Speed>13&&straight>14&&straight<track.Straight-14&&b.FinishTime==null&&!b.Fell){
                        stats[k,0]++;
                        stats[k,1]+=Math.Abs(b.Lean);
                        stats[k,2]+=Math.Abs(b.Lean-last[i]);
                        if(Math.Abs(b.Lean)>.14){
                            int direction=Math.Sign(b.Lean);
                            if(sign[i]*direction<0)stats[k,3]++;
                            sign[i]=direction;
                        }
                    }else sign[i]=0;
                    last[i]=b.Lean;
                    if(b.Speed>13&&track.InCorner(b.Distance)&&b.FinishTime==null){
                        stats[k,7]++;stats[k,8]+=Math.Abs(b.RollVelocity);
                        if(b.Lane>track.WidthAt(b.Distance)*.55)stats[k,9]++;
                    }
                }
            }
            foreach(var e in race.Incidents)Console.WriteLine($"INCIDENT {k} {e.Cause} {e.Speed:F1} {e.Impact:F1}");
            stats[k,4]=race.Passes.Count;stats[k,5]=race.ContactFrames;stats[k,6]=race.Incidents.Count;
            stats[k,10]=race.Bikes.Min(b=>b.FinishTime??130);
            if(!race.Complete&&!race.NeedsRestart)throw new Exception("Stalled");
        });
        double Sum(int col)=>Enumerable.Range(0,48).Sum(k=>stats[k,col]);
        GD.Print(FormattableString.Invariant($"STRAIGHT seconds={Sum(0)/60:F2} meanLean={Sum(1)/Sum(0):F4} rollRate={60*Sum(2)/Sum(0):F3} reversals={Sum(3)} perMinute={3600*Sum(3)/Sum(0):F3}"));
        GD.Print(FormattableString.Invariant($"CORNER rollRate={Sum(8)/Sum(7):F3} outside={Sum(9)/Sum(7):F3} passes={Sum(4)} contactFrames={Sum(5)} incidents={Sum(6)} medianWinner={Enumerable.Range(0,48).Select(k=>stats[k,10]).Order().ElementAt(24):F2}"));
        GD.Print($"RESPONSE {Sum(11)} approach {Sum(12)}");
        if(Sum(0)==0||3600*Sum(3)/Sum(0)>20||Sum(12)==0||Sum(4)==0)
            throw new Exception("Straight stability or race interaction regression");
        var file=ProjectSettings.GlobalizePath("user://career-2027.json");
        if(System.IO.File.Exists(file)){
            var career=new Career(CareerFiles.Load(file));
            var state=career.State;
            GD.Print("CAREER ",state.Year," ",state.CompletedRound," ",state.ActiveFixtureId);
            if(state.ActiveMatch!=null||career.NextPlayerFixture!=null){
                var match=career.BeginMatch();
                int initial=match.Results.Count;
                GD.Print($"RESUME {match.Heat} {match.HomeScore}-{match.AwayScore}");
                string probe=System.IO.Path.Combine(System.IO.Path.GetTempPath(),$"sm3-check-{Guid.NewGuid():N}.json");
                while(!match.Finished){
                    match.SkipHeat();
                    career.Checkpoint(match);
                    if(match.Results.Count==initial+1){
                        try{
                            CareerFiles.Save(state,probe);
                            career=new Career(CareerFiles.Load(probe));
                            state=career.State;
                            var restored=career.BeginMatch();
                            if(restored.Results.Count!=match.Results.Count||restored.HomeScore!=match.HomeScore||restored.AwayScore!=match.AwayScore)
                                throw new Exception("Match checkpoint mismatch");
                            match=restored;
                            GD.Print($"SAVE_RELOAD_OK {match.Results.Count}");
                        }finally{System.IO.File.Delete(probe);}
                    }else match=MatchSession.Restore(state.ActiveMatch!);
                }
                if(match.Results.Count!=15)throw new Exception("Incomplete match");
                GD.Print("MATCH_OK ",match.Results.Count);
            }
        }
    }
}
