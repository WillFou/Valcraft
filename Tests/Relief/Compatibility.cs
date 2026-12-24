// Test doubles for the .NET console runner only. Unity ignores Tests/ outside Assets/.
// All world-generation methods are linked from the actual Unity project.
using System;
namespace Valcraft
{
    static class Explorer { public const int Slots=(int)Block.CoralStone; }
    static class Workshop { public static void Normalize(ref int[] stock) => Array.Resize(ref stock,Explorer.Slots+1); }
    public sealed partial class Valley
    {
        sealed class NoMachines { public bool Guards(UnityEngine.Vector3Int p) => false; }
        NoMachines Devices => null;
    }
}
namespace UnityEngine
{
    public readonly struct Vector2Int
    {
        public readonly int x,y;
        public Vector2Int(int x,int y) { this.x=x; this.y=y; }
        public int sqrMagnitude => x*x+y*y;
        public static Vector2Int operator +(Vector2Int a,Vector2Int b) => new(a.x+b.x,a.y+b.y);
        public static Vector2Int operator -(Vector2Int a,Vector2Int b) => new(a.x-b.x,a.y-b.y);
    }
    public readonly struct Vector3Int : IEquatable<Vector3Int>
    {
        public readonly int x,y,z;
        public Vector3Int(int x,int y,int z) { this.x=x; this.y=y; this.z=z; }
        public int sqrMagnitude => x*x+y*y+z*z;
        public static readonly Vector3Int up=new(0,1,0),down=new(0,-1,0),left=new(-1,0,0),right=new(1,0,0),
            forward=new(0,0,1),back=new(0,0,-1),zero=new(0,0,0);
        public static Vector3Int operator +(Vector3Int a,Vector3Int b) => new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3Int operator -(Vector3Int a,Vector3Int b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3Int operator *(Vector3Int a,int b) => new(a.x*b,a.y*b,a.z*b);
        public static bool operator ==(Vector3Int a,Vector3Int b) => a.Equals(b);
        public static bool operator !=(Vector3Int a,Vector3Int b) => !a.Equals(b);
        public bool Equals(Vector3Int p) => x==p.x && y==p.y && z==p.z;
        public override bool Equals(object obj) => obj is Vector3Int other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(x,y,z);
        public static implicit operator Vector3(Vector3Int p) => new(p.x,p.y,p.z);
    }
    public readonly struct Vector3
    {
        public readonly float x,y,z;
        public Vector3(float x,float y,float z) { this.x=x; this.y=y; this.z=z; }
        public static readonly Vector3 one=new(1,1,1);
        public float sqrMagnitude => x*x+y*y+z*z;
        public static Vector3 operator +(Vector3 a,Vector3 b) => new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a,float b) => new(a.x*b,a.y*b,a.z*b);
    }
    public static class Mathf
    {
        public const float PI=MathF.PI;
        public static int RoundToInt(float x) => (int)MathF.Round(x);
        public static int FloorToInt(float x) => (int)MathF.Floor(x);
        public static float Clamp01(float x) => Math.Clamp(x,0f,1f);
        public static float Clamp(float x,float a,float b) => Math.Clamp(x,a,b);
        public static int Clamp(int x,int a,int b) => Math.Clamp(x,a,b);
        public static float Abs(float x) => MathF.Abs(x);
        public static int Abs(int x) => Math.Abs(x);
        public static float Min(float a,float b) => MathF.Min(a,b);
        public static int Min(int a,int b) => Math.Min(a,b);
        public static float Max(float a,float b) => MathF.Max(a,b);
        public static int Max(int a,int b) => Math.Max(a,b);
        public static float Sin(float x) => MathF.Sin(x);
        public static float Cos(float x) => MathF.Cos(x);
        public static float Sqrt(float x) => MathF.Sqrt(x);
        public static float Atan2(float y,float x) => MathF.Atan2(y,x);
        public static float Lerp(float a,float b,float t) => a+(b-a)*Clamp01(t);
        public static float SmoothStep(float a,float b,float t)
        {
            t=Clamp01(t);
            return a+(b-a)*(t*t*(3-2*t));
        }

        // Improved Perlin noise on the z=0 plane, with the published reference
        // permutation. Approximation of Mathf.PerlinNoise, not the Unity runtime.
        static readonly byte[] Perm = {
            151,160,137,91,90,15,131,13,201,95,96,53,194,233,7,225,
            140,36,103,30,69,142,8,99,37,240,21,10,23,190,6,148,
            247,120,234,75,0,26,197,62,94,252,219,203,117,35,11,32,
            57,177,33,88,237,149,56,87,174,20,125,136,171,168,68,175,
            74,165,71,134,139,48,27,166,77,146,158,231,83,111,229,122,
            60,211,133,230,220,105,92,41,55,46,245,40,244,102,143,54,
            65,25,63,161,1,216,80,73,209,76,132,187,208,89,18,169,
            200,196,135,130,116,188,159,86,164,100,109,198,173,186,3,64,
            52,217,226,250,124,123,5,202,38,147,118,126,255,82,85,212,
            207,206,59,227,47,16,58,17,182,189,28,42,223,183,170,213,
            119,248,152,2,44,154,163,70,221,153,101,155,167,43,172,9,
            129,22,39,253,9,98,108,110,79,113,224,232,178,185,112,104,
            218,246,97,228,251,34,242,193,238,210,144,12,191,179,162,241,
            81,51,145,235,249,14,239,107,49,192,214,31,181,199,106,157,
            184,84,204,176,115,121,50,45,127,4,150,254,138,236,205,93,
            222,114,67,29,24,72,243,141,128,195,78,66,215,61,156,180,
        };
        static int Hash(int x,int y) => Perm[Perm[(Perm[x&255]+y)&255]] & 15;
        static float Blend(float a,float b,float t) => a+t*(b-a);
        static float Curve(float t) => t*t*t*(t*(t*6-15)+10);
        static float Gradient(int i,float u,float v)
        {
            float a=i<8?u:v;
            float b=i<4?v:(i==12 || i==14)?u:0;
            return ((i&1)==0?a:-a)+((i&2)==0?b:-b);
        }
        public static float PerlinNoise(float x,float y)
        {
            int a=FloorToInt(x),b=FloorToInt(y);
            float u=x-a,v=y-b;
            float u0=Blend(Gradient(Hash(a,b),u,v),Gradient(Hash(a+1,b),u-1,v),Curve(u));
            float u1=Blend(Gradient(Hash(a,b+1),u,v-1),Gradient(Hash(a+1,b+1),u-1,v-1),Curve(u));
            return (Blend(u0,u1,Curve(v))+.69f)/1.483f;
        }
    }
}
