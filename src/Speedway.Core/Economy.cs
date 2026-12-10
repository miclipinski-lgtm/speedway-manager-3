namespace Speedway.Core;

public record ContractInstallment(int Number,DateOnly Due,decimal Amount);
public record ContractQuote(decimal Signing, decimal PerPoint, decimal Support, string Evidence,bool Amateur=false,decimal PerStart=0)
{
    public decimal Forecast(int points, int bonuses = 0, bool payBonuses = true,int starts=60) =>
        Signing + Support + PerPoint * (points + (payBonuses ? bonuses : 0))+PerStart*starts;
    public ContractInstallment[] Installments(int year,int count=4)
    {
        if(count is <1 or >12)throw new ArgumentOutOfRangeException(nameof(count));
        if(Signing==0)return [];
        decimal regular=decimal.Floor(Signing/count*100)/100;
        return Enumerable.Range(0,count).Select(i=>new ContractInstallment(i+1,
            new DateOnly(year,1,15).AddMonths(i*8/count),i==count-1?Signing-regular*(count-1):regular)).ToArray();
    }
}
public static class Contracts
{
    public static ContractQuote Estimate(Rider rider, League league, int year, double competingOffers = 0,bool? amateurJunior=null)
    {
        // User's calibration, 20.10.2026: top 1.4m/14k, weak lower-league ~100k/1k; amateur U21 0/500.
        bool junior=(amateurJunior??false)&&rider.Age(year) is >=16 and <=21;
        if(junior)return new(0,0,0,"Założenie użytkownika: własny wychowanek U21, 500 zł za start, bez podpisu i punktowego.",true,500);
        // Market demands follow the rider: moving down a league does not halve a leader's pay.
        double[] levels=[35,50,65,72,80,87,94],fees=[50_000,100_000,250_000,400_000,600_000,950_000,1_400_000];
        double ability=Math.Clamp(rider.Ability,35,94);int band=Enumerable.Range(0,levels.Length-1).First(i=>ability<=levels[i+1]);
        double fee=fees[band]+(fees[band+1]-fees[band])*(ability-levels[band])/(levels[band+1]-levels[band]);
        double scarcity = 1+(league==League.Pgee?.05:0)+(rider.IsDomestic("POL")?.08:0)
            +(rider.Age(year) is >=16 and <=24?.06:0)+Math.Clamp(competingOffers,0,5)*.025;
        decimal signing=Math.Min(1_400_000,Round((decimal)(fee*scarcity),5000));
        decimal point=Math.Min(14_000,Round((decimal)Math.Max(1000,fee/100*scarcity),50));
        if(year>=2028 && league==League.M2e)
        {
            if(rider.Id is "jason-doyle" or "tai-woffinden")signing=800_000;
            if(rider.Id=="nicolai-klindt"){signing=300_000;point=4000;}
            return new(signing,point,0,"Scenariusz 2028: stawki według siły i roli. Punkty odniesienia z doniesień o rynku: Doyle i Woffinden ok. 800 tys. za podpis; oferta Klindta 300 tys. i 4 tys./pkt.");
        }
        return new(signing,point,0,"Szacunek / estymacja gry v0.8, 2026-10-21: lider M2E około 600 tys. / 6 tys.; poziom zawodnika i dostępność regulaminowa, bez rabatu za przejście do KLŻ.");
    }
    static decimal Round(decimal value, int step) => Math.Round(value/step,0,MidpointRounding.AwayFromZero)*step;
}
public record LedgerEntry(string Id, string Description, decimal Cost, decimal Paid, string Evidence);
public sealed class ClubLedger(decimal openingCash)
{
    private readonly List<LedgerEntry> entries = [];
    public IReadOnlyList<LedgerEntry> Entries => entries;
    public decimal Cash => openingCash - entries.Sum(x => x.Paid);
    public decimal Costs => entries.Sum(x => x.Cost);
    public decimal Liabilities => entries.Sum(x => x.Cost-x.Paid);
    public bool Commit(string id, string description, decimal cost, decimal paid, string evidence = "game_estimate")
    {
        if (entries.Any(x => x.Id == id)) return false;
        if (cost < 0 || paid < 0 || paid > cost || paid > Cash) throw new InvalidOperationException("Niewystarczająca gotówka lub błędne rozliczenie.");
        entries.Add(new(id,description,cost,paid,evidence));
        return true;
    }
    public void Pay(string id,decimal amount)
    {
        int index=entries.FindIndex(x=>x.Id==id);
        if(index<0)throw new InvalidOperationException("Nie znaleziono zobowiązania.");
        var entry=entries[index];
        if(amount<=0||amount>entry.Cost-entry.Paid||amount>Cash)throw new InvalidOperationException("Nieprawidłowa rata lub brak gotówki.");
        entries[index]=entry with {Paid=entry.Paid+amount};
    }
}
