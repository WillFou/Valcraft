using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        const int PerPage=5;
        readonly List<(string path,string title,bool adventure,int seed,string date)> slots=new();
        int pageNumber;
        bool createAdventure;
        string worldDraft,worldError,seedDraft="";
        bool editSeed;
        string WorldTitle => TitleOf(player.State,Adventure);
        string DirectoryPath => Path.GetFullPath(Path.Combine(Application.persistentDataPath,testing?"check-worlds-055":"Mondes-055"));
        static string TitleOf(Progress state,bool adventure) => !string.IsNullOrWhiteSpace(state.worldName)
            ? state.worldName : adventure?"Aventure d’origine":"Vallée d’origine";
        static string SeedLabel(int seed) => "   •   Graine "+seed;
        static string Prefix(bool adventure) => adventure?"aventure-":"creatif-";
        string Original(bool adventure) => Path.Combine(Application.persistentDataPath,adventure?"aventure-055.json":"val-055.json");

        string OldDirectory => Path.Combine(Application.persistentDataPath,"Mondes-040");

        // Optional sidecar next to Assets in the editor or next to the executable
        // in a Windows build. Never packaged in Resources or applied to new worlds.
        void ImportVoyage()
        {
            const string name="creatif-val-grandes-traversees.json";
            string source=Path.Combine(Application.dataPath,"..",name);
            if (!File.Exists(source)) return;
            string dest=Path.Combine(DirectoryPath,name);
            if (File.Exists(dest) || File.Exists(dest+".bak") || SlotFile(dest).Exists) return;
            string temp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                string json=File.ReadAllText(source);
                var state=JsonUtility.FromJson<Progress>(json);
                SaveUpgrade.ReadWorld(state);
                if (state.adventureMode || !Adoptions.FamilyReady(state) || !state.heaven.Rescue)
                    throw new InvalidDataException("Le refuge des 28 adultes est incomplet.");
                Directory.CreateDirectory(DirectoryPath);
                File.WriteAllText(temp,json);
                File.Move(temp,dest);
            }
            catch (Exception e) { Debug.LogWarning("Import des Grandes Traversées impossible. "+e.Message); }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); }
                catch (Exception e) { Debug.LogWarning(e.Message); }
            }
        }

        // Keep the most recent copy of each historical slot. All writes go to this release.
        LocalSave SlotFile(string path)
        {
            if (testing || File.Exists(path)) return new LocalSave(path);
            if (File.Exists(path+".bak")) return new LocalSave(path,path+".bak");
            string name=Path.GetFileName(path);
            bool slot=Path.GetDirectoryName(Path.GetFullPath(path))==DirectoryPath;
            for (int version=Valley.GenerationVersion-1;version>=39;version--)
            {
                string earlier=slot ? Path.Combine(Application.persistentDataPath,"Mondes-0"+version,name)
                    : Path.Combine(Application.persistentDataPath,name.Replace("-0"+Valley.GenerationVersion+".json","-0"+version+".json"));
                if (File.Exists(earlier)) return new LocalSave(path,earlier);
            }
            return new LocalSave(path);
        }

        IEnumerable<string> WorldFiles(bool adventure)
        {
            if (!testing) yield return Original(adventure);
            var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int version=Valley.GenerationVersion;version>=39;version--)
            {
                if (testing && version<Valley.GenerationVersion) yield break;
                string dir=version==Valley.GenerationVersion ? DirectoryPath :
                    Path.Combine(Application.persistentDataPath,"Mondes-0"+version);
                if (!Directory.Exists(dir)) continue;
                foreach (string entry in Directory.GetFiles(dir,Prefix(adventure)+"*.json"))
                {
                    string name=Path.GetFileName(entry);
                    if (seen.Add(name)) yield return Path.Combine(DirectoryPath,name);
                }
            }
        }

        string Latest(bool adventure)
        {
            string path=Original(adventure);
            DateTime latest=DateTime.MinValue;
            foreach (var candidate in WorldFiles(adventure))
            {
                var file=SlotFile(candidate);
                if (!file.Exists) continue;
                var date=File.GetLastWriteTimeUtc(file.ReadPath);
                if (date>latest) { path=candidate; latest=date; }
            }
            return path;
        }

        void ContinueWorld()
        {
            if (mode==ScreenMode.Title && !hasSave && !testing) NewWorld();
            else Play();
        }

        void ManualSave()
        {
            dirty=true;
            SaveNow();
            Notify(save.Error ?? "Partie sauvegardée");
        }

        void NewWorld()
        {
            mode=ScreenMode.Create;
            createAdventure=Adventure;
            worldDraft="";
            seedDraft=""; editSeed=false;
            worldError=null;
        }

        void CreateSlot()
        {
            SaveNow();
            if (dirty && !testing) { worldError=save.Error; return; }
            try
            {
                Directory.CreateDirectory(DirectoryPath);
                int seed;
                if (string.IsNullOrWhiteSpace(seedDraft))
                {
                    do seed=Guid.NewGuid().GetHashCode() & int.MaxValue;
                    while (seed==0 || seed==player.State.worldSeed);
                }
                else if (!int.TryParse(seedDraft,out seed) || seed==0)
                {
                    worldError="Graine : entier de -2147483648 à 2147483647, sauf 0.";
                    return;
                }
                string name=worldDraft.Trim();
                if (name.Length==0) name="Monde "+seed;
                var file=new LocalSave(Path.Combine(DirectoryPath,Prefix(createAdventure)+Guid.NewGuid().ToString("N")+".json"));
                var land=new Valley(seed:seed,layout:SkyLayout.Realms);
                if (createAdventure) land.AddTreasures();
                land.AddCaches();
                var state=new Explorer(land,null,createAdventure).State;
                state.townCells=land.TownCells();
                state.expeditions=land.AddExpeditions();
                var habitats=land.AddNatureHabitats();
                foreach (var site in habitats)
                    Debug.Log($"Valcraft 0.55.2 · {NatureHabitatNames[land.Region(site.x,site.z)]} X={site.x} Y={site.y} Z={site.z}");
                state.worldName=name;
                state.adventureMode=createAdventure;
                if (!file.Write(state,land)) { worldError=file.Error; return; }
                if (!SwitchWorld(file,state,createAdventure,land)) return;
                Play();
                Notify("Bienvenue dans "+name+" !   M puis C   •   Cités et marchés");
            }
            catch (Exception e)
            {
                Debug.LogWarning(e);
                worldError="Création impossible. Consulte le journal Unity.";
            }
        }

        void OpenLibrary()
        {
            slots.Clear();
            pageNumber=0;
            worldError=null;
            previewMenu=false;
            mode=ScreenMode.Library;
            void Add(string path,bool adventure)
            {
                var file=SlotFile(path);
                if (!file.Exists) return;
                var state=file.Load();
                if (state==null) { worldError="Une sauvegarde illisible a été laissée intacte."; return; }
                slots.Add((path,TitleOf(state,adventure),adventure,state.worldSeed,File.GetLastWriteTime(file.ReadPath).ToString("dd/MM/yyyy   HH:mm")));
            }
            try
            {
                foreach (bool adventure in new[]{false,true})
                    foreach (string path in WorldFiles(adventure)) Add(path,adventure);
                slots.Sort((a,b)=>File.GetLastWriteTimeUtc(SlotFile(b.path).ReadPath)
                    .CompareTo(File.GetLastWriteTimeUtc(SlotFile(a.path).ReadPath)));
            }
            catch (Exception e) { Debug.LogWarning(e); worldError="Impossible de lire la liste des mondes."; }
        }

        void OpenSlot(int index)
        {
            var entry=slots[index];
            if (Path.GetFullPath(entry.path)==Path.GetFullPath(save.PathName) && hasSave) { Play(); return; }
            var file=SlotFile(entry.path);
            var data=file.Load();
            if (data==null) { worldError="Sauvegarde inaccessible."; return; }
            if (SwitchWorld(file,data,entry.adventure)) Play();
            else worldError=save.Error;
        }

        void WorldsInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { if (previewMenu) previewMenu=false; else mode=ScreenMode.Title; return; }
