using System;
using System.IO;
using System.Collections;
using UnityEngine;
using static Valcraft.NoirecimeQuest;

namespace Valcraft
{
    public sealed partial class Game
    {
        IEnumerator CheckNoirecimeGame()
        {
            yield return new WaitForEndOfFrame();
            string path=Path.Combine(Application.temporaryCachePath,"noirecime-"+Guid.NewGuid().ToString("N")+".json");
            try
            {
                var file=new LocalSave(path);
                var s=JsonUtility.FromJson<Progress>(Resources.Load<TextAsset>("ChampionsCiel").text);
                s.version=54; s.noirecime=null; s.breed=10; s.riding=true;
                SaveUpgrade.ReadWorld(s);
                Require(SwitchWorld(file,s,false),"Load a v54 world");
                Play();
                OpenEscorts(); guardTown=0; StartGuard();
                Require(Patrol.Active && OnRainbow,"Original escort from Valéria");
                Vector3 start=s.feet;
                float distance=Patrol.distance;
                void Press(MenuAction action)
                {
                    PrepareOverlay(eye);
                    Require(buttons.Exists(b=>b.action==action),"Available "+action);
                    ClickMenu(buttons.Find(b=>b.action==action).bounds.center);
                }
                void Aim(int target)
                {
                    s.feet=Point(valley,target)+Vector3.up*3;
                    Require(!player.Blocked(s.feet),"Clear target "+target);
                    AnimateRoute();
                }
                OpenMap(); Press(MenuAction.Noirecime);
                Capture("Noirecime-01-Plan");
                Press(MenuAction.NightTrip);
                terrain.Stream(s.feet,true);
                Require(InBlackrock && nightFriend!=null && nightRoot.gameObject.activeInHierarchy &&
                    !player.Blocked(s.feet) && NightQuest.hasReturn,"Arrival");
                GuardTick(5,false,0);
                Require(distance==Patrol.distance,"Caravan paused");
                Capture("Noirecime-02-Porte");
                Aim(Welcome);NightAction();
                for(int j=0;j<3;j++) {Aim(Fruit+j);NightAction();}
                Aim(Picnic);NightAction();
                Require(NightQuest.step==NightStep.Arches,"Snack and escort");
                for(int j=0;j<GateCount;j++) {Aim(Passage+j);TickNoirecime(.02f);}
                Require(NightQuest.step==NightStep.Bells && file.Write(s,valley),"Save at the belfry");
                s=file.Load();
                Require(s!=null && SwitchWorld(file,s,false),"Resume");
                Play();
                foreach(int i in new[]{0,1,2,1}) {Aim(Bell+i);NightAction();}
                Aim(Nest);NightAction();
                Require(NightReady && mode==ScreenMode.Noirecime,"Confirmation near Chapard");
                Capture("Noirecime-03-Adoption");
                Press(MenuAction.NightAdopt);
                Require(Drake.Adult && s.breed==Dragon.Chapard && NightQuest.Adopted &&
                     !nightFriend.body.gameObject.activeInHierarchy && Patrol.Enemy!=Raider.Chapard,"No second Chapard");
                OpenRefuge();Capture("Noirecime-04-Refuge");
                Require(resident==Dragon.Chapard && Races.Length==Dragon.Species,"36th roster entry");
                Press(MenuAction.Noirecime); Press(MenuAction.NightReturn);
                Require(!InBlackrock && s.riding && (s.feet-start).sqrMagnitude<.001f &&
                    Patrol.Active && Patrol.distance==distance,"Return to Malo");
                UsePower();
                Require(ScentActive && file.Write(s,valley),"Capital guidance");
                var check=file.Load();
                Require(check.noirecime.Adopted && check.Active.Adult && check.escort.friendOfChapard,"Adoption saved");
                Debug.Log("VALCRAFT NOIRECIME CHECK PASSED");
                Application.Quit(0);
            }
            catch(Exception e) {Debug.LogException(e);Application.Quit(1);}
            finally
            {
                foreach(string suffix in new[]{"",".tmp",".bak"}) if(File.Exists(path+suffix)) File.Delete(path+suffix);
            }
        }
    }
}
