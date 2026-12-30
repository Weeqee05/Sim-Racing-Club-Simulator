using System;
using System.IO;
namespace Club
{
    public class LoopChecks
    {
        static void Expect(bool ok, string detail)
        {
            if (!ok) throw new Exception(detail);
        }

        static ClubState Reload(ClubState state)
        {
            using (var stream = new MemoryStream())
            {
                SaveSlot.Write(stream, state);
                stream.Position = 0;
                var copy = SaveSlot.Read(stream);
                Expect(copy.delivery == state.delivery && copy.money == state.money &&
                    copy.stations.Count == state.stations.Count, "Restore");
                for (int i = 0; i < state.stations.Count; i++)
                    Expect(copy.stations[i].Equals(state.stations[i]), "Position and angle");
                return copy;
            }
        }

        [NUnit.Framework.Test]
        public void CompleteLoopAndRejectInvalidState() => Run();

        public static string Run()
        {
            var first = new Station(1, 0, 0);
            var second = new Station(9, 1, 1);
            var s = Reload(new ClubState { version=1, money=ClubState.Budget });
            Expect(s.money == 5000 && !s.Receive() && !s.Unpack() && !s.Place(first), "Initial");
            Expect(s.Order() && !s.Order() && s.money == 3000 && !s.Unpack(), "Payment");
            s = Reload(s);
            Expect(s.Receive() && !s.Receive() && !s.Order(), "Delivery");
            s = Reload(s);
            Expect(s.Unpack() && !s.Unpack() && !s.Order(), "Unpacking");
            s = Reload(s);
            Expect(!s.Place(new Station(-8, 0, 0)) && !s.Place(new Station(3, -4, 0))
                && !s.Place(new Station(int.MaxValue, 1, 1)), "Hall");
            Expect(s.Place(first) && !s.Place(first), "First installation");
            s = Reload(s);
            Expect(s.Order() && s.Receive() && s.Unpack(), "Second kit");
            Expect(!s.Place(first) && !s.Place(new Station(6, 0, 1)), "Occupied");
            Expect(s.Place(second) && !s.Order() && s.money == 1000, "No overdraft");
            s = Reload(s);
            s.stations[1] = first;
            Expect(!s.Valid(), "Overlapping save");
            s.stations[1] = second;
            s.money = -1;
            Expect(!s.Valid(), "Invalid funds");
            s.money = 1000;
            s.version = 2;
            Expect(!s.Valid(), "Version");
            return "PASS: two installations, balance 1000, six XML round trips, invalid actions and corrupt state rejected";
        }
    }
}
