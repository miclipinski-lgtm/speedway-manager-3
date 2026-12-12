using System.Text.Json;

namespace Speedway.Core;

public record RiderIdentity(string Id, string Name, string? ProfileUrl, int? BirthYear,
    string? Nationality, string? Federation, string IdentityStatus);
public record Club(string Id, string Name, string? League2026);
public record Observation(string RiderId, string ClubId, string ClubName, string League,
    int Season, bool Classified, int Matches, int Starts, int Points, int Bonuses,
    double Average, double DerivedAverage, double HomeAverage, double AwayAverage,
    string SourceUrl, string Retrieved, string[] ValidationIssues);
public record World(int SchemaVersion, string Scenario, int CareerYear, int RosterYear, int RuleYear,
    string DataStatus, RiderIdentity[] Riders, Club[] Clubs, Observation[] Observations)
{
    public static readonly JsonSerializerOptions Json = new()
    { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };
    public static World Load(string path) => JsonSerializer.Deserialize<World>(File.ReadAllText(path), Json)
        ?? throw new InvalidDataException("Nie można odczytać bazy świata.");
}

public record Rider(string Id, string Name, int? BirthYear, string? Nationality, string? Federation,
    double Ability, double StartSkill, double DistanceSkill, double TrackKnowledge = 0,
    bool Generated = false,double EnginePerformance=1)
{
    public RidingStyle? Style {get;init;}
    public int? Age(int year) => BirthYear is int birth ? year - birth : null;
    public bool IsDomestic(string country) => Nationality == country && Federation == FederationFor(country);
    public static string FederationFor(string country) => country switch
    { "POL" => "PZM", "GER" => "DMSB", "LAT" => "LaMSF", _ => country };
}

public static class Ratings
{
    // A deliberately conservative aggregate-only estimate, not a measured skill or GuruStats input.
    public static Rider From(World world, string id)
    {
        var identity = world.Riders.Single(x => x.Id == id);
        var rows = world.Observations.Where(x => x.RiderId == id && x.Starts > 0).ToArray();
        double weight = rows.Sum(x => Math.Min(x.Starts, 70) * (x.Season == 2026 ? 1.0 : .55));
        double score = rows.Sum(x => (x.DerivedAverage + (x.League switch { "pgee" => .65, "m2e" => .3, _ => 0 }))
            * Math.Min(x.Starts, 70) * (x.Season == 2026 ? 1.0 : .55));
        double ability = Math.Clamp(30 + 20 * (weight > 0 ? score / weight : 1.1), 30, 94);
        return new(id, identity.Name, identity.BirthYear, identity.Nationality, identity.Federation,
            ability, ability, ability);
    }
}
