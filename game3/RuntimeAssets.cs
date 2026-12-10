using Godot;
namespace Speedway.Game;
internal static class RuntimeAssets
{
    static readonly Dictionary<string,ImageTexture> textures=[];
    public static ImageTexture Texture(string name,bool normal=false)
    {
        if(textures.TryGetValue(name,out var texture))return texture;
        var image=Image.LoadFromFile(ProjectSettings.GlobalizePath("res://Assets/"+name));
        if(image is null||image.IsEmpty())throw new InvalidOperationException("Brak lokalnego materiału: "+name);
        image.GenerateMipmaps(normal);return textures[name]=ImageTexture.CreateFromImage(image);
    }
}
