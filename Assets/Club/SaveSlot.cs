using System;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace Club
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SaveSlot
    {
        static readonly XmlSerializer Format = new XmlSerializer(typeof(ClubState));

        public static void Write(Stream stream, ClubState state)
        {
            if (!state.Valid()) throw new InvalidDataException();
            Format.Serialize(stream, state);
        }

        public static ClubState Read(Stream stream)
        {
            var policy = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null, MaxCharactersInDocument = 32768 };
            using (var reader = XmlReader.Create(stream, policy))
            {
                var state = (ClubState)Format.Deserialize(reader);
                if (state == null || !state.Valid()) throw new InvalidDataException();
                // Freeze legacy receipts while a pending upgrade still uses S1.
                foreach(var visit in state.visits)
                    if(visit.charged==0) visit.charged=state.ChargedRate(visit);
                return state;
            }
        }

        public static void Store(string path, ClubState state)
        {
            // Validate and serialize before touching the slot or its previous generation.
            using var payload = new MemoryStream();
            Write(payload, state);
            var staging = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            using (var file = new FileStream(staging, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                payload.WriteTo(file);
                file.Flush(true);
            }
            if (File.Exists(path)) File.Replace(staging, path, path + ".bak");
            else File.Move(staging, path);
        }

        public static ClubState Load(string path)
        {
            using (var file = File.OpenRead(path)) return Read(file);
        }
    }
}
