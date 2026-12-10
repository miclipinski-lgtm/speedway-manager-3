using Godot;
namespace Speedway.Game;

internal record FictionalSponsor(string Id,string Name,string Tagline,string Background,string Ink);
internal static class SequelSponsors
{
    public static readonly FictionalSponsor[] All=[new("gravix","GRAVIX","MATERIAŁY / TOR / PASJA","e9eddf","172725"),new("zar","ŻAR","ENERGIA DLA SPORTU","ee592f","fff4dd"),new("torq","TORQ LAB","RACING ENGINEERING","101d27","bce7e7"),new("polnoc","PÓŁNOC","TWÓJ KIERUNEK","c5d7ed","203444"),new("linia","LINIA","LOGISTICS / NEXT MOVE","d8e776","172725")];
    static readonly Dictionary<string,ImageTexture> textures=[];
    public static ImageTexture Icon(string id)
    {
        if(textures.TryGetValue(id,out var t))return t;
        var img=new Image();var error=img.LoadSvgFromString(System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://Assets/"+id+".svg")),2);
        if(error!=Error.Ok)throw new InvalidOperationException("Nie można odczytać autorskiego logo: "+id);
        return textures[id]=ImageTexture.CreateFromImage(img);
    }
    public static void Board(Node3D parent,FictionalSponsor sponsor,float width=7,float height=1.45f)
    {
        Geo.Box(parent,new(width,height,.13f),Vector3.Zero,Geo.Paint(sponsor.Background,.45f),.04f);
        var icon=new StandardMaterial3D{AlbedoTexture=Icon(sponsor.Id),Transparency=BaseMaterial3D.TransparencyEnum.Alpha,Roughness=.55f,CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        Geo.Mesh(parent,new QuadMesh{Size=new(height*.85f,height*.85f)},icon,new(-width*.37f,0,.075f));
        Geo.Text(parent,sponsor.Name,new(width*.06f,height*.10f,.082f),height*.42f,new(sponsor.Ink));
        Geo.Text(parent,sponsor.Tagline,new(width*.06f,-height*.29f,.082f),height*.11f,new(sponsor.Ink));
        Geo.Merge(parent);
    }
}
