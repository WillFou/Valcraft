using UnityEngine;
namespace Valcraft
{
    public sealed partial class Game
    {
        void CheckTowns(LocalSave file)
        {
            var sample=JsonUtility.FromJson<Progress>(Resources.Load<TextAsset>("ChampionsCiel").text);
            SaveUpgrade.ReadWorld(sample);
            sample.riding=sample.flying=sample.followDragon=false;
            Require(SwitchWorld(file,sample,false),"Town visit");
            Play();
            for(int i=0;i<Valley.TownCount;i++)
            {
                var place=valley.Towns[i];
                player.State.feet=StandAt(place.Arrival);
                player.State.yaw=-90;
                AnimateRoute();
                Require(nearTown==i && KnownTown(i) && NearestShop()==0 && !player.Blocked(player.State.feet),"Market arrival "+i);
                Require(townDay!=null && townDay.town.id==i && locals[0]!=null && locals[0].root.gameObject.activeSelf,
                    "Local actors at the counter "+i);
                uint initial=valley.EditVersion;
                player.State.elapsed=318;
                AnimateRoute();
                int lights=0;
                foreach(var pane in shutters) if(pane && pane.gameObject.activeSelf) lights++;
                Require(lights>0 && NearestShop()==0,"Warm light and night market "+i);
                for (int j=0;j<locals.Length;j++)
                    if(locals[j]!=null && !townDay.people[j].OnDuty)
                        Require(!locals[j].root.gameObject.activeSelf,"Sleeping resident "+j);
                player.State.elapsed=696;
                AnimateRoute();
                foreach(var pane in shutters) if(pane) Require(!pane.gameObject.activeSelf,"Daylight "+i);
                Require(initial==valley.EditVersion,"Lighting left the blocks intact "+i);
                if (i<3)
                {
                    var leader=townDay.people[place.Shops];
                    Require(leader.role==Occupation.Leader,"Capital leader "+i);
                    for(topic=0;topic<3;topic++) Require(!string.IsNullOrEmpty(LocalWords(leader)),"Topic "+topic);
                    topic=0;
                }
                var stock=(int[])sample.stock.Clone();
                uint revision=valley.EditVersion;
                adjacent=place.Arrival+Vector3Int.right;
                hit=adjacent+Vector3Int.down;
                Require(!player.CanPlace(adjacent) && !Edit(false) && !Edit(true),"Town placement and mining "+i);
                Require(BuildingError(BuildingPlans.LocalPlan(0),place.Arrival+Vector3Int.forward*3,0)==TownProtection,
                    "No building project in town "+i);
                Require(!Grid.Install(valley,player,new Device {cell=adjacent,kind=Mechanism.Lever}),"No town device");
                Require(SameStock(stock,sample.stock) && revision==valley.EditVersion,"No payment or edit");
                toastUntil=0;
                Require(SpeakToTrader() && mode==ScreenMode.Barter,"Trade in person");
                if(i==0) Capture("Cites-Troc");
                TownExchange(0);
                Require((player.State.townTrades&(1<<i))!=0,"Market stamp");
                if(i<3)
                {
                    TownExchange(3);
                    Require(TownMarket.Learned(sample,i),"City plan");
                }
                Play();
            }
            OpenTownBook();
            Capture("Cites-Carnet");
            townFocus=0;
            VisitTown();
            Require(mode==ScreenMode.Playing && valley.TownAt((int)player.State.feet.x,(int)player.State.feet.z)==0,"Return to capital");
            Require(sample.townPlans==7 && sample.townTrades==32767 && file.Write(sample,valley) && file.Load().townPlans==7,"Persistent plans");
        }
    }
}
