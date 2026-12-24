using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        void CheckHabitatGame(LocalSave file)
        {
            var sample=JsonUtility.FromJson<Progress>(Resources.Load<TextAsset>("ChampionsCiel").text);
            SaveUpgrade.ReadWorld(sample);
            var land=new Valley(sample.changes,sample.chests,sample.worldSeed,SkyLayout.Realms);
            PrepareHabitatSample(sample,land);
            Require(SwitchWorld(file,sample,false,land),"Open habitat copy");
            Play();
            terrain.Stream(sample.feet,true);
            var start=sample.feet;
            BeginHavenVisit(14,true);
            for (int n=0;n<7;n++)
            {
                Require(mode==ScreenMode.HabitatVisit && resident==14+n,"Visit order");
                for (int j=0;j<35;j++) VisitFrame(.08f);
                var actor=residents[resident];
                Require(actor!=null && actor.body && actor.display!=null && actor.display.root.gameObject.activeSelf &&
                    actor.display.sparks[0] && (sample.feet-start).sqrMagnitude<.0001f,"Visit without moving player");
                if (n==4) Require(actor.display.water && actor.display.water.vertexCount>0,"Coral pool generated");
                Capture("Habitat-0"+(n+1));
                NextVisit(1,false);
            }
            Play();
            OpenRefuge();
            resident=14;
            site=Vector3Int.zero;
            OpenHabitats();
            Capture("Habitats-carnet");
            PickHomeGift(1);
            var d=Breed(14);
            Require(d.homeGift==1,"Breath selected");
            PickHomeGift(2);
            Require(d.homeGift==2,"Only one gift");
            var p=d.roost+new Vector3Int(3,0,-3);
            Require(land.Get(p)==Block.Lamp,"Garden light");
            land.Set(p,Block.Air);
            Require(DragonHabitat.Active(d,14,InspectHome(14,d.roost))==HavenGift.None,"Bonus paused");
            land.Set(p,Block.Lamp);
            Require(DragonHabitat.Active(d,14,InspectHome(14,d.roost))==HavenGift.Friendship,"Bonus restored");
            OpenHomePlan();
            Require(mode==ScreenMode.Building && SelectedPlan==BuildingPlans.For(HavenType.Garden),"Catalog from notebook");
            Capture("Habitats-plans");
            Require(file.Write(sample,land) && SwitchWorld(file,file.Load(),false) && Breed(14).homeGift==2,"Save choice");
            Play();
            Require(eye.fieldOfView==72,"Restore view after visit");
        }
    }
}
