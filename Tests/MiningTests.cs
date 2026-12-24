using System;
namespace Valcraft
{
    static class MiningTests
    {
        static int tests;
        static void Check(bool ok,string name)
        {
            if (!ok) throw new Exception(name);
            tests++;
        }

        static void CheckMaterial(Block block,int hand,Tool best,int equipped)
        {
            foreach (Tool t in Enum.GetValues(typeof(Tool)))
                Check(Mining.HitsRequired(block,t)==(t==best ? equipped : hand),$"Balance {block} / {t}");
        }

        static void Main()
        {
            WinterTests.CheckWinter();
            CheckMaterial(Block.Shale,6,Tool.Pick,2);
            CheckMaterial(Block.Brick,6,Tool.Pick,2);
            CheckMaterial(Block.Diamond,8,Tool.Pick,3);
            CheckMaterial(Block.Soil,2,Tool.Spade,1);
            CheckMaterial(Block.Sand,2,Tool.Spade,1);
            CheckMaterial(Block.Cedar,4,Tool.Saw,2);
            CheckMaterial(Block.Planks,4,Tool.Saw,2);
            CheckMaterial(Block.Blossom,2,Tool.Shears,1);
            CheckMaterial(Block.Polar,3,Tool.Pick,1);
            CheckMaterial(Block.Lantern,2,Tool.None,2);

            var m=new Mining();
            foreach (Block b in Enum.GetValues(typeof(Block)))
            foreach (Tool t in Enum.GetValues(typeof(Tool)))
            foreach (bool group in new[]{false,true})
            {
                if (b==Block.Air) continue;
                int count=Mining.HitsRequired(b,t,group);
                Check(count>=1 && count<=9 && count==Mining.HitsRequired(b,t)+(group?1:0),"Cost "+b);
                for (int click=1;click<=count;click++)
                {
                    bool done=m.Hit(1,2,3,b,t,group);
                    Check(done==(click==count),$"Completion {b} {t} {click}/{count}");
                    // Simulate holding still or releasing: tracking the target does no work.
                    for (int frame=0;frame<240;frame++) m.Track(1,2,3,b,t);
                    if (done) Check(m.Hits==0 && m.Required==0 && m.Progress==0,"Reset after completion");
                    else Check(m.Hits==click && m.Required==count && m.Progress==(float)click/count && m.Area==group,
                        "Idle frames keep progress "+b);
                }
            }

            for(int scenario=0;scenario<7;scenario++)
            {
                m.Cancel();
                for(int i=0;i<5;i++) Check(!m.Hit(1,2,3,Block.Shale,Tool.None,false),"Before change");
                if (scenario==6) m.Cancel();
                bool done=m.Hit(scenario==0?4:1,scenario==1?4:2,scenario==2?4:3,
                    scenario==3?Block.Soil:Block.Shale,scenario==4?Tool.Pick:Tool.None,scenario==5);
                Check(!done && m.Hits==1,"Reset on change "+scenario);
            }
            m.Track(1,2,4,Block.Shale,Tool.None);
            m.Track(1,2,3,Block.Shale,Tool.None);
            Check(m.Hits==0,"Aiming elsewhere between clicks cancels progress");
            Check(!m.Hit(1,2,3,Block.Shale,Tool.Pick,true) &&
                  !m.Hit(1,2,3,Block.Shale,Tool.Pick,false) && m.Hits==1 && !m.Area,"Area to single");
            Check(m.Hit(1,2,3,Block.Shale,Tool.Pick,false) &&
                  !m.Hit(1,2,3,Block.Shale,Tool.Pick,false),"Next block requires fresh hits");
            Console.WriteLine("PASS Mining.cs : "+tests+" checks");
        }
    }
}
