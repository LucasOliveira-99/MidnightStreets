using MidnightStreets.Core;
using MidnightStreets.Scenes;

namespace MidnightStreets;

internal static class Program
{
    private static void Main()
    {
        GameManager.Run(new TestScene());
    }
}
