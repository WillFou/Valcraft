using System;
namespace Valcraft
{
    static class WinterTests
    {
        static void Assert(bool ok,string message)
        {
            if (!ok) throw new Exception(message);
        }
        public static void CheckWinter()
        {
            Block[] column=new Block[160];
            var random=new Random(42);
            for (int i=0;i<512;i++)
            {
                float phase=i*.01227f;
                Assert(Winter.Frozen(0,0,phase) && !Winter.Frozen(0,-24,phase),"shore");
                int frost=0;
                for (int x=-17;x<=17;x++)
                for (int z=20;z<=46;z++)
                {
                    Array.Clear(column,0,column.Length);
                    column[32]=Block.Snow;
                    Winter.Carve(x,z,phase,random.Next(),column,0);
                    if (Math.Abs(x)<=1 && z<=32 || x>=-8 && x<=0 && z==33)
                        Assert(column[32]!=Block.Air && column[33]==Block.Air && column[34]==Block.Air,"path");
                    if (x==0 && z==32) Assert(column[41]!=Block.Air || column[40]!=Block.Air,"roof");
                    if (x==-9 && z==35) Assert(column[33]==Block.Lantern,"annex");
                    for(int j=33;j<50;j++) if(column[j]==Block.Frost) frost++;
                }
                Assert(frost>=3,"crystals");
            }
            foreach (int fps in new[]{24,30,60,120,240,689})
            {
                float speed=5.1f,dist=0;
                for (int j=0;j<fps*2;j++)
                {
                    speed=Math.Max(0,speed-Glide.Rate(true,speed*speed,0,0)/fps);
                    dist+=speed/fps;
                }
                Assert(speed==0 && dist>3.4f && dist<3.6f,"coast distance");
            }
            Assert(Glide.Rate(false,25,0,0)<Glide.Rate(true,25,0,0),"jump");
            Assert(Glide.Rate(true,25,25,-25)>Glide.Rate(true,25,0,0),"braking");
            Console.WriteLine("PASS Winter.cs : 512 phases, 483840 columns, 6 braking simulations");
        }
    }
}
