using System;
using System.Collections.Generic;
namespace Unity.Profiling
{
    internal struct ProfilerMarker : IDisposable
    {
        public ProfilerMarker(string n){}
        public ProfilerMarker Auto()=>this;
        public void Dispose(){}
    }
}
namespace Valcraft
{
    internal static class BuildingPlans { public static int Fabric(int style)=>Math.Min(4,(style&112)>>4); }
}
namespace UnityEngine
{
    public static class TestThread
    {
        public static int main;
        public static void Assert()
        { if(main!=Environment.CurrentManagedThreadId) throw new Exception("Upload outside main thread"); }
    }
    public static class Debug { public static void LogWarning(string s)=>throw new Exception(s); }
    public static class SystemInfo { public static int processorCount=12; }
    public readonly partial struct Vector2Int : IEquatable<Vector2Int>
    {
        public static bool operator ==(Vector2Int l,Vector2Int r)=>l.x==r.x && l.y==r.y;
        public static bool operator !=(Vector2Int l,Vector2Int r)=>!(l==r);
        public bool Equals(Vector2Int other)=>this==other;
        public override bool Equals(object obj)=>obj is Vector2Int p && this==p;
        public override int GetHashCode()=>HashCode.Combine(x,y);
    }
    public readonly partial struct Vector3Int
    {
        public static Vector3Int operator -(Vector3Int a)=>new(-a.x,-a.y,-a.z);
    }
    public readonly struct Vector2
    {
        public readonly float x,y;
        public Vector2(float x,float y){this.x=x;this.y=y;}
        public static Vector2 zero=>default;
        public static Vector2 right=>new(1,0);
    }
    public readonly partial struct Vector3
    {
        public static readonly Vector3 zero=default,up=new(0,1,0),right=new(1,0,0),forward=new(0,0,1);
        public static Vector3 operator /(Vector3 a,float d)=>a*(1f/d);
        public static Vector3 operator -(Vector3 a)=>a*(-1);
        public Vector3 normalized=>sqrMagnitude<1e-10f?zero:this/MathF.Sqrt(sqrMagnitude);
        public static Vector3 Max(Vector3 a,Vector3 b)=>new(Math.Max(a.x,b.x),Math.Max(a.y,b.y),Math.Max(a.z,b.z));
        public static Vector3 Cross(Vector3 a,Vector3 b)=>new(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
        public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
    }
    public partial struct Color
    {
        public static Color white=>new(1,1,1);
        public static Color Lerp(Color a,Color b,float t)=>new(a.r+(b.r-a.r)*t,a.g+(b.g-a.g)*t,a.b+(b.b-a.b)*t,a.a+(b.a-a.a)*t);
        public static Color operator *(Color a,Color b)=>new(a.r*b.r,a.g*b.g,a.b*b.b,a.a*b.a);
    }
    public partial class Mesh
    {
        public void SetNormals(List<Vector3> arr) {if(arr.Count!=count) throw new Exception("Normals");}
        public void SetUVs<T>(int channel,List<T> arr) {if(arr.Count!=count) throw new Exception("UV");}
    }
}
