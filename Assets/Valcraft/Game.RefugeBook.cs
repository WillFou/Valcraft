using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly string[] Ribbons={"Rubis","Miel","Jade","Azur"};
        static readonly int[] Trims={0xd53545,0xf6b541,0x218b80,0x4168b3};

        void DrawRefuge()
        {
            float x=mid-376;
            Frame(mid-408,56,816,609,Ink);
            Frame(mid-404,60,808,601,RGB(0x152d41));
            Star(x+12,97,8,Gold);
            Text(x+31,96,"REFUGE",22,Cream,TextAnchor.MiddleLeft);
            int total=0;
            for (int i=0;i<Dragon.Species;i++) if (Breed(i).found) total++;
            Text(x+163,97,total+" / "+Dragon.Species,17,Mint);
            CraftButton(new Rect(mid-168,78,117,36),"Habitats",MenuAction.Habitats,true,true);
            CraftButton(new Rect(mid-42,78,130,36),"Carnet  [J]",MenuAction.Book);
            CraftButton(new Rect(mid+97,78,142,36),"Royaume  [K]",MenuAction.Kingdom);
            CraftButton(new Rect(mid+248,78,128,36),"Fermer  [U]",MenuAction.Play);
            void Label(int y,string title)
            {
                Text(x,y,title,14,Soft,TextAnchor.MiddleLeft);
                Box(x+158,y,594,2,RGB(0x35546a));
            }
            bool noir=resident==Dragon.Chapard;
            bool seven=Dragon.IsSeven(resident);
            bool second=!seven && !noir && resident>=14;
            int first=noir?Dragon.Chapard:seven?Dragon.FirstRescue:second?14:0;
            Text(x,139,noir?"NOIRECIME":seven?"DRAGONS ADOPTÉS":second?"ÎLES CÉLESTES":"DRAGONS DU VAL",14,Soft,TextAnchor.MiddleLeft);
            FamilyTab(mid-224,0,"Le Val",first==0);
            FamilyTab(mid-72,14,"Dragons du ciel",second);
            FamilyTab(mid+80,28,"Les Sept",seven);
            FamilyTab(mid+232,Dragon.Chapard,"Noirecime",noir);
            if (noir) ChapardCard(x);
            else if (seven) SevenCard(x);
            else Label(289,second?"HYBRIDES DU CIEL":"RARES ET HYBRIDES");
            for (int n=0;n<(noir?1:seven?7:14);n++)
            {
                int i=n+first;
                bool rare=i==10;
                var d=Breed(i);
                float w=100;
                float u=x+i%7*(w+8),v=n>=7?308:159,c=u+w/2;
                var area=new Rect(u,v,w,109);
                buttons.Add((area,MenuAction.Resident,i));
                if (resident==i) Frame(u-2,v-2,w+4,113,Gold);
                Frame(u,v,w,109,RGB(area.Contains(overlay.Pointer)?0x36546b:d.found?0x23435b:0x0e2234));
                if (rare && !d.found)
                {
                    for (int k=0;k<8;k++) Box(c-24+k*6,v+49,6,6,RGB(Spectrum[k]));
                    Text(c,v+26,"?",30,Gold);
                }
                else DragonPortrait(c-31,v+1,i,2);
                if (d.Trained) Star(u+14,v+16,5,Gold);
                if (d.roost.y>0) overlay.Rectangle(new Rect(u+w-26,v+5,21,21),icons[(int)Block.Roost-1],Color.white);
                Text(c,v+69,rare && !d.found?"Légende":i==27 && !d.found?"?":Races[i],Races[i].Length>11?12:15,rare?Gold:RGB(Scales[i,2]));
                Text(c,v+92,!d.found?"À découvrir":!d.Hatched?"Œuf":d.Adult?"Adulte":"Dragonnet",14,d.found?Mint:Soft);
            }
            Frame(x,434,752,142,RGB(0x0e2234));
            var selected=Breed(resident);
            bool secret=resident==10 && !selected.found;
            string title=secret || resident==27 && !selected.found?"Un œuf mystérieux":Races[resident]+"   •   "+Powers[resident];
            Text(x+15,460,title,20,Gold,TextAnchor.MiddleLeft);
            string effect=resident==27 && !selected.found?"Les quatorze statues de la Citadelle gardent un secret.":secret?"Un éclat de diamant et deux champions hybrides…":Effects[resident];
            Text(x+15,490,effect,15,Cream,TextAnchor.MiddleLeft);
            string line,status;
            if (selected.found)
            {
                line=!selected.Hatched ? "Éclosion dans "+CeilToInt(Dragon.HatchTime-selected.age)+" s de jeu" :
                    !selected.Adult ? "Repas "+selected.meals+" / 3   •   Choisis ce dragon puis nourris-le avec J" :
                    selected.Trained ? "Champion   •   Recharge du pouvoir réduite de 3 s" :
                    $"Entraînement en vol   •   {FloorToInt(selected.flight)} / {Dragon.Goal} m";
                status=selected.roost.y==0 ? "Sans nid" : selected.roost==site ? "Habite ici" :
                    "Nid à "+RoundToInt(Vector3.Distance(player.State.feet,selected.roost))+" m";
                status=(string.IsNullOrEmpty(selected.name)?DefaultNames[resident]:selected.name)+"   •   "+status;
                bool landFirst=player.State.riding && !selected.Adult && !player.Grounded;
                CraftButton(new Rect(mid+136,450,224,45),landFirst?"Pose-toi d’abord":Drake==selected?"Voir mon dragon":"Choisir ce dragon",
                    Drake==selected?MenuAction.Book:MenuAction.FlyWith,!landFirst,true);
                CraftButton(new Rect(mid+136,512,224,45),site==selected.roost && HasSite?"Déjà installé":
                    selected.roost.y>0?"Déplacer ici":"Installer ici",MenuAction.Install,HasSite && Occupant(site)<0);
            }
            else if (noir)
            {
                line="Le dragon aux grelots te cherche dans la forteresse.";
                status="Carte M puis R   •   Accessible à pied ou à dos de dragon";
                CraftButton(new Rect(mid+136,477,224,48),"Voir Noirecime",MenuAction.Noirecime,true,true);
            }
            else if (seven)
            {
                line="Refuge   •   "+Valley.DistantHavens[resident-Dragon.FirstRescue];
                status=QuestSky.Rescue ? "Après l’escorte, appuie sur P avec Arc-en-ciel au centre." :
                    "Réunis d’abord les 28 adultes du Val et du ciel.";
                CraftButton(new Rect(mid+136,477,224,48),"Voir le trajet",MenuAction.SevenMap,QuestSky.Rescue);
            }
            else if (resident>=14 && (resident<=20 || resident==27))
            {
                line=resident==27?(QuestSky.Wide?"14 champions, le relais et le dernier vol.":"Réunis les 14 champions à la Citadelle."):Valley.IslandNames[resident-14];
                status="Entrée en jeu   •   Consulter la carte du ciel";
                CraftButton(new Rect(mid+136,477,224,48),"Carte du ciel",MenuAction.Crown,true,true);
            }
            else if (resident==11 || resident==12)
            {
                line=resident==11?"Cascade • 1 relique et 2 pommes":"Grotte • 2 reliques et 2 pommes";
                status="Approche du nid sauvage et appuie sur F2.";
                CraftButton(new Rect(mid+136,477,224,48),"Voir la route",MenuAction.Atlas,true,true);
            }
            else if (resident<4)
            {
                line=resident==0?"Suis le guide du carnet pour trouver ton premier œuf.":"Offre une gemme au gardien de son île.";
                status="Tu peux préparer son nid dès maintenant.";
                CraftButton(new Rect(mid+136,477,224,48),"Voir le royaume",MenuAction.Kingdom,true,true);
            }
            else
            {
                if (resident>=21)
                {
                    var pair=SkyQuest.Cross(resident);
                    line="Parents   •   "+Races[pair.a]+" + "+Races[pair.b];
                }
                else line=secret?"Œuf légendaire":resident==13?"Parents   •   Sylve + Nacré": "Parents   •   "+Races[Parents[resident-4].a]+" + "+Races[Parents[resident-4].b];
                string reason=Missing();
                status=reason ?? "Tout est prêt pour accueillir le bébé !";
                CraftButton(new Rect(mid+136,477,224,48),secret?"Offrir 1 diamant":"Croiser les parents",MenuAction.Adopt,reason==null,true);
            }
            Text(x+15,521,line,15,Mint,TextAnchor.MiddleLeft);
            Text(x+15,550,status,14,Soft,TextAnchor.MiddleLeft);
            int occupant=Occupant(site);
            overlay.Rectangle(new Rect(x,593,42,42),icons[(int)Block.Roost-1],Color.white);
            if (HasSite)
            {
                Text(x+56,615,occupant<0?"Nid libre   •   Choisis un dragon ou un croisement.":"Ce nid accueille "+Races[occupant],16,Cream,TextAnchor.MiddleLeft);
                int trim=valley.Style(site)&3;
                CraftButton(new Rect(mid+136,594,224,43),"Ruban   •   "+Ribbons[trim],MenuAction.Ribbon);
                Frame(mid+148,607,17,17,RGB(Trims[trim]));
            }
            else Text(x+56,615,"E → Enclos pour le nid   •   O pour les plans   •   Clic droit sur un nid pour l’attribuer.",16,Cream,TextAnchor.MiddleLeft);
        }
    }
}
