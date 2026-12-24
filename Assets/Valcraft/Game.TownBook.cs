using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly string[] Provinces={"Plaine royale","Haut plateau","Littoral","Plaines","Désert des dunes",
            "Terres volcaniques","Royaume enneigé","Forêt enchantée","Îles tropicales"};
        int TownDistance(Valley.Town t)
        {
            float a=player.State.feet.x-t.x,b=player.State.feet.z-t.z;
            return RoundToInt(Sqrt(a*a+b*b));
        }
        void DrawTownBook()
        {
            if(mode==ScreenMode.Escorts) { DrawGuardBook(); return; }
            if(mode==ScreenMode.Renown) { DrawRenown(); return; }
            if(mode==ScreenMode.RoadSign || mode==ScreenMode.Caravan) { DrawRoadScreen(); return; }
            if(mode==ScreenMode.Missions) { DrawOrders(); return; }
            if (mode==ScreenMode.Conversation) { DrawConversation(); return; }
            bool trading=mode==ScreenMode.Barter;
            var t=valley.Towns[townFocus];
            int seen=0,deals=0;
            for(int i=0;i<Valley.TownCount;i++)
            {
                if(KnownTown(i)) seen++;
                if((player.State.townTrades&(1<<i))!=0) deals++;
            }
            float x=mid-376,r=x+752,l=x+257;
            Frame(mid-408,42,816,636,Ink);
            Frame(mid-404,46,808,628,RGB(0x152d41));
            Star(x+12,85,9,Gold);
            Text(x+34,85,trading?"MARCHÉ":"LES CITÉS",23,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(x+212,65,145,37),"Réputation [P]",MenuAction.Renown);
            CraftButton(new Rect(x+363,65,144,37),"Missions [N]",MenuAction.Orders,true,player.State.order!=0);
            if(trading || !TownTour) CraftButton(new Rect(x,636,240,31),"Escortes [D]",MenuAction.Escorts,true,OnPatrol);
            if(!trading && TownTour) CraftButton(new Rect(x,636,240,31),"Caravane [essai]",MenuAction.CartDemo);
            if(!TownTour || trading) Text(l,651,seen+" visites   •   "+deals+" marchés",14,Mint,TextAnchor.MiddleLeft);
            CraftButton(new Rect(r-240,65,123,37),trading?"Les cités":"Carte",trading?MenuAction.Towns:MenuAction.Map);
            CraftButton(new Rect(r-107,65,107,37),"Fermer",MenuAction.Play);
            Box(x,116,752,2,RGB(0x35546a));
            float y=126;
            for(int i=0;i<Valley.TownCount;i++)
            {
                var place=valley.Towns[i];
                if(i==0 || i==3 || i==9)
                {
                    Text(x+4,y+12,i==0?"CAPITALES":i==3?"VILLAGES":"HAMEAUX",14,Gold,TextAnchor.MiddleLeft);
                    y+=25;
                }
                var area=new Rect(x,y,241,28);
                bool on=i==townFocus;
                Frame(x,y,241,28,on?RGB(0x345d72):!trading && area.Contains(overlay.Pointer)?RGB(0x274159):RGB(0x0d2337));
                Box(x,y,4,28,(player.State.townTrades&(1<<i))!=0?Gold:KnownTown(i)?Mint:RGB(0x35546a));
                Text(x+11,y+14,place.Name,15,on?Gold:Cream,TextAnchor.MiddleLeft);
                int meters=TownDistance(place);
                Text(x+233,y+14,meters<1000?meters+" m":(meters*.001f).ToString("0.0")+" km",13,Soft,TextAnchor.MiddleRight);
                if(!trading) buttons.Add((area,MenuAction.TownRow,i));
                y+=30;
            }
            Text(l,148,t.Name,26,Gold,TextAnchor.MiddleLeft);
            Text(r,148,Provinces[t.Hamlet?t.id-6:t.id],15,Mint,TextAnchor.MiddleRight);
            Text(l,181,TownMarket.Sights[t.id],16,Cream,TextAnchor.MiddleLeft);
            Text(l,204,"X "+t.x+"   Z "+t.z+"   •   "+TownDistance(t)+" m   •   "+(KnownTown(t.id)?"Visitée":"À découvrir")+"   •   Site protégé",14,Soft,TextAnchor.MiddleLeft);
            Text(l,244,TownMarket.Guild[t.id]+(TownHonours.Rank(player.State,TownOrders.Seat(t.id))>0?"   •   Bonus +1":""),16,Mint,TextAnchor.MiddleLeft);
            Text(r,244,trading && townDay!=null && townStall>=0 ? townDay.people[townStall].name :
                Valley.TownDay.Clock(player.State.elapsed),15,Gold,TextAnchor.MiddleRight);
            Text(l,277,"TU DONNES",13,Soft,TextAnchor.MiddleLeft);
            Text(l+169,277,"TU REÇOIS",13,Soft,TextAnchor.MiddleLeft);
            var bag=player.Workshop;
            for(int i=0;i<4;i++)
            {
                var p=TownMarket.Deal(player.State,t.id,i);
                float y0=293+i*59;
                bool paid=p.Plan && TownMarket.Learned(player.State,t.id);
                bool afford=bag.Has(p.cost,p.quantity),space=p.Plan || bag.CanCollect(p.gift,p.amount);
                Frame(l,y0,495,54,RGB(0x0d2337));
                overlay.Rectangle(new Rect(l+7,y0+12,29,29),icons[(int)p.cost-1],Color.white);
                Text(l+44,y0+17,p.quantity+" × "+Names[(int)p.cost],13,afford?Cream:Coral,TextAnchor.MiddleLeft);
                Text(l+44,y0+36,Adventure?"Sac   "+bag.Count(p.cost):"Illimité",13,Soft,TextAnchor.MiddleLeft);
                if(p.Plan)
                {
                    Star(l+182,y0+26,8,Gold);
                    Text(l+203,y0+17,BuildingPlans.LocalPlan(t.id).Name,14,Gold,TextAnchor.MiddleLeft);
                    Text(l+203,y0+36,paid?"Plan appris":"Plan à apprendre",13,Soft,TextAnchor.MiddleLeft);
                }
                else
                {
                    overlay.Rectangle(new Rect(l+166,y0+12,29,29),icons[(int)p.gift-1],Color.white);
                    Text(l+203,y0+27,p.amount+" × "+Names[(int)p.gift],14,Mint,TextAnchor.MiddleLeft);
                }
                if (!trading) continue;
                bool can=afford && space && !paid;
                var area=new Rect(r-110,y0+8,102,36);
                CraftButton(area,paid?"Acquis":!space?"Sac plein":!afford?"Manque":p.Plan?"Apprendre":"Troquer",MenuAction.TownDeal,can,can);
                if (can) buttons[buttons.Count-1]=(area,MenuAction.TownDeal,i);
            }
            Text(l,553,Time.time<toastUntil?toast:trading?
                (Adventure?"Vérifie les quantités avant chaque troc.":"Les échanges ne réduisent pas ton stock en Créatif."):
                "À pied, vise un habitant et appuie sur F2. L’étoile indique un marchand.",14,Soft,TextAnchor.MiddleLeft);
            if(!trading && TownTour) PreviewButtons(l);
            if(trading)
            {
                CraftButton(new Rect(l,586,495,45),"Retour au marché [F2]",MenuAction.Play,true,true);
            }
            else
            {
                bool open=KnownTown(t.id) || TownTour;
                CraftButton(new Rect(l,586,234,45),"Poser le repère",MenuAction.MarkTown,true,!open);
                CraftButton(new Rect(l+244,586,251,45),TownTour?"Visiter [essai]":open?"Revenir au marché":"Visite requise",MenuAction.VisitTown,open,open);
            }
        }
    }
}
