namespace Speedway.Core;

public sealed partial class Career
{
    void AssignHistoricalSquads()
    {
        foreach(var club in State.Clubs.Where(x=>x.Id!="player"))
        {
            var members=State.Riders.Where(x=>x.RegisteredClubId==club.Id).Select(x=>x.Rider).ToList();
            var juniors=members.Where(x=>x.Age(State.Year)<=21&&x.IsDomestic(club.Country)).OrderByDescending(x=>x.Ability).Take(2).ToList();
            while(juniors.Count<2){var rider=AcademyRider(club,juniors.Count);members.Add(rider);juniors.Add(rider);}
            foreach(var junior in juniors)
            {
                int i=State.Riders.FindIndex(x=>x.Rider.Id==junior.Id);
                State.Riders[i]=State.Riders[i] with {AcademyClubId=club.Id,AcademyEvidence=junior.Generated?"Fikcyjny wychowanek wygenerowany do scenariusza":"Założenie gry: miejscowa grupa juniorska z rejestru 2026; historia pierwszej licencji niezweryfikowana"};
            }
            if(!members.Except(juniors).Any(x=>x.Age(State.Year)<=24))members.Add(AcademyRider(club,2));
            var seven=SelectSeven(members,club);
            foreach(var rider in seven)SignAi(club,rider);
            var reserve=members.Where(x=>seven.All(r=>r.Id!=x.Id)&&x.Age(State.Year)<=24).OrderByDescending(x=>x.Ability).FirstOrDefault();
            if(reserve is not null)SignAi(club,reserve);
            // Keep established riders at their club even if the 2027 age boundary moves them out of the best legal seven.
            foreach(var rider in members.Where(x=>x.Age(State.Year)>21&&x.Ability>=58&&State.Contracts.All(c=>c.RiderId!=x.Id)).OrderByDescending(x=>x.Ability).Take(Math.Max(0,11-Squad(club.Id).Count())))SignAi(club,rider);
        }
    }
    Rider AcademyRider(CareerClub club,int index)
    {
        string id=club.Id+"-academy-"+index;
        string name=club.Id=="player"?new[]{"Jan Rudzki","Michał Wilk","Filip Brzeziński","Kacper Lis"}[index%4]:$"Junior {index+1} · {club.Name.Split(' ').Last()}";
        var rider=new Rider(id,name,2009+index%2,club.Country,Rider.FederationFor(club.Country),35+index*2,34+index*2,35+index*2,0,true);
        State.Riders.Add(new(rider,null,"Fikcyjny wychowanek / brak danych historycznych",club.Name,"scenario://academy","2026-10-20","generated_scenario_identity",club.Id,club.Id,"Fikcyjny wychowanek scenariusza gry"));return rider;
    }
    void AddPlayerAcademy()
    {for(int i=0;i<2;i++)SignAi(Player,AcademyRider(Player,i));}
    public Rider PromoteAcademy()
    {
        if(State.ActiveFixtureId is not null)throw new InvalidOperationException("Juniora ze szkółki zgłasza się między meczami.");
        int count=State.Riders.Count(x=>x.AcademyClubId==Player.Id);
        if(count>=4||Squad(Player.Id).Count()>=12)throw new InvalidOperationException("Limit: czterech wychowanków szkółki i dwunastu zawodników w kadrze.");
        if(Cash<50_000)throw new InvalidOperationException("Szkolenie i przygotowanie dodatkowego juniora wymaga 50 tys. zł.");
        var rider=AcademyRider(Player,count);SignAi(Player,rider);Expense("academy-"+rider.Id,"Szkolenie dodatkowego wychowanka / koszt gry",50_000);return rider;
    }
}
