using System;
using System.Collections.Generic;

namespace Club
{
    public enum VisitStage { Walking, Driving }

    [Serializable]
    public sealed class Visit
    {
        public int station;
        public VisitStage stage;
        public float remaining;
    }

    public sealed partial class ClubState
    {
        public const int Fee = 100;
        public const float SessionLength = 30f;
        public int paidVisits;
        public List<Visit> visits = new List<Visit>();

        public bool IsBusy(int index) => visits.Exists(v => v.station == index);

        public bool TryCheckIn(int index)
        {
            if (index < 0 || index >= stations.Count || IsBusy(index)
                || money > int.MaxValue - Fee) return false;
            visits.Add(new Visit {station = index, remaining = SessionLength});
            paidVisits++;
            money += Fee;
            return true;
        }

        public bool Seat(int index)
        {
            var visit = visits.Find(v => v.station == index);
            if (visit == null || visit.stage != VisitStage.Walking) return false;
            visit.stage = VisitStage.Driving;
            return true;
        }

        public void Advance(float seconds)
        {
            if (seconds <= 0 || float.IsNaN(seconds)) return;
            for (int i = visits.Count-1; i>=0; --i)
            {
                var visit = visits[i];
                if (visit.stage != VisitStage.Driving) continue;
                visit.remaining -= seconds;
                if (visit.remaining <= 0) visits.RemoveAt(i);
            }
        }

        bool ValidVisits()
        {
            if (visits == null || paidVisits < visits.Count || visits.Count > stations.Count ||
                (stations.Count == 0 && paidVisits != 0)) return false;
            var occupied = new HashSet<int>();
            foreach (var v in visits)
                if (v == null || v.station < 0 || v.station >= stations.Count ||
                    !occupied.Add(v.station) || !(v.remaining > 0 && v.remaining <= SessionLength) ||
                    !Enum.IsDefined(typeof(VisitStage), v.stage)) return false;
            return true;
        }
    }
}
