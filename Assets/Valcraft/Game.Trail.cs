using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly string[] Villages={"Boisclair","Rochebrune","Clairval"};
        static readonly string[] Locals={"Lina","Milo","Basile","Nina","Tess","Élio"};
        static readonly string[] Relics={"Feuille d’or","Perle de lune","Soleil de verre"};
        static readonly string[] Glyphs={"Rubis","Saphir","Améthyste"};
        static readonly int[] GlyphColors={0xfe5866,0x55bbff,0xda8bff};
        static readonly string[] Requests={"Je répare les toits. Apporte-moi du bois de cèdre.",
            "Le vieux pont a besoin de pierre. Peux-tu m’aider ?",
            "On construit des nids. Il nous faut des planches."};
        int marketTown,marketRole;
        SourceTrail Trail => player.State.route;
        static Vector3 StandAt(Vector3Int p) => (Vector3)p+new Vector3(.5f,.01f,.5f);

        bool AtTrail(Vector3Int p,float radius)
        {
            Vector3 delta=player.State.feet-StandAt(p);
            return Abs(delta.y)<1.45f && delta.x*delta.x+delta.z*delta.z<=radius*radius;
        }
        // 0..5 inhabitants, 6..14 pedestals, 15..16 guardians, 17..19 entrances.
        int TrailTarget()
        {
            for (int i=0;i<3;i++)
            {
                var place=valley.Havens[i];
                for (int r=0;r<2;r++) if (AtTrail(place.Person(r),2.8f)) return i*2+r;
                for (int r=0;r<3;r++) if (AtTrail(place.Stone(r),1.85f)) return 6+i*3+r;
                if (AtTrail(place.Door,2.1f)) return 17+i;
            }
            for (int i=0;i<2;i++) if (AtTrail(valley.Aeries[i],3.2f)) return 15+i;
            return -1;
        }
        string CodeFor(int id,bool deciphered)
        {
            var order=valley.Havens[id].maze.Order;
            if (deciphered || id==0) return Glyphs[order[0]]+"  •  "+Glyphs[order[1]]+"  •  "+Glyphs[order[2]];
            if (id==1) return Glyphs[order[2]]+"  •  "+Glyphs[order[1]]+"  •  "+Glyphs[order[0]];
            return Glyphs[order[2]]+"  •  "+Glyphs[order[0]]+"  •  "+Glyphs[order[1]];
        }
        static string Cipher(int id) => id==0?"Lis de gauche à droite":id==1?"Lis de droite à gauche":"Lis 2, puis 3, puis 1";

        void ActHere()
        {
            if (player.State.riding) { Notify("Appuie sur H pour descendre"); return; }
            int target=TrailTarget();
            if (target<0) { Notify("Approche-toi d’un habitant, d’une rune ou d’un nid sauvage"); return; }
            if (target<6)
            {
                marketTown=target/2;
                marketRole=target%2;
                Trail.visited|=1<<marketTown;
                dirty=true;
                ShowTrailScreen(ScreenMode.Bazaar);
                return;
            }
            if (target<15)
            {
                int id=(target-6)/3,rune=(target-6)%3;
                if (!Trail.Helped(id)) { Notify("Aide "+Locals[id*2]+" à "+Villages[id]); return; }
                if (Trail.Solved(id)) { Notify("Les passages nord et est sont ouverts"); return; }
                bool right=Trail.Press(valley,id,rune);
                if (Trail.Solved(id))
                {
                    var p=valley.Havens[id].temple;
                    terrain.Refresh(p+new Vector3Int(-1,1,-1),p+new Vector3Int(11,3,11));
                    Notify("Bravo ! La grille s’ouvre. Un autre mur a bougé…");
                }
                else Notify(right?Glyphs[rune]+"   •   "+Trail.steps[id]+" / 3":"Essaie encore • on reprend à la première rune");
                speaker.PlayOneShot(right?tap:chip);
            }
            else if (target<17)
            {
                int i=target-15;
                if (Breed(11+i).found) { Notify("Ton dragon t’attend au refuge [U]"); return; }
                if (Trail.Total<=i) { Notify("Rapporte "+(i+1)+" relique(s) des sanctuaires"); return; }
                if (!Trail.ReceiveEgg(player,i)) { Notify("Il te faut 2 pommes • marché de Boisclair"); return; }
                Notify("Œuf de "+Races[i+11]+" ! Éclosion dans 20 secondes [U]");
                speaker.PlayOneShot(tap);
            }
            else
            {
                int id=target-17;
                Notify(Trail.Helped(id)?Cipher(id)+"   •   "+CodeFor(id,false):"Parle à "+Locals[id*2]+" au village de "+Villages[id]);
                return;
            }
            dirty=true;
            SaveNow();
        }

        bool CheckVault(Chest chest)
        {
            for (int i=0;i<3;i++)
            {
                var v=valley.Havens[i];
                if (chest.position!=v.Vault && chest.position!=v.Stash) continue;
                if (Trail.Solved(i)) return true;
                Notify("Le sanctuaire est scellé • active les trois runes");
                return false;
            }
            return true;
        }

        void DiscoverRelic(Chest chest)
        {
            for (int i=0;i<3;i++)
            {
                if (!Trail.Solved(i)) continue;
                var v=valley.Havens[i];
                if (chest.position==v.Vault && !Trail.Claimed(i))
                {
                    Trail.relics|=1<<i;
                    dirty=true;
                    Notify(Relics[i]+"   •   "+Trail.Total+" / 3   •   Consulte la route [Tab]");
                }
                if (chest.position==v.Stash && (Trail.secrets & (1<<i))==0)
                {
                    Trail.secrets|=1<<i;
                    dirty=true;
                    Notify("Cache secrète découverte !");
                }
            }
        }

        void MakeDeal(int slot)
        {
            if (mode!=ScreenMode.Bazaar || !AtTrail(valley.Havens[marketTown].Person(marketRole),2.8f) ||
                (slot==0)!=(marketRole==0)) return;
            if (!Trail.Trade(player,marketTown,slot)) { Notify("Vérifie tes ressources et la place dans ton sac"); return; }
            dirty=true;
            speaker.PlayOneShot(tap);
            SaveNow();
            Notify(slot==0?"Merci ! Je t’ai copié le message des pierres.":"Échange terminé !");
        }

        void ShowTrailScreen(ScreenMode page)
        {
            focusBox.SetActive(false);
            mode=page;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            toastUntil=0;
            SaveNow();
        }
        void OpenAtlas() => ShowTrailScreen(ScreenMode.Atlas);
        void RouteInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.F2))
            { Play(); return; }
            if (MapPressed) { OpenMap(); return; }
            if (Input.GetKeyDown(KeyCode.U)) { OpenRefuge(); return; }
            if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }
        Vector3Int Waypoint(int id)
        {
            if (id<3) return valley.Havens[id].square+new Vector3Int(0,1,-3);
            if (id<6) return valley.Havens[id-3].Door;
            if (id<8) return valley.Aeries[id-6];
            return valley.Vistas[1]+Vector3Int.up;
        }

        void GuideTrail(int id)
        {
            var point=Waypoint(id);
            var s=player.State;
            s.marked=true;
            s.markerX=point.x; s.markerZ=point.z;
            s.yaw=Atan2(point.x+.5f-s.feet.x,point.z+.5f-s.feet.z)*Rad2Deg;
            s.pitch=5;
            guiding=false;
            skyDestination=0;
            Play();
            dirty=true;
            Notify("Suis le repère doré   •   altitude "+point.y);
        }
        bool CanTravelTrail(int id) => id<3?(Trail.visited & (1<<id))!=0:
            id<6?Trail.Helped(id-3):id<8?Trail.Total>=id-5:Trail.Total>=1;
        void TravelTrail(int id)
        {
            if (!CanTravelTrail(id)) return;
            var point=Waypoint(id);
            if (id==6 || id==7) point+=Vector3Int.right*2;
            var landing=StandAt(point);
            if (player.Blocked(landing) || !player.Blocked(landing-Vector3.up*.03f) || valley.WaterAt(landing))
            { Notify("Arrivée occupée • utilise le repère"); return; }
            player.Home();
            var s=player.State;
            s.feet=landing;
            s.marked=false;
            s.yaw=id==6 || id==7?-90:id==8?90:0;
            s.pitch=12;
            guiding=false;
            skyDestination=0;
            watchTime=0;
            Play();
            dirty=true;
            SaveNow();
            Notify(id<3?"Habitant à gauche • marchand à droite [F2]":id<6?"Entre et cherche les trois runes":"Regarde autour de toi !");
        }
    }
}
