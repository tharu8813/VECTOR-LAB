using System;
using System.Globalization;
using System.IO;

namespace VectorLab.Game.Menu
{
    // The settings file on disk. Loading always gives usable settings. A file
    // that could not be read in full is copied aside before anything replaces it.
    public sealed class GameSettingsStore
    {
        public const string FileName="settings.json";
        public readonly string FilePath;
        public string BackupPath { get; private set; }
        // Null when all is well, otherwise what happened, for the log.
        public string Message { get; private set; }
        // True when there was no file: nobody has chosen anything yet.
        public bool First { get; private set; }
        private bool backupNeeded;
        public GameSettingsStore(string folder){FilePath=Path.Combine(folder,FileName);}
        public GameSettings Load()
        {
            Message=null;backupNeeded=First=false;BackupPath=null;
            string text;
            try
            {
                if(!File.Exists(FilePath)){First=true;return new GameSettings();}
                text=File.ReadAllText(FilePath);
            }
            catch(Exception e)
            {
                // Perhaps only in use by another program: keep it and try again when saving.
                backupNeeded=true;Message="Settings could not be read: "+e.Message;return new GameSettings();
            }
            var source=GameSettings.Decode(text,out var settings);
            if(source==GameSettings.Source.Current||source==GameSettings.Source.Older)return settings;
            backupNeeded=true;Message="Settings file "+source;
            try{Backup();}
            catch(Exception e){Message+="; no backup yet: "+e.Message;}
            return settings;
        }
        private void Backup()
        {
            if(!backupNeeded)return;
            if(File.Exists(FilePath))
            {
                string stem=Path.ChangeExtension(FilePath,null)+".backup-"+DateTime.Now.ToString("yyyyMMdd-HHmmss",CultureInfo.InvariantCulture);
                string path=stem+".json";
                for(int i=2;File.Exists(path);i++)path=stem+"-"+i.ToString(CultureInfo.InvariantCulture)+".json";
                File.Copy(FilePath,path);
                BackupPath=path;Message+="; kept as "+path;
            }
            backupNeeded=false;
        }
        // Written beside the old file first, so a crash cannot leave half a file.
        public bool Save(GameSettings settings)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FilePath)));
                Backup();
                string temporary=FilePath+".tmp";
                File.WriteAllText(temporary,settings.Encode());
                if(File.Exists(FilePath))File.Replace(temporary,FilePath,null);
                else File.Move(temporary,FilePath);
                return true;
            }
            catch(Exception e){Message="Settings could not be saved: "+e.Message;return false;}
        }
    }
}
