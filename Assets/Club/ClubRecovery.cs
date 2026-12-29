using System;
using System.IO;
using System.Xml;

namespace Club
{
    public static class ClubRecovery
    {
        static string Auto(string slot)
        {
            if(string.IsNullOrWhiteSpace(slot)) throw new ArgumentException("Missing save path", nameof(slot));
            return slot+".auto";
        }

        // SaveSlot handles validation, atomic replacement and the auto backup.
        public static void Store(string slot, ClubState state) => SaveSlot.Store(Auto(slot),state);

        static string[] Candidates(string slot)
        {
            string auto=Auto(slot);
            // Earlier entries win equal timestamps. Prefer the manual lineage.
            return new[] {slot,slot+".bak",auto,auto+".bak"};
        }

        public static bool HasAny(string slot) => Array.Exists(Candidates(slot),File.Exists);

        public static bool Available(string slot) => Find(slot,true)!=null;

        public static ClubState Resume(string slot) => Find(slot,false)
            ?? throw new InvalidDataException("No valid club save found.");

        static ClubState Find(string slot,bool firstValid)
        {
            ClubState result=null;
            DateTime newest=DateTime.MinValue;
            foreach(string path in Candidates(slot))
            {
                if(!File.Exists(path)) continue;
                try
                {
                    var modified=File.GetLastWriteTimeUtc(path);
                    if(result!=null && modified<=newest) continue;
                    var state=SaveSlot.Load(path);
                    if(firstValid) return state;
                    result=state;
                    newest=modified;
                }
                catch(Exception e) when(e is IOException || e is UnauthorizedAccessException ||
                    e is InvalidDataException || e is InvalidOperationException || e is XmlException ||
                    e is OverflowException)
                {
                    // A broken or locked generation must not hide another valid one.
                }
            }
            return result;
        }
    }
}
