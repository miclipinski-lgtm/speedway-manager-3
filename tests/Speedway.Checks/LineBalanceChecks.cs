using Speedway.Core;
namespace Speedway.Checks;
public static class LineBalanceChecks
{
    public static int Quick(string root)
    {
        int failed=0;var teams=DemoTeams.Create();var rider=teams.Home.At(9) with {Ability=75,StartSkill=75,DistanceSkill=75,TrackKnowledge=.7};
        double Trial(string venue,double moisture,double fraction,bool rail=false,bool preparedOutside=false)
        {
            var track=ClubVenues.Track(venue);track.ResetMeetingMoisture(moisture,false);track.Ruts.Clear();
            if(preparedOutside){track.Prepare(TrackWork.Harrow,TrackZone.Outside);track.Prepare(TrackWork.Water,TrackZone.Outside);track.LimitPrematchMoisture();}
            var race=new RaceSimulation(track,[new(9,rider,"red")],101);
            while(race.Time<.7)race.Step(rider.Id,new(0,0));var bike=race.Bikes[0];bike.Distance=0;bike.Lane=fraction*track.WidthAt(0);bike.Speed=20;
            int steps=0;while(!race.Complete&&!race.NeedsRestart&&steps++<15000)
            {
                double desired=Math.Clamp((fraction*track.WidthAt(bike.Distance)-bike.Lane)*.13,-.32,.32);
                double yaw=(track.InCorner(bike.Distance)?bike.Speed/track.LocalRadius(bike.Distance,bike.Lane):0)-(desired-bike.Heading)*2.8;
                if(!track.InCorner(bike.Distance)&&track.InCorner(bike.Distance+bike.Speed*.18))yaw+=bike.Speed/track.LocalRadius(bike.Distance,bike.Lane)*.55;
                double steering=-Math.Atan(yaw*Math.Max(4,bike.Speed)/9.81)/RaceSimulation.MaxLean;
                race.Step(rider.Id,new(1,rail?-1:steering));
            }
            return bike.FinishTime is {} finish?finish-.7:999;
        }
        bool outerWin=false,innerWin=false;
        foreach(var venue in new[]{"ks-torun","start-gniezno","gkm-grudziadz","player"})foreach(double water in new[]{.25,.45})
        {
            double inside=Trial(venue,water,.14),outside=Trial(venue,water,.70);Console.WriteLine($"LINE_PACE {venue} water={water:0.00} inside={inside:0.00} outside={outside:0.00}");
            outerWin|=outside<inside-.15;innerWin|=inside<outside-.15;
            if(inside==999||outside==999){Console.Error.WriteLine("FAIL Nieukończona próba ścieżki");failed++;}
        }
        if(!outerWin){Console.Error.WriteLine("FAIL Brak skutecznej szerokiej ścieżki");failed++;}else Console.WriteLine("OK Szeroka ścieżka może wygrać przy właściwej nawierzchni");
        if(!innerWin){Console.Error.WriteLine("FAIL Krawężnik przestał być użyteczną strategią");failed++;}else Console.WriteLine("OK Suchy/ubity profil zachowuje zalety krótszej drogi");
        double preparedInside=Trial("ks-torun",.27,.14,preparedOutside:true),preparedWide=Trial("ks-torun",.27,.70,preparedOutside:true);
        Console.WriteLine($"WORKING_OUTSIDE inside={preparedInside:0.00} wide={preparedWide:0.00}");
        if(preparedWide>=preparedInside-.7){Console.Error.WriteLine("FAIL Przygotowana zewnętrzna nie daje wyraźnego napędu");failed++;}else Console.WriteLine("OK Pracująca, nawodniona zewnętrzna daje realną przewagę czasu");
        double clean=Trial("player",.42,.14),railTime=Trial("player",.42,.14,true);Console.WriteLine($"CURB_RAIL clean={clean:0.00} rail={railTime:0.00}");
        if(railTime<clean){Console.Error.WriteLine("FAIL Opieranie o krawężnik szybsze od czystego przejazdu");failed++;}else Console.WriteLine("OK Stałe wciskanie w krawężnik nie zastępuje poprawnego prowadzenia");
        return failed;
    }
}
