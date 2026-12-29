using System;
using System.IO;
using UnityEngine;

namespace Club
{
    [Serializable]
    internal sealed class ClubPreferences
    {
        public int version, music, effects, sensitivity, quality, fps, width, height;
        public bool fullscreen;

        public ClubPreferences(int music,int effects,int sensitivity,Vector2Int size,bool fullscreen,int quality,int fps)
        {
            version=1;
            this.music=music; this.effects=effects; this.sensitivity=sensitivity;
            width=size.x; height=size.y;
            this.fullscreen=fullscreen; this.quality=quality; this.fps=fps;
        }

        public Vector2Int Size => new Vector2Int(width,height);
        public bool Valid => version==1 && music>=0 && music<=100 && effects>=0 && effects<=100 &&
            sensitivity>=25 && sensitivity<=200 && quality>=0 && quality<=2 && width>0 && height>0 &&
            (fps==0 || fps==60 || fps==100 || fps==120);

        public static ClubPreferences Read(string path,Vector2Int[] modes)
        {
            foreach(string file in new[]{path,path+".bak"})
            {
                try
                {
                    var info=new FileInfo(file);
                    if(!info.Exists || info.Length>4096) continue;
                    var value=JsonUtility.FromJson<ClubPreferences>(File.ReadAllText(file));
                    if(value==null || !value.Valid) continue;
                    if(Array.IndexOf(modes,value.Size)<0)
                    {
                        value.width=modes[0].x;
                        value.height=modes[0].y;
                        value.fullscreen=false;
                    }
                    return value;
                }
                catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is ArgumentException) {}
            }
            return new ClubPreferences(35,80,100,modes[modes.Length-1],true,2,120);
        }

        public void Save(string path)
        {
            if(!Valid) throw new InvalidDataException();
            string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                File.WriteAllText(tmp,JsonUtility.ToJson(this,true));
                if(File.Exists(path)) File.Replace(tmp,path,path+".bak");
                else File.Move(tmp,path);
            }
            finally { if(File.Exists(tmp)) File.Delete(tmp); }
        }
    }
}
