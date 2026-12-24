using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly string[] ExpeditionNames={"Tour des voyageurs","Temple des dunes","Forge oubliée",
            "Crypte du givre","Portail des lucioles","Épave des aurores"};
        static readonly string[] ExpeditionSeals={"Sceau du voyageur","Sceau solaire","Sceau de braise",
            "Sceau de givre","Sceau astral","Sceau des marées"};
        static readonly string[] ExpeditionClues={"Une vieille tour au-delà de la vallée, vers l’est.",
            "Des pierres dorées entre les dunes.","Des briques et des braises sur les flancs du volcan.",
            "Une salle bleue, cachée parmi les neiges.","Un portail de mousse et de lumière dans la forêt.",
            "Un mât brisé sur une île tropicale."};
        ExpeditionSite[] Expeditions => player.State.expeditions ?? System.Array.Empty<ExpeditionSite>();
        int Seals
        {
            get { int count=0; foreach (var site in Expeditions) if (site.collected) count++; return count; }
        }
        ScreenMode expeditionReturn;

        void DiscoverExpeditions()
        {
            foreach (var site in Expeditions)
                if (site.Discover(player.State.feet))
                {
                    dirty=true;
                    Notify("Découverte : "+ExpeditionNames[site.kind]+" !   [L]");
                }
        }

        void ClaimExpedition(Chest chest)
        {
            foreach (var site in Expeditions)
                if (site.Claim(chest))
                {
                    dirty=true;
                    Notify(ExpeditionSeals[site.kind]+" obtenu !   "+Seals+" / "+Expeditions.Length);
                    break;
                }
        }

        void OpenExpeditions()
        {
            expeditionReturn=mode==ScreenMode.Map?ScreenMode.Map:ScreenMode.Playing;
            mode=ScreenMode.Expeditions;
            focusBox.SetActive(false);
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            SaveNow();
        }

        void CloseExpeditions()
        {
            if (expeditionReturn==ScreenMode.Map) OpenMap();
            else Play();
        }

        void ExpeditionsInput()
        {
            if (Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.Escape)) { CloseExpeditions(); return; }
            if (MapPressed) { OpenMap(); return; }
            if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }

        void GuideExpedition(int index)
        {
            if ((uint)index>=Expeditions.Length) return;
            var site=Expeditions[index];
            var s=player.State;
            // Before discovery the clue points to the surroundings, not directly to the chest.
            s.markerX=site.chest.x;
            s.markerZ=site.discovered?site.chest.z:Clamp(site.chest.z-16,Valley.MinCoord,Valley.Limit-1);
            s.marked=dirty=true;
            Play();
            Notify(site.discovered?"Repère vers "+ExpeditionNames[site.kind]:"Repère approximatif : cherche les ruines !");
        }

        void DrawExpeditions()
        {
            var sites=Expeditions;
            Frame(mid-408,56,816,609,Ink);
            Frame(mid-404,60,808,601,RGB(0x152d41));
            Star(mid-366,97,8,Gold);
            Text(mid-342,96,"CARNET DES EXPÉDITIONS",24,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid+242,77,136,39),"Retour [L]",MenuAction.ExpeditionBack);
            if (sites.Length==0)
            {
                Text(mid,275,"Les nouvelles expéditions t’attendent !",22,Gold);
                Text(mid,325,"Crée un nouveau monde pour découvrir les ruines.",18,Cream);
                Text(mid,357,"Ton monde actuel et ses trésors restent intacts.",16,Soft);
                return;
            }
            int count=Seals;
            Text(mid,139,$"{count} / {sites.Length} sceaux   •   Chaque coffre offre un sceau unique",18,Mint);
            for (int i=0;i<sites.Length;i++)
            {
                var site=sites[i];
                float x=mid-376,y=170+i*70;
                Frame(x,y,752,63,RGB(0x0e2234));
                Star(x+23,y+30,site.collected?8:5,site.collected?Gold:site.discovered?Mint:Soft);
                Text(x+48,y+19,ExpeditionNames[site.kind],19,site.collected?Gold:Cream,TextAnchor.MiddleLeft);
                Text(x+48,y+44,site.collected?ExpeditionSeals[site.kind]:ExpeditionClues[site.kind],15,Soft,TextAnchor.MiddleLeft);
                Text(x+540,y+19,site.collected?"Sceau obtenu":site.discovered?"Découvert":"À chercher",15,site.collected?Gold:Mint);
                CraftButton(new Rect(x+616,y+12,120,38),site.discovered?"Repère":"Indice",MenuAction.ExpeditionGuide,true,!site.collected);
                // CraftButton defaults index to zero; assign the selected card without adding overlapping hitboxes.
                var button=buttons[buttons.Count-1];
                buttons[buttons.Count-1]=(button.bounds,button.action,i);
            }
            Text(mid,625,count==sites.Length?"Bravo ! Ton carnet est complet !":"Les lieux découverts apparaissent sur la carte [M].",17,count==sites.Length?Gold:Soft);
        }
    }
}
