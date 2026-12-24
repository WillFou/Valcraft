using System;
using System.IO;
using System.Collections;
using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        void CheckVoyageGame(LocalSave file,Progress collected)
        {
            foreach (var geography in new[]{SkyLayout.Realms,SkyLayout.Wide})
            foreach (bool adventure in new[]{false,true})
            {
                var world=new Valley(seed:42,layout:geography);
                var state=new Explorer(world,null,adventure).State;
                Require(!state.championHome && !state.dragon.found && !Array.Exists(state.companions,d=>d.found)
                    && state.heaven.Wide && !state.heaven.opened,"New world starts empty "+adventure);
                Require(file.Write(state,world) && SwitchWorld(file,file.Load(),adventure),"Round trip fresh world");
                Require(valley.Layout==geography && valley.Peaks[6]==world.Peaks[6],"Fresh sky layout survives");
            }
            var start=JsonUtility.FromJson<Progress>(Resources.Load<TextAsset>("ChampionsCiel").text);
            SaveUpgrade.ReadWorld(start);
            Require(SwitchWorld(file,start,false) && QuestSky.Realms && !QuestSky.opened && !player.Blocked(start.feet),"Large realm save");
            for (int i=0;i<28;i++) Require(i<14 ? Breed(i).Trained : !Breed(i).found,"Roster "+i);
            Play();
            var intro=QuestSky;
            intro.Open(13,true,true,155);
            start.breed=13; start.riding=true;
            ResetDragon();
            int first=intro.GateCount;
            for(int g=0;g<first;g++) Require(intro.Fly(valley,13,true,true,intro.Target(valley)),"New flight "+g);
            for(int n=0;n<intro.SongLength;n++) Require(intro.Sing(valley,13,true,true,intro.Heart(valley),intro.Note(valley,n)),"New song");
            start.feet=intro.Heart(valley);
            Require(intro.Mission && !intro.Accessible(0),"Mission before altars");
            OpenChart(); Capture("Carnet-des-couleurs"); CallForFlight();
            start.feet=intro.Target(valley);
            VisitHeavens(.05f);
            UsePower();
            Require(intro.story.step==1 && !intro.Accessible(0),"First call with Sylve");
            for (int n=1;n<=4;n++)
            {
                OpenChart(); CallForFlight();
                start.feet=intro.Target(valley);
                VisitHeavens(.05f);
                UsePower();
                if (n<4) Require(intro.story.step==n+1,"Spring stage "+n);
            }
            Require(mode==ScreenMode.SkyDevice && Visit.kind==VisitKind.Water,"Valve puzzle");
            var water=SkyStory.Circuit(Visit);
            Capture("Canal-du-couchant");
            DeviceTouch(0);
            int orientation=Story.turns;
            Play();
            UsePower();
            Require(mode==ScreenMode.SkyDevice && orientation==Story.turns,"Return to valve");
            for (int piece=0;piece<water.parts.Length;piece++)
                for(int spin=0;water.Rotation(Story.turns,piece)!=0 && spin<4;spin++)
                    DeviceTouch(piece);
            CommitDevice();
            Require(mode==ScreenMode.Playing && intro.story.step==5,"Water flows");
            // The test fixture uses the old 14 champions plus the seven restored altars.
            // No personal save is part of the project.
            collected.heaven.layout=SkyLayout.Rescue;
            for (int i=13;i<Dragon.FirstRescue-1;i++)
            {
                var d=collected.companions[i];
                d.found=true;
                d.age=Dragon.HatchTime;
                d.meals=3;
            }
            Require(SwitchWorld(file,collected,false),"Open rescue chapter");
            var q=QuestSky;
            var s=player.State;
            Play();
            OpenChart();
            Capture("Carte-des-refuges");
            CallForFlight();
            Require(q.Rescue && q.Leg==0 && q.restored==127 && s.riding && s.breed==14,"Rescue departure");
            s.feet=q.Target(valley)-Vector3.forward*58;
            s.yaw=0; s.pitch=-10;
            VisitHeavens(.05f);
            Play();
            terrain.Stream(s.feet,true);
            Capture("Premier-anneau");
            Require(hoop && hoop.gameObject.activeSelf && q.gates==0,"Visible gate");
            int count=q.GateCount;
            for (int gate=0;gate<count;gate++)
            {
                s.feet=q.Target(valley);
                VisitHeavens(.03f);
                Require(q.gates==gate+1,"Flight gate "+gate);
            }
            s.feet=q.Heart(valley);
            VisitHeavens(.03f);
            UsePower();
            Require(playingSong && q.Listening,"Start song");
            int notes=q.SongLength;
            for (int note=0;note<notes;note++)
                Require(q.Sing(valley,s.breed,s.riding,Drake.Adult,s.feet,q.Note(valley,note)),"Song note "+note);
            OpenChart();
            CallForFlight();
            Require(q.Guiding && s.breed==21,"Escort with Rosée");
            for (int k=0;k<q.EscortLength;k++)
            {
                s.feet=q.Target(valley);
                VisitHeavens(.03f);
                Require(q.escort==k+1 && young,"Escorted gate "+k);
            }
            OpenChart(); CallForFlight();
            s.feet=q.Heart(valley);
            Require(s.breed==10,"Call Arc-en-ciel");
            UsePower();
            VisitHeavens(.05f);
            Require(q.rescues==1 && q.restored==127 && rainbow[0].gameObject.activeSelf,"Colour reward");
            Require(Breed(28).Hatched && !Breed(28).Adult && !Breed(29).found && !young,"First adoption exactly once");
            Require(file.Write(s,valley) && SwitchWorld(file,file.Load(),false) && QuestSky.rescues==1 &&
                QuestSky.Pilot==15 && valley.Layout==SkyLayout.Rescue,"Return for Cristal");
        }

        void CheckSevenGame(LocalSave file)
        {
            var sample=JsonUtility.FromJson<Progress>(Resources.Load<TextAsset>("ChampionsCiel").text);
            SaveUpgrade.ReadWorld(sample);
            var land=new Valley(sample.changes,sample.chests,sample.worldSeed,SkyLayout.Realms);
            PrepareSevenPreview(sample,land);
            Require(SwitchWorld(file,sample,false,land),"Open final rescue");
            Play();
            VisitHeavens(.05f);
            Require(OnRainbow && !SevenUnlocked && QuestSky.rescues==6 && young && !Breed(34).found,
                "Six adopted and the last one waiting");
            UsePower();
            VisitHeavens(.05f);
            Require(SevenUnlocked && Breed(34).Hatched && !Breed(34).Adult && InSquad &&
                reunion>0 && !young && QuestSky.guardianSeen,"Seventh adoption triggers the gathering");
            for (int i=0;i<7;i++)
                Require(wingmates[i]!=null && wingmates[i].ribbon && Breed(28+i).roost==valley.OriginNest(i) &&
                    wingmates[i].model.body.GetComponentsInChildren<MeshRenderer>().Length==9,
                    "Flight companion and home "+i);
            terrain.Stream(sample.feet,true);
            for (int k=0;k<52;k++) TickSeven(.1f);
            RideCamera();
            Capture("Gardien-des-Sept");
            for (int k=0;k<45;k++) TickSeven(.1f);
            Require(reunion==0 && InSquad,"Formation after the gathering");
            var departure=sample.feet;
            OpenPortal();
            Require(mode==ScreenMode.Portal,"Portal menu");
            Capture("Portail-arc-en-ciel");
            BeginPortal(1);
            TickSeven(.1f);
            Require(portalClock>0 && portalRing && portalRing.gameObject.activeSelf,"Active ring");
            CancelPortal();
            Require(sample.feet==departure && portalClock==0 && !portalRing.gameObject.activeSelf,"Cancel crossing");
            OpenPortal();
            BeginPortal(1);
            for (int k=0;k<25;k++) TickSeven(.1f);
            Require(portalClock==0 && !portalRing.gameObject.activeSelf && originStatue &&
                Adoptions.Destination(sample,valley,1,out var point) &&
                sample.feet.x==point.x && sample.feet.z==point.z && !player.Blocked(sample.feet),
                "Arrival on Origins");
            ToggleSquad();
            VisitHeavens(.05f);
            AdvanceRefuge(0);
            Require(!InSquad && !flightGroup.gameObject.activeSelf &&
                residents[34].body.gameObject.activeSelf &&
                residents[34].body.GetComponent<MeshFilter>().sharedMesh==
                wingmates[6].model.body.GetComponent<MeshFilter>().sharedMesh,"Residents return to their nests");
            terrain.Stream(sample.feet,true);
            RideCamera();
            Capture("Ile-des-Origines");
            player.Home();
            OpenRefuge();
            resident=34;
            Capture("Les-Sept");
            chosen=resident;
            ChooseDragon();
            EditDragonName();
            draft="Myrtille";
            EditDragonName();
            for (int k=0;k<3;k++) { FeedDragon(); AdvanceDragon(10.1f); }
            Require(Drake.Adult && Drake.name=="Myrtille","Feeding and renaming an adoptee");
            ToggleRide();
            Require(file.Write(sample,valley) && SwitchWorld(file,file.Load(),false) && SevenUnlocked &&
                player.State.breed==34 && Drake.Adult && Drake.name=="Myrtille" &&
                QuestSky.guardianSeen && Drake.roost==valley.OriginNest(6),"Reload the grown dragon");
            Play();
            OpenPortal();
            Require(OnRainbow && mode==ScreenMode.Portal,"Call Arc-en-ciel from another adult");
            Play();
            VisitHeavens(.05f);
            Require(reunion==0,"Gathering does not repeat on reload");
        }

        IEnumerator CheckSkyGame()
        {
            for (int i=0;i<4;i++) yield return new WaitForEndOfFrame();
            string path=Path.Combine(Application.temporaryCachePath,"vc-sky-"+Guid.NewGuid().ToString("N")+".json");
            try
            {
                var data=JsonUtility.FromJson<Progress>(Resources.Load<TextAsset>("Champions").text);
                SaveUpgrade.ReadWorld(data);
                var file=new LocalSave(path);
                Require(SwitchWorld(file,data,false),"Load champion copy");
                var s=player.State;
                Require(!Adventure && s.breed==10 && s.route.Total==3 && !player.Blocked(s.feet),"Welcome flight");
                var nests=new System.Collections.Generic.HashSet<Vector3Int>();
                for (int i=0;i<14;i++)
                {
                    var d=Breed(i);
                    Require(d.Trained && nests.Add(d.roost) && valley.Get(d.roost)==Block.Roost,"Champion "+i);
                }
                Play();
                AdvanceRefuge(0);
                terrain.Stream(s.feet,true);
                Capture("Refuge-14");
                OpenChart();
                Capture("Carte-du-ciel");
                TrackPeak(0);
                var cell=new Vector3Int(valley.MeadowCentre.x+16,0,valley.MeadowCentre.y);
                foreach(int h in new[]{159,160,255,256,319}) valley.Set(cell+Vector3Int.up*h,Block.Stairs,3);
                Require(!Valley.Inside(0,320,0),"Upper limit");
                for (int i=0;i<Valley.Isles;i++)
                {
                    var p=valley.Peaks[i];
                    Require(valley.Get(p)==Block.Sunstone && valley.Get(p+Vector3Int.up)==Block.Air,"Open temple "+i);
                }
                s.feet=(Vector3)valley.Peaks[0]+new Vector3(.5f,18,-34);
                s.pitch=23; s.yaw=0; s.flying=true;
                Play();
                terrain.Stream(s.feet,true);
                MoveClouds();
                Capture("Jardins");
                s.breed=13;
                s.flying=false; s.riding=true;
                ResetDragon();
                UsePower();
                Require(QuestSky.opened,"Passage open");
                for(int i=0;i<7;i++)
                {
                    for(int step=0;step<3;step++)
                    {
                        skyRow=i;
                        s.feet=(Vector3)SkyQuest.Altar(valley.Peaks[i],step)+new Vector3(.5f,4,.5f);
                        CallForFlight();
                        Require(s.riding && s.breed==QuestSky.Needed(i),"Flight relay");
                        UsePower();
                        Require(QuestSky.Stage(i)==step+1,"Restore island "+i+" part "+step);
                    }
                    Require(Breed(i+14).found && QuestSky.Alive(i),"Egg received");
                }
                Require(Breed(27).found && s.breed==10,"Iris and rainbow");
                AnimateShrine(6);
                for(int b=14;b<28;b++)
                {
                    if (b>=21 && b<=26)
                    {
                        var pair=SkyQuest.Cross(b);
                        Require(pair.a>=14 && pair.b<=20,"Sky parents");
                    }
                    BuildDragon(b,out var pet,out _,new Transform[2],new Transform[5],true);
                    Destroy(pet.gameObject);
                }
                Require(file.Write(s,valley),"Write champion save");
                var replay=file.Load();
                var rebuilt=new Valley(replay.changes,replay.chests,replay.worldSeed);
                foreach(int h in new[]{159,160,255,256,319})
                {
                    var p=cell+Vector3Int.up*h;
                    Require(rebuilt.Get(p)==Block.Stairs && rebuilt.Style(p)==3,"Reload "+h);
                }
                Require(replay.heaven.restored==127 && replay.companions[26].found,"Restored colours saved");
                Require(replay.breed==10 && replay.companions[12].Trained,"Dragon save after crossing");
                CheckVoyageGame(file,replay);
                CheckSevenGame(file);
                CheckFoundry(file);
                CheckMists(file);
                CheckIris(file);
                CheckHabitatGame(file);
                CheckTowns(file);
                Debug.Log("VALCRAFT SKY CHECK PASSED");
                Application.Quit(0);
            }
            catch(Exception e) { Debug.LogException(e); Application.Quit(1); }
            finally
            {
                foreach(string suffix in new[]{"",".tmp",".bak"}) if(File.Exists(path+suffix)) File.Delete(path+suffix);
            }
        }
    }
}
