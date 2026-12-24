// Minimal inputs and drawing recorder for the C# HUD checks outside Unity.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UnityEngine
{
    enum KeyCode { None, LeftAlt, Tab, LeftArrow, RightArrow, UpArrow, DownArrow, Return, KeypadEnter, Backspace, Delete, Alpha0=48, Alpha1, Keypad0=256, Keypad1 }
    enum TextAnchor { MiddleCenter, MiddleLeft, MiddleRight }
    static class Input
    {
        public static KeyCode pressed;
        public static (float x,float y) mousePosition=(-10,-10);
        public static bool GetMouseButtonUp(int key) => false;
        public static bool alt;
        public static (float x,float y) mouseScrollDelta;
        public static bool GetKey(KeyCode key) => alt && key==KeyCode.LeftAlt;
        public static bool GetKeyDown(KeyCode key) => pressed==key;
    }
    static class Time { public static float time=5; }
    static class PlayerPrefs
    {
        static int value;
        static readonly Dictionary<string,string> strings=new();
        public static string GetString(string key,string fallback)=>strings.TryGetValue(key,out string result)?result:fallback;
        public static void SetString(string key,string data)=>strings[key]=data;
        public static int GetInt(string key,int fallback) => value;
        public static void SetInt(string key,int v) => value=v;
        public static void Save() { }
    }
    static class Mathf
    {
        public static int Abs(int x)=>Math.Abs(x);
        public static int Clamp(int x,int a,int b)=>Math.Clamp(x,a,b);
        public const float PI=MathF.PI;
        public static float Sin(float v) => MathF.Sin(v);
        public static int RoundToInt(float v) => (int)MathF.Round(v);
        public static int FloorToInt(float v) => (int)MathF.Floor(v);
        public static int CeilToInt(float v) => (int)MathF.Ceiling(v);
        public static int Max(int a,int b) => Math.Max(a,b);
        public static int Min(int a,int b) => Math.Min(a,b);
        public static float Min(float a,float b) => Math.Min(a,b);
    }
    readonly struct Color
    {
        public readonly int id;
        public Color(int i) { id=i; }
        public static Color white => new(0xffffff);
    }
    readonly struct Rect
    {
        public readonly float x,y,w,h;
        public (float x,float y) center => (x+w/2,y+h/2);
        public bool Contains((float x,float y) p)=>p.x>=x && p.x<x+w && p.y>=y && p.y<y+h;
        public Rect(float x,float y,float w,float h) { this.x=x;this.y=y;this.w=w;this.h=h; }
    }
}
namespace Valcraft
{
    static class Palette
    {
        public static readonly string[] Names=Enum.GetNames(typeof(Block));
        public static Color RGB(int value) => new(value);
    }
    public sealed class Progress
    {
        public int[] stock,hotbar;
        public int tools,selection,discoveries,worldSeed=42;
        public bool riding,balloon;
        public Tool equipped;
    }
    public sealed class Chest { public int[] stock=new int[Explorer.Slots+1]; }
    public partial class Explorer
    {
        public readonly Progress State=new();
        public readonly Workshop Workshop;
        public Explorer(bool adventure) { Workshop=new Workshop(State,adventure); }
        public Block Selected => (Block)(State.selection+1);
        public (float x,float y) Eyes => (0,0);
    }
    public sealed partial class Game
    {
        sealed class Recorder
        {
            public readonly List<(Rect at,int id)> drawn=new();
            public (float x,float y) ToUI((float x,float y) p)=>p;
            public (float x,float y) Pointer=>Input.mousePosition;
            public void Rectangle(Rect rect,int texture,Color color) => drawn.Add((rect,texture));
        }
        readonly Recorder overlay=new();
        readonly List<(Rect at,int color)> frames=new();
        readonly List<(float x,float y,string value)> labels=new();
        readonly List<Rect> boxes=new();
        readonly int[] icons=Enumerable.Range(0,Explorer.Slots).ToArray();
        readonly int[] toolIcons=Enumerable.Range(100,20).ToArray();
        static readonly Color Ink=new(1), Cream=new(2), Gold=new(3), Glass=new(4), Mint=new(5), Soft=new(6);
        float uiWidth,mid,selectionTime;
        Explorer player;
        Tool Equipped => player.State.equipped;
        sealed class LanSettings { public bool host; }
        LanSettings lanOptions;
        bool Adventure,coopBags;
        enum MenuAction { Item,Gear,Shortcut }
        readonly List<(Rect bounds,MenuAction action,int index)> buttons=new();
        static readonly string[] Clues={"X"};
        readonly Progress partner=new();
        int saves,returns;
        void SaveNow()=>saves++;
        void SaveCoop()=>saves++;
        void Play()=>returns++;
        void LanPause(bool paused) {}
        readonly int tap=1;
        class Speaker { public void PlayOneShot(int clip,float ratio){} }
        readonly Speaker speaker=new();
        bool Coop;
        void Frame(float x,float y,float w,float h,Color c) => frames.Add((new Rect(x,y,w,h),c.id));
        void Box(float x,float y,float w,float h,Color c) => boxes.Add(new Rect(x,y,w,h));
        void Text(float x,float y,string value,int size,Color color,TextAnchor anchor=TextAnchor.MiddleCenter)
            => labels.Add((x,y,value));
        // Unrelated hints, kept so the complete Game.Hud.cs compiles.
        const bool testing=false;
        bool sailing=>false; bool RidingMachine=>false; bool UnderWater=>false;
        bool aimedDragon=>false; bool targeting=>false; bool zoom=>false;
        int placingDevice=>0; int hit=>0;
        float hookTime=>-1; float biteAt=>0; float toastUntil=>0; float strike=>0;
        string toast=>null;
        string TownPrompt()=>null;
        class Valley { public const int Sea=17; public float Waterline((float x,float y) p)=>Sea; public Block Get(int cell)=>Block.Air; }
        readonly Valley valley=new();
        class Dragon { public const int HatchTime=20; public bool found=>false; public bool Hatched=>false; public float age=>0; }
        readonly Dragon Drake=new();
        class Device { public int kind=>0; }
        Device NearbyMachine()=>null;
        string[] DeviceNames=>null;
        string ToolHint()=>null;
        string FarmHint()=>null;
        string DragonHint()=>null;
        string HomeHint(int cell)=>null;
        void DrawBreakProgress() { }
    }
}
