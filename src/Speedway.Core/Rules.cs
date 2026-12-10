namespace Speedway.Core;

public enum League { Pgee, M2e, Klz }
public record LineupEntry(int Number, Rider Rider);
public record RuleIssue(string Code, string Message, string Reference);
public record Lineup(League League, int Year, bool Home, string Country, LineupEntry[] Entries)
{
    public Rider At(int number) => Entries.Single(x => x.Number == number).Rider;
}

public static class Rules2026
{
    public static string Reference(League league) => league switch
    { League.Pgee => "Ekstraliga 2026, art. 709", League.M2e => "M2E 2026, art. 759", _ => "KLŻ 2026, art. 1159" };

    public static IReadOnlyList<RuleIssue> Validate(Lineup lineup)
    {
        var issues = new List<RuleIssue>();
        void Fail(string code, string message) => issues.Add(new(code, message, Reference(lineup.League)));
        int first = lineup.Home ? 9 : 1;
        var entries = lineup.Entries;
        if (entries.Length is < 6 or > 8) Fail("size", "Skład musi liczyć od 6 do 8 zawodników.");
        if (entries.Select(x => x.Number).Distinct().Count() != entries.Length) Fail("numbers", "Powtórzony numer startowy.");
        if (entries.Select(x => x.Rider.Id).Distinct().Count() != entries.Length) Fail("duplicate", "Zawodnik występuje dwukrotnie w składzie.");
        if (entries.Any(x => x.Number < first || x.Number > first + 7)) Fail("range", "Numer spoza zakresu gospodarzy/gości.");
        var primary = entries.Where(x => x.Number >= first && x.Number <= first + 6).ToArray();
        if(Enumerable.Range(first,7).Any(number=>entries.All(x=>x.Number!=number)))
            issues.Add(new("unsupported_short_lineup","Ten prototyp wymaga pełnej siódemki zgłoszonych nazwisk, także przy statusie ZZ. Składy skrócone wymagają dalszej implementacji.","Zakres prototypu"));
        if (primary.Count(x => x.Rider.IsDomestic(lineup.Country)) < 4) Fail("domestic", "W podstawowej siódemce potrzeba minimum czterech uprawnionych krajowych.");
        foreach (var entry in entries)
        {
            int slot = entry.Number - first + 1;
            var rider = entry.Rider;
            if (rider.Age(lineup.Year) is not int age || rider.Nationality is null || rider.Federation is null)
            { Fail("identity", $"{rider.Name}: brak zweryfikowanego rocznika lub statusu licencji."); continue; }
            if (age < 16) Fail("minimum_age", $"{rider.Name}: poniżej wieku dopuszczenia do tej symulacji 500cc.");
            if (slot is 6 or 7 && (age > 21 || (lineup.League != League.Pgee && !rider.IsDomestic(lineup.Country))))
                Fail("junior", $"{rider.Name}: nie spełnia wymogów miejsca juniorskiego.");
            if (slot == 8 && age > 24) Fail("reserve_age", "Rezerwowy 8/16 musi spełniać U24.");
        }
        if (lineup.League == League.Pgee && !entries.Any(x => x.Number - first is 5 or 6 && x.Rider.Federation == "PZM"))
            Fail("junior_federation", "Minimum jeden junior musi mieć właściwy status licencji PZM.");
        if (!entries.Any(x => x.Number >= first && x.Number <= first + 4 && x.Rider.Age(lineup.Year) is >= 16 and <= 24))
            Fail("u24", "Pod numerem seniorskim wymagany jest zawodnik U24.");
        return issues;
    }

    public static bool CanUseTactical(int heat, int deficit, bool alreadyUsed) =>
        heat is >= 3 and <= 15 && deficit >= 6 && !alreadyUsed;

    public static bool ForeignReserveForDomesticU24(Lineup lineup)
    {
        int first = lineup.Home ? 9 : 1;
        return lineup.League == League.Pgee
            ? lineup.Entries.Count(x => x.Number >= first && x.Number <= first + 6 && x.Rider.IsDomestic(lineup.Country)) >= 5
            : lineup.Entries.Count(x => x.Number >= first && x.Number <= first + 4 && x.Rider.IsDomestic(lineup.Country)) >= 3;
    }
}

public record Gate(string GateName, int? RiderNumber, string Helmet);
public record ScheduledHeat(int Heat, Gate[] Gates);
public record HeatSet(int Id, ScheduledHeat[] Heats);

public static class Schedule
{
    private static readonly int[][] Numbers =
    [ [1,9,3,11], [15,6,14,7], [5,12,2,13], [14,4,10,6], [11,3,12,4],
      [13,2,15,1], [7,10,5,9], [3,13,4,14], [9,1,10,2], [6,11,5,12],
      [12,4,9,1], [2,15,7,11], [10,5,13,3] ];
    private static readonly string[][] Colors =
    [ ["yellow","red","white","blue"], ["red","white","blue","yellow"],
      ["yellow","blue","white","red"], ["blue","yellow","red","white"],
      ["red","white","blue","yellow"], ["red","white","blue","yellow"],
      ["white","blue","yellow","red"], ["white","red","yellow","blue"],
      ["red","yellow","blue","white"], ["white","red","yellow","blue"],
      ["blue","white","red","yellow"], ["yellow","blue","white","red"],
      ["blue","yellow","red","white"] ];
    public static ScheduledHeat Heat(int number, int set = 1)
    {
        if (number is < 1 or > 15 || set is < 1 or > 2) throw new ArgumentOutOfRangeException();
        var numbers = number <= 13 ? Numbers[number-1].Select(x => (int?)x).ToArray() : new int?[4];
        var colors = number <= 13 ? Colors[number-1] : number == 14
            ? ["yellow","red","white","blue"] : new[] {"red","yellow","blue","white"};
        if (set == 2) { numbers = [numbers[1],numbers[0],numbers[3],numbers[2]]; colors = [colors[1],colors[0],colors[3],colors[2]]; }
        return new(number, Enumerable.Range(0,4).Select(i => new Gate("ABCD"[i].ToString(),numbers[i],colors[i])).ToArray());
    }
}
