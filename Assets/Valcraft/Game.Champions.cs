using System;
using System.IO;
using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        // The editor can stage the last rescue on a fresh copy. The normal campaign and
        // existing slots are never used as the source for this sample.
        static void PrepareSevenPreview(Progress state,Valley land)
        {
            for (int i=13;i<Dragon.FirstRescue-1;i++)
            {
                var adult=state.companions[i];
                adult.found=true;
                adult.meals=3;
                adult.age=Dragon.HatchTime;
            }
            var q=state.heaven=new SkyQuest {
                opened=true,layout=land.Layout,restored=127,altars=16383,relay=SkyQuest.RelayLength,
                extraRescues=true,rescues=6,guided=true
            };
            q.gates=q.GateCount; q.echoes=q.SongLength; q.escort=q.EscortLength;
            q.Normalize();
            Array.Resize(ref state.companions,Dragon.Species-1);
            Adoptions.Synchronize(state,land);
            land.OpenCrystalPass(true,out _,out _);
            land.OpenCrystalPass(false,out _,out _);
            state.breed=10;
            state.feet=q.Heart(land);
            state.riding=true;
        }

        static void PrepareFlightTest(Progress state,Valley land,int chapter,int startStep=0)
        {
            int restored=Math.Min(7,chapter);
            for (int i=0;i<restored;i++)
            {
                var adult=state.companions[13+i];
                adult.found=true; adult.meals=3; adult.age=Dragon.HatchTime;
                if (i==0) continue;
                var hybrid=state.companions[19+i];
                hybrid.found=true; hybrid.meals=3; hybrid.age=Dragon.HatchTime;
            }
            var q=state.heaven=new SkyQuest {
                opened=true,layout=land.Layout,restored=(1<<restored)-1,altars=(1<<(2*restored))-1,
                guided=true,story=new SkyStory{help=2,revision=Valley.GenerationVersion}
            };
            if (chapter==8) { q.relay=SkyQuest.RelayLength; q.colours=7; }
            if (chapter<7) q.story.step=Math.Max(0,Math.Min(SkyStory.Route(chapter).Length-1,startStep));
            q.gates=q.GateCount; q.echoes=q.SongLength;
            q.Normalize();
            if (chapter>=2)
            {
                land.OpenCrystalPass(true,out _,out _);
                land.OpenCrystalPass(false,out _,out _);
            }
            state.breed=q.Pilot;
            state.feet=q.Target(land)+Vector3.up*2;
            if (chapter==7) state.feet=q.Heart(land)+Vector3.up*14;
            if (chapter==8 && startStep>0)
            {
                q.colours=0;
                state.feet=q.Heart(land)+Vector3.up*20;
            }
            state.riding=true;
        }

        static void PrepareHabitatSample(Progress state,Valley land)
        {
            PrepareFlightTest(state,land,8);
            var iris=state.companions[26];
            iris.found=true;
            iris.age=Dragon.HatchTime;
            iris.meals=3;
            HabitatExhibit.Build(state,land);
        }

        void StartChampions(bool previewSeven=false,int chapter=-1,int startStep=0,bool habitats=false,bool cities=false)
        {
            SaveNow();
            if (dirty && !testing) { worldError=save.Error; return; }
            try
            {
                var asset=Resources.Load<TextAsset>("ChampionsCiel");
                if (!asset) throw new InvalidDataException("Modèle absent");
                var state=JsonUtility.FromJson<Progress>(asset.text);
                SaveUpgrade.ReadWorld(state);
                if (state.heaven==null || !state.heaven.Realms || state.heaven.opened ||
                    !state.dragon.Trained || state.companions.Length!=27) throw new InvalidDataException("Refuge invalide");
                for (int i=0;i<27;i++)
                    if (state.companions[i]==null || (i<13 ? !state.companions[i].Trained : state.companions[i].found))
                        throw new InvalidDataException("Collection inattendue");
                Directory.CreateDirectory(DirectoryPath);
                if (chapter>=SkyStory.PreviewCount) throw new InvalidDataException("Île inconnue");
                string stem=(cities?"creatif-cites-0":habitats?"creatif-habitats-0":chapter>=0?"creatif-essai-ile"+chapter+"-0":previewSeven?"creatif-essai-envol-0":"creatif-ciel-0")+Valley.GenerationVersion+"-";
                int slot=1;
                string path;
                do { path=Path.Combine(DirectoryPath,stem+slot+".json"); slot++; }
                while (SlotFile(path).Exists || File.Exists(path+".bak"));
                state.worldName="Les 14 • Ciel 0."+Valley.GenerationVersion+" • "+(slot-1);
                var land=new Valley(state.changes,state.chests,state.worldSeed,SkyLayout.Realms);
                state.townCells=land.TownCells();
                if (cities)
                {
                    state.townTour=true;
                    state.worldName="Les escortes du Val • "+(slot-1);
                    state.feet=(Vector3)land.Towns[0].Arrival+new Vector3(.5f,.01f,.5f);
                    state.riding=state.flying=state.followDragon=state.balloon=false;
                    state.yaw=-90; state.pitch=0;
                    state.elapsed=74;
                }
                else if (habitats)
                {
                    state.worldName="Les sept habitats • "+(slot-1);
                    PrepareHabitatSample(state,land);
                }
                else if (chapter>=0)
                {
                    state.worldName="Essai • "+SkyStory.PreviewTitle(chapter)+" • "+(slot-1);
                    PrepareFlightTest(state,land,chapter,startStep);
                    if (startStep>0) state.worldName=chapter==8?"Essai • Envol final • "+(slot-1):
                        "Essai • "+state.heaven.story.Current(chapter).title+" • "+(slot-1);
                }
                else if (previewSeven)
                {
                    state.worldName="Essai de l’Envol • "+(slot-1);
                    PrepareSevenPreview(state,land);
                }
                var file=new LocalSave(path);
                if (!file.Write(state,land)) { worldError=file.Error; return; }
                if (!SwitchWorld(file,state,false,land)) { worldError=save.Error; return; }
                Play();
                dirty=true;
                SaveNow();
                if(cities) { Notify("M puis D pour escorter Malo   •   M puis C pour les cités"); return; }
                if (habitats) { BeginHavenVisit(14,true); return; }
                Notify(chapter==8 && startStep==0?"P   •   Réveille Iris !":chapter>=7?"Entrée puis Espace pour viser le premier anneau.":
                    chapter>=0?"Essai   •   Entrée pour le carnet, P pour agir.":previewSeven?"P   •   Adopte Prune, le dragonnet violet, pour réunir les Sept !":"14 champions   •   Entrée puis Espace pour appeler Zénith.");
            }
            catch(Exception e)
            {
                worldError="Impossible d’ouvrir le refuge des champions.";
                Debug.LogWarning(e);
            }
        }
    }
}