#if UNITY_EDITOR
            if (mode==ScreenMode.Library && Input.GetKeyDown(KeyCode.F6)) { previewMenu=!previewMenu; return; }
            if (mode==ScreenMode.Library && Input.GetKeyDown(KeyCode.F7)) { StartChampions(habitats:true); return; }
            if (mode==ScreenMode.Library && Input.GetKeyDown(KeyCode.F9)) { StartChampions(cities:true); return; }
            if (mode==ScreenMode.Library && Input.GetKeyDown(KeyCode.F8)) { StartChampions(true); return; }
#endif
            if (Input.GetMouseButtonUp(0))
            {
                var point=overlay.ToUI(Input.mousePosition);
                if (mode==ScreenMode.Create)
                {
                    if (new Rect(mid-290,241,580,59).Contains(point)) { editSeed=false; return; }
                    if (new Rect(mid-290,335,580,43).Contains(point)) { editSeed=true; return; }
                }
                ClickMenu(point); return;
            }
            if (mode!=ScreenMode.Create) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { CreateSlot(); return; }
            if (Input.GetKeyDown(KeyCode.Tab)) editSeed=!editSeed;
            foreach (char ch in Input.inputString)
            {
                if (editSeed)
                {
                    if (ch=='\b') { if (seedDraft.Length>0) seedDraft=seedDraft.Substring(0,seedDraft.Length-1); }
                    else if (seedDraft.Length<11 && (ch>='0' && ch<='9' || ch=='-' && seedDraft.Length==0)) seedDraft+=ch;
                }
                else if (ch=='\b') { if (worldDraft.Length>0) worldDraft=worldDraft.Substring(0,worldDraft.Length-1); }
                else if (worldDraft.Length<18 && (char.IsLetterOrDigit(ch) || " -'’".Contains(ch))) worldDraft+=ch;
            }
        }

        void DrawCreate()
        {
            Frame(mid-337,115,674,490,Ink);
            Frame(mid-333,119,666,482,RGB(0x152d41));
            Star(mid-289,161,8,Gold);
            Text(mid-265,160,"NOUVELLE PARTIE",26,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid+162,142,133,37),"Retour",MenuAction.Title);
            Text(mid-290,218,"NOM DU MONDE",16,Mint,TextAnchor.MiddleLeft);
            Frame(mid-290,241,580,59,Ink);
            Text(mid-274,270,worldDraft==""?"Tape un nom ou laisse le jeu choisir…":worldDraft+(editSeed?"":"|"),20,
                worldDraft==""?Soft:Cream,TextAnchor.MiddleLeft);
            Text(mid-290,319,"GRAINE (facultative)   •   Tab pour changer de champ",15,Mint,TextAnchor.MiddleLeft);
            Frame(mid-290,335,580,43,editSeed?RGB(0x36546b):Ink);
            Text(mid-274,356,seedDraft==""?"Aléatoire":seedDraft+(editSeed?"|":""),18,Cream,TextAnchor.MiddleLeft);
            for (int i=0;i<2;i++)
            {
                var bounds=new Rect(mid-290+i*296,392,284,43);
                bool selected=createAdventure==(i==1);
                Frame(bounds.x,bounds.y,284,43,selected?Gold:RGB(bounds.Contains(overlay.Pointer)?0x477798:0x28485f));
                buttons.Add((bounds,MenuAction.SelectMode,i));
                Text(bounds.center.x,bounds.center.y,i==1?"AVENTURE":"CRÉATIF",19,selected?Ink:Cream);
            }
            Text(mid,454,createAdventure?"Pars sans matériel et retrouve les trois trésors du Val.":"Ressources illimitées et tous les outils dès le départ.",17,Cream);
            Text(mid,480,"Monde procédural   •   Sauvegarde indépendante",15,Soft);
            CraftButton(new Rect(mid-193,505,386,48),"CRÉER MON MONDE",MenuAction.CreateSlot,true,true);
            if (worldError!=null) Text(mid,578,worldError,15,Coral);
        }

        void DrawLibrary()
        {
#if UNITY_EDITOR
            if (previewMenu) { DrawFlightTests(); return; }
#endif
            float x=mid-376;
            Frame(mid-408,56,816,609,Ink);
            Frame(mid-404,60,808,601,RGB(0x152d41));
            Star(x+12,98,8,Gold);
            Text(x+36,97,"MES MONDES",26,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid-175,78,196,39),"14 champions",MenuAction.ChampionStart,true,true);
            CraftButton(new Rect(mid+29,78,214,39),"Nouvelle partie",MenuAction.NewWorld,true,true);
            CraftButton(new Rect(mid+254,78,122,39),"Retour",MenuAction.Title);
            if (slots.Count==0) Text(mid,343,"Crée ton premier monde pour commencer !",20,Soft);
            for (int i=0;i<PerPage && i+pageNumber*PerPage<slots.Count;i++)
            {
                int id=i+pageNumber*PerPage;
                var entry=slots[id];
                float y=140+i*87;
                var row=new Rect(x,y,752,77);
                Frame(x,y,752,77,RGB(row.Contains(overlay.Pointer)?0x36546b:0x0e2234));
                buttons.Add((row,MenuAction.OpenSlot,id));
                overlay.Rectangle(new Rect(x+14,y+16,44,44),icons[(int)(entry.adventure?Block.Chest:Block.Meadow)-1],Color.white);
                Text(x+76,y+24,entry.title,19,Cream,TextAnchor.MiddleLeft);
                Text(x+76,y+53,(entry.adventure?"Aventure":"Créatif")+SeedLabel(entry.seed),15,Soft,TextAnchor.MiddleLeft);
                Text(x+594,y+38,entry.date,15,Soft,TextAnchor.MiddleRight);
                Frame(x+612,y+17,125,43,Mint);
                Text(x+675,y+38,"Jouer",17,Ink);
            }
            CraftButton(new Rect(x,594,148,40),"Précédent",MenuAction.PreviousPage,pageNumber>0);
            CraftButton(new Rect(mid+228,594,148,40),"Suivant",MenuAction.NextPage,(pageNumber+1)*PerPage<slots.Count);
#if UNITY_EDITOR
            Text(mid,586,worldError ?? $"Page {pageNumber+1} / {Math.Max(1,(slots.Count+4)/5)}",14,worldError!=null?Coral:Soft);
            CraftButton(new Rect(mid-220,601,96,36),"Îles [F6]",MenuAction.PreviewList);
            CraftButton(new Rect(mid-119,601,120,36),"Habitats [F7]",MenuAction.HabitatSample,true,true);
            CraftButton(new Rect(mid+6,601,100,36),"Envol [F8]",MenuAction.PreviewSeven);
            CraftButton(new Rect(mid+111,601,109,36),"Cités [F9]",MenuAction.TownSample,true,true);
#else
            Text(mid,614,worldError ?? $"Page {pageNumber+1} / {Math.Max(1,(slots.Count+4)/5)}",16,worldError!=null?Coral:Soft);
#endif
        }
    }
}
