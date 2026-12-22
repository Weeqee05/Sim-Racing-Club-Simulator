using System.IO;
namespace Club.Tests
{
    public class SessionChecks
    {
        static void Check(bool ok) { if (!ok) throw new System.Exception("Session invariant"); }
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
