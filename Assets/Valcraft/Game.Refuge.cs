using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly (int a,int b)[] Parents={(0,1),(0,2),(0,3),(1,2),(1,3),(2,3)};
        sealed class Nestling
        {
            public Transform body,head,egg;
            public NestDisplay display;
            public float activity;
            public Transform[] wings=new Transform[2],tail=new Transform[5];
        }
        readonly Nestling[] residents=new Nestling[Dragon.Species];
        int resident;
        Vector3Int site;
        bool HasSite => site.y>0 && valley.Get(site)==Block.Roost;
        int Occupant(Vector3Int p)
        {
            if (p.y>0)
                for (int i=0;i<Dragon.Species;i++) if (Breed(i).roost==p) return i;
            return -1;
        }

        void ClearResident(int i)
        {
            var model=residents[i];
            if (model==null) return;
            foreach (var t in new[]{model.body,model.egg})
                if (t) { t.gameObject.SetActive(false); Destroy(t.gameObject); }
            ClearDisplay(model.display);
            residents[i]=null;
        }

        void ClearResidents()
        {
            for (int i=0;i<residents.Length;i++) ClearResident(i);
            System.Array.Clear(dwelling,0,dwelling.Length);
            site=Vector3Int.zero;
        }

        void ReleaseNest(Vector3Int p)
        {
            int id=Occupant(p);
            if (id<0) return;
            Breed(id).roost=Vector3Int.zero;
            ClearResident(id);
        }

        void AdvanceRefuge(float dt,bool poseOnly=false)
        {
            for (int i=0;i<Dragon.Species;i++)
            {
                var d=Breed(i);
                if (!d.found) continue;
                if (!poseOnly && d!=Drake)
                {
                    if (!d.Hatched)
                    {
                        d.age=Min(Dragon.HatchTime,d.age+dt);
                        if (d.Hatched) Notify("Un dragon "+Races[i]+" est né !   U pour le voir");
                    }
                    d.digestion=Max(0,d.digestion-dt);
                    d.recharge=Max(0,d.recharge-dt);
                    DragonBond.Advance(d,dt);
                }
                if (d.roost.y==0) continue;
                var home=(Vector3)d.roost+new Vector3(.5f,.42f,.5f);
                var model=residents[i] ??= new Nestling();
                bool here=!(Dragon.IsSeven(i) && SevenOut) && (home-player.Eyes).sqrMagnitude<55*55 &&
                    !(d==Drake && (player.State.riding || player.State.followDragon || watchTime>0) && d.Hatched);
                if (model.egg) model.egg.gameObject.SetActive(here && !d.Hatched);
                if (model.body) model.body.gameObject.SetActive(here && d.Hatched);
                if ((!here || !d.Hatched) && model.display!=null) model.display.root.gameObject.SetActive(false);
                if (!here) continue;
                float t=wingTime*.16f+i*2.4f;
                if (!d.Hatched)
                {
                    if (!model.egg)
                    {
                        model.egg=Part(transform,"Œuf de "+Races[i],home);
                        for (int k=0;k<6;k++)
                        {
                            float w=k<2?.53f+k*.16f:.72f-(k-2)*.13f;
                            Cube(model.egg,i==10?Spectrum[k]:Scales[i,k==2?3:k<2?1:0],0,k*.15f,0,w,.16f,w);
                        }
                    }
                    model.egg.position=home;
                    model.egg.rotation=Quaternion.Euler(0,0,Sin(t*4)*4);
                    continue;
                }
                if (!model.body)
                {
                    if (i>=Dragon.FirstRescue) BuildFlyer(i,model);
                    else BuildDragon(i,out model.body,out model.head,model.wings,model.tail);
                }
                float size=.3f+.105f*d.meals;
                bool watching=mode==ScreenMode.HabitatVisit && resident==i;
                bool lunar=DragonHabitat.Favorite(i)==HavenType.Moon && Night && InspectHome(i,d.roost).Ready(HavenType.Moon);
                model.activity=MoveTowards(model.activity,Night && !lunar && !watching?0:1,dt*.65f);
                float drift=model.activity*(.68f+.64f*Sin(t*.42f));
                var offset=new Vector3(Cos(t*.55f)*drift,0,Sin(t*.55f)*drift);
                var perch=home+Vector3.up*(size*.7f);
                var goal=perch+offset+Vector3.up*drift*(.63f+.14f*Sin(t*2));
                var probe=goal-Vector3.up*(size*.65f);
                probe.y=Max(probe.y,d.roost.y+1.01f);
                if (player.Blocked(probe)) goal=perch;
                if ((model.body.position-perch).sqrMagnitude<5)
                    goal=Vector3.Lerp(model.body.position,goal,1-Exp(-dt*5));
                model.body.localScale=Vector3.one*size;
                model.body.SetPositionAndRotation(goal,Quaternion.Euler(0,180+Sin(t*.55f)*48,0));
                model.head.localRotation=Quaternion.Euler(Night?26:Sin(t*2)*6,Sin(t)*14,0);
                float flap=Night ? 7 : Sin(t*6)*27;
                for (int j=0;j<2;j++) model.wings[j].localRotation=Quaternion.Euler(0,0,j==0?-flap:flap);
                for (int j=0;j<5;j++) model.tail[j].localRotation=Quaternion.Euler(3,Sin(t*2-j*.55f)*10,0);
                AnimateHome(i,model,t,(home-player.Eyes).sqrMagnitude);
            }
        }

        void OpenRefuge()
        {
            site=!player.State.riding && targeting && valley.Get(hit)==Block.Roost ? hit : Vector3Int.zero;
            resident=Occupant(site);
            if (resident<0) resident=player.State.breed;
            mode=ScreenMode.Refuge;
            focusBox.SetActive(false);
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            SaveNow();
        }

        void RefugeInput()
        {
            if (Input.GetKeyDown(KeyCode.U) || Input.GetKeyDown(KeyCode.Escape)) { Play(); return; }
            if (Input.GetKeyDown(KeyCode.K)) { OpenKingdom(); return; }
            if (Input.GetKeyDown(KeyCode.J)) { OpenDragonBook(); return; }
            if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }

        void Ribbon()
        {
            if (!HasSite || RefuseTownEdit(site)) return;
            valley.Set(site,Block.Roost,(valley.Style(site)+1)%4);
            terrain.Refresh(site);
            dirty=true;
            SaveNow();
        }

        void Install()
        {
            var d=Breed(resident);
            if (!d.found || !HasSite || Occupant(site)>=0) return;
            ClearResident(resident);
            d.roost=site;
            if (d==Drake) { player.State.followDragon=false; RestDragon(); }
            dirty=true;
            AdvanceRefuge(0);
            Play();
            var home=InspectHome(resident,d.roost);
            Notify(home.Ready(DragonHabitat.Favorite(resident)) && d.Hatched ?
                Races[resident]+" adore son habitat !   •   U puis Habitats" :
                Races[resident]+" a rejoint son nid !   •   U puis Habitats");
            SaveNow();
        }

        bool Nearby(Dragon d) => d.Adult && d.roost.y>0 && ((Vector3)d.roost-site).sqrMagnitude<=16*16;
        string Missing()
        {
            if (resident<4 || Breed(resident).found) return null;
            if (resident==Dragon.Chapard) return "Aide Chapard à Noirecime.";
            if (resident>=Dragon.FirstRescue) return "Guide le petit jusqu’à son refuge.";
            if (resident>=14 && (resident<21 || resident==27)) return "Trouve cet œuf dans le ciel.";
            if (resident==11 || resident==12) return "Pars sur la route des sources [Tab].";
            if (!HasSite) return "Fais un clic droit sur un nid vide.";
            if (Occupant(site)>=0) return "Choisis un nid vide pour le nouvel œuf.";
            if (resident>=21 && resident<=26)
            {
                var pair=SkyQuest.Cross(resident);
                if (!Nearby(Breed(pair.a)) || !Nearby(Breed(pair.b))) return "Les deux parents adultes doivent nicher à 16 m maximum.";
            }
            else if (resident==13)
            {
                if (Trail.Total<3) return "Réunis les trois reliques des sanctuaires.";
                if (!Nearby(Breed(11)) || !Nearby(Breed(12))) return "Les deux parents adultes doivent nicher à 16 m maximum.";
            }
            else if (resident==10)
            {
                int trained=0;
                for (int i=4;i<10;i++) if (Nearby(Breed(i)) && Breed(i).Trained) trained++;
                if (trained<2) return "Deux hybrides champions doivent nicher à 16 blocs ou moins.";
                if (!player.Workshop.Available(Block.Diamond)) return "Il manque un diamant des profondeurs.";
            }
            else
            {
                var pair=Parents[resident-4];
                if (!Nearby(Breed(pair.a)) || !Nearby(Breed(pair.b)))
                    return "Installe les deux parents adultes à 16 blocs ou moins de ce nid.";
            }
            return null;
        }

        void Adopt()
        {
            var d=Breed(resident);
            if (d.found || resident<4 || resident>=Dragon.FirstRescue || Missing()!=null) return;
            if (resident==10 && !player.Workshop.TakeForPlacement(Block.Diamond)) return;
            player.CheckSelection();
            d.found=true;
            Install();
            Notify("Œuf de "+Races[resident]+" • Éclosion dans 20 secondes !");
        }
    }
}
