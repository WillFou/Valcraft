using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        void DrawRotors(SkyVisit v)
        {
            bool rays=v.kind==VisitKind.Rays;
            int n=rays?7:SkyStory.Wheels(v);
            int next=Story.NextPiece(v);
            string heading=rays?"Allume les sept rayons. Chaque pression inverse aussi les deux voisins.":
                v.kind==VisitKind.Gear?"Place les témoins turquoise sur les repères dorés. La roue de droite recule.":
                "Vise les étoiles. La flèche de droite tourne en sens inverse.";
            Text(mid,151,heading,16,Mint);
            if (rays)
            {
                int mask=Story.RaysLit(v);
                for (int j=0;j<7;j++)
                {
                    float a=2*PI*j/7;
                    bool on=(mask&(1<<j))!=0;
                    for (int k=0;k<8;k++)
                        Frame(mid-4+Sin(a)*(35+9*k),340-Cos(a)*(35+9*k),9,9,on?Gold:Soft);
                    float cx=mid+Sin(a)*146,cy=344-Cos(a)*136;
                    var r=new Rect(cx-38,cy-23,76,46);
                    Frame(r.x,r.y,r.width,r.height,j==deviceCursor?Cream:RGB(0x527084));
                    Frame(r.x+3,r.y+3,r.width-6,r.height-6,on?Gold:Ink);
                    buttons.Add((r,MenuAction.SkyPiece,j));
                    Text(cx,cy,(j+1).ToString(),19,on?Ink:Cream);
                }
                Star(mid,344,17,Story.Solved(v)?Gold:Soft);
            }
            else
            {
                for (int j=0;j<n;j++)
                {
                    float cx=mid+(j-(n-1)*.5f)*139,cy=320;
                    int facing=Story.Wheel(j),goal=SkyStory.Mark(v,j);
                    var r=new Rect(cx-65,cy-94,130,188);
                    buttons.Add((r,MenuAction.SkyPiece,j));
                    Frame(r.x,r.y,130,188,j==deviceCursor?Cream:RGB(0x385570));
                    Frame(r.x+3,r.y+3,124,182,Ink);
                    for(int t=0;t<32;t++)
                    {
                        float a=t*PI/16,rad=t%2==0?43:48;
                        Frame(cx+Sin(a)*rad-5,cy-Cos(a)*rad-5,10,10,facing==goal?RGB(0x368a84):RGB(0x945b38));
                    }
                    float theta=facing*PI*.5f;
                    for(int t=0;t<=5;t++) Box(cx-4+Sin(theta)*6*t,cy-4-Cos(theta)*6*t,8,8,Mint);
                    Star(cx+Sin(goal*PI*.5f)*47,cy-Cos(goal*PI*.5f)*47,6,Gold);
                    Text(cx,cy+71,facing==goal?"Calé":(j+1).ToString(),16,facing==goal?Mint:Cream);
                    if (j<n-1) Box(cx+65,cy-2,9,4,Gold);
                }
            }
            DeviceFooter(v,next<0?"Mécanisme prêt !":Story.help==3?"Actionne la pièce "+(next+1)+".":
                rays?"Les deux voisins du premier rayon sont le septième et le deuxième.":"Commence par le côté gauche.");
        }

        void DeviceFooter(SkyVisit v,string advice)
        {
            bool solved=Story.Solved(v);
            Text(mid,526,solved?"C’est prêt ! Appuie sur Entrée pour continuer.":deviceFeedback??advice,16,solved?Mint:Gold);
            Text(mid,562,"Clic ou flèches et Espace   •   Échap conserve les réglages.",15,Soft);
            CraftButton(new Rect(mid-366,593,192,42),"Recommencer",MenuAction.SkyReset);
            CraftButton(new Rect(mid+84,593,282,42),"Valider   [Entrée]",MenuAction.SkyCommit,solved,true);
        }

        static readonly string[] ShortTests={"Floréal","La géode","Le train","Le Courlis","La baleine","Le labyrinthe","Éternel","","Dernier vol"};
        static readonly int[] TestSteps={23,6,8,7,7,9,23,0,1};
        bool previewMenu;
        void DrawFlightTests()
        {
            float x=mid-342;
            Frame(x-28,65,740,588,Ink);
            Text(mid,111,"ESSAIS DES ÎLES",27,Gold);
            Text(mid,149,"Chaque départ crée un monde séparé avec les compagnons nécessaires.",16,Cream);
            for (int i=0;i<SkyStory.PreviewCount;i++)
            {
                float y=183+i*45;
                var area=new Rect(x,y,459,40);
                Frame(x,y,459,40,RGB(area.Contains(overlay.Pointer)?0x355f74:0x1e394e));
                Box(x,y,6,40,RGB(Spectrum[Min(i,6)]));
                Text(x+23,y+20,SkyStory.PreviewTitle(i),17,Cream,TextAnchor.MiddleLeft);
                Text(x+441,y+20,"Jouer  ›",16,Mint,TextAnchor.MiddleRight);
                buttons.Add((area,MenuAction.TryIsland,i));
                if (TestSteps[i]>0)
                {
                    var r=new Rect(x+468,y,216,40);
                    Frame(r.x,y,r.width,40,RGB(r.Contains(overlay.Pointer)?0x836534:0x483e38));
                    Text(r.center.x,y+20,ShortTests[i]+"  ›",16,Gold);
                    buttons.Add((r,MenuAction.TryScene,i));
                }
            }
            if (worldError!=null) Text(mid,584,worldError,14,Coral);
            CraftButton(new Rect(mid-96,601,192,37),"Retour   [Échap]",MenuAction.PreviewList);
        }
    }
}
