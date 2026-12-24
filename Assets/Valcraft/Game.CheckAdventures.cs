using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        void TestChapter(LocalSave file,int chapter,int step)
        {
            var sample=JsonUtility.FromJson<Progress>(Resources.Load<TextAsset>("ChampionsCiel").text);
            SaveUpgrade.ReadWorld(sample);
            var land=new Valley(sample.changes,sample.chests,sample.worldSeed,SkyLayout.Realms);
            PrepareFlightTest(sample,land,chapter);
            var q=sample.heaven;
            q.story.step=step;
            sample.breed=q.Pilot;
            sample.feet=q.Target(land);
            Require(SwitchWorld(file,sample,false,land),"Island test slot");
            Play();
            VisitHeavens(.04f);
            terrain.Stream(sample.feet,true);
            RideCamera();
        }

        void CheckIris(LocalSave file)
        {
            TestChapter(file,6,23);
            Require(Story.RestoredDistricts==6 && eternal && city,"Eternal awake in six boroughs");
            UsePower();
            Require(mode==ScreenMode.SkyDevice && Visit.kind==VisitKind.Choir,"Citadel refrain");
            Capture("Chant-des-royaumes");
            DeviceTouch(5);
            Require(Story.progress==0,"Wrong note");
            for(int i=0;i<7;i++) DeviceTouch(SkyStory.KeyAt(Visit,i));
            CommitDevice();
            Require(Story.Done(6) && !QuestSky.Mission && QuestSky.Accessible(6),"Final altars available");
            TestChapter(file,8,0);
            Require(!Breed(27).found && QuestSky.CanReceiveIris(player.State),"Iris available");
            UsePower();
            Require(ShowingIris && Breed(27).found && !Breed(27).Hatched,"Award before cinematic");
            for(int i=0;i<86;i++) IrisTick(.1f);
            Require(irisSpirit && irisSpirit.gameObject.activeSelf && !QuestSky.CanReceiveIris(player.State),"Iris appears once");
            Capture("Leveil-d-Iris");
            EndIris(true);
            Require(!ShowingIris && !finale && eye.fieldOfView==72,"Restored camera");
            Require(file.Write(player.State,valley) && SwitchWorld(file,file.Load(),false) && Breed(27).found &&
                !QuestSky.RainbowFlight && !QuestSky.CanReceiveIris(player.State),"Permanent reward");
        }

        void CheckMists(LocalSave file)
        {
            TestChapter(file,4,6);
            UsePower();
            Require(mode==ScreenMode.SkyDevice && Visit.kind==VisitKind.Chart,"Chart");
            Capture("Portulan");
            for(int j=0;j<20 && !Story.Solved(Visit);j++) DeviceTouch(Story.MapHint(Visit));
            CommitDevice();
            Require(Story.step==7,"Reassembled chart");
            player.State.feet=Story.Goal(valley,4);
            OpenChart(); CallForFlight();
            VisitHeavens(.05f);
            UsePower();
            VisitHeavens(.05f);
            Require(OnWhale && seaRider.gameObject.activeSelf && Story.progress==0,"Whale rider");
            SwimSky(new Vector3(0,1,1),false,.05f);
            RideCamera();
            Capture("Nacreline");
            Require(file.Write(player.State,valley) && SwitchWorld(file,file.Load(),false),"Save at sea");
            Play(); VisitHeavens(.05f);
            Require(OnWhale,"Remount whale");
            ToggleRide();
            Require(!OnWhale && !Story.aboard && player.State.riding && player.State.breed==12,"Back on Nacré");
            player.State.feet=SkyStory.Buoy(valley,Story.progress);
            EmbarkWhale();
            Require(OnWhale,"Resume on the same buoy");
            TestChapter(file,4,9);
            Require(UnderWater && basinSurface,"Dive");
            Capture("Cite-engloutie");
            TestChapter(file,5,9);
            Require(Story.progress==1 && CanShift,"Maze entrance");
            ShiftMoon();
            Require(!Story.shadow,"Never materialise a wall around a player");
            player.State.feet+=Vector3.forward*8;
            ShiftMoon();
            Require(Story.shadow && valley.MoonNight && !player.Blocked(player.State.feet),"Moon shift");
            VisitHeavens(.05f);
            RideCamera();
            Capture("Labyrinthe-lunaire");
        }

        void CheckFoundry(LocalSave file)
        {
            TestChapter(file,2,4);
            UsePower();
            Require(mode==ScreenMode.SkyDevice && Visit.kind==VisitKind.Gear,"Open gearing");
            Capture("Forge-engrenages");
            for(int j=0;j<20 && !Story.Solved(Visit);j++) DeviceTouch(Story.NextPiece(Visit));
            CommitDevice();
            Require(Story.step==5 && mode==ScreenMode.Playing,"Power station");
            TestChapter(file,2,8);
            UsePower();
            Require(driving && cartRider.gameObject.activeSelf && !wyrm.gameObject.activeSelf,"On the train");
            Capture("Train-du-soleil");
            EndTrain();
            Require(!driving && !cartRider.gameObject.activeSelf,"Leave train");
            TestChapter(file,3,7);
            Require(courlis && Story.progress==0,"Airship waits at the port");
            player.State.feet=Story.Ferry(valley);
            VisitHeavens(.05f);
            Require(Story.ferryTravel>0,"Airship follows");
            RideCamera();
            Capture("Le-Courlis");
        }
    }
}
