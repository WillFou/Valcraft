using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;
using static Valcraft.TownHonours;

namespace Valcraft
{
    public sealed partial class Game
    {
        int seatView;
        Transform regalia;
        static readonly int[] houseColor={0xd13b56,0xf17828,0x1096ac};
        void RefreshInsignia()
        {
            if(regalia)
            {
                regalia.gameObject.SetActive(false);Destroy(regalia.gameObject);
            }
            int key=player.State.honour;
            if(lanOptions!=null || !wyrm || !skull || key==0 || !Qualifies(player.State,key)) return;
            int rank=key==Legend?5:(key-1)%4+1;
            if(rank<2) return;
            int color=key==Legend?0xffdb58:houseColor[(key-1)/4];
            regalia=Part(wyrm,"Couleurs du Val",Vector3.zero);
            for(int s=-1;s<=1;s+=2)
            {
                Cube(regalia,color,s*.469f,.003f,-.175f,.074f,.481f,.606f);
                Cube(regalia,0xffc54d,s*.479f,-.243f,-.175f,.085f,.046f,.617f);
                Cube(regalia,0xffe5a1,s*.512f,-.017f,-.175f,.029f,.168f,.17f,true);
                if(rank<4) continue;
                // Gem-set pennants behind the saddle. The rider's view stays clear.
                Cube(regalia,0xd18c33,s*.314f,.701f,-.54f,.045f,.85f,.045f);
                for(int j=0;j<3;j++)
                {
                    int tint=key==Legend?houseColor[j]:color;
                    Cube(regalia,tint,s*.314f,.98f,-.629f-.15f*j,.048f,.283f-.045f*j,.162f);
                }
                Cube(regalia,0xffe392,s*.314f,1.161f,-.54f,.107f,.127f,.107f,true);
            }
        }
        void WearHonour(int key)
        {
            if(mode!=ScreenMode.Renown || !Wear(player.State,key)) return;
            RefreshInsignia();
            dirty=true; SaveNow();
            Notify(key>0?"Titre porté   •   "+Titles[key]:"Titre retiré");
        }
        void RenownChange(int seat,int before,string message)
        {
            int score=Score(player.State,seat);
            if(score>before)
            {
                int rank=Rank(player.State,seat);
                if(rank>0 && before<Threshold[rank]) message="Titre débloqué   •   "+Titles[TitleKey(seat,rank)];
                message+="   •   "+Valley.TownNames[seat]+" +"+(score-before);
            }
            Notify(message);
        }
        void OpenRenown(int town)
        {
            if(lanOptions!=null) return;
            seatView=TownOrders.Seat(Clamp(town,0,14));
            ShowTrailScreen(ScreenMode.Renown);
        }
        void RenownKeys()
        {
            if(Input.GetKeyDown(KeyCode.Escape)) {OpenTownBook();return;}
            if(MapPressed || Input.GetKeyDown(KeyCode.P)) { Play();return; }
            if(Input.GetKeyDown(KeyCode.LeftArrow)) seatView=(seatView+2)%3;
            if(Input.GetKeyDown(KeyCode.RightArrow)) seatView=(seatView+1)%3;
            if(Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }
        void DrawRenown()
        {
            var s=player.State;
            float x=mid-376,r=x+752;
            Frame(x-28,42,808,635,RGB(0x102536));
            Text(x,81,"RÉPUTATION",24,Gold,TextAnchor.MiddleLeft);
            Text(mid-20,81,Titles[s.honour],18,Mint);
            CraftButton(new Rect(r-220,61,110,38),"Cités",MenuAction.Towns);
            CraftButton(new Rect(r-100,61,100,38),"Fermer",MenuAction.Play);
            for(int i=0;i<3;i++)
            {
                var tab=new Rect(x+i*254,121,244,42);
                int value=Score(s,i);
                CraftButton(tab,Valley.TownNames[i]+"    "+value+"/100",MenuAction.House,true,i==seatView);
                buttons[buttons.Count-1]=(tab,MenuAction.House,i);
                Box(tab.x,169,244,7,RGB(0x375469));
                if(value>0) Box(tab.x,169,244*value/100f,7,RGB(houseColor[i]));
            }
            Text(x,205,"TERRITOIRE",15,Gold,TextAnchor.MiddleLeft);
            Text(x+305,205,"DISTINCTIONS",15,Gold,TextAnchor.MiddleLeft);
            int k=0;
            for(int i=0;i<15;i++) if(TownOrders.Seat(i)==seatView)
            {
                float y=224+k++*53;
                Rect area=new Rect(x,y,281,47);
                Frame(x,y,281,47,area.Contains(overlay.Pointer)?RGB(0x375469):RGB(0x1b394c));
                Text(x+10,y+23,Valley.TownNames[i],16,Cream,TextAnchor.MiddleLeft);
                Text(x+225,y+23, TownOrders.Finished(s,i)+"/3",15,Mint,TextAnchor.MiddleRight);
                Star(x+254,y+23,8,(s.townTrades&(1<<i))!=0?Gold:Soft);
                buttons.Add((area,MenuAction.HouseTown,i));
            }
            int score=Score(s,seatView);
            for(int i=1;i<=4;i++)
            {
                int key=TitleKey(seatView,i);
                float y=224+(i-1)*65;
                bool earned=score>=Threshold[i],on=s.honour==key;
                Frame(x+305,y,447,60,RGB(0x192f44));
                Text(x+317,y+18,Threshold[i]+"   "+Titles[key],16,earned?Gold:Cream,TextAnchor.MiddleLeft);
                string reward=i==1?"Un article en plus par troc au marché":i==2?"Housse de selle aux couleurs de la cité":
                    i==3?"Plan   •   "+BuildingPlans.Catalog[BuildingPlans.FirstHonour+seatView].Name:"Fanions dorés pour ton dragon";
                Text(x+317,y+42,reward,14,Soft,TextAnchor.MiddleLeft);
                var rect=new Rect(r-112,y+11,102,36);
                CraftButton(rect,on?"Retirer":earned?"Porter":"Bloqué",MenuAction.TitlePick,earned,on);
                if(earned) buttons[buttons.Count-1]=(rect,MenuAction.TitlePick,on?0:key);
            }
            Text(x,510,"Missions   +5 chacune     •     Premier troc par marché   +4     •     Caravane   +5 par capitale",15,Soft,TextAnchor.MiddleLeft);
            bool seal=(s.caravanSeals&(1<<seatView))!=0;
            Text(x,541,seal?"Sceau de caravane obtenu":"Troque avec un attelage de ce territoire",15,seal?Mint:Gold,TextAnchor.MiddleLeft);
            Text(r,541,"Étoile dorée   •   Troc effectué",15,Soft,TextAnchor.MiddleRight);
            CraftButton(new Rect(x,567,282,42),"Plans des cités",MenuAction.HousePlan,!s.riding && !s.balloon);
            var legend=new Rect(x+304,567,448,42);
            bool ready=Qualifies(s,Legend);
            CraftButton(legend,ready?(s.honour==Legend?"Retirer le titre":"Porter   •   Légende du Val"):"Légende du Val   •   3 capitales à 100",MenuAction.TitlePick,ready,true);
            if(ready) buttons[buttons.Count-1]=(legend,MenuAction.TitlePick,s.honour==Legend?0:Legend);
            Text(mid,641,Time.time<toastUntil?toast:"Sélectionne un lieu pour voir les missions. Le titre porté détermine les couleurs du dragon.",14,Mint);
        }
    }
}
