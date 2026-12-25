using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly int[] HomeTints={0x8fe78e,0x93e2ff,0xff895d,0xffda73,0x55dfd5,0xc1aaff,0xffc97e};
        static readonly string[] HomeDances={"Bal des pétales","Valse des flocons","Souffle de braise",
            "Vol en spirale","Danse des bulles","Lune et étoiles","Ronde des cristaux"};
        struct HomeCache
        {
            public Valley world;
            public uint revision;
            public Vector3Int site;
            public HavenReport result;
        }
        // One cached report per dragon, never run a block scan for every rendered frame.
        readonly HomeCache[] dwelling=new HomeCache[Dragon.Species];
        HavenReport InspectHome(int breed,Vector3Int p)
        {
            if (p.y==0) return default;
            ref var entry=ref dwelling[breed];
            if (entry.world!=valley || entry.revision!=valley.EditVersion || entry.site!=p)
            {
                entry.world=valley;
                entry.site=p;
                entry.result=DragonHabitat.Survey(valley,p,DragonHabitat.Favorite(breed));
                entry.revision=valley.EditVersion;
            }
            return entry.result;
        }
        HavenGift CurrentGift()
        {
            if (Drake.homeGift==0 || lanOptions!=null) return HavenGift.None;
            int id=player.State.breed;
            return DragonHabitat.Active(Drake,id,InspectHome(id,Drake.roost));
        }
        void PickHomeGift(int value)
        {
            if ((uint)value>2 || mode!=ScreenMode.Habitats || lanOptions!=null) return;
            var d=Breed(resident);
            if (!d.found || !d.Hatched) return;
            if (value>0 && !InspectHome(resident,d.roost).Complete(DragonHabitat.Favorite(resident))) return;
            if (d.homeGift==value) return;
            d.homeGift=value;
            dirty=true;
            SaveNow();
            Chime(value);
        }

        void OpenHabitats()
        {
            mode=ScreenMode.Habitats;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            focusBox.SetActive(false);
        }
        void ChooseHome(int index)
        {
            if ((uint)index>=DragonHabitat.Kinds) return;
            var type=(HavenType)index;
            if (type==DragonHabitat.Favorite(resident)) return;
            int first=-1;
            for(int j=0;j<DragonHabitat.FamilySize(type);j++)
            {
                int id=DragonHabitat.Member(type,j);
                if (!Breed(id).found) continue;
                if (first<0) first=id;
                if (Breed(id).roost.y>0) { first=id; break; }
            }
            resident=first<0?DragonHabitat.Member(type,0):first;
        }
        void HabitatInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { mode=ScreenMode.Refuge; return; }
            if (Input.GetKeyDown(KeyCode.U)) { Play(); return; }
            if (Input.GetKeyDown(KeyCode.O)) { OpenHomePlan(); return; }
            if (Input.GetKeyDown(KeyCode.LeftArrow)) ChooseHome(((int)DragonHabitat.Favorite(resident)+6)%7);
            if (Input.GetKeyDown(KeyCode.RightArrow)) ChooseHome(((int)DragonHabitat.Favorite(resident)+1)%7);
            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (HasSite && Occupant(site)<0) mode=ScreenMode.Refuge;
                else BeginHavenVisit(resident,false);
                return;
            }
            if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }
        void OpenHomePlan()
        {
            if (player.State.riding || player.State.balloon) return;
            SelectBuilding(BuildingPlans.FirstHome+(int)DragonHabitat.Favorite(resident));
            OpenBuildingCatalog();
        }
        bool CanObserve(int id)
        {
            var d=Breed(id);
            if (!d.Hatched || d.roost.y<=0 || player.State.riding || player.State.balloon ||
                (d==Drake && (player.State.followDragon || watchTime>0)) || (Dragon.IsSeven(id) && SevenOut))
                return false;
            return ((Vector3)d.roost-player.Eyes).sqrMagnitude<35*35 && valley.Get(d.roost)==Block.Roost;
        }
        void DrawHabitats()
        {
            float x=mid-376,r=x+752,left=x+254;
            var d=Breed(resident);
            var kind=DragonHabitat.Favorite(resident);
            bool proposed=HasSite && Occupant(site)<0 && site!=d.roost;
            var nest=proposed?site:d.roost;
            var report=InspectHome(resident,nest);
            bool happy=report.Ready(kind),complete=report.Complete(kind);
            bool unlocked=complete && !proposed && d.Hatched;
            Color tone=RGB(HomeTints[(int)kind]);
            Frame(mid-408,44,816,632,Ink);
            Frame(mid-404,48,808,624,RGB(0x152d41));
            Star(x+12,87,9,tone);
            Text(x+35,85,"LES HABITATS",26,Cream,TextAnchor.MiddleLeft);
            Text(mid-6,86,"7 habitats   •   35 dragons",16,Mint);
            CraftButton(new Rect(r-235,67,125,37),"Refuge",MenuAction.HabitatBack);
            CraftButton(new Rect(r-102,67,102,37),"Fermer [U]",MenuAction.Play);
            Box(x,119,752,2,RGB(0x35546a));
            for(int i=0;i<7;i++)
            {
                var type=(HavenType)i;
                bool selected=kind==type;
                float y=136+i*65;
                var area=new Rect(x,y,237,57);
                Frame(x,y,237,57,selected?RGB(0x365776):area.Contains(overlay.Pointer)?RGB(0x2e4a63):RGB(0x0e2438));
                Box(x,y,5,57,RGB(HomeTints[i]));
                DragonPortrait(x+10,y+2,14+i,1);
                Text(x+52,y+18,DragonHabitat.Titles[i],16,selected?Gold:Cream,TextAnchor.MiddleLeft);
                Text(x+52,y+39,Races[14+i],14,RGB(HomeTints[i]),TextAnchor.MiddleLeft);
                buttons.Add((area,MenuAction.HabitatChoose,i));
            }
            int count=DragonHabitat.FamilySize(kind);
            float cardWidth=count==6?78:94;
            for(int j=0;j<count;j++)
            {
                int id=DragonHabitat.Member(kind,j);
                float u=left+j*(cardWidth+6),centre=u+cardWidth*.5f;
                var rect=new Rect(u,136,cardWidth,83);
                var other=Breed(id);
                bool hidden=!other.found && (id==10 || id==27);
                if (id==resident) Frame(u-2,134,cardWidth+4,87,tone);
                Frame(u,136,cardWidth,83,rect.Contains(overlay.Pointer)?RGB(0x395777):other.found?RGB(0x244861):RGB(0x0f2638));
                if (!hidden) DragonPortrait(centre-16,141,id,1);
                else Text(centre,156,"?",19,Gold);
                if (other.roost.y>0) overlay.Rectangle(new Rect(u+cardWidth-22,140,17,17),icons[(int)Block.Roost-1],Color.white);
                Text(centre,184,hidden?"Mystère":Races[id],Races[id].Length>11?11:13,Cream);
                Text(centre,203,other.found?other.roost.y>0?"Au nid":"Sans nid":"À trouver",12,other.found?Mint:Soft);
                buttons.Add((rect,MenuAction.Resident,id));
            }
            string title=proposed?"Aperçu du nid libre":!d.found?"Prépare ce nid":!report.nest?"Sans nid":
                !report.space?"Dégage 2 blocs au-dessus du nid":!d.Hatched?"Œuf en incubation":
                happy?"Heureux   •   "+HomeDances[(int)kind]:"Habitat à compléter";
            Text(left,247,title,18,happy?tone:Gold,TextAnchor.MiddleLeft);
            string coords=report.nest?"Nid   •   X "+nest.x+"   Y "+nest.y+"   Z "+nest.z:
                "Clic droit sur un nid vide pour essayer son emplacement.";
            Text(left,274,coords,14,Soft,TextAnchor.MiddleLeft);
            for(int n=0;n<4;n++)
            {
                int need=DragonHabitat.Target(kind,n),amount=Min(need,report.Value(n));
                bool met=amount==need;
                float y=294+n*36;
                Frame(left,y,498,32,RGB(n==3?0x343448:0x0e2438));
                Box(left,y,4,32,met?Mint:RGB(0x455b70));
                if (met) Star(left+19,y+16,5,Mint);
                Text(left+32,y+16,(n==3?"Bonus   •   ":"")+DragonHabitat.Label(kind,n),15,met?Cream:Soft,TextAnchor.MiddleLeft);
                Text(r-12,y+16,amount+" / "+need,15,met?Mint:Gold,TextAnchor.MiddleRight);
            }
            string advice=kind==HavenType.Spire?"Piliers à flanc libre juste sous le sol, ou nid à 72 m ou plus.":
                kind==HavenType.Glacier?"Toit sur 5 cases du carré 3 × 3, dont le centre.":
                kind==HavenType.Temple?"Colonnes dès la hauteur du nid, en ardoise, pavés ou briques.":
                kind==HavenType.Lagoon?"Eau ou corail découvert au niveau du nid ou juste dessous.":
                "Carré de 7 × 7 autour du nid, du sol à 4 blocs au-dessus.";
            Text(left,455,advice,13,Soft,TextAnchor.MiddleLeft);
            string info=proposed?"Installe ton dragon depuis le refuge pour activer ce nid.":
                unlocked?"Choisis un avantage pour ce dragon.":
                d.homeGift>0?"Avantage en pause. Termine le nid pour le réactiver.":
                "Complète les 4 lignes et attends l’éclosion pour choisir.";
            Text(left,488,info,15,unlocked?Mint:Cream,TextAnchor.MiddleLeft);
            for(int k=0;k<3;k++)
            {
                var box=new Rect(left+(k==0?0:k==1?111:295),505,k==0?104:k==1?177:203,42);
                bool on=d.homeGift==k;
                bool enabled=!proposed && d.Hatched && (k==0 || unlocked);
                CraftButton(box,k==0?"Aucun":k==1?"Recharge -1 s":"Complicité +2",MenuAction.HabitatGift,enabled,on);
                if (enabled) buttons[buttons.Count-1]=(box,MenuAction.HabitatGift,k);
                if (on && !enabled) Box(box.x,box.yMax-3,box.width,3,Gold);
            }
            Text(left,570,"Pouvoir rechargé plus vite ou complicité accrue dans le carnet.",13,Soft,TextAnchor.MiddleLeft);
            bool grounded=!player.State.riding && !player.State.balloon;
            bool view=!proposed && CanObserve(resident);
            CraftButton(new Rect(x,602,237,42),grounded?"Voir le plan [O]":"Descends de selle",MenuAction.HabitatPlan,grounded,true);
            CraftButton(new Rect(left,602,237,42),proposed?"Retour au refuge":"Observer [Espace]",
                proposed?MenuAction.HabitatBack:MenuAction.HabitatLook,proposed || view);
            Text(left+252,623,proposed?"Choisis « Installer ici ».":view?"Flèches pour changer de vue.":"Dragon au nid à moins de 35 m.",14,Soft,TextAnchor.MiddleLeft);
        }
    }
}
