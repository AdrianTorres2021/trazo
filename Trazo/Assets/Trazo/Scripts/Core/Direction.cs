using UnityEngine;

namespace Trazo.Core
{
    /// <summary>
    /// Direcciones en coordenadas de pantalla (x hacia la derecha, y hacia abajo),
    /// ordenadas en sentido horario.
    /// </summary>
    public enum Direction
    {
        Up = 0,
        Right = 1,
        Down = 2,
        Left = 3,
    }

    public static class DirectionExtensions
    {
        /// <summary>Giro de 90° a la izquierda relativo al avance (antihorario en pantalla).</summary>
        public static Direction TurnLeft(this Direction d) => (Direction)(((int)d + 3) % 4);

        /// <summary>Giro de 90° a la derecha relativo al avance (horario en pantalla).</summary>
        public static Direction TurnRight(this Direction d) => (Direction)(((int)d + 1) % 4);

        public static Direction Opposite(this Direction d) => (Direction)(((int)d + 2) % 4);

        public static Vector2 ToVector(this Direction d)
        {
            switch (d)
            {
                case Direction.Up: return new Vector2(0f, -1f);
                case Direction.Right: return new Vector2(1f, 0f);
                case Direction.Down: return new Vector2(0f, 1f);
                default: return new Vector2(-1f, 0f);
            }
        }

        public static Vector2Int ToCellOffset(this Direction d)
        {
            switch (d)
            {
                case Direction.Up: return new Vector2Int(0, -1);
                case Direction.Right: return new Vector2Int(1, 0);
                case Direction.Down: return new Vector2Int(0, 1);
                default: return new Vector2Int(-1, 0);
            }
        }

        /// <summary>Ángulo del avance en grados de pantalla: 0 = derecha, 90 = abajo.</summary>
        public static float ToAngle(this Direction d)
        {
            switch (d)
            {
                case Direction.Up: return -90f;
                case Direction.Right: return 0f;
                case Direction.Down: return 90f;
                default: return 180f;
            }
        }
    }
}
