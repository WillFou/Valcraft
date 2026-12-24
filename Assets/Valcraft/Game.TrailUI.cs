using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        void TrailPanel(string heading)
        {
            Frame(mid-408,42,816,635,Ink);
            Frame(mid-404,46,808,627,RGB(0x152d41));
            Star(mid-361,84,8,Gold);
            Text(mid-337,83,heading,25,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid+240,64,136,39),"Retour [Tab]",MenuAction.Play);
            Box(mid-375,114,750,2,RGB(0x416481));
        }

        void TrailButtons(float left,float y,int id)
        {
            QuestButton(new Rect(left,y,107,34),"Repère",MenuAction.Waypoint,id);
            QuestButton(new Rect(left+114,y,92,34),"Aller",MenuAction.RouteTrip,id,CanTravelTrail(id),true);
        }

        void DrawAtlas()
        {
            TrailPanel("LA ROUTE DES SOURCES");
            float left=mid-376;
            Text(mid+154,83,Trail.Total+" / 3 reliques",17,Gold);
            Text(mid,135,"Va au village, aide l’habitant de gauche [F2], puis cherche le coffre du sanctuaire.",16,Cream);
            for (int i=0;i<3;i++)
            {
                float y=156+i*85;
                bool done=Trail.Claimed(i);
                Frame(left,y,752,78,RGB(0x0d2335));
                Box(left+5,y+5,4,68,RGB(GlyphColors[i]));
                Text(left+19,y+20,Villages[i],19,Gold,TextAnchor.MiddleLeft);
                Text(left+19,y+45,done?Relics[i]:Trail.Solved(i)?"Ouvre le coffre au nord":
                    Trail.Helped(i)?"Runes    "+Trail.steps[i]+" / 3":"Aide "+Locals[i*2],15,done?Mint:Cream,TextAnchor.MiddleLeft);
                Text(left+19,y+64,(Trail.secrets & (1<<i))!=0?"Cache trouvée":Trail.Helped(i)?"Indice au portail":"Rapporte "+DealText(i,0,true),13,Soft,TextAnchor.MiddleLeft);
                Text(left+329,y+17,"VILLAGE",13,Soft);
                Text(left+594,y+17,"SANCTUAIRE",13,Soft);
                TrailButtons(left+226,y+32,i);
                TrailButtons(left+491,y+32,3+i);
            }
            for (int i=0;i<3;i++)
            {
                float x=left+254*i;
                Frame(x,416,244,117,RGB(0x19394b));
                Text(x+122,438,i==0?"Cascade de Sylve":i==1?"Grotte de Nacré":"Arche du levant",17,Cream);
                Text(x+122,464,i==2?"Voyage dès 1 relique":Breed(11+i).found?"Œuf reçu [U]":(i+1)+" relique(s) + 2 pommes",14,Mint);
                TrailButtons(x+19,483,6+i);
            }
            Text(mid,554,Trail.Total==3?"Trois reliques ! Installe Sylve et Nacré adultes près d’un nid vide pour obtenir Zénith.":
                "Trois reliques permettent de croiser Sylve et Nacré au refuge [U].",15,Gold);
            Text(mid,577,"Le repère te montre le chemin. « Aller » se débloque en parlant aux habitants.",14,Soft);
            CraftButton(new Rect(mid-368,592,241,38),Trail.guidance?"Aide des runes activée":"Aide des runes coupée",MenuAction.TrailHelp,true,Trail.guidance);
            CraftButton(new Rect(mid-111,592,222,38),"Carte   [M]",MenuAction.Map);
            CraftButton(new Rect(mid+127,592,241,38),"Refuge   [U]",MenuAction.Refuge);
            Text(mid,650,Time.time<toastUntil?toast:"Dans un sanctuaire, l’aide affiche le plan et la prochaine rune.",14,Mint);
        }

        static string DealText(int id,int slot,bool cost)
        {
            var offer=SourceTrail.Deal(id,slot);
            return cost?offer.quantity+" × "+Names[(int)offer.cost]:offer.amount+" × "+Names[(int)offer.gift];
        }
        void DrawMarket()
        {
            int id=marketTown;
            bool job=marketRole==0;
            TrailPanel(Locals[id*2+marketRole]+"   •   "+Villages[id]);
            Text(mid,156,job?Requests[id]:"Bienvenue ! Que veux-tu troquer aujourd’hui ?",20,Cream);
            Text(mid-210,199,"TU DONNES",15,Soft);
            Text(mid+70,199,"TU REÇOIS",15,Soft);
            int start=job?0:1;
            for (int j=start;j<(job?1:4);j++)
            {
                float x=mid-370,y=220+94*(j-start);
                var deal=SourceTrail.Deal(id,j);
                bool enough=player.Workshop.Has(deal.cost,deal.quantity);
                bool paid=j==0 && Trail.Helped(id);
                bool room=player.Workshop.CanCollect(deal.gift,deal.amount);
                Frame(x,y,740,81,RGB(0x0d2335));
                overlay.Rectangle(new Rect(x+18,y+18,44,44),icons[(int)deal.cost-1],Color.white);
                Text(x+80,y+30,DealText(id,j,true),18,Cream,TextAnchor.MiddleLeft);
                Text(x+80,y+55,Adventure ? "Dans le sac   "+player.Workshop.Count(deal.cost) : "Ressource illimitée",14,enough?Mint:Soft,TextAnchor.MiddleLeft);
                Text(x+315,y+39,">",24,Gold);
                Text(x+367,y+39,DealText(id,j,false),17,Mint,TextAnchor.MiddleLeft);
                QuestButton(new Rect(x+568,y+19,155,44),paid?"Terminé":!room?"Sac plein":job?"Livrer":"Échanger",
                    MenuAction.RouteDeal,j,!paid && room && enough,true);
            }
            if (job)
            {
                Text(mid,344,Trail.Helped(id)?"Le message du sanctuaire":"Récompense supplémentaire • le code des trois runes",19,Gold);
                Text(mid,388,Trail.Helped(id)?CodeFor(id,false):"Le coffre renferme une relique ancienne.",21,Mint);
                Text(mid,427,Trail.Helped(id)?Cipher(id):"Le marchand à droite échange aussi des ressources.",16,Cream);
                if (Trail.Helped(id)) TrailButtons(mid-103,463,3+id);
            }
            Text(mid,538,Adventure ? "Les échanges utilisent le stock du sac." : "Créatif   •   Les ressources restent illimitées après l’échange.",15,Soft);
            CraftButton(new Rect(mid-143,566,286,43),"La route des sources",MenuAction.Atlas,true,true);
            if (Time.time<toastUntil) Text(mid,641,toast,16,Mint);
        }

        void DrawTrailHud()
        {
            if (!shortcutsHidden)
            {
                float y=showFps?522:399;
                Frame(20,y,218,35,Glass);
                Text(129,y+17,"Tab   •   Route des sources",15,Mint);
            }
            string local=TownPrompt();
            if (local!=null)
            {
                Banner(296,local);
                return;
            }
            int target=TrailTarget();
            if (target>=0)
            {
                string hint=target<6?Locals[target]+(target%2==0?"   •   Mission":"   •   Marché"):
                    target<15?"Activer   •   "+Glyphs[(target-6)%3]:
                    target<17?(Breed(11+target-15).found?"Œuf reçu [U]":Trail.Total<=target-15?
                    "Rapporte "+(target-14)+" relique(s)":"Offrir 2 pommes   •   "+Races[11+target-15]):"Lire le portail";
                Banner(296,player.State.riding?"H   •   Descendre":"F2   •   "+hint);
            }
            for (int i=0;i<3;i++)
            {
                var point=valley.Havens[i].temple;
                var delta=Vector3Int.FloorToInt(player.State.feet)-point;
                if (Abs(delta.x)>15 || Abs(delta.z)>15 || delta.y<1 || delta.y>4) continue;
                if (!Trail.Helped(i)) { Banner(185,"Aide d’abord "+Locals[i*2]+" à "+Villages[i]); return; }
                int step=Trail.steps[i];
                if (step==3) { Banner(184,"Trésor au nord   •   Une cache à l’est…"); return; }
                var maze=valley.Havens[i].maze;
                Banner(183,Trail.guidance?"Rune "+(step+1)+" / 3   •   "+Glyphs[maze.Order[step]]+"   •   Approche-toi et appuie sur F2":
                    Cipher(i)+"   •   "+CodeFor(i,false)+"   •   "+step+" / 3");
                if (!Trail.guidance) return;
                float left=uiWidth-182,top=320;
                Frame(left-10,top-29,167,206,Glass);
                Text(left+74,top-16,"NORD",13,Gold);
                for (int a=-10;a<=10;a++)
                for (int b=-10;b<=10;b++)
                    if (maze.Wall(a,b)) Box(left+(10+a)*7,top+(10-b)*7,7,7,RGB(0x628399));
                for (int j=0;j<3;j++)
                {
                    int cell=maze.Stones[j];
                    float x=left+(10+Labyrinth.X(cell))*7+3.5f,z=top+(10-Labyrinth.Z(cell))*7+3.5f;
                    if (j==maze.Order[step]) Star(x,z,6,Gold);
                    Box(x-4,z-4,8,8,RGB(GlyphColors[j]));
                }
                Box(left+(10+Clamp(delta.x,-10,10))*7,top+(10-Clamp(delta.z,-10,10))*7,7,7,Color.white);
                Text(left+74,top+162,"Toi en blanc",13,Cream);
                return;
            }
        }
    }
}
