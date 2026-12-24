using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Valley
    {
        public static float RailZ(float leg) => 60-13.85640646f*Sin(PI*leg/3);

        void WorkshopColumn(Sector sector,int slot,int i,int x,int z,int y,int seed)
        {
            void Put(int h,Block b) => sector.Put(slot,y+h,b);
            void Stack(int a,int b,Block material)
            { for (int h=a;h<=b;h++) Put(h,material); }
            void Hall(int u,int v,int high,Block roof)
            {
                int a=Abs(u),b=Abs(v);
                if (a>13 || b>11) return;
                Put(0,Block.Brick);
                if (a==10 && (b==9 || b==4)) Stack(1,high,Block.Shale);
                if (b==9 && a>4) Stack(1,4,Block.Sandstone);
                if (b==9 && a==5) Put(5,Block.Lantern);
                if (Max(a,b)>5) Put(high+(13-a)/3,roof);
                if (a>=7 && a<=9 && v>=3 && v<=5)
                {
                    bool core=a==8 && v==4;
                    Stack(1,high+8,core?Block.Magma:Block.Brick);
                    Put(high+9,core?Block.Sunstone:Block.Shale);
                }
            }
            void Spire(int u,int v,int height)
            {
                int a=Abs(u),b=Abs(v),r=Max(a,b);
                if (r>12) return;
                if (r<10) Put(0,Block.Polar);
                if (r==7 && Min(a,b)>=5)
                {
                    Stack(1,height,Block.Pavers);
                    Put(height+1,Block.Sunstone);
                }
                if (r==8 && Min(a,b)>=3) Stack(1,3,Block.Shale);
                if ((r==6 || r==8) && Min(a,b)<6) Put(height-2,Block.Sapphire);
                if (a==9 && b==0) Put(1,Block.Lantern);
            }
            if (i==2)
            {
                if (Abs(x)<=88 && Abs(z-RailZ((x+84)/28f))<=2.5f)
                {
                    if ((x+84)%14==0) Stack(1,3,Block.Brick);
                    Put(4,(x+84)%3==0?Block.Cedar:Block.Planks);
                    return;
                }
                Hall(x+76,z+52,11,Block.Roof);
                Hall(x-68,z+61,9,Block.Shale);
                Hall(x-72,z-8,14,Block.Brick);
                int pool=Max(Abs(x+72),Abs(z-9));
                if (pool<12)
                {
                    Put(0,pool>=10?Block.Shale:pool>3?Block.Ice:Block.Pavers);
                    if (pool==10 && Min(Abs(x+72),Abs(z-9))>4) Stack(1,2,Block.CoralStone);
                }
                if (Abs(x)<20 && Abs(z-92)<8 && Abs(x)>=5)
                {
                    Put(0,Block.Moss);
                    if ((x+20)%6==0 && z==92) Stack(1,6,Block.Pavers);
                    if (z==92) Put(7,Block.Ice);
                    else if(seed%8==0) Put(1,Block.Blossom);
                }
                int ring=Sq(x,z+80);
                if (ring>=90 && ring<=120 && Min(Abs(x),Abs(z+80))>3)
                    Stack(1,2+(seed%4),Block.Sandstone);
                if (Abs(z+37)==8 && Abs(x)>3 && Abs(x)<=10) Stack(1,3,Block.Ruby);
                if (x==86 && Abs(z+20)==6) Stack(1,7,Block.Sapphire);
                if (x== -44 && Abs(z+10)==6) Stack(1,5,Block.Cedar);
            }
            else
            {
                Spire(x+76,z+52,16); Spire(x-68,z+61,18);
                Spire(x,z-92,21); Spire(x-85,z-33,16);
                if (Abs(Abs(x)-88)<15 && Abs(z)<8)
                {
                    Put(0,Block.Planks);
                    if (Abs(z)==7 && x%5==0) { Stack(1,4,Block.Cedar); Put(5,Block.Lantern); }
                }
                if (Sq(x,z-34)<=11*11) Put(0,Sq(x,z-34)>8*8?Block.Amethyst:Block.Polar);
            }
        }
    }
}
