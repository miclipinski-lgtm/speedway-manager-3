namespace Speedway.Core;

public sealed partial class MatchSession
{
    public void AutoReplaceInjured()
    {
        if(Finished||Race is {Complete:false})return;
        foreach(var gate in Preview(Heat))
        {
            if(!Injuries.ContainsKey(gate.Number)||IsReplacement(gate.OriginalNumber))continue;
            var lineup=gate.Number>=9?Home:Away;
            var replacement=ReserveChoices(gate.OriginalNumber,false,ReserveKind.Ordinary).Where(x=>x.Legal)
                .Where(x=>lineup.At(x.Number).Age(lineup.Year)<=21&&lineup.At(x.Number).IsDomestic(lineup.Country))
                .OrderByDescending(x=>lineup.At(x.Number).Ability).ThenBy(x=>x.Number).FirstOrDefault();
            if(replacement is not null)Substitute(gate.OriginalNumber,replacement.Number,ReserveKind.Ordinary);
        }
    }
    public void RestartHeat()
    {
        if(Race is not {NeedsRestart:true})throw new InvalidOperationException("Bieg nie wymaga powtórki.");
        foreach(var b in Race.Bikes.Where(x=>x.InjuryMatches>0))Injuries[b.Starter.Number]=b.InjuryMatches;
        foreach(var victim in Race.Bikes.Where(x=>!x.Excluded&&x.InjuryMatches>0).ToArray())
        {
            var gate=Preview(Heat).Single(x=>x.Number==victim.Starter.Number);
            var lineup=gate.Number>=9?Home:Away;
            var kind=Changes.FirstOrDefault(x=>x.Heat==Heat&&x.OriginalNumber==gate.OriginalNumber)?.Kind??ReserveKind.Ordinary;
            var replacement=ReserveChoices(gate.OriginalNumber,true).Where(x=>x.Legal&&x.Kind==kind)
                .Where(x=>lineup.At(x.Number).Age(lineup.Year)<=21&&lineup.At(x.Number).IsDomestic(lineup.Country))
                .OrderByDescending(x=>lineup.At(x.Number).Ability).ThenBy(x=>x.Number).FirstOrDefault();
            if(replacement is null)continue;
            Substitute(gate.OriginalNumber,replacement.Number,kind,true);
            Race.ReplaceInjuredForRestart(victim.Starter.Number,new(replacement.Number,lineup.At(replacement.Number),gate.Helmet));
        }
        Race.Restart();
    }
}
