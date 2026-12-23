using System.IO;
namespace Club.Tests
{
    public class SessionChecks
    {
        static void Check(bool ok) { if (!ok) throw new System.Exception("Session invariant"); }
        [NUnit.Framework.Test]
        public void RequestWaitsForCompleteUnlockedToken()
        {
            string path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, "bad");
                Check(!ClubTestRunner.TryReadRequest(path, out _));
                ClubTestRunner.Publish(path);
                using (File.Open(path, FileMode.Open, FileAccess.Write, FileShare.None))
                    Check(!ClubTestRunner.TryReadRequest(path, out _));
                Check(ClubTestRunner.TryReadRequest(path, out var first));
                ClubTestRunner.Publish(path);
                Check(ClubTestRunner.TryReadRequest(path, out var second) && second != first);
                File.SetLastWriteTimeUtc(path, System.DateTime.UtcNow.AddMinutes(-11));
                Check(!ClubTestRunner.TryReadRequest(path, out _));
            }
            finally { File.Delete(path); }
        }

        [NUnit.Framework.Test]
        public void EquipmentAndLegacyOrders()
        {
            const string old="<ClubState><version>1</version><money>3000</money>"+
                "<delivery>InTransit</delivery><stations/><paidVisits>0</paidVisits><visits/></ClubState>";
            using (var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(old)))
            {
                var state=SaveSlot.Read(stream);
                Check(state.Receive() && state.Unpack());
                var spot=new Station(1,0,0);
                var hacked=spot;
                hacked.equipment=Equipment.DirectDrive;
                Check(!state.Place(hacked) && state.Place(spot));
                Check(state.Rate(0)==100 && !state.Upgrade(-1) && !state.Upgrade(1));
                Check(state.Upgrade(0) && !state.Upgrade(0) && !state.CanOrder && state.money==1200);
                Check(state.TryCheckIn(0) && !state.TryCheckIn(0) && state.money==1375 && state.Valid());
                state.premiumVisits=0;
                Check(!state.Valid());
            }
            var two=ClubState.NewGame();
            foreach(int x in new[]{1,9})
                Check(two.Order() && two.Receive() && two.Unpack() && two.Place(new Station(x,0,0)));
            Check(!two.Upgrade(0) && two.money==1000);
            Check(two.TryCheckIn(0) && two.TryCheckIn(1) && two.money==1200 && two.Valid());
        }

        [NUnit.Framework.Test]
        public void PaymentIsUniqueAndTimed()
        {
            var state=ClubState.NewGame();
            Check(!state.TryCheckIn(0));
            Check(state.Order() && state.Receive() && state.Unpack() && state.Place(new Station(1,0,0)));
            Check(state.TryCheckIn(0) && !state.TryCheckIn(0) && state.money == 3100);
            state.Advance(60);
            Check(state.IsBusy(0) && state.Seat(0) && !state.Seat(0));
            state.Advance(11);
            using (var stream = new MemoryStream())
            {
                SaveSlot.Write(stream,state);
                stream.Position = 0;
                state = SaveSlot.Read(stream);
            }
            Check(state.IsBusy(0) && !state.TryCheckIn(0) && state.visits[0].remaining == 19);
            state.Advance(19);
            Check(!state.IsBusy(0) && state.money == 3100 && state.TryCheckIn(0) && state.money == 3200);
            state.visits.Add(state.visits[0]);
            Check(!state.Valid());
        }
    }
}
