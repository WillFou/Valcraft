using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    [System.Serializable]
    public sealed class Dragon
    {
        public const float HatchTime=20, Goal=250;
        public const int FirstRescue=28, Chapard=FirstRescue+7, Species=Chapard+1;
        public static bool IsSeven(int breed)=>breed>=FirstRescue && breed<Chapard;
        public int crest;
        public int homeGift; // 0 none, 1 breath, 2 friendship
        public Vector3Int roost;
        public float flight;
        public bool Trained => Adult && flight>=Goal;
        public bool found;
        public float age, digestion, recharge;
        public int meals;
        public string name;
        // Added in 0.14; missing fields in old JSON intentionally start at zero.
        public int bond, bondActions, bondPowers, bondAccessory;
        public float bondCooldown, bondMeters;
        public bool Hatched => found && age>=HatchTime;
        public bool Adult => Hatched && meals>=3;
    }

    public sealed partial class Game
    {
        Dragon Drake => player.State.Active;
        string PetName => string.IsNullOrWhiteSpace(Drake.name) ? DefaultNames[player.State.breed] : Drake.name;
        Transform nest, shell, wyrm, skull, rider;
        readonly Transform[] wings=new Transform[2], tail=new Transform[5], sparks=new Transform[8];
        bool aimedDragon, guiding;
        float wingTime;
        static readonly Block[] Treats={Block.Apple,Block.Carrot,Block.Tomato,Block.Wheat};
        const int Jade=0x16b9ac, Deep=0x175576, LightJade=0x56f1ce, Butter=0xffdb82, Amber=0xff9941;

        void ResetDragon()
        {
            if (!nest) BuildNest();
            if (wyrm) { wyrm.gameObject.SetActive(false); Destroy(wyrm.gameObject); }
            BuildDragon(player.State.breed,out wyrm,out skull,wings,tail);
            BuildRider();
            BuildBondAccessories();
            RefreshInsignia();
            RefreshGuardTrim();
            aimedDragon=guiding=false;
            PlaceNest();
            nest.gameObject.SetActive(!Drake.found);
            wyrm.gameObject.SetActive(Drake.Hatched && (player.State.riding || player.State.followDragon));
            if (Drake.Hatched && !player.State.riding)
            {
                wyrm.position=CompanionSpot(false);
                wyrm.rotation=Quaternion.Euler(0,player.State.yaw+126,0);
            }
            watchTime=0;
            PoseDragon();
        }

        // Look for a free ledge above existing edits. No new terrain or chest is required.
        void PlaceNest()
        {
            var site=valley.NestSite;
            for (int r=0;r<=5;r++)
            for (int x=-r;x<=r;x++)
            for (int z=-r;z<=r;z++)
            {
                if (Max(Abs(x),Abs(z))!=r) continue;
                int a=site.x+x,b=site.z+z,y=valley.GroundTop(a,b)+1;
                if (y<site.y || y>=Valley.Height-2) continue;
                var ground=valley.Get(a,y-1,b);
                if (ground==Block.Chest || Valley.Furnishing(ground)) continue;
                nest.position=new Vector3(a+.5f,y,b+.5f);
                return;
            }
            nest.position=(Vector3)site+new Vector3(.5f,0,.5f);
        }

        void BuildNest()
        {
            nest=Part(transform,"Nid des aurores",Vector3.zero);
            shell=Part(nest,"Œuf d’azur",Vector3.zero);
            for (int i=0;i<8;i++)
            {
                var rim=Part(nest,"Brindilles",Vector3.zero);
                rim.localRotation=Quaternion.Euler(0,45*i,0);
                Cube(rim,0x85402f,0,.14f,.72f,.68f,.27f,.21f);
                Cube(rim,0xffbb4a,0,.29f,.68f,.61f,.09f,.17f);
                sparks[i]=Part(nest,"Étincelle",Vector3.zero);
                Cube(sparks[i],Butter,0,0,0,.09f,.22f,.09f);
                Cube(sparks[i],0xfff7be,0,0,0,.18f,.08f,.1f,true);
            }
            for (int i=0;i<7;i++)
            {
                float w=new[]{.68f,.93f,1.04f,1f,.86f,.66f,.4f}[i];
                Cube(shell,i==3 ? Butter : i==6 ? LightJade : i<2 ? Deep : Jade,0,.31f+.19f*i,0,w,.195f,w);
            }
            for (int i=0;i<4;i++)
            {
                var face=Part(shell,"Écaille",Vector3.zero);
                face.localRotation=Quaternion.Euler(0,i*90,0);
                Cube(face,Deep,0,.89f,.51f,.35f,.34f,.06f);
                Cube(face,LightJade,0,.89f,.55f,.15f,.44f,.04f);
                Cube(face,0xfff2af,0,.89f,.57f,.32f,.11f,.04f);
            }
        }

        void BuildDragon(int breed,out Transform wyrm,out Transform skull,Transform[] wings,Transform[] tail,bool wild=false)
        {
            paintingBreed=breed;
            wyrm=Part(transform,Races[breed],Vector3.zero);
            Cube(wyrm,Jade,0,0,0,.88f,.76f,1.44f);
            Cube(wyrm,Butter,0,-.27f,.08f,.7f,.35f,1.36f);
            Cube(wyrm,Deep,0,.34f,-.15f,.94f,.18f,.7f);
            Cube(wyrm,0xc35337,0,.45f,-.15f,.71f,.12f,.62f);
            Cube(wyrm,Jade,0,.26f,.64f,.65f,.73f,.56f);
            Cube(wyrm,Butter,0,.19f,.89f,.51f,.73f,.12f);
            skull=Part(wyrm,"Tête",new Vector3(0,.63f,.91f));
            Cube(skull,Jade,0,.06f,.1f,1.06f,.78f,.87f);
            Cube(skull,LightJade,0,-.11f,.64f,.74f,.35f,.45f);
            Cube(skull,Deep,0,-.29f,.63f,.68f,.055f,.44f);
            Cube(skull,Butter,0,-.37f,.55f,.73f,.13f,.54f);
            for (int i=0;i<2;i++)
            {
                int s=i*2-1;
                Cube(skull,Deep,s*.34f,.15f,.538f,.29f,.37f,.08f);
                Cube(skull,0xffbe37,s*.34f,.15f,.585f,.22f,.3f,.04f,true);
                Cube(skull,0x181e3b,s*.31f,.16f,.61f,.11f,.26f,.035f);
                Cube(skull,0xffffff,s*.29f,.25f,.636f,.08f,.08f,.025f);
                if (breed==1)
                    for (int k=0;k<3;k++) Cube(skull,k==2?Butter:Amber,s*(.42f+.08f*k),.57f+.14f*k,-.22f-.13f*k,.16f,.24f,.2f);
                if (breed==2)
                    for (int k=0;k<4;k++) Cube(skull,LightJade,s*(.5f+.09f*k),.18f+.13f*k,-.06f,.13f,.26f,.11f);
                if (breed==3)
                    for (int k=0;k<3;k++) Cube(skull,Butter,s*(.61f+.1f*k),.05f+.15f*k,-.26f,.13f,.17f,.26f);
                Cube(skull,Deep,s*.21f,-.025f,.866f,.1f,.075f,.025f);
                Cube(skull,Amber,s*.36f,.51f,-.085f,.2f,.25f,.22f);
                Cube(skull,Butter,s*.41f,.68f,-.2f,.14f,.22f,.18f);
                Cube(skull,0xfff2ce,s*.43f,.81f,-.31f,.087f,.13f,.16f);
                Cube(skull,Deep,s*.57f,.13f,-.18f,.22f,.32f,.34f);
                Cube(skull,LightJade,s*.69f,.22f,-.31f,.13f,.22f,.24f);
                for (int j=-1;j<=1;j+=2)
                {
                    Cube(wyrm,Deep,s*.36f,-.38f,j*.44f,.29f,.42f,.33f);
                    Cube(wyrm,Jade,s*.36f,-.58f,j*.44f+.08f,.32f,.17f,.43f);
                    Cube(wyrm,Butter,s*.36f,-.6f,j*.44f+.3f,.24f,.09f,.1f);
                }
                var wing=wings[i]=Part(wyrm,"Aile",new Vector3(s*.36f,.22f,.04f));
                for (int k=0;k<8;k++)
                {
                    float depth=1.35f-.12f*k-.18f*(k%3);
                    float y=k<4?k*.16f:.64f-(k-4)*.085f;
                    float z=.38f-k*.075f;
                    Cube(wing,Deep,s*(k+.5f)*.225f,y,z,.245f,.2f,.17f);
                    Cube(wing,breed==10 ? Spectrum[k] : k%3==0 ? Amber : Butter,s*(k+.5f)*.225f,y-.04f,z-depth/2,.235f,.17f,depth);
                }
            }
            if (breed==3)
            {
                Cube(skull,Butter,0,.32f,.54f,.11f,.27f,.05f);
                Cube(skull,Butter,0,.32f,.54f,.26f,.1f,.06f);
            }
            for (int j=0;j<tail.Length;j++)
            {
                var t=tail[j]=Part(j==0?wyrm:tail[j-1],"Queue",new Vector3(0,0,j==0?-.63f:-.31f));
                float w=.49f-.075f*j;
                Cube(t,j==4?Amber:Jade,0,0,-.15f,w,w,.37f);
                Cube(t,breed==10 ? Spectrum[j] : j==4?Butter:Deep,0,w*.5f,-.14f,.11f,.18f,.21f);
            }
            if (breed>=4)
                for (int k=0;k<5;k++)
                    Cube(skull,breed==10 ? Spectrum[k] : k%2==0?Amber:Butter,(k-2)*.155f,.48f+.1f*(k%2),.23f,.13f,.29f,.15f);
            WildDetails(breed,skull,wings,tail,wild);
            if (breed==Dragon.Chapard) ChapardDetails(wyrm,skull,wings,tail);
            else if (breed>=14) SkyDetails(breed,wyrm,skull,wings,tail);
            paintingBreed=-1;
        }

        void BuildRider()
        {
            rider=Part(wyrm,"Explorateur",new Vector3(0,.5f,-.15f));
            const int boots=0x38233a, blue=0x264278, coat=0x3877c6, scarf=0xef4438, hair=0x633326;
            Cube(rider,blue,0,.1f,0,.48f,.21f,.31f);
            Cube(rider,coat,0,.34f,0,.53f,.45f,.34f);
            Cube(rider,0xd78b43,0,.31f,-.22f,.39f,.39f,.18f);
            Cube(rider,0x854936,0,.35f,-.32f,.4f,.07f,.04f);
            Cube(rider,Butter,0,.34f,-.35f,.085f,.1f,.04f);
            Cube(rider,scarf,0,.59f,0,.64f,.13f,.46f);
            Cube(rider,scarf,-.21f,.56f,-.38f,.16f,.075f,.52f);
            Cube(rider,0xff8a32,-.21f,.55f,-.66f,.16f,.08f,.1f);
            Cube(rider,0xffbf89,0,.88f,0,.54f,.5f,.5f);
            Cube(rider,hair,0,.94f,-.19f,.6f,.37f,.24f);
            Cube(rider,hair,0,1.1f,0,.62f,.2f,.59f);
            Cube(rider,0xd57323,0,1.17f,0,.69f,.12f,.64f);
            Cube(rider,0xffb837,0,1.28f,0,.57f,.14f,.54f);
            Cube(rider,0xffd979,0,1.38f,0,.41f,.08f,.39f);
            for (int s=-1;s<=1;s+=2)
            {
                Cube(rider,boots,.14f*s,.91f,.256f,.058f,.088f,.024f);
                Cube(rider,hair,.28f*s,.97f,.04f,.074f,.2f,.34f);
                Cube(rider,coat,.34f*s,.4f,.1f,.16f,.24f,.32f);
                Cube(rider,boots,.34f*s,.32f,.32f,.15f,.15f,.19f);
                Cube(rider,blue,.36f*s,.08f,.14f,.26f,.2f,.41f);
                Cube(rider,boots,.49f*s,-.09f,.23f,.16f,.29f,.22f);
            }
        }

        void PoseDragon()
        {
            if (!Drake.Hatched) return;
            rider.gameObject.SetActive(player.State.riding);
            bool ride=player.State.riding;
            wyrm.localScale=Vector3.one*(ride?1.18f:.48f+Drake.meals*.19f);
            if (ride)
            {
                rider.localRotation=Quaternion.Euler(8+Sin(wingTime)*2,0,0);
                var rot=Quaternion.Euler(0,player.State.yaw,0);
                wyrm.SetPositionAndRotation(player.State.feet+Vector3.up*(.84f+.07f*Sin(wingTime)),rot);
            }
            // Existing mounted pose is preserved. Personality and reactions only change visual poses.
            var temperament=DragonBond.Temperament(player.State.breed);
            float nod=Sin(wingTime)*3, look=0, tilt=0, tailSwing=12;
            float flap=Sin(wingTime)*(ride?27:33);
            if (!ride)
            {
                if (temperament==DragonTemperament.Gentle) { flap*=.77f; tilt=Sin(wingTime*.3f)*5; }
                else if (temperament==DragonTemperament.Playful) { flap*=1.24f; tailSwing=19; }
                else if (temperament==DragonTemperament.Curious) look=Sin(wingTime*.38f)*15;
                else { flap*=1.07f; nod-=5; }
                float reaction=Clamp01(bondGestureTime/.35f);
                if (bondGesture==BondAction.Pet) { nod+=20*reaction; tilt+=15*reaction; flap*=1-.55f*reaction; }
                else if (bondGesture==BondAction.Play) { flap+=Sin(wingTime*1.7f)*24*reaction; tailSwing+=18*reaction; }
                else if (bondGesture==BondAction.Treat) nod+=Sin(wingTime*1.7f)*15*reaction;
            }
            if(ride && OnPatrol && Patrol.shoutDelay>1.1f)
            {
                float roar=Sin(PI*Clamp01((1.65f-Patrol.shoutDelay)/.55f));
                nod-=32*roar; flap=Lerp(flap,11,roar);
            }
            skull.localRotation=Quaternion.Euler((ride?12:0)+nod,look,tilt);
            wings[0].localRotation=Quaternion.Euler(0,0,-flap);
            wings[1].localRotation=Quaternion.Euler(0,0,flap);
            for (int i=0;i<tail.Length;i++)
                tail[i].localRotation=Quaternion.Euler(3,Sin(wingTime*.51f-i*.55f)*tailSwing,0);
        }

        Vector3 CompanionSpot(bool inFront)
        {
            Quaternion turn=Quaternion.Euler(0,player.State.yaw,0);
            Vector3 spot=player.Eyes+turn*(inFront?new Vector3(0,-.3f,4.35f):new Vector3(-3.2f,.4f,1.4f));
            for (int i=0;i<8 && player.Blocked(spot-Vector3.up*.68f);i++) spot+=Vector3.up;
            return spot;
        }

        void ToggleDragonFollow()
        {
            player.State.followDragon=!player.State.followDragon;
            if (player.State.followDragon) RecallDragon();
            else RestDragon();
            dirty=true;
            SaveNow();
        }

        void RestDragon()
        {
            watchTime=0;
            aimedDragon=false;
            wyrm.gameObject.SetActive(false);
        }

        void RecallDragon()
        {
            if (!Drake.Hatched || player.State.riding) return;
            wyrm.gameObject.SetActive(true);
            wyrm.position=watchSpot=CompanionSpot(true);
            wyrm.rotation=Quaternion.Euler(0,player.State.yaw+202,0);
            watchTime=8;
            player.State.pitch=1;
            PoseDragon();
        }

        Vector3 watchSpot;
        float watchTime;
        void AdvanceDragon(float dt)
        {
            wingTime+=dt*(player.State.riding?4.7f:6);
            DragonBond.Advance(Drake,dt);
            bondGestureTime=Max(0,bondGestureTime-dt);
            if (player.State.riding) bondGestureTime=0;
            if (!Drake.found)
            {
                var cell=Vector3Int.FloorToInt(nest.position);
                if (valley.Get(cell+Vector3Int.up)!=Block.Air || valley.Get(cell)!=Block.Air || valley.Get(cell+Vector3Int.down)==Block.Air) PlaceNest();
                shell.localPosition=Vector3.up*(.1f+.07f*Sin(wingTime*.42f));
                for (int i=0;i<sparks.Length;i++)
                {
                    float phase=i*.7854f+wingTime*.25f;
                    sparks[i].localPosition=new Vector3(Cos(phase)*.93f,.5f+Repeat(i*.37f+wingTime*.16f,2.4f),Sin(phase)*.93f);
                }
                return;
            }
            if (!Drake.Hatched)
            {
                Drake.age=Min(Dragon.HatchTime,Drake.age+dt);
                if (!Drake.Hatched) return;
                RecallDragon();
                dt=0; // Start the brief visit at hatching, after incubation.
                Notify("Ton dragon est né !   J pour le nommer");
                speaker.PlayOneShot(tap);
                dirty=true;
            }
            Drake.digestion=Max(0,Drake.digestion-dt);
            if (!player.State.riding)
            {
                watchTime=Max(0,watchTime-dt);
                if ((player.Eyes-watchSpot).sqrMagnitude>36) watchTime=0;
                if (!player.State.followDragon && watchTime<=0)
                {
                    if (wyrm.gameObject.activeSelf) RestDragon();
                    return;
                }
                wyrm.gameObject.SetActive(true);
                Vector3 goal=(watchTime>0?watchSpot:CompanionSpot(false))+Vector3.up*(.13f*Sin(wingTime*.52f));
                float distance=Vector3.Distance(wyrm.position,goal);
                if (distance>14 || distance>6 && player.Blocked(wyrm.position-Vector3.up*.68f)) wyrm.position=goal;
                wyrm.position=Vector3.Lerp(wyrm.position,goal,1-Exp(-dt*4));
                Vector3 face=player.Eyes-wyrm.position;
                face.y=0;
                if (face.sqrMagnitude>.01f)
                    wyrm.rotation=Quaternion.Slerp(wyrm.rotation,Quaternion.LookRotation(face)*Quaternion.Euler(0,watchTime>0?22:0,0),1-Exp(-dt*6));
            }
            PoseDragon();
        }

        // Follow the saddle in open air. Pull in before a wall or a tree can obscure the view.
        void RideCamera()
        {
            if (OnWhale) { SeaCamera(); return; }
            var look=Quaternion.Euler(Clamp(player.State.pitch+13,-75,85),player.State.yaw,0);
            var origin=player.Eyes;
            float boom=SevenOut ? (portalClock>0 ? 13 : 17) : 5.7f;
            var arm=look*new Vector3(0,SevenOut?2.45f:1.08f,-boom);
            float distance=arm.magnitude;
            Ray ray=new Ray(origin,arm.normalized);
            if (player.Cast(origin,ray.direction,out var cell,out _) &&
                new Bounds((Vector3)cell+Vector3.one*.5f,Vector3.one).IntersectRay(ray,out float wall))
                distance=Min(distance,Max(0,wall-.35f));
            if (distance>7)
            {
                for (float m=7;m<distance+.23f;m+=.23f)
                {
                    Vector3 point=ray.GetPoint(Min(m,distance));
                    if (valley.Passage(Vector3Int.FloorToInt(point))) continue;
                    distance=m-.45f;
                    break;
                }
            }
            wyrm.gameObject.SetActive(distance>2.65f);
            if (!wyrm.gameObject.activeSelf) distance=0;
            eye.transform.SetPositionAndRotation(ray.GetPoint(distance),look);
            focusBox.SetActive(false);
            targeting=aimedDragon=false;
            aimedPet=null;
            aimedPlot=null;
        }

        void TargetDragon(Ray ray,float reach)
        {
            aimedDragon=false;
            if (player.State.riding || Drake.found && !wyrm.gameObject.activeSelf) return;
            var bounds=Drake.found ? new Bounds(wyrm.position+Vector3.up*.24f,Vector3.one*wyrm.localScale.x*2.3f)
                : new Bounds(nest.position+Vector3.up*.9f,new Vector3(1.7f,1.9f,1.7f));
            aimedDragon=bounds.IntersectRay(ray,out float distance) && distance<=reach;
            if (aimedDragon) { aimedPlot=null; aimedPet=null; }
        }

        string DragonHint() => !Drake.found ? "Œuf de dragon   •   Clic droit pour recueillir" :
            PetName+(Drake.Adult?"   •   H pour voler":"   •   Clic droit pour nourrir");

        bool DragonClick(bool shift)
        {
            if (shift || !aimedDragon) return false;
            if (!Drake.found)
            {
                Drake.found=true;
                guiding=false;
                nest.gameObject.SetActive(false);
                Notify("Œuf au chaud ! Il va bientôt éclore");
                dirty=true;
                SaveNow();
            }
            else if (Drake.Adult) ToggleRide();
            else FeedDragon();
            return true;
        }

        Block NextTreat()
        {
            if (System.Array.IndexOf(Treats,player.Selected)>=0 && player.Workshop.Available(player.Selected))
                return player.Selected;
            foreach (var b in Treats) if (player.Workshop.Available(b)) return b;
            return Block.Air;
        }

        void FeedDragon()
        {
            if (!Drake.Hatched || Drake.Adult) return;
            if (Drake.digestion>0) { Notify("Laisse-lui le temps de digérer"); return; }
            var food=NextTreat();
            if (food==Block.Air || !player.Workshop.TakeForPlacement(food))
            { Notify("Récolte du blé, une pomme, une carotte ou une tomate"); return; }
            player.CheckSelection();
            Drake.meals++;
            DragonBond.Meal(Drake);
            Drake.digestion=Drake.Adult?0:10;
            RecallDragon();
            speaker.PlayOneShot(tap);
            Notify(Drake.Adult ? PetName+" est prêt à voler !   H pour monter" : PetName+" grandit !   "+Drake.meals+" / 3");
            dirty=true;
            SaveNow();
        }

        void ToggleRide()
        {
            if (OnWhale)
            {
                Story.aboard=false;
                whaleMotion=Vector3.zero;
                player.ClearFall();
                PoseDragon();
                RideCamera();
                dirty=true;
                SaveNow();
                Notify("De retour sur Nacré !   •   P près de Nacreline pour reprendre.");
                return;
            }
            if (!Drake.Adult) { Notify("J pour découvrir comment élever ton dragon"); return; }
            var state=player.State;
            state.riding=!state.riding;
            state.flying=state.balloon=false;
            Equip(Tool.None);
            watchTime=0;
            if (state.riding) { state.pitch=0; PoseDragon(); RideCamera(); }
            else if (state.followDragon) RecallDragon();
            else RestDragon();
            dirty=true;
            SaveNow();
        }
    }
}
