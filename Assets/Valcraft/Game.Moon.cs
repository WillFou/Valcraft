using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly int Twilight=Shader.PropertyToID("_ValMoonNight");
        readonly Transform[] phases=new Transform[2],templeLights=new Transform[3];
        Transform sanctuary,lunarDisc;
        float moonFlash;
        bool CanShift => QuestSky.Realms && skyLocal==5 && !(SevenUnlocked && OnRainbow) && (Story.Done(5) ||
            QuestSky.Mission && CurrentLeg==5 && Story.step>=2);

        void CloseSanctuary()
        {
            if (sanctuary) { sanctuary.gameObject.SetActive(false); Destroy(sanctuary.gameObject); }
            sanctuary=lunarDisc=null;
            Shader.SetGlobalFloat(Twilight,0);
            moonFlash=0;
        }

        void BuildSanctuary()
        {
            sanctuary=Part(transform,"Sanctuaire lunaire",(Vector3)valley.Peaks[5]+new Vector3(.5f,1,.5f));
            for (int k=0;k<2;k++)
            {
                var stage=phases[k]=Part(sanctuary,k==0?"Aube":"Nuit",Vector3.zero);
                int tone=k==0?0xffbb60:0x9b86ff;
                for(int row=0;row<9;row++)
                for(int col=0;col<9;col++)
                {
                    if (!Valley.MazeWall(col,row,k==1)) continue;
                    float x=28.5f+8*col,z=-44.5f+8*row;
                    Cube(stage,k==0?0xb8775b:0x4c427e,x,5,z,8,10,8);
                    Cube(stage,tone,x,2,z,8.05f,.29f,8.05f,true);
                    Cube(stage,tone,x,8,z,8.05f,.29f,8.05f,true);
                }
                for(int j=0;j<3;j++)
                {
                    var v=SkyStory.Route(5)[3+2*j];
                    for(int t=0;t<12;t++)
                    {
                        float a=PI*t/6;
                        Cube(stage,tone,v.x+7*Sin(a),2+(j%2==k?0:6),v.z+7*Cos(a),1,.85f,1,true);
                    }
                }
            }
            for(int j=0;j<3;j++)
            {
                var v=SkyStory.Route(5)[3+2*j];
                var shaft=templeLights[j]=Part(sanctuary,"Faisceau",new Vector3(v.x,0,v.z));
                Cube(shaft,0xffefa0,0,22,0,.53f,44,.53f,true);
            }
            lunarDisc=Part(sanctuary,"Lune recomposée",new Vector3(0,22,52));
            for(int j=-9;j<=9;j++)
                Cube(lunarDisc,Abs(j)%3==0?0xd4e7fc:0xfff0cc,0,j,0,Sqrt(95-j*j)*2,1.05f,2,true);
        }

        void MoonScene(float dt)
        {
            if (skyLocal!=5 || !QuestSky.opened)
            {
                if (sanctuary) CloseSanctuary();
                return;
            }
            if (!sanctuary) BuildSanctuary();
            moonFlash=Max(0,moonFlash-dt);
            Shader.SetGlobalFloat(Twilight,Story.shadow?1:0);
            phases[0].gameObject.SetActive(!Story.shadow);
            phases[1].gameObject.SetActive(Story.shadow);
            int step=Story.Done(5)?100:QuestSky.Mission && CurrentLeg==5?Story.step:0;
            for (int j=0;j<3;j++) templeLights[j].gameObject.SetActive(step>4+2*j);
            lunarDisc.gameObject.SetActive(step>11);
            lunarDisc.localPosition=new Vector3(0,22+Sin(heartbeat),52);
        }

        void ShiftMoon()
        {
            if (!CanShift) return;
            valley.SetMoon(!Story.shadow);
            if (player.Blocked(player.State.feet))
            {
                valley.SetMoon(Story.shadow);
                Notify("Un mur apparaîtrait ici. Avance dans le couloir avant de basculer.");
                return;
            }
            Story.shadow=!Story.shadow;
            moonFlash=.45f;
            MoonScene(0);
            Chime(Story.shadow?0:2);
            dirty=true;
            SaveNow();
            Notify(Story.shadow?"Nuit   •   Les passages violets se déplacent.":"Aube   •   Les passages dorés se déplacent.");
        }

        void MoonHud()
        {
            if (!CanShift) return;
            if (moonFlash>0) Box(0,0,uiWidth,720,new Color(.62f,.72f,1,moonFlash*.49f));
            float x=uiWidth-211,y=233;
            Frame(x,y,188,34,Glass);
            Text(x+94,y+17,(Story.shadow?"Nuit":"Aube")+"   •   G pour basculer",14,Story.shadow?Mint:Gold);
            if (!QuestSky.Mission || CurrentLeg!=5 || Visit.kind!=VisitKind.VeilMaze) return;
            var rel=player.State.feet-(Vector3)valley.Peaks[5];
            Frame(x,y+39,188,217,Glass);
            for (int j=0;j<9;j++)
            for (int k=0;k<9;k++)
                Box(x+13+k*18,y+50+(8-j)*18,17,17,Valley.MazeWall(k,j,Story.shadow)?
                    RGB(Story.shadow?0x7564a7:0xcc8050):Ink);
            if (Story.progress<5)
            {
                var goal=Story.Waypoint(valley,5)-(Vector3)valley.Peaks[5];
                Star(x+13+(goal.x-25)*2.25f,y+50+(24-goal.z)*2.25f,5,Gold);
            }
            if (rel.x>=25 && rel.x<97 && rel.z>=-48 && rel.z<24)
                Box(x+9+(rel.x-25)*2.25f,y+46+(24-rel.z)*2.25f,8,8,Mint);
            Text(x+94,y+233,Story.progress>=5?"P à la sortie":Story.progress%2==0?"Prochaine porte · Aube":"Prochaine porte · Nuit",14,Cream);
        }

        void DrawChartPuzzle(SkyVisit v)
        {
            bool night=v.number==1;
            Text(mid,151,night?"Relie les étoiles dans le sens des aiguilles d’une montre.":"Recompose la carte des huit bouées en suivant le courant.",17,Mint);
            float left=mid-209,top=183;
            for(int k=0;k<8;k++)
            {
                int piece=Story.Fragment(v,k),col=k<3?k:k<5?2:k<7?6-k:0,row=k<3?0:k<4?1:k<7?2:1;
                float x=left+col*140,y=top+row*108;
                var area=new Rect(x,y,136,104);
                bool selected=Story.progress==k+1;
                buttons.Add((area,MenuAction.SkyPiece,k));
                Frame(x,y,136,104,selected?Gold:deviceCursor==k?Cream:k==piece?Mint:RGB(0x466787));
                Frame(x+4,y+4,128,96,RGB(night?0x242548:0x144660));
                int inlet=piece==0?2:piece<=2?3:piece<=4?0:piece<=6?1:2;
                int outlet=piece<2?1:piece<4?2:piece<6?3:0;
                for (int j=0;j<2;j++)
                {
                    int d=j==0?inlet:outlet;
                    for (int t=1;t<=5;t++) Box(x+66+Sin(d*PI/2)*t*12,y+50-Cos(d*PI/2)*t*9,4,4,night?Cream:Mint);
                }
                for(int t=0;t<=(piece%3);t++)
                    Star(x+23+t*13,y+20+(piece*7+t*11)%16,3,RGB(Spectrum[piece]));
                Frame(x+51,y+35,34,34,Ink);
                Text(x+68,y+52,(piece+1).ToString(),19,k==piece?Mint:Gold);
                Text(x+16,y+87,(k+1).ToString(),13,Soft);
            }
            Text(mid,321,night?"ASTRES":"NORD",17,Gold);
            Text(mid,352,"1  ›  2  ›  3",17,Cream);
            int hint=Story.MapHint(v);
            DeviceFooter(v,Story.help==3 && hint>=0?"Choisis la case "+(hint+1)+".":
                Story.progress>0?"Sélectionne la seconde case pour échanger les fragments.":"Les petits numéros indiquent les emplacements. Échange deux cases.");
        }
    }
}
