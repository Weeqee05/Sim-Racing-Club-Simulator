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
        public int charged; // Zero in legacy XML: the original fixed rate for this rig.
        public bool budgetRig;
        public bool telemetryPaid;
        public int coffeePaid;
        public long coffeeGuest;
        public long telemetryGuest; // One-based arrival number to check the original budget on reload.
        public int standardAlternative=ClubState.Fee;
    }

    // Only count deviations from the original fixed rates. A legacy ledger with
    // no such counters therefore has the correct revenue, even across shifts.
    [Serializable]
    public struct PriceBands
    {
        public int discounted, raised;
        internal void Record(int rate,int normal)
        {
            if(rate<normal) discounted++;
            if(rate>normal) raised++;
        }

        internal bool Fits(int count) => discounted>=0 && raised>=0 && (long)discounted+raised<=count;
        internal PriceBands Except(PriceBands other) => new PriceBands
        {
            discounted=discounted-other.discounted, raised=raised-other.raised
        };
        internal long StandardDelta => raised*20L-discounted*10L;
        internal long PremiumDelta => (raised-(long)discounted)*25;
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

        public bool PrefersDirect => preference==ClubState.DirectFee;
        public bool Accepts(int fee,bool direct) => fee<=budget && (!needsDirect || direct);
        public bool Accepts(int fee) => Accepts(fee,ClubState.IsPremiumPrice(fee));
    }

    public sealed partial class ClubState
    {
        public const int Fee = 100, DirectFee = 175;
        public const float SessionLength = 30f;
        public int paidVisits, premiumVisits;
        public int budgetSessions, startBudget;
        public int BudgetVisits => budgetSessions;
        public int TodayBudgetVisits => budgetSessions-startBudget;
        public long BudgetRevenue => (long)BudgetVisits*BudgetRigFee;
        public long TodayBudgetRevenue => (long)TodayBudgetVisits*BudgetRigFee;
        public int telemetrySales, startTelemetrySales;
        public long TelemetryRevenue => (long)telemetrySales*TelemetryFee;
        public long TodayTelemetryRevenue => (long)(telemetrySales-startTelemetrySales)*TelemetryFee;
        public int standardTariff=Fee, premiumTariff=DirectFee;
        public int StandardPrice => standardTariff;
        public int PremiumPrice => premiumTariff;
        public PriceBands standardSales, premiumSales, startStandardSales, startPremiumSales;
        // What the S1 would have cost when each D1 guest paid.
        public PriceBands directAlternatives;
        static bool IsStandardPrice(int price) => price==90 || price==Fee || price==120;
        internal static bool IsPremiumPrice(int price) => price==150 || price==DirectFee || price==200;

        public bool SetPrices(int standard,int premium)
        {
            if(!IsStandardPrice(standard) || !IsPremiumPrice(premium)) return false;
            standardTariff=standard;
            premiumTariff=premium;
            return true;
        }

        // Existing v1 clubs are open on day one. Snapshots keep the all-time ledger
        // intact, including refunds against equipment bought on a previous day.
        public int completedDays, startPaid, startPremium, startEquipment;
        public long startLost;
        public bool closed;
        // An unpaid person at reception always corresponds to NextGuest.
        // Older XML defaults to an empty queue. Never store a second receipt.
        public bool waitingAtDesk;
        public int agreedDeskPrice; // v1: zero unless this waiting guest has a price ceiling.
        public int AgreedDeskPrice => agreedDeskPrice;
        internal const float DecisionSeconds=12;
        public float deskDecisionElapsed; // Absent in older saves. Only time with a sellable seat counts.
        // Subset of today's base receipts, not a second source of revenue.
        public int matchedStandard, matchedDirect;
        public long MatchedTakings => (long)matchedStandard*Fee+(long)matchedDirect*DirectFee;
        public int Day => completedDays+1;

        // Legacy slots default to zero paid shifts. Keep the active contract
        // until the next opening, even while the last drivers finish.
        public const int AttendantWage=150;
        public int priorAttendantShifts, servicesThisShift;
        public bool attendantOnDuty;
        public bool AttendantHired => attendantOnDuty;
        public bool CanHireAttendant => !closed && !AttendantHired && stations.Count>0 && money>=AttendantWage;
        public int TodayServices => servicesThisShift;
        public const int BaristaWage=48, BaristaUnlock=3;
        public int priorBaristaShifts;
        public bool baristaOnDuty;
        public bool BaristaHired => baristaOnDuty;
        public bool CanHireBarista => !closed && !BaristaHired && CoffeeInstalled &&
            WindowSold>=BaristaUnlock && money>=BaristaWage;

        public int AttendantShifts => priorAttendantShifts+(AttendantHired ? 1 : 0);
        public int BaristaShifts => priorBaristaShifts+(BaristaHired ? 1 : 0);
        public int TodayWages => (AttendantHired ? AttendantWage : 0)+(BaristaHired ? BaristaWage : 0);
        long PriorWages => (long)priorAttendantShifts*AttendantWage+(long)priorBaristaShifts*BaristaWage;
        public long TotalWages => PriorWages+TodayWages;

        public bool HireBarista()
        {
            if(!CanHireBarista || !SetWindowOpen(true)) return false;
            money-=BaristaWage;
            baristaOnDuty=true;
            return true;
        }

        public bool HireAttendant()
        {
            if(!CanHireAttendant) return false;
            money-=AttendantWage;
            attendantOnDuty=true;
            return true;
        }

        public bool ServiceRig(int index)
        {
            if(!AttendantHired || !Clean(index)) return false;
            servicesThisShift++;
            return true;
        }

        // Regulars arrive sooner when another rig is free. Only past shifts count.
        int DiscountedTiers(int standard,int premium)
        {
            int count=0;
            if(standard<Fee && stations.Exists(s=>s.equipment==Equipment.Standard || s.equipment==Equipment.Pending)) count++;
            if(premium<DirectFee && stations.Exists(s=>s.equipment==Equipment.DirectDrive)) count++;
            return count;
        }
        public int PreviewDelay(int standard,int premium) =>
            Math.Max(2,7-Math.Min(3,startPaid/3)-DiscountedTiers(standard,premium));
        public float AdmissionDelaySeconds => PreviewDelay(StandardPrice,PremiumPrice);
        internal int DepartureDelaySeconds => Math.Max(2,3-DiscountedTiers(StandardPrice,PremiumPrice));
        public int TodaySessions => paidVisits-startPaid;
        public int TodayDirect => premiumVisits-startPremium;
        public long TodayLost => Walkouts-startLost;
        public long TodayStandardRevenue => (long)(TodaySessions-TodayDirect-TodayBudgetVisits)*Fee+standardSales.Except(startStandardSales).StandardDelta;
        public long TodayPremiumRevenue => (long)TodayDirect*DirectFee+premiumSales.Except(startPremiumSales).PremiumDelta;
        public long TodayRevenue => TodayBudgetRevenue+TodayStandardRevenue+TodayPremiumRevenue+TodayTelemetryRevenue+TodayCoffeeRevenue;
        public int TodayCost => EquipmentPaid-startEquipment;
        public long TodayNet => TodayRevenue-TodayCost-TodayWages-TodayExpansionCost-TodayCoffeeSpent;
        public bool StartNextDay()
        {
            if(!closed || visits.Count!=0 || completedDays>=int.MaxValue-1) return false;
            matchedStandard=matchedDirect=0;
            startPaid=paidVisits;
            startBudget=BudgetVisits;
            startPremium=premiumVisits;
            startTelemetrySales=telemetrySales;
            startCoffee=coffee;
            startStandardSales=standardSales;
            startPremiumSales=premiumSales;
            startEquipment=EquipmentPaid;
            startLost=Walkouts;
            if(AttendantHired) priorAttendantShifts++;
            if(BaristaHired) priorBaristaShifts++;
            baristaOnDuty=false;
            baristaCups=default;
            baristaBulkToday=0;
            attendantOnDuty=false;
            servicesThisShift=0;
            completedDays++;
            closed=false;
            return true;
        }

        public bool EndAdmissions()
        {
            if(closed) return false;
            ClearDeskOffer();
            waitingAtDesk=false;
            SetWindowOpen(false);
            closed=true;
            return true;
        }

        bool ValidDay()
        {
            if(waitingAtDesk && (closed || stations.Count==0)) return false;
            if(!(deskDecisionElapsed>=0 && deskDecisionElapsed<DecisionSeconds) ||
                (deskDecisionElapsed>0 && (!waitingAtDesk || agreedDeskPrice!=0))) return false;
            // List prices may have changed. A pending S1 conversion will serve as D1.
            if(agreedDeskPrice!=0 && (!waitingAtDesk || agreedDeskPrice!=NextGuest.budget ||
                !stations.Exists(rig=>agreedDeskPrice switch
                {
                    Fee => rig.equipment==Equipment.Standard,
                    DirectFee => rig.equipment==Equipment.DirectDrive || rig.equipment==Equipment.Pending,
                    _ => false
                }))) return false;
            if(completedDays<0 || completedDays==int.MaxValue || startPaid<0 || startPaid>paidVisits ||
                startPremium<0 || startPremium>startPaid || startPremium>premiumVisits ||
                TodayDirect>TodaySessions || TodaySessions<visits.Count || startLost<0 ||
                startLost>Walkouts || startLost>2L*startPaid || startEquipment<0) return false;
            if(completedDays==0 && (startPaid!=0 || startEquipment!=0)) return false;
            if(startBudget<0 || startBudget>startPaid-startPremium || BudgetVisits<startBudget ||
                TodayBudgetVisits>TodaySessions-TodayDirect || (BudgetVisits>0 && !boughtBudgetRig) ||
                (startBudget>0 && startEquipment<BudgetRigPrice)) return false;
            if(startTelemetrySales<0 || startTelemetrySales>startPaid || telemetrySales<startTelemetrySales ||
                telemetrySales-startTelemetrySales>TodaySessions ||
                (telemetrySales>0 && !stations.Exists(s=>s.telemetry)) ||
                (startTelemetrySales>0 && startEquipment<Price+TelemetryPrice)) return false;
            if(annexDay<0 || annexDay>Day || (Expanded && (paidVisits<VisitsToExpand ||
                !stations.Exists(s=>s.InsideHall)))) return false;
            bool expandedAtOpening=Expanded && annexDay<Day;
            if(expandedAtOpening && (startPaid<VisitsToExpand || startEquipment<FirstRigCost)) return false;
            if(priorAttendantShifts<0 || priorAttendantShifts>completedDays ||
                (priorAttendantShifts>0 && startEquipment<FirstRigCost) || (TotalWages>0 && stations.Count==0) ||
                TodayServices<0 || (!AttendantHired && TodayServices!=0)) return false;
            // Up to one full cleaning interval per rig can carry into this shift.
            int carried=Math.Min(startPaid,stations.Count*Station.CleaningInterval);
            if(TodayServices>(carried+TodaySessions-visits.Count)/Station.CleaningInterval) return false;
            if(!startStandardSales.Fits(startPaid-startPremium-startBudget) || !startPremiumSales.Fits(startPremium)) return false;
            // A full-price $200 D1 leaves no guest with enough for the add-on.
            if(startTelemetrySales>startPaid-startBudget-startPremiumSales.raised) return false;
            var standardDay=standardSales.Except(startStandardSales);
            var premiumDay=premiumSales.Except(startPremiumSales);
            if(matchedStandard<0 || matchedDirect<0 ||
                (long)matchedStandard+standardDay.discounted+standardDay.raised>TodaySessions-TodayDirect-TodayBudgetVisits ||
                (long)matchedDirect+premiumDay.discounted+premiumDay.raised>TodayDirect) return false;
            if(!ValidCoffee() || priorBaristaShifts<0 || priorBaristaShifts>completedDays ||
                (priorBaristaShifts>0 && startCoffee.window.Sold<BaristaUnlock) || !ValidBaristaSales()) return false;
            long opening=StartingFunds+startCoffee.Revenue-startCoffee.Spent+(long)startBudget*BudgetRigFee
                +(long)(startPaid-startPremium-startBudget)*Fee+startStandardSales.StandardDelta
                +(long)startPremium*DirectFee+startPremiumSales.PremiumDelta-startEquipment
                +(long)startTelemetrySales*TelemetryFee-PriorWages
                -(expandedAtOpening ? AnnexPrice : 0);
            return opening>=0 && opening<=int.MaxValue;
        }
        // Missing counters in v1 saves default to zero. A walkout advances demand
        // once, but never affects the paid session ledger or the bank balance.
        public int overBudget, missingDirect;
        public long Walkouts => (long)overBudget+missingDirect;
        public GuestRequest NextGuest => GuestAt(paidVisits+Walkouts);
        static int DrinkLimit(long ordinal) => (ordinal%6) switch
        {
            0 or 5 => 16,
            1 or 4 => 12,
            _ => 8
        };
        internal const int DemandCycle=6;
        static GuestRequest GuestAt(long ordinal) => (ordinal%DemandCycle) switch
        {
            0 => new GuestRequest(Fee,200),
            2 => new GuestRequest(DirectFee,200),
            3 => new GuestRequest(Fee,Fee),
            5 => new GuestRequest(DirectFee,200,true),
            _ => new GuestRequest(Fee,DirectFee)
        };

        // One always-ready rig serving the same arrivals. Optional sales and
        // spillover to other equipment are deliberately outside this comparison.
        internal int EligibleGuests(int price,bool direct)
        {
            long next=paidVisits+Walkouts;
            int count=0;
            for(int i=0;i<DemandCycle;i++)
                if(GuestAt(next+i).Accepts(price,direct)) count++;
            return count;
        }

        // One cycle at the proposed prices with each rig ready for every arrival.
        // This is a price comparison, not a prediction of visits per minute.
        internal (int sessions,int receipts,int offers,int extra,int timing) PreviewFloor(int standard,int premium)
        {
            int sessions=0,receipts=0,offers=0,extra=0,timing=0;
            for(int n=0;n<DemandCycle;n++)
            {
                var guest=GuestAt(paidVisits+Walkouts+n);
                int best=int.MaxValue, fare=0, surcharge=0;
                bool canMatch=false;
                foreach(var rig in stations)
                {
                    // An upgrade in progress is complete when this seat becomes free.
                    bool direct=rig.equipment==Equipment.DirectDrive || rig.equipment==Equipment.Pending;
                    bool basic=rig.equipment==Equipment.Budget;
                    int price=basic ? BudgetRigFee : direct ? premium : standard;
                    if(!guest.Accepts(price,direct))
                    {
                        if(!basic && guest.budget==(direct ? DirectFee : Fee) &&
                            guest.Accepts(guest.budget,direct)) canMatch=true;
                        continue;
                    }
                    bool timed=rig.telemetry && price+TelemetryFee<=guest.budget;
                    int priority=RigPriority(guest,basic,direct,timed);
                    if(priority>=best) continue;
                    best=priority;
                    fare=price;
                    surcharge=timed ? TelemetryFee : 0;
                }
                if(fare>0)
                {
                    sessions++;
                    receipts+=fare+surcharge;
                    timing+=surcharge;
                }
                else if(canMatch && pace==ClubPace.Standard)
                {
                    offers++;
                    extra+=guest.budget;
                }
            }
            return (sessions,receipts,offers,extra,timing);
        }

        internal static int RigPriority(GuestRequest guest,bool basic,bool direct,bool timed) =>
            basic ? 4 : (direct==guest.PrefersDirect ? 0 : 2)+(timed ? 0 : 1);

        public int ProjectedRigRevenue(bool desk)
        {
            int price=desk ? BudgetRigFee : StandardPrice;
            return price*EligibleGuests(price,false);
        }

        internal int ProjectedDirectRevenue => PremiumPrice*EligibleGuests(PremiumPrice,true);
        public int BudgetPaybackGroups => Payback(BudgetUpgradePrice,ProjectedRigRevenue(false)-ProjectedRigRevenue(true));
        internal int DirectPaybackGroups => Payback(UpgradePrice,ProjectedDirectRevenue-ProjectedRigRevenue(false));
        static int Payback(int cost,int gain) => gain>0 ? (cost+gain-1)/gain : 0;

        public bool IsDirect(int index) => stations[index].equipment==Equipment.DirectDrive;
        public int Rate(int index) => IsBudgetRig(index) ? BudgetRigFee : IsDirect(index) ? PremiumPrice : StandardPrice;
        int BaseReceipt(Visit visit) => visit.charged!=0 ? visit.charged : (IsDirect(visit.station) ? DirectFee : Fee);
        public int ChargedRate(Visit visit) => BaseReceipt(visit)+(visit.telemetryPaid ? TelemetryFee : 0);
        internal bool WantsTelemetry(int index,GuestRequest request) =>
            stations[index].telemetry && request.budget>=AdmissionRate(index)+TelemetryFee;
        public List<Visit> visits = new List<Visit>();

        public bool IsBusy(int index) => visits.Exists(v => v.station == index);

        public int NextAppearance => (int)((paidVisits+Walkouts)%3);

        public bool Available(int index) => index>=0 && index<stations.Count &&
            !(delivery==Delivery.Kit && telemetryTarget==index+1) && !stations[index].NeedsCleaning && !IsBusy(index);

        // A quote is for installed hardware after the current session ends.
        // It never reserves a station, changes a tariff or advances demand.
        internal bool CanServeNext(int standard,int premium)
        {
            var guest=NextGuest;
            foreach(var rig in stations)
            {
                bool direct=rig.equipment==Equipment.DirectDrive || rig.equipment==Equipment.Pending;
                int fee=direct ? premium : rig.equipment==Equipment.Budget ? BudgetRigFee : standard;
                if(guest.Accepts(fee,direct)) return true;
            }
            return false;
        }

        internal bool CanFitAtLowestRates => CanServeNext(90,150);

        public int DeskOfferPrice
        {
            get
            {
                if(!waitingAtDesk || closed || agreedDeskPrice!=0 ||
                    CanServeNext(StandardPrice,PremiumPrice) || !CanFitAtLowestRates) return 0;
                int cap=NextGuest.budget;
                return cap==Fee || cap==DirectFee ? cap : 0;
            }
        }

        public bool AcceptDeskOffer()
        {
            int offer=DeskOfferPrice;
            if(offer==0) return false;
            agreedDeskPrice=offer;
            deskDecisionElapsed=0;
            return true;
        }

        public void ClearDeskOffer()
        {
            agreedDeskPrice=0;
            deskDecisionElapsed=0;
        }

        internal bool ReadyForOffer(int cap)
        {
            for(int i=0;i<stations.Count;i++)
                if(Available(i) && !IsBudgetRig(i) && cap==(IsDirect(i) ? DirectFee : Fee))
                    return true;
            return false;
        }

        // A $100 agreement covers S1 only, even if the player upgrades it
        // while the guest waits. Keep list prices for forecasts and later guests.
        public int AdmissionRate(int index)
        {
            int rate=Rate(index);
            if(!waitingAtDesk || IsBudgetRig(index) || agreedDeskPrice!=(IsDirect(index) ? DirectFee : Fee))
                return rate;
            return Math.Min(rate,agreedDeskPrice);
        }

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
            int fee = AdmissionRate(index);
            if(waitingAtDesk && !NextGuest.Accepts(fee,IsDirect(index))) return false;
            bool extra=WantsTelemetry(index,NextGuest);
            int total=fee+(extra ? TelemetryFee : 0);
            int refund=ReservedRefund;
            if (money > int.MaxValue-total-refund) return false;
            long ordinal=paidVisits+Walkouts;
            // A waiting passer-by has a reserved cup, still visible on the counter.
            int drink=CoffeeStock>(windowPending ? 1 : 0) && CoffeePrice<=DrinkLimit(ordinal) && total+CoffeePrice<=NextGuest.budget &&
                money<=int.MaxValue-total-refund-CoffeePrice ? CoffeePrice : 0;
            visits.Add(new Visit {station=index, appearance=NextAppearance, remaining=RideSeconds,
                coffeePaid=drink, coffeeGuest=drink>0 ? ordinal+1 : 0,
                charged=fee, budgetRig=IsBudgetRig(index), standardAlternative=StandardPrice, telemetryPaid=extra,
                telemetryGuest=stations[index].telemetry ? paidVisits+Walkouts+1 : 0});
            if(extra) telemetrySales++;
            if(agreedDeskPrice==fee && fee<Rate(index))
            {
                if(IsDirect(index)) matchedDirect++;
                else matchedStandard++;
            }
            ClearDeskOffer();
            waitingAtDesk=false;
            paidVisits++;
            if(IsDirect(index))
            {
                premiumVisits++;
                premiumSales.Record(fee,DirectFee);
                directAlternatives.Record(StandardPrice,Fee);
            }
            else if(IsBudgetRig(index)) budgetSessions++;
            else standardSales.Record(fee,Fee);
            if(drink>0) coffee.UseServing();
            coffee.Sell(drink);
            if(windowOpen && !windowPending && CoffeeStock>0)
            {
                coffee.window.offers++;
                windowPending=true;
            }
            money += total+drink;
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
            // Guests 0 and 2 can afford any rig. The other four can all walk
            // out in a mixed club if the affordable/required rig is busy.
            if (overBudget<0 || missingDirect<0 || Walkouts>2L*paidVisits ||
                visits == null || paidVisits < visits.Count || visits.Count > stations.Count || !ValidDay() ||
                (stations.Count == 0 && paidVisits != 0)) return false;
            if(!IsStandardPrice(StandardPrice) || !IsPremiumPrice(PremiumPrice) ||
                !standardSales.Fits(paidVisits-premiumVisits-BudgetVisits) || !premiumSales.Fits(premiumVisits) ||
                !directAlternatives.Fits(premiumVisits)) return false;
            PriceBands activeStandard=default, activeDirect=default, activeAlternatives=default;
            int activePremium = 0, activeTelemetry=0, activeBudget=0;
            long lastTelemetryGuest=startPaid+startLost;
            long lastDrinkGuest=startPaid+startLost;
            var accounted=startCoffee;
            var occupied = new HashSet<int>();
            foreach (var v in visits)
            {
                if (v == null || v.appearance < -1 || v.appearance > 2 || v.station < 0 || v.station >= stations.Count ||
                    !occupied.Add(v.station) || !(v.remaining > 0 && v.remaining <= RideSeconds) ||
                    !Enum.IsDefined(typeof(VisitStage), v.stage)) return false;
                int fare=BaseReceipt(v);
                if(stations[v.station].telemetry)
                {
                    // Active visits retain admission order. Validate against the
                    // locked base receipt even when prices have since changed.
                    if(v.charged==0 || v.telemetryGuest<=lastTelemetryGuest || v.telemetryGuest>paidVisits+Walkouts ||
                        v.appearance!=(v.telemetryGuest-1)%3 ||
                        v.telemetryPaid!=(GuestAt(v.telemetryGuest-1).budget>=fare+TelemetryFee)) return false;
                    lastTelemetryGuest=v.telemetryGuest;
                    if(v.telemetryPaid) activeTelemetry++;
                }
                else if(v.telemetryPaid || v.telemetryGuest!=0) return false;
                if(v.coffeePaid!=0)
                {
                    long ordinal=v.coffeeGuest-1;
                    if(!DrinkPriceAllowed(v.coffeePaid) || v.coffeeGuest<=lastDrinkGuest ||
                        v.coffeeGuest>paidVisits+Walkouts || v.appearance!=ordinal%3 ||
                        (v.telemetryGuest!=0 && v.coffeeGuest!=v.telemetryGuest) ||
                        v.coffeePaid>DrinkLimit(ordinal) || ChargedRate(v)+v.coffeePaid>GuestAt(ordinal).budget) return false;
                    accounted.Sell(v.coffeePaid);
                    lastDrinkGuest=v.coffeeGuest;
                }
                else if(v.coffeeGuest!=0) return false;
                if(v.budgetRig!=IsBudgetRig(v.station)) return false;
                if(v.budgetRig)
                {
                    if(fare!=BudgetRigFee || v.telemetryPaid) return false;
                    activeBudget++;
                }
                else if(IsDirect(v.station))
                {
                    if(!IsPremiumPrice(fare) || !IsStandardPrice(v.standardAlternative)) return false;
                    activePremium++;
                    activeDirect.Record(fare,DirectFee);
                    activeAlternatives.Record(v.standardAlternative,Fee);
                }
                else
                {
                    if(!IsStandardPrice(fare)) return false;
                    activeStandard.Record(fare,Fee);
                }
            }
            // After removing active receipts, the remaining counts must still
            // describe a possible set of completed sessions for the shift.
            int activeBasic=visits.Count-activePremium-activeBudget;
            int completedBudget=TodayBudgetVisits-activeBudget;
            if(accounted.small>coffee.small || accounted.regular>coffee.regular || accounted.large>coffee.large ||
                coffee.DriverSold-accounted.DriverSold>TodaySessions-visits.Count) return false;
            int completedExtras=telemetrySales-startTelemetrySales-activeTelemetry;
            var completedPremium=premiumSales.Except(startPremiumSales).Except(activeDirect);
            return completedBudget>=0 && completedPremium.Fits(TodayDirect-activePremium)
                && completedExtras>=0 && completedExtras<=TodaySessions-visits.Count-completedPremium.raised-completedBudget
                && standardSales.Except(startStandardSales).Except(activeStandard).Fits(TodaySessions-TodayDirect-TodayBudgetVisits-activeBasic)
                && directAlternatives.Except(activeAlternatives).Fits(premiumVisits-activePremium);
        }
    }
}
