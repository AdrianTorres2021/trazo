namespace Trazo.Game
{
    /// <summary>La dificultad solo cambia la velocidad del puntero.</summary>
    public enum Difficulty
    {
        Easy = 0,
        Medium = 1,
        Hard = 2,
    }

    public static class DifficultyExtensions
    {
        /// <summary>Nombre visible; se mantiene en inglés en toda la interfaz.</summary>
        public static string Label(this Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return "EASY";
                case Difficulty.Hard: return "HARD";
                default: return "MEDIUM";
            }
        }

        public static string SpeedLabel(this Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return Loc.T("difficulty.speed.easy");
                case Difficulty.Hard: return Loc.T("difficulty.speed.hard");
                default: return Loc.T("difficulty.speed.medium");
            }
        }
    }
}
