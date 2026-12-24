using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        int conversation=-1,topic;
        static readonly string[] trialLabels={"Aube","Midi","Soir","Nuit"};
        static readonly float[] trialHours={565,96,221,318};
        static readonly string[] subjects={"Ton métier","Les environs","Les dragons"};
        static readonly string[] stories={
            "Les cinq tours se voient depuis la plaine. Monte à la galerie\npour compter celles qui portent un drapeau.",
            "La neige des sommets nourrit notre aqueduc. Sous les arches,\non entend encore les coups de marteau des forgerons.",
            "Les voiliers suivent le feu du phare. Du haut de la tour,\ntu peux compter les mâts qui dépassent des pontons.",
            "Le moulin se dresse derrière la place. Au marché,\ndix épis de blé valent quatre pelotes de laine.",
            "Ici les terrasses sont plates. On y monte le soir,\nquand les dernières pierres de grès sont encore chaudes.",
            "Nos trois cheminées ne fument pas à la même hauteur.\nLa plus haute se repère de très loin, même à dos de dragon.",
            "La neige étouffe les pas, mais les cristaux tintent sous le vent.\nQuatre laines te rapporteront deux saphirs au marché.",
            "Les champignons poussent à l’ombre du grand arbre.\nLeurs chapeaux brillent quand les fenêtres s’allument.",
            "Les maisons au bord de l’eau sont sur pilotis.\nSuis les planches du quai pour voir le bateau de près.",
            "Ici, on sait que le jour se lève à l’odeur du pain chaud.\nRegarde le champ, juste de l’autre côté de la place.",
            "On reconnaît la source aux palmiers et aux reflets bleus.\nLes caravanes s’y arrêtaient autrefois pour la nuit.",
            "Il y a un four pour chaque famille. Les plus jeunes\napprennent à lire la couleur des braises avant les lettres.",
            "Les loups suivent la crête au clair de lune. Depuis la tour,\nles traces dans la neige ressemblent à un long collier.",
            "Sous les branches, les petites lumières te ramènent au village.\nLes plus pressés les prennent parfois pour des étoiles.",
            "Derrière les toits, le petit navire est à l’abri des vagues.\nOn raccommode ses voiles au soleil, sur les pontons."
        };

        // Looking directly at a walker takes priority over a nearby stall.
        // Keep the original proximity interaction for the market on arrival.
        int TownTarget()
        {
            if (townDay==null || lanOptions!=null) return -1;
            var t=townDay.town;
            int stall=NearestShop(),best=-1;
            float score=stall>=0?.88f:.14f;
            Vector3 eyes=player.Eyes,view=player.Rotation*Vector3.forward;
            for(int i=t.Shops;i<locals.Length;i++)
            {
                var a=locals[i];
                if(a==null || !a.root.gameObject.activeSelf) continue;
                var c=townDay.people[i];
                Vector3 v=a.root.position+Vector3.up*(c.Pet?.55f:c.role==Occupation.Child?.95f:1.35f)-eyes;
                float dist=v.magnitude;
                if(dist>3.9f || dist<.01f) continue;
                float weight=Vector3.Dot(view,v)/dist-.028f*dist;
                if(weight<score) continue;
                bool clear=true;
                for(float s=.22f;s<dist;s+=.24f)
                {
                    if(valley.Passage(Vector3Int.FloorToInt(eyes+v*(s/dist)))) continue;
                    clear=false;
                    break;
                }
                if(clear) { score=weight; best=i; }
            }
            return best>=0?best:stall;
        }
        string TownPrompt()
        {
            if (OrderNearby()) return player.State.orderPacked?"F2   •   Remettre la mission au marché":
                TownOrders.Kind(player.State.order)==2?"F2   •   Mettre le petit à l’abri":"F2   •   Récupérer l’objet";
            string caravan=RoadHint();
            if(caravan!=null) return caravan;
            int target=TownTarget();
            if(target<0) return null;
            if(player.State.riding || player.State.balloon) return "Descends pour parler aux habitants";
            var c=townDay.people[target];
            return c.Pet?"F2   •   Caresser "+c.name:c.role==Occupation.Trader?
                "F2   •   Troquer avec "+c.name:"F2   •   "+c.name+"   ·   "+c.job;
        }
        bool TalkInTown()
        {
            if(OrderNearby()) return ServeOrder();
            if(RoadAction()) return true;
            int target=TownTarget();
            if(target<0) return false;
            if(target<townDay.town.Shops) return SpeakToTrader();
            if(player.State.riding || player.State.balloon) { Notify("Descends pour saluer les habitants."); return true; }
            var c=townDay.people[target];
            if(c.Pet)
            {
                Notify(c.name+(c.role==Occupation.Cat?" ronronne contre ta main.":" remue la queue et te lèche la main !"));
                speaker.PlayOneShot(tap);
                return true;
            }
            conversation=target;
            topic=0;
            var root=locals[target].root;
            var d=player.State.feet-root.position;
            root.rotation=Quaternion.Euler(0,Atan2(d.x,d.z)*Rad2Deg,0);
            ShowTrailScreen(ScreenMode.Conversation);
            return true;
        }

        string LocalWords(Citizen c)
        {
            if(topic==1) return stories[c.town];
            if(topic==2)
            {
                if(player.State.heaven!=null && Adoptions.Unlocked(player.State)) return "Les sept petits ont retrouvé un foyer grâce à toi !\nLes enfants racontent ton voyage chaque soir.";
                if(!Drake.found) return "J’ai vu une ombre ailée au-dessus de la prairie.\nCherche près du premier nid, et garde une pomme dans ton sac.";
                if(!Drake.Hatched) return "Ton œuf remue déjà. Encore un peu de patience…\nQui verra le bout de son museau en premier ?";
                if(!Drake.Adult) return PetName+" a encore de petites ailes.\nUn bon repas et beaucoup de tendresse l’aideront à grandir.";
                if(c.role==Occupation.Child) return "Un jour, je volerai aussi haut que "+PetName+" !\nTu crois qu’on voit ma maison depuis les nuages ?";
                if(c.role==Occupation.Smith) return PetName+" pourrait chauffer ma forge d’un souffle !\nMais je tiens quand même à mon toit…";
                return PetName+" connaît le ciel mieux que moi.\nPour atterrir, cherche le cercle doré près du marché.";
            }
            var pose=c.At(player.State.elapsed);
            if(pose.task==Activity.Returning) return "Je rentre à la maison avant la tombée de la nuit.\nLes marchands restent sur la place si tu as besoin d’eux.";
            if(pose.task==Activity.Outbound) return "Je viens de sortir de chez moi. Accompagne-moi un instant,\nje te montrerai où je passe la journée.";
            switch(c.role)
            {
                case Occupation.Leader: return c.town==0?
                    "Bienvenue à ma cour ! Au marché, trois rubis te donnent\nle plan de la halle royale. Où bâtiras-tu la tienne ?" : c.town==1?
                    "J’ai appris la forge sous ces arches. Avec trois saphirs,\ntu peux apprendre à construire notre brasero au marché." :
                    "Je veille sur les équipages et sur le grand phare. Apporte\ntrois améthystes au marché pour en apprendre le plan.";
                case Occupation.Baker: return "Je garde toujours le premier pain pour la garde de nuit.\nLe suivant vient de sortir du four. Tu sens cette odeur ?";
                case Occupation.Smith: return "Une étincelle, deux coups de marteau, puis un bain froid.\nC’est comme ça que je fabrique les ferrures des portes.";
                case Occupation.Fisher: return "Les petits poissons se cachent sous le ponton.\nLes grands rôdent un peu plus loin, dans le reflet des voiles.";
                case Occupation.Grower: return "Je choisis les épis les plus lourds pour les semis.\nAvec une houe, tu peux aussi commencer ton potager hors du village.";
                case Occupation.Innkeeper: return "Le soir, chacun s’assoit à ma table avec une histoire de voyage.\nTu me raconteras la tienne ?";
                case Occupation.Guard: return townDay.town.Capital?
                    "Je surveille les remparts. D’ici, je vois arriver les dragons\nbien avant que les gens de la place lèvent les yeux." :
                    "Je fais ma ronde, même la nuit. Les portes restent ouvertes\npour celles et ceux qui arrivent après le coucher du soleil.";
                default: return "On fait la course près de la fontaine. Premier arrivé,\npremier à choisir le nom du prochain dragon !";
            }
        }
        void DrawConversation()
        {
            if(townDay==null || conversation<0 || conversation>=locals.Length) return;
            var c=townDay.people[conversation];
            float x=mid-359;
            if(player.State.honour!=0)
            {
                Frame(x,350,479,41,RGB(0x102536));
                Text(x+17,370,"Bienvenue, "+TownHonours.Titles[player.State.honour]+" !",18,Gold,TextAnchor.MiddleLeft);
            }
            CraftButton(new Rect(x+500,351,218,40),"Missions du Val",MenuAction.Orders);
            Frame(x-4,400,726,248,Ink);
            Frame(x,404,718,240,RGB(0x152d41));
            Box(x,404,7,240,Gold);
            Text(x+30,442,c.name+"    ·    "+c.job,22,Gold,TextAnchor.MiddleLeft);
            Text(x+690,442,townDay.town.Name+"   •   "+Valley.TownDay.Clock(player.State.elapsed),15,Mint,TextAnchor.MiddleRight);
            Box(x+28,467,662,2,RGB(0x35546a));
            Text(x+30,516,LocalWords(c),18,Cream,TextAnchor.MiddleLeft);
            for (int i=0;i<3;i++)
            {
                var r=new Rect(x+27+166*i,576,156,43);
                CraftButton(r,c.role==Occupation.Child && i==0?"Ta course":subjects[i],MenuAction.Topic,true,topic==i);
                buttons[buttons.Count-1]=(r,MenuAction.Topic,i);
            }
            CraftButton(new Rect(x+525,576,166,43),"Au revoir [F2]",MenuAction.Play);
        }
        void PreviewButtons(float x)
        {
            Text(x,653,"Essai",15,Gold,TextAnchor.MiddleLeft);
            for(int i=0;i<4;i++)
            {
                var r=new Rect(x+58+i*111,637,103,30);
                CraftButton(r,trialLabels[i],MenuAction.TownTime);
                buttons[buttons.Count-1]=(r,MenuAction.TownTime,i);
            }
        }
        void PreviewHour(int index)
        {
            if(!TownTour || mode!=ScreenMode.Towns || (uint)index>=trialHours.Length) return;
            // Move forward within the test copy so existing timers never go backwards.
            float now=player.State.elapsed;
            float cycle=Valley.TownDay.Seconds;
            player.State.elapsed=now+(trialHours[index]+cycle-now%cycle)%cycle;
            dirty=true;
            Play(); Sky(); AnimateTowns();
            Notify(trialLabels[index]+"   •   "+Valley.TownDay.Clock(player.State.elapsed));
        }
    }
}
