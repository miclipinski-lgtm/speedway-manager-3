using Godot;
using Speedway.Core;
namespace Speedway.Game;

public partial class Main
{
    void AddHeatProgramCards(VBoxContainer box,MatchSession m,bool interactive)
    {
        var title=Text("BIEG PO BIEGU",21,Accent);title.Name="HeatCardsHeading";box.AddChild(title);
        ManagerText(box,"Każdy bieg ma osobną kartę. Kolor pola odpowiada kaskowi; po prawej wynik biegu i narastający wynik meczu.");
        int home=0,away=0;
        for(int heat=1;heat<=15;heat++)
        {
            int number=heat;var result=m.Results.FirstOrDefault(x=>x.Number==heat);bool next=result is null&&heat==m.Heat;
            if(result is not null){home+=result.Home;away+=result.Away;}
            var card=Card(box);card.Name="HeatCard"+heat;
            ((PanelContainer)card.GetParent()).AddThemeStyleboxOverride("panel",new StyleBoxFlat {
                BgColor=next?new("20342c"):new("14231e"),BorderColor=next?Accent:new("33483b"),BorderWidthLeft=next?4:1,BorderWidthTop=1,BorderWidthRight=1,BorderWidthBottom=1,
                CornerRadiusTopLeft=10,CornerRadiusTopRight=10,CornerRadiusBottomLeft=10,CornerRadiusBottomRight=10,ContentMarginLeft=18,ContentMarginRight=18,ContentMarginTop=15,ContentMarginBottom=15});
            var header=Buttons(card);header.AddChild(Text($"{heat:00}   BIEG",23,next?Accent:Ink));
            var status=Text(result is not null?"ROZEGRANY":next?"NASTĘPNY":"PLAN",12,Muted);status.SizeFlagsHorizontal=SizeFlags.ExpandFill;header.AddChild(status);
            header.AddChild(Text(result is null?"— : —":$"{result.Home} : {result.Away}",23,Accent));
            header.AddChild(Text(result is null?"   MECZ  —":"   MECZ  "+home+" : "+away,17,Ink));
            var table=new GridContainer {Columns=4,SizeFlagsHorizontal=SizeFlags.ExpandFill};table.AddThemeConstantOverride("h_separation",14);table.AddThemeConstantOverride("v_separation",8);card.AddChild(table);
            foreach(string label in new[]{"POLE / KASK","ZAWODNIK","PKT","CZAS"})table.AddChild(Text(label,11,Muted));
            foreach(var g in m.Preview(heat))
            {
                Color colour=new(g.Helmet switch {"red"=>"ef7777","blue"=>"7bafff","white"=>"ffffff",_=>"f2df73"});
                var gate=Text($"●   {g.Gate}",17,colour);gate.CustomMinimumSize=new(105,28);table.AddChild(gate);
                var lineup=g.Helmet is "red" or "blue"?m.Home:m.Away;
                var change=m.Changes.FirstOrDefault(x=>x.Heat==number&&x.OriginalNumber==g.OriginalNumber);
                string name=g.Number==0?"Nominacja po XIII biegu":$"#{g.Number} {lineup.At(g.Number).Name}";
                if(change is not null)name+=$"   {ReserveName(change.Kind)} za #{g.OriginalNumber}";
                else if(m.IsReplacement(g.Number))name+="   [ZZ — wybierz zastępcę]";
                var rider=Text(name,16);rider.SizeFlagsHorizontal=SizeFlags.ExpandFill;rider.AutowrapMode=TextServer.AutowrapMode.WordSmart;table.AddChild(rider);
                var f=result?.Finishes.FirstOrDefault(x=>x.Number==g.Number&&x.Status!="medical_withdrawal");
                string pts="—";
                if(f is not null)
                {
                    var order=result!.Finishes.Where(x=>x.Status=="finished").OrderBy(x=>x.Place).ToArray();int i=Array.IndexOf(order,f);
                    bool bonus=i>0&&f.Points>0&&(order[i-1].Number>=9)==(f.Number>=9);
                    pts=f.Status=="finished"?f.Points+(bonus?"*":""):f.Fell?"u":"w";
                }
                var points=Text(pts,20,Accent);points.CustomMinimumSize=new(45,0);table.AddChild(points);
                var time=Text(f?.Time is double t?$"{t:0.00} s":"—",14,Muted);time.CustomMinimumSize=new(80,0);table.AddChild(time);
            }
            if(next&&interactive)
            {
                var actions=Buttons(card);actions.AddChild(ActionButton("Dokonaj zmian / ZZ",ShowManagerChanges));
                actions.AddChild(ActionButton("Obejrzyj bieg",()=>{ShowMatch();StartRace(false);},true));
                actions.AddChild(ActionButton("Pojedź samodzielnie",()=>{ShowMatch();StartRace(true);}));
            }
            if(new[]{4,7,10,13}.Contains(heat))
            {
                var service=Card(box);ManagerText(service,$"PO BIEGU {heat:00} · PRZERWA TECHNICZNA · równanie i polewanie całego toru"+(result is not null?" — wykonano":""),13,Accent);
                if(interactive&&m.Results.Count==heat&&PlayerIsHome)service.AddChild(ActionButton("Zaplanuj dodatkowe polewanie strefy",ShowProgramTrackWork));
            }
        }
    }
}
