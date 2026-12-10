namespace Speedway.Core;

public record ProgramCell(string Text,string Detail,int Heat=0,ReserveKind? Kind=null);
public sealed partial class MatchSession
{
    // Display order is chronological; regulatory counters remain independent.
    public ProgramCell[] RiderCard(int number)
    {
        var cells=new List<ProgramCell>();
        foreach(var heat in Results.OrderBy(x=>x.Number))
        {
            var gate=Preview(heat.Number).FirstOrDefault(x=>x.OriginalNumber==number);
            if(gate is not null&&gate.Number!=number&&!heat.Finishes.Any(f=>f.Number==number&&f.Status=="medical_withdrawal"))cells.Add(new("-",$"Bieg {heat.Number}: zastąpiony przez #{gate.Number}",heat.Number));
            var finish=heat.Finishes.FirstOrDefault(x=>x.Number==number);
            if(finish is null)
            {
                if(gate is not null&&gate.Number==number)cells.Add(new("ns",$"Bieg {heat.Number}: nie wystartował",heat.Number));
                continue;
            }
            var order=heat.Finishes.Where(x=>x.Status=="finished").OrderBy(x=>x.Place).ToArray();int ix=Array.IndexOf(order,finish);
            bool bonus=ix>0&&finish.Points>0&&(order[ix-1].Number>=9)==(number>=9);
            string points=finish.Status=="finished"?finish.Points+(bonus?"*":""):finish.Fell?"u":"w";
            var change=Changes.FirstOrDefault(x=>x.Heat==heat.Number&&x.RiderNumber==number);
            cells.Add(new(points,$"Bieg {heat.Number}"+(change is null?"":change.Kind==ReserveKind.Tactical?" / RT":change.Kind==ReserveKind.Replacing?" / ZZ":" / RZ"),heat.Number,change?.Kind));
        }
        while(cells.Count<7)cells.Add(new("",""));
        return cells.ToArray();
    }
}
