using UnityEngine;

namespace Y2555.Core
{
    /// <summary>Deterministischer Zufall für Generatoren.</summary>
    public struct Rng
    {
        uint state;
        public Rng(int seed) { state = (uint)seed * 747796405u + 2891336453u; if (state == 0) state = 1; Next(); }
        public uint Next()
        {
            state ^= state << 13; state ^= state >> 17; state ^= state << 5;
            return state;
        }
        public float Value => (Next() & 0xFFFFFF) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * Value;
        public int Range(int a, int b) => a + (int)(Next() % (uint)Mathf.Max(b - a, 1));
        public bool Chance(float p) => Value < p;
        public Vector2 InCircle { get { float a = Value * Mathf.PI * 2f, r = Mathf.Sqrt(Value); return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); } }
        public Vector3 OnSphere { get { float z = Range(-1f, 1f), a = Value * Mathf.PI * 2f, r = Mathf.Sqrt(1f - z * z); return new Vector3(r * Mathf.Cos(a), z, r * Mathf.Sin(a)); } }
        public T Pick<T>(params T[] items) => items[Range(0, items.Length)];
    }
}
