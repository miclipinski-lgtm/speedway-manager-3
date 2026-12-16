namespace Speedway.Core;

public sealed partial class MatchSession
{
    public bool AiHome {get;set;}
    public bool AiAway {get;set;}
    static double RaceStrength(Rider r)=>r.Ability*.6+r.StartSkill*.15+r.DistanceSkill*.25+(r.EnginePerformance-1)*45+r.TrackKnowledge*3;
    (double Rating,bool Protected,int Points,int Starts) MatchForm(int number,Lineup lineup)
    {
        var starts=Results.SelectMany(h=>h.Finishes).Where(f=>f.Number==number).ToArray();
        double rating=RaceStrength(lineup.At(number));
        if(starts.Length==0)return (rating,false,0,0);
        int points=starts.Sum(f=>f.Points);
        double avg=(double)points/starts.Length;
        double weight=starts.Length>=2?.65:.25;
        return (rating*(1-weight)+(40+20*avg)*weight,avg>=2||starts[^1].Points==3,points,starts.Length);
    }
    public void ManageAiTeams()
    {
        if(Finished||Race is {Complete:false})return;
        foreach(bool home in new[]{true,false})
        {
            if(!(home?AiHome:AiAway))continue;var lineup=home?Home:Away;
            // Two slots, one change per slot. The same validator as the player's tiles decides legality.
            for(int pass=0;pass<2;pass++)
            {
                var candidates=new List<(int Original,int Rider,ReserveKind Kind,double Gain)>();
                foreach(var g in Preview(Heat).Where(g=>(g.OriginalNumber>=9)==home))
                {
                    if(IsReplacement(g.OriginalNumber)||Changes.Any(c=>c.Heat==Heat&&c.OriginalNumber==g.OriginalNumber&&c.Kind!=ReserveKind.Ordinary))continue;
                    bool missing=IsUnavailable(g.Number);
                    var form=MatchForm(g.Number,lineup);
                    if(!missing&&form.Protected)continue;
                    double current=missing?-100:form.Rating;
                    foreach(var c in ReserveChoices(g.OriginalNumber,false,ReserveKind.Ordinary,ReserveKind.Tactical).Where(c=>c.Legal))
                    {
                        var sub=MatchForm(c.Number,lineup);
                        if(!missing&&Heat>=14&&form.Starts>0&&
                            (sub.Starts==0||sub.Points*form.Starts<form.Points*sub.Starts))continue;
                        double gain=sub.Rating-current;
                        if(c.Kind==ReserveKind.Tactical)
                        {
                            if(Heat<=3)continue;
                            if(Heat==4&&!IsUnavailable(g.Number)&&!Results.Any(h=>h.Finishes.Any(f=>f.Number==g.Number)))continue;
                            // Spending a tactical ride requires a meaningful advantage over the scheduled rider.
                            if(Heat<14 && gain<6)continue;
                        }
                        if(gain>1)candidates.Add((g.OriginalNumber,c.Number,c.Kind,gain));
                    }
                }
                var best=candidates.OrderByDescending(c=>c.Gain).ThenBy(c=>c.Kind).ThenBy(c=>c.Original).ThenBy(c=>c.Rider).FirstOrDefault();
                if(best.Gain<=0)break;Substitute(best.Original,best.Rider,best.Kind);
            }
        }
    }
}
