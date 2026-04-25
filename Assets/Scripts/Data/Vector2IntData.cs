using System;

namespace CityBuilder.Data
{
    [Serializable]
    public class Vector2IntData
    {
        public int x;
        public int y;

        public Vector2IntData(int x, int y)
        {
            this.x = x;
            this.y = y;
        }

        public static Vector2IntData operator +(Vector2IntData a, Vector2IntData b)
        {
            return new Vector2IntData(a.x + b.x, a.y + b.y);
        }

        public static Vector2IntData operator -(Vector2IntData a, Vector2IntData b)
        {
            return new Vector2IntData(a.x - b.x, a.y - b.y);
        }

        public override bool Equals(object obj)
        {
            if (obj is Vector2IntData other)
            {
                return x == other.x && y == other.y;
            }
            return false;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(x, y);
        }

        public override string ToString()
        {
            return $"({x}, {y})";
        }
    }
}
