using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Valley
    {
        public static readonly int[] BoroughX={-56,-59,0,60,59,0};
        public static readonly int[] BoroughZ={-36,36,66,39,-32,-66};
        static readonly Block[] Pavement={Block.Moss,Block.Polar,Block.Brick,Block.Planks,Block.CoralStone,Block.Amethyst};
        static readonly Block[] Cornice={Block.Blossom,Block.Ice,Block.Magma,Block.Sapphire,Block.Diamond,Block.Sunstone};

        bool Borough(Sector sector,int slot,int x,int z,int y)
        {
            for(int j=0;j<6;j++)
            {
                int a=Abs(x-BoroughX[j]),b=Abs(z-BoroughZ[j]);
                int edge=Max(a,b),inner=Min(a,b);
                if (edge>16) continue;
                void Put(int h,Block block) => sector.Put(slot,y+h,block);
                void Stack(int lo,int hi,Block block) { for(int h=lo;h<=hi;h++) Put(h,block); }
                Put(0,inner<=1?Block.Sandstone:edge==15?Block.Pavers:Pavement[j]);
                if (inner<5) return true;
                int u=Abs(a-10),v=Abs(b-10),r=Max(u,v);
                switch(j)
                {
                    case 0:
                        if (r==0) Stack(1,9,Block.Cedar);
                        if (u+v<=5) Stack(7+u/2,13-(u+v),u+v<3?Block.Blossom:Block.Pine);
                        break;
                    case 1:
                        if (r<3) Stack(1,17-4*r,Block.Ice);
                        if (r==3 && (u==0 || v==0)) Stack(1,6,Block.Sapphire);
                        break;
                    case 2:
                        if (r<=3) Stack(1,5,Block.Brick);
                        if (r<=1) Stack(6,15,r==0?Block.Magma:Block.Shale);
                        if (r==2) Put(14,Block.Roof);
                        break;
                    case 3:
                        if (r==0) Stack(1,15,Block.Cedar);
                        if (v==0 && u<=4) Put(14,Block.Planks);
                        if (v==0 && u>0 && u<=4) Stack(9+u/2,13,u%2==0?Block.Wool:Block.Ruby);
                        break;
                    case 4:
                        if (r<=4) Put(1,r==4?Block.CoralStone:Block.Sapphire);
                        if (r==0) Stack(2,7,Block.Diamond);
                        if (r==3 && (u==0 || v==0)) Stack(2,4,Block.Sandstone);
                        break;
                    case 5:
                        if (r<=3) Stack(1,9,Block.Polar);
                        if (r<=4) Stack(10,14-r,Block.Amethyst);
                        if (r==0) Stack(15,18,Block.Sunstone);
                        break;
                }
                if (inner==5 && edge==15) { Stack(1,4,Block.Pavers); Put(5,Cornice[j]); }
                return true;
            }
            return false;
        }
    }
}
