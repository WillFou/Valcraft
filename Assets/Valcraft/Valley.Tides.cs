using UnityEngine;
using static UnityEngine.Mathf;
namespace Valcraft
{
    public sealed partial class Valley
    {
        public bool MoonNight {get; private set;}
        public void SetMoon(bool night) { MoonNight=night; }

        public static bool MazeWall(int x,int z,bool night)
        {
            if ((uint)x>8 || (uint)z>8) return false;
            if (x==0 || x==8) return true;
            if (z==0 || z==8) return x!=4 || night;
            if (z==2) return x!=(night?1:6);
            if (z==4) return x!=(night?3:7);
            if (z==6) return x!=(night?2:5);
            return false;
        }
        public bool MoonBarrier(Vector3Int p)
        {
            if (Layout!=SkyLayout.Realms || p.y<250 || p.y>259) return false;
            var center=Peaks[5];
            int x=p.x-center.x-25,z=p.z-center.z+48;
            return (uint)x<72 && (uint)z<72 && MazeWall(x/8,z/8,MoonNight);
        }
        public static bool SkyBasin(int x,int z) => x>-44 && x<44 && z>-144 && z< -56 && Sq(x,z+100)<44*44;
        public bool InBasin(Vector3 p) => Layout==SkyLayout.Realms && p.y>201 && p.y<236 &&
            SkyBasin(FloorToInt(p.x)-Peaks[4].x,FloorToInt(p.z)-Peaks[4].z);
        public float Waterline(Vector3 p) => InBasin(p)?Peaks[4].y+.76f:Sea;

        void HarbourColumn(Sector sector,int slot,int i,int x,int z,int y,int seed)
        {
            void Put(int h,Block b) => sector.Put(slot,y+h,b);
            void Stack(int a,int b,Block material)
            { for (int h=a;h<=b;h++) Put(h,material); }
            void Temple(int u,int v,int high)
            {
                int a=Abs(u),b=Abs(v),r=Max(a,b);
                if (r>15) return;
                Put(0,r%3==0?Block.Amethyst:Block.Polar);
                if (r==11 && Min(a,b)>=5 && Min(a,b)%3==2)
                {
                    Stack(1,high,Block.Polar);
                    Put(high+1,Block.Sunstone);
                }
                if (r>=7 && r<=13) Put(high+1+(13-r)/2,Block.Amethyst);
                if (r==7 && Min(a,b)%4==0) Put(high+5,Block.Sunstone);
            }
            if (i==5)
            {
                int u=x-25,v=z+48;
                if ((uint)u<72 && (uint)v<72)
                {
                    Put(0,u%8==0 || v%8==0?Block.Sunstone:Block.Polar);
                    if (v>=8 && v<64) Put(11,Block.Amethyst);
                    return;
                }
                Temple(x+104,z-20,13);
                Temple(x+42,z-102,20);
                Temple(x-96,z-63,15);
                if (Sq(x+42,z+88)<144) Put(0,Block.Polar);
                return;
            }
            if (SkyBasin(x,z))
            {
                int a=Abs(x),b=Abs(z+100);
                if (a%16==8 && b%16==8 && a<30 && b<30)
                { Stack(1,11,Block.CoralStone); Put(12,Block.Lantern); }
                if ((a==8 || a==24) && b<=24) Put(11,Block.Sandstone);
                if (a==6 && b<=9 && b%3==0) Stack(1,17,Block.Polar);
                if (a<=6 && b<=10 && (a>=4 || b>=5)) Put(18,Block.Sunstone);
                if (a<=2 || b<=2) Put(0,Block.Pavers);
                else if (seed%11==0) Put(1,Block.GlowCap);
                return;
            }
            int r2=Sq(x+86,z+52);
            if (r2<49)
            {
                for(int h=1;h<=31;h++) if (r2<49-h) Put(h,h/5%2==0?Block.Polar:Block.Brick);
                if (r2<=34) { Put(32,Block.Pavers); Put(38,Block.Roof); }
                if (r2<13) Stack(33,37,Block.Sunstone);
            }
            if (Abs(x-68)<=13 && Abs(z+61)<=9 || Abs(x+62)<=14 && Abs(z-68)<=9)
                Put(0,Block.Planks);
            if (x==5 && z==92) { Stack(1,15,Block.Cedar); Put(16,Block.Lantern); }
        }
    }
}
