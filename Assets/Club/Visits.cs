using System;
using System.Collections.Generic;

namespace Club
{
    public enum VisitStage { Walking, Driving }

    [Serializable]
    public sealed class Visit
    {
        public int station;
        public int appearance=-1; // v1 saves without an identity use the original arrival order.
        public VisitStage stage;
        public float remaining;
    }

    // A preference can be flexible. A spending cap and a hardware requirement cannot.
    public readonly struct GuestRequest
    {
        public readonly int preference, budget;
        public readonly bool needsDirect;
        public GuestRequest(int preference,int budget,bool needsDirect=false)
        {
            this.preference=preference;
            this.budget=budget;
            this.needsDirect=needsDirect;
        }

        public bool Accepts(int fee) => fee<=budget && (!needsDirect || fee==ClubState.DirectFee);
    }

    public sealed partial class ClubState
    {
        public const int Fee = 100, DirectFee = 175;
        public const float SessionLength = 30f;
        public int paidVisits, premiumVisits;

        // Existing v1 clubs are open on day one. Snapshots keep the all-time ledger
        // intact, including refunds against equipment bought on a previous day.
        public int completedDays, startPaid, startPremium, startEquipment;
        public long startLost;
        public bool closed;
        public int Day => completedDays+1;
        // Regulars arrive sooner when another rig is free. Only past shifts count.
        public float AdmissionDelaySeconds => 7f - Math.Min(3, startPaid / 3);
        public int TodaySessions => paidVisits-startPaid;
        public int TodayDirect => premiumVisits-startPremium;
        public long TodayLost => Walkouts-startLost;
        public long TodayRevenue => (long)(TodaySessions-TodayDirect)*Fee+(long)TodayDirect*DirectFee;
        public int TodayCost => EquipmentPaid-startEquipment;
        public long TodayNet => TodayRevenue-TodayCost;
        public bool StartNextDay()
        {
            if(!closed || visits.Count!=0 || completedDays>=int.MaxValue-1) return false;
            startPaid=paidVisits;
            startPremium=premiumVisits;
            startEquipment=EquipmentPaid;
            startLost=Walkouts;
            completedDays++;
            closed=false;
            return true;
        }

        public bool EndAdmissions()
        {
            if(closed) return false;
            closed=true;
            return true;
        }

        bool ValidDay()
        {
            if(completedDays<0 || completedDays==int.MaxValue || startPaid<0 || startPaid>paidVisits ||
                startPremium<0 || startPremium>startPaid || startPremium>premiumVisits ||
                TodayDirect>TodaySessions || TodaySessions<visits.Count || startLost<0 ||
                startLost>Walkouts || startLost>startPaid || startEquipment<0) return false;
            if(completedDays==0 && (startPaid!=0 || startEquipment!=0)) return false;
            long opening=Budget+(long)(startPaid-startPremium)*Fee+(long)startPremium*DirectFee-startEquipment;
            return opening>=0 && opening<=int.MaxValue;
        }
        // Missing counters in v1 saves default to zero. A walkout advances demand
        // once, but never affects the paid session ledger or the bank balance.
        public int overBudget, missingDirect;
        public long Walkouts => (long)overBudget+missingDirect;
        public GuestRequest NextGuest => ((paidVisits+Walkouts)%6) switch
        {
            2 => new GuestRequest(DirectFee,DirectFee),
            3 => new GuestRequest(Fee,Fee),
            5 => new GuestRequest(DirectFee,DirectFee,true),
            _ => new GuestRequest(Fee,DirectFee)
        };
        public int Rate(int index) => stations[index].equipment == Equipment.DirectDrive ? DirectFee : Fee;
        public List<Visit> visits = new List<Visit>();

        public bool IsBusy(int index) => visits.Exists(v => v.station == index);

        public int NextAppearance => (int)((paidVisits+Walkouts)%3);

        public bool Available(int index) => index>=0 && index<stations.Count &&
            !stations[index].NeedsCleaning && !IsBusy(index);

        public bool HasAvailableRig()
        {
            for(int i=0;i<stations.Count;i++) if(Available(i)) return true;
            return false;
        }

        public bool Clean(int index)
        {
            if(index<0 || index>=stations.Count || !stations[index].NeedsCleaning || IsBusy(index)) return false;
            var rig=stations[index];
            rig.sessionsSinceClean=0;
            stations[index]=rig;
            return true;
        }

        public bool TryCheckIn(int index)
        {
            if (closed || !Available(index)) return false;
            int fee = Rate(index);
            if (money > int.MaxValue - fee) return false;
            visits.Add(new Visit {station = index, appearance=NextAppearance, remaining = SessionLength});
            paidVisits++;
            if (fee == DirectFee) premiumVisits++;
            money += fee;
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
                if (visit.remaining > 0) continue;
                visits.RemoveAt(i);
                var rig=stations[visit.station];
                rig.sessionsSinceClean++;
                stations[visit.station]=rig;
                if (stations[visit.station].equipment == Equipment.Pending)
                    SetEquipment(visit.station, Equipment.DirectDrive);
            }
        }

        bool ValidVisits()
        {
            if (overBudget<0 || missingDirect<0 || Walkouts>paidVisits ||
                visits == null || paidVisits < visits.Count || visits.Count > stations.Count || !ValidDay() ||
                (stations.Count == 0 && paidVisits != 0)) return false;
            int activePremium = 0;
            var occupied = new HashSet<int>();
            foreach (var v in visits)
            {
                if (v == null || v.appearance < -1 || v.appearance > 2 || v.station < 0 || v.station >= stations.Count ||
                    !occupied.Add(v.station) || !(v.remaining > 0 && v.remaining <= SessionLength) ||
                    !Enum.IsDefined(typeof(VisitStage), v.stage)) return false;
                if (stations[v.station].equipment == Equipment.DirectDrive) activePremium++;
            }
            return activePremium <= premiumVisits && visits.Count - activePremium <= paidVisits - premiumVisits;
        }
    }
}
