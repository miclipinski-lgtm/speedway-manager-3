namespace Speedway.Core;

public enum TrainingKind { TrackTeam,Starts,Distance,General }
public record SkillGain(string RiderId,double Ability,double Start,double Distance);
public record TrainingSession(int Round,TrainingKind Kind,decimal Cost,SkillGain[] Gains,string Evidence="Parametry rozwoju i kosztów gry 2026-10-20");

public sealed partial class Career
{
    public const decimal TeamTrainingCost=12_000;
    public static decimal TrainingCost(TrainingKind kind)=>kind switch{TrainingKind.TrackTeam=>TeamTrainingCost,TrainingKind.Starts=>6000,TrainingKind.Distance=>7000,_=>8000};
    public void TrainRider(string id,TrainingKind kind)
    {
        BetweenMatches();if(kind==TrainingKind.TrackTeam)throw new InvalidOperationException("Trening zespołu wybierz w przygotowaniu toru.");
        if(!Squad(Player.Id).Any(x=>x.Rider.Id==id))throw new InvalidOperationException("Wybierz zawodnika własnej kadry.");
        if(IsInjured(id))throw new InvalidOperationException("Kontuzjowany zawodnik nie może trenować.");
        if(State.TrainingSessions.Any(x=>x.Round==State.CompletedRound&&x.Kind!=TrainingKind.TrackTeam&&x.Gains.Any(g=>g.RiderId==id)))throw new InvalidOperationException("Ten zawodnik wykorzystał indywidualny trening między tymi kolejkami.");
        var cost=TrainingCost(kind);if(Cash<cost)throw new InvalidOperationException("Brak gotówki na trening.");
        var gain=Develop(id,kind);State.TrainingSessions.Add(new(State.CompletedRound,kind,cost,[gain]));
        Expense("training-"+State.TrainingSessions.Count,"Trening "+kind+": "+Profile(id).Rider.Name,cost);
    }
    void CheckTeamTraining()
    {
        if(State.TrainingSessions.Count(x=>x.Round==State.CompletedRound&&x.Kind==TrainingKind.TrackTeam)>=2)throw new InvalidOperationException("Limit: dwa treningi torowe zespołu między kolejkami.");
        if(!Squad(Player.Id).Any(x=>!IsInjured(x.Rider.Id)))throw new InvalidOperationException("Brak zdrowych zawodników do treningu.");
    }
    void DevelopTeam()
    {
        var gains=Squad(Player.Id).Where(x=>!IsInjured(x.Rider.Id)).Select(x=>x.Rider.Id).ToArray().Select(id=>Develop(id,TrainingKind.TrackTeam)).ToArray();
        State.TrainingSessions.Add(new(State.CompletedRound,TrainingKind.TrackTeam,TeamTrainingCost,gains));
    }
    SkillGain Develop(string id,TrainingKind kind)
    {
        int i=State.Riders.FindIndex(x=>x.Rider.Id==id);var profile=State.Riders[i];var rider=profile.Rider;
        double age=rider.Age(State.Year)<=21?1.2:rider.Age(State.Year)<=24?1:rider.Age(State.Year)<=30?.8:.55;
        double ability=kind switch{TrainingKind.Starts=>.10,TrainingKind.Distance=>.15,TrainingKind.General=>.24,_=>.14};
        double start=kind==TrainingKind.Starts?.40:kind==TrainingKind.TrackTeam?.18:.12;
        double distance=kind==TrainingKind.Distance?.40:kind==TrainingKind.TrackTeam?.25:.12;
        double Grow(double skill,double delta)=>Math.Max(skill,Math.Min(95,skill+delta*age));
        var updated=rider with {Ability=Grow(rider.Ability,ability),StartSkill=Grow(rider.StartSkill,start),DistanceSkill=Grow(rider.DistanceSkill,distance)};
        State.Riders[i]=profile with {Rider=updated};return new(id,updated.Ability-rider.Ability,updated.StartSkill-rider.StartSkill,updated.DistanceSkill-rider.DistanceSkill);
    }
    public SkillGain Development(string id)
    {
        var rows=State.TrainingSessions.SelectMany(x=>x.Gains).Concat(State.AiInvestments.SelectMany(x=>x.Gains)).Where(x=>x.RiderId==id).ToArray();return new(id,rows.Sum(x=>x.Ability),rows.Sum(x=>x.Start),rows.Sum(x=>x.Distance));
    }
}
