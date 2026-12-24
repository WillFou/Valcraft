using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly string[] TemperamentNames={"Câlin","Joueur","Curieux","Courageux"};
        static readonly string[] TemperamentHints={"Adore les caresses", "Adore jouer avec toi", "Adore jouer et explorer", "Adore utiliser son pouvoir"};
        static readonly string[] BondTitles={"Première rencontre","Amis","Compagnons","Inséparables"};
        static readonly string[] BondAccessories={"Sans accessoire","Foulard rouge","Médaillon étoilé","Couronne d’or"};
        readonly Transform[] bondModels=new Transform[4];
        float bondGestureTime;
        BondAction bondGesture;

        void BuildBondAccessories()
        {
            // Fixed colors: accessories are cosmetics, not another breed or inventory item.
            var scarf=bondModels[1]=Part(wyrm,"Foulard de l’amitié",new Vector3(0,.27f,.61f));
            Cube(scarf,0xd53545,0,0,0,.76f,.19f,.6f);
            Cube(scarf,0xff8a66,0,.045f,.32f,.78f,.07f,.05f);
            Cube(scarf,0xd53545,.37f,-.21f,-.12f,.16f,.48f,.12f);
            Cube(scarf,0xffb177,.37f,-.45f,-.12f,.16f,.09f,.12f);
            var medal=bondModels[2]=Part(wyrm,"Médaillon étoilé",new Vector3(0,.21f,.9f));
            Cube(medal,0x26366c,0,.03f,-.26f,.71f,.14f,.54f);
            Cube(medal,0xffbd3d,0,-.17f,.035f,.25f,.27f,.12f);
            Cube(medal,0xffe6a3,0,-.17f,.102f,.06f,.19f,.035f,true);
            Cube(medal,0xffe6a3,0,-.17f,.102f,.17f,.06f,.035f,true);
            var crown=bondModels[3]=Part(skull,"Couronne d’or",new Vector3(0,.48f,.09f));
            Cube(crown,0xefb53e,0,0,0,.82f,.12f,.64f);
            for (int i=-1;i<=1;i++)
                Cube(crown,0xffd66b,i*.27f,.12f,.25f,.15f,i==0?.29f:.19f,.13f);
            Cube(crown,0x60e6cf,0,.12f,.332f,.115f,.115f,.05f,true);
            bondGestureTime=0;
            SyncBondAccessories();
        }

        void SyncBondAccessories()
        {
            for (int i=1;i<bondModels.Length;i++)
            {
                if (!bondModels[i]) continue;
                bool show=Drake.bondAccessory==i && DragonBond.Unlocked(Drake,i);
                if (bondModels[i].gameObject.activeSelf!=show) bondModels[i].gameObject.SetActive(show);
            }
        }

        void OpenDragonBond()
        {
            if (!Drake.Hatched) return;
            mode=ScreenMode.DragonBond;
            editingName=false;
            focusBox.SetActive(false);
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            SaveNow();
        }

        void DragonBondInput()
        {
            if (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Escape)) { OpenDragonBook(); return; }
            if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }

        Block BondTreat()
        {
            var favorite=DragonBond.Favorite(player.State.breed);
            return player.Workshop.Available(favorite)?favorite:NextTreat();
        }

        bool PerformBondAction(BondAction action)
        {
            var food=action==BondAction.Treat?BondTreat():Block.Air;
            if (!DragonBond.CanInteract(Drake,action,player.State.riding,food)) return false;
            if (action==BondAction.Treat && !player.Workshop.TakeForPlacement(food)) return false;
            // The same preconditions were checked above, on Unity's main thread.
            int before=Drake.bond, level=DragonBond.Level(before);
            if (!DragonBond.Interact(Drake,player.State.breed,action,false,food)) return false;
            DragonHabitat.Bond(Drake,CurrentGift());
            if (action==BondAction.Treat) player.CheckSelection();
            RecallDragon();
            bondGesture=action;
            bondGestureTime=3.2f;
            PoseDragon();
            dirty=true;
            SaveNow();
            Play();
            string reaction=action==BondAction.Pet?"se blottit contre toi":action==BondAction.Play?"bat des ailes de joie":
                food==DragonBond.Favorite(player.State.breed)?"adore sa friandise préférée":"savoure sa friandise";
            Notify(DragonBond.Level(Drake.bond)>level?"Nouvel accessoire débloqué !   J • Complicité":
                PetName+" "+reaction+(Drake.bond>before?"   •   +"+(Drake.bond-before):""));
            return true;
        }

        void CycleBondAccessory()
        {
            int next=(Drake.bondAccessory+1)%(DragonBond.Level(Drake.bond)+1);
            if (!DragonBond.Equip(Drake,next)) return;
            SyncBondAccessories();
            dirty=true;
            SaveNow();
        }

        void DrawDragonBond()
        {
            Frame(mid-363,105,726,527,Ink);
            Frame(mid-359,109,718,519,RGB(0x152d41));
            Star(mid-315,148,8,Gold);
            Text(mid-289,148,"COMPLICITÉ",28,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid+180,129,143,39),"Carnet [J]",MenuAction.DragonBondBack);
            Box(mid-323,181,646,2,RGB(0x37536b));
            DragonPortrait(mid-321,198);
            float x=mid-112;
            int breed=player.State.breed, temperament=(int)DragonBond.Temperament(breed), level=DragonBond.Level(Drake.bond);
            void Line(float y,string s,int size,Color color) => Text(x,y,s,size,color,TextAnchor.MiddleLeft);
            Line(213,PetName+"  •  "+TemperamentNames[temperament],23,Gold);
            Line(245,TemperamentHints[temperament],16,Cream);
            Line(273,"Aliment préféré : "+Names[(int)DragonBond.Favorite(breed)],16,Mint);
            Line(302,BondTitles[level]+"  •  "+Drake.bond+" / 100",18,Gold);
            Frame(x,319,420,12,Ink);
            Box(x,319,420*Drake.bond/100f,12,Mint);
            Line(353,Drake.bondActions+(Drake.bondActions>1?" interactions":" interaction")+"   •   "+FloorToInt(Drake.bondMeters)+" m en vol",15,Soft);
            Line(377,Drake.bondPowers+" pouvoirs utilisés",15,Soft);
            string hint=player.State.riding?"Descends de selle pour jouer avec ton dragon.":Drake.bondCooldown>0?
                "Prochaine interaction dans "+CeilToInt(Drake.bondCooldown)+" s de jeu.":"Les soins sont facultatifs : ton dragon ne perd jamais de complicité.";
            Text(mid,410,hint,15,Cream);
            bool ready=DragonBond.CanInteract(Drake,BondAction.Pet,player.State.riding,Block.Air);
            var food=BondTreat();
            CraftButton(new Rect(mid-321,431,203,44),"Caresser",MenuAction.DragonPet,ready);
            CraftButton(new Rect(mid-101,431,203,44),"Jouer",MenuAction.DragonPlay,ready);
            CraftButton(new Rect(mid+119,431,203,44),!Drake.Adult?"Friandise (adulte)":food==Block.Air?"Friandise (sac vide)":"Offrir : "+Names[(int)food],MenuAction.DragonTreat,
                DragonBond.CanInteract(Drake,BondAction.Treat,player.State.riding,food));
            Text(mid,491,"ACCESSOIRES   •   Foulard 20  /  Médaillon 50  /  Couronne 80",15,Gold);
            CraftButton(new Rect(mid-321,513,350,43),BondAccessories[Drake.bondAccessory]+"   •   Changer",MenuAction.DragonAccessory,level>0);
            CraftButton(new Rect(mid+40,513,282,43),"Crête   •   "+CrestName[Drake.crest],MenuAction.Plumage,Drake.Hatched);
            Text(mid,575,player.State.breed>=11?"POUVOIR   •   NIVEAU "+(level+1)+" / 4":"PETITS DÉFIS",14,Gold);
            Text(mid-217,600,$"Soins   {Min(5,Drake.bondActions)}/5",16,Drake.bondActions>=5?Mint:Soft);
            Text(mid,600,$"Vol   {Min(500,FloorToInt(Drake.bondMeters))}/500 m",16,Drake.bondMeters>=500?Mint:Soft);
            Text(mid+217,600,$"Pouvoirs   {Min(3,Drake.bondPowers)}/3",16,Drake.bondPowers>=3?Mint:Soft);
        }
    }
}
