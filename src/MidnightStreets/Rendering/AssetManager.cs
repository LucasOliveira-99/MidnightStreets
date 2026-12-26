using Raylib_cs;

namespace MidnightStreets.Rendering;

internal sealed class AssetManager : IDisposable
{
    private readonly Dictionary<string, Texture2D> textures = new(StringComparer.Ordinal);
    private bool disposed;

    public static string FilePath(string relative)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "assets", relative);
        return File.Exists(path) ? path : throw new FileNotFoundException($"Recurso ausente em {relative}.", path);
    }

    // O chamador apenas utiliza a textura. A liberação pertence ao gerenciador.
    public Texture2D LoadTexture(string relative)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (textures.TryGetValue(relative, out Texture2D texture))
        {
            return texture;
        }

        texture = Raylib.LoadTexture(FilePath(relative));
        if (!Raylib.IsTextureValid(texture))
        {
            throw new InvalidDataException($"Não foi possível carregar a textura {relative}.");
        }
        Raylib.SetTextureFilter(texture, TextureFilter.Point);
        textures.Add(relative, texture);
        return texture;
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        foreach (Texture2D texture in textures.Values)
        {
            Raylib.UnloadTexture(texture);
        }
        textures.Clear();
        disposed = true;
    }
}
