using MidnightStreets.Rendering;

namespace MidnightStreets.Core;

internal abstract class GameScene
{
    public abstract void LoadAssets(AssetManager assets);
    public abstract void Update(float deltaSeconds);
    public abstract void Draw();
}
