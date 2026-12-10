namespace Speedway.Core;

// Medical ZZ: 2026 arts 711 / 761 / 1161; classification is supplied by the career, never by skill.
public record RiderReplacement(int Number,double Si,int Rank,int CertificateDays,bool FinalStage,string Basis);
public sealed partial class MatchSession
{
    public List<RiderReplacement> Replacements {get;}=[];
    public bool IsReplacement(int number)=>Replacements.Any(x=>x.Number==number);
    public bool IsUnavailable(int number)=>IsReplacement(number)||Injuries.ContainsKey(number);
    public void DeclareReplacement(RiderReplacement declaration)
    {
        if(Results.Count!=0||Race is not null)throw new InvalidOperationException("Status ZZ zgłasza się przed pierwszym biegiem meczu.");
        int n=declaration.Number;bool home=n>=9;var l=home?Home:Away;int first=home?9:1;
        if(n<first||n>first+4||l.Entries.All(x=>x.Number!=n)||l.At(n).Age(l.Year) is not >21)
            throw new InvalidOperationException("ZZ wymaga sklasyfikowanego seniora pod numerem 1–5 / 9–13.");
        if(declaration.Rank<1||declaration.Rank>(declaration.FinalStage?3:2)||!double.IsFinite(declaration.Si)||declaration.Si is <0 or >3||declaration.CertificateDays<15||string.IsNullOrWhiteSpace(declaration.Basis))
            throw new InvalidOperationException("Medyczna ZZ: pierwsza lub druga SI kadry w lidze, pierwsza–trzecia w finałach i zwolnienie co najmniej 15 dni.");
        if(Replacements.Any(x=>(x.Number>=9)==home))throw new InvalidOperationException("Zespół może zgłosić jednego zawodnika zastępowanego.");
        Replacements.Add(declaration);
    }
    public int ReserveStarts(int number,ReserveKind kind)=>Changes.Count(x=>x.RiderNumber==number&&x.Kind==kind&&x.Heat<Heat&&
        Results.Any(h=>h.Number==x.Heat&&h.Finishes.Any(f=>f.Number==number&&f.Status!="medical_withdrawal")));
    void AutoSelectReplacements()
    {
        foreach(var gate in Preview(Heat).Where(x=>IsReplacement(x.Number)))
        {
            var l=gate.Number>=9?Home:Away;
            var choice=ReserveChoices(gate.OriginalNumber,false,ReserveKind.Replacing).Where(x=>x.Legal)
                .OrderByDescending(x=>l.At(x.Number).Ability).ThenBy(x=>x.Number).FirstOrDefault();
            if(choice is not null)Substitute(gate.OriginalNumber,choice.Number,choice.Kind);
        }
    }
}
