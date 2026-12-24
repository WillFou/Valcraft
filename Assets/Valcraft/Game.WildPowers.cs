using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly string[] CrestName={"Naturelle","Menthe","Corail","Lune","Soleil"};
        static readonly int[] CrestColor={0,0x71ffc2,0xff6779,0xacb9ff,0xffcf52};
        void ChangePlumage()
        {
            if (!Drake.Hatched) return;
            Drake.crest=(Drake.crest+1)%CrestName.Length;
            ClearResident(player.State.breed);
            ResetDragon();
            dirty=true;
            SaveNow();
        }

        void WildDetails(int breed,Transform head,Transform[] fins,Transform[] segments,bool wild)
        {
            if (breed==11)
            {
                for (int s=-1;s<=1;s+=2)
                for (int j=0;j<3;j++)
                {
                    Cube(head,Deep,s*(.42f+j*.14f),.51f+j*.14f,-.15f,.15f,.22f,.13f);
                    Cube(head,LightJade,s*(.42f+j*.14f),.65f+j*.14f,-.12f,.1f,.19f,.25f);
                }
            }
            if (breed==12 || breed==13)
                for (int s=-1;s<=1;s+=2)
                for (int k=0;k<3;k++)
                    Cube(head,breed==12?LightJade:Butter,s*(.61f+.08f*k),.18f+.13f*k,-.12f-.09f*k,.15f,.24f,.27f,true);
            if (breed==13)
                for (int j=0;j<10;j++)
                    Cube(head,0xffec86,Cos(j*PI/5)*.62f,.98f,Sin(j*PI/5)*.47f,.2f,.07f,.17f,true);
            int tint=wild?0:Breed(breed).crest;
            if (tint<=0 || tint>=CrestColor.Length) return;
            for (int j=0;j<segments.Length;j++) Cube(segments[j],CrestColor[tint],0,.24f,-.14f,.14f,.19f,.17f,true);
            for (int j=0;j<fins.Length;j++) Cube(fins[j],CrestColor[tint],j==0?-.44f:.44f,.13f,0,.91f,.07f,.12f,true);
            Cube(head,CrestColor[tint],0,.29f,.55f,.15f,.18f,.07f,true);
        }

        bool WildPower(int breed)
        {
            int rank=DragonBond.Level(Drake.bond);
            if (breed==11)
            {
                int radius=10+rank*6,count=0;
                foreach (var plot in plots)
                {
                    if (plot.crop==Block.Egg || plot.age>=plot.Duration ||
                        ((Vector3)plot.ground-player.State.feet).sqrMagnitude>radius*radius) continue;
                    plot.age=plot.Duration;
                    plot.watered=true;
                    DrawPlot(plot);
                    count++;
                }
                if (count==0) { Notify("Approche-toi de cultures en croissance"); return false; }
                Notify("Floraison   •   "+count+" cultures mûres dans un rayon de "+radius+" m");
                return true;
            }
            if (breed==12)
            {
                bool placed=Bridge(9+3*rank);
                if (GemPulse(true,22+5*rank)) sight=14+4*rank;
                else if (!placed) return false;
                Notify("Chemin de nacre   •   niveau "+(rank+1));
                return true;
            }
            if (!player.State.riding) { Notify("Monte en selle [H] pour faire lever le soleil"); return false; }
            player.wind=12+rank*4;
            if (GemPulse(true,28+rank*6)) sight=player.wind;
            Notify("Aube céleste   •   "+RoundToInt(player.wind)+" secondes de vol rapide");
            return true;
        }
    }
}
