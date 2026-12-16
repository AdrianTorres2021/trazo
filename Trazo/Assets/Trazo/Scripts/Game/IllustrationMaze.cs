using Trazo.Core;

namespace Trazo.Game
{
    /// <summary>
    /// Laberinto fijo para las ilustraciones de Inicio y Cómo jugar. Los niveles que se juegan
    /// no salen de aquí: los crea <see cref="LevelGenerator"/> a partir de su número.
    /// </summary>
    public static class IllustrationMaze
    {
        static MazeData _maze;

        public static MazeData Get()
        {
            if (_maze == null)
                _maze = MazeData.Parse(Text, "ilustración");
            return _maze;
        }

        const string Text =
            "+--+--+--+  +--+--+--+--+\n" +
            "|        |  |           |\n" +
            "+  +--+  +  +  +  +--+  +\n" +
            "|  |  |  |  |  |  |  |  |\n" +
            "+  +  +  +  +  +  +  +  +\n" +
            "|  |     |  |  |  |  |  |\n" +
            "+  +--+--+  +  +  +  +  +\n" +
            "|           |  |  |  |  |\n" +
            "+  +--+--+--+--+  +  +  +\n" +
            "|        |     |  |     |\n" +
            "+--+--+  +  +  +  +--+--+\n" +
            "|     |  |  |  |        |\n" +
            "+  +  +  +  +  +  +--+  +\n" +
            "|  |  |     |  |     |  |\n" +
            "+  +--+--+--+  +--+--+  +\n" +
            "|                       |\n" +
            "+--+--+--+--+  +--+--+--+\n";
    }
}
