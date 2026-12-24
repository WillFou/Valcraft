using System;
using System.IO;
using UnityEngine;

namespace Valcraft
{
    public sealed class LocalSave
    {
        readonly string file,source;
        public string ReadPath => File.Exists(file) || source==null ? file : source;
        public string PathName => file;
        public string Error { get; private set; }
        public bool Exists => File.Exists(ReadPath);

        public LocalSave(string path,string previous=null) { file=path; source=previous; }

        public Progress Load()
        {
            if (!Exists) return null;
            try
            {
                Progress progress=JsonUtility.FromJson<Progress>(File.ReadAllText(ReadPath));
                SaveUpgrade.ReadWorld(progress);
                return progress;
            }
            catch (Exception ex)
            {
                Error="Sauvegarde illisible • session temporaire";
                Debug.LogWarning(ex);
                return null;
            }
        }

        public bool Write(Progress progress, Valley world)
        {
            if (Error!=null && Error!="Échec de la sauvegarde") return false;
            try
            {
                string parent=Path.GetDirectoryName(file);
                if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                if (progress.atlas!=null) progress.explored=progress.atlas.Pack();
                progress.version=Valley.GenerationVersion;
                progress.worldSeed=world.Seed;
                progress.changes=world.Changes();
                progress.chests=world.Chests;
                File.WriteAllText(file+".tmp",JsonUtility.ToJson(progress));
                if (File.Exists(file)) File.Replace(file+".tmp",file,file+".bak");
                else File.Move(file+".tmp",file);
                Error=null;
                return true;
            }
            catch (Exception ex)
            {
                Error="Échec de la sauvegarde";
                Debug.LogWarning(ex);
                return false;
            }
        }
    }
}
