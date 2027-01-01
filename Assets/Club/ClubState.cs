using System;
using System.Collections.Generic;

namespace Club
{
    public enum Delivery { None, InTransit, Box, Kit }
    // Missing in original v1 XML. Never infer the rules from a player's balance.
    public enum ClubPace { Original, Standard }

    // Zero preserves legacy XML stations and all in-flight S1 orders.
    public enum Equipment { Standard, Pending, DirectDrive, Budget }

    // Zero is the original, preassembled order. Only one station can be under construction.
    public enum ComponentPack { None, Steel, Profile, Belt, Direct, Flat, Wide }

    // Integer quarter-metres ensure identical collision bounds after a save/load.
    public struct Station
    {
        public int x, z, turns;
        public Equipment equipment;
        public bool telemetry;
        public const int CleaningInterval=3;
        public int sessionsSinceClean;
        public bool NeedsCleaning => sessionsSinceClean>=CleaningInterval;
        public Station(int x, int z, int turns)
        {
            telemetry=false;
            sessionsSinceClean=0;
            equipment = Equipment.Standard;
            this.x = x;
            this.z = z;
            this.turns = turns;
        }

        public int HalfWidth => turns % 2 == 0 ? 2 : 4;
        public int HalfDepth => turns % 2 == 0 ? 4 : 2;
        public bool InsideHall => InsideZone(-3,15);
        internal bool InsideZone(int left,int right) => turns >= 0 && turns < 4
            && x >= left + HalfWidth && x <= right - HalfWidth
            && z >= -6 + HalfDepth && z <= 8 - HalfDepth;

        public bool Overlaps(Station other) =>
            Math.Abs(x - other.x) < HalfWidth + other.HalfWidth + 1 &&
            Math.Abs(z - other.z) < HalfDepth + other.HalfDepth + 1;
    }

    // Street customers draw from the same batches as drivers, but never have
    // session receipts. Offers are cumulative, including declined requests.
    [Serializable]
    public struct WindowLedger
    {
        public int offers, small, regular, large;
        internal int Sold => small+regular+large;
        internal long Revenue => small*8L+regular*12L+large*16L;
        internal int Budget => (offers%3) switch { 1=>12, 2=>8, _=>16 };

        internal void Sell(int price)
        {
            if(price==8) small++;
            if(price==12) regular++;
            if(price==16) large++;
        }

        // Offers repeat $12, $8, $16 across shifts. Only resolved requests
        // may count as sales. Every third offer can afford the highest rate.
        internal bool ValidSince(WindowLedger start,int sessions,bool waiting)
        {
            if(offers<start.offers || offers-start.offers>sessions ||
                small<start.small || regular<start.regular || large<start.large) return false;
            long resolved=(long)offers-(waiting ? 1 : 0);
            long sales=(long)small+regular+large-start.Sold;
            long full=large-start.large;
            long atLeastTwelve=full+regular-start.regular;
            long eightOnly=(resolved+1)/3-(start.offers+1L)/3;
            return (long)small+regular+large<=int.MaxValue &&
                sales<=resolved-start.offers && full<=resolved/3-start.offers/3 &&
                atLeastTwelve<=resolved-start.offers-eightOnly;
        }
    }

    // The first fitted batch includes the machine. An unfilled order is paid
    // for immediately but its drinks cannot be sold until the player fits it.
    [Serializable]
    public struct CoffeeLedger
    {
        // Bulk boxes count as two v1 batches, with one discount.
        public int bulkOrders, bulkRemaining;
        // A case fits only in an empty machine. Any later standard refill goes
        // behind these servings, so a single FIFO counter covers mixed stock.
        internal void UseServing()
        {
            if(bulkRemaining>0) bulkRemaining--;
        }
        public bool bulkPending;
        public int batches, small, regular, large;
        public bool pending;
        public WindowLedger window;
        internal int DriverSold => small+regular+large;
        internal int Sold => DriverSold+window.Sold;
        internal int Stock => (int)(12L*batches-Sold);
        internal int OrderCost => bulkPending ? 60 : batches==0 ? 240 : 36;
        internal long Spent => (batches==0 ? 0 : 240+(batches-1)*36L-bulkOrders*12L)+(pending ? OrderCost : 0);
        internal long Revenue => small*8L+regular*12L+large*16L+window.Revenue;
        internal void Sell(int price)
        {
            if(price==8) small++;
            if(price==12) regular++;
            if(price==16) large++;
        }
        internal bool Valid(int sessions)
        {
            long sold=(long)small+regular+large;
            long stock=12L*batches-sold-window.Sold;
            return bulkOrders>=0 && (bulkOrders==0 || 2L*bulkOrders<batches) &&
                bulkRemaining>=0 && bulkRemaining<=stock && bulkRemaining<=24L*bulkOrders &&
                24L*bulkOrders-bulkRemaining<=sold+window.Sold &&
                (!bulkPending || (pending && batches>0 && stock==0)) &&
                batches>=0 && small>=0 && regular>=0 && large>=0 && sold<=sessions &&
                sold+window.Sold<=int.MaxValue && (window.offers==0 || batches>0) &&
                stock>=0 && stock<=(pending ? 12 : 24);
        }
    }

    public sealed partial class ClubState
    {
        public const int Budget = 5000, Price = 2000, UpgradePrice = 1800;
        public int version;
        public int money;
        public Delivery delivery;
        // Saves without this field resume at the beginning of the trip.
        public const float TransitSeconds = 3f;
        public float transitElapsed;
        public ClubPace pace;
        public int StartingFunds => pace==ClubPace.Original ? Budget : 3100;
        public float DeliverySeconds => pace==ClubPace.Original ? TransitSeconds : 16f;
        public float RideSeconds => pace==ClubPace.Original ? SessionLength : 64f;
        public int VisitsToExpand => pace==ClubPace.Original ? AnnexVisits : 20;
        public float Remaining => delivery == Delivery.InTransit ? DeliverySeconds - transitElapsed : 0;
        public List<Station> stations = new List<Station>();

        public static ClubState NewGame()
        {
            var state=new ClubState { version=1, pace=ClubPace.Standard };
            state.money=state.StartingFunds;
            return state;
        }

        // Zero in older XML means the club still occupies only the original hall.
        public const int AnnexPrice=2400, AnnexVisits=10;
        public int annexDay;
        public bool Expanded => annexDay>0;
        public bool CanExpand => !Expanded && paidVisits>=VisitsToExpand && money>=AnnexPrice;
        public int TodayExpansionCost => annexDay==Day ? AnnexPrice : 0;
        public int TotalExpansionCost => Expanded ? AnnexPrice : 0;

        public bool Expand()
        {
            if(!CanExpand) return false;
            money-=AnnexPrice;
            annexDay=Day;
            return true;
        }

        // Keep the whole footprint on one side of the divider at x=16.
        public bool FitsHall(Station spot) => spot.InsideHall || (Expanded && spot.InsideZone(17,31));

        public ComponentPack shipment, fitted;
        public Station worksite;
        public bool Building => fitted != ComponentPack.None;
        public bool Modular => Building || shipment != ComponentPack.None;
        public bool CanOrder => !Modular && delivery == Delivery.None && money >= Price;
        public bool ReadyToPlace => delivery == Delivery.Kit && !Building && !TelemetryPending && !CoffeePending;

        public const int BudgetRigPrice=1200, BudgetRigFee=60, BudgetUpgradePrice=Price-BudgetRigPrice;
        // Only the first rig can originate as B1. Retain its history after the
        // conversion so a later shift can still reconcile its opening ledger.
        public bool boughtBudgetRig;
        public bool BudgetRigPending => boughtBudgetRig && stations.Count==0;
        public bool CanOrderBudgetRig => pace==ClubPace.Standard && !boughtBudgetRig &&
            stations.Count==0 && !Modular && delivery==Delivery.None && money>=BudgetRigPrice;
        int FirstRigCost => boughtBudgetRig ? BudgetRigPrice : Price;
        public bool IsBudgetRig(int index) => index>=0 && index<stations.Count &&
            stations[index].equipment==Equipment.Budget;

        public bool OrderBudgetRig()
        {
            if(!CanOrderBudgetRig) return false;
            money-=BudgetRigPrice;
            boughtBudgetRig=true;
            delivery=Delivery.InTransit;
            return true;
        }

        public bool CanUpgradeBudgetRig(int index) => IsBudgetRig(index) && Available(index) &&
            !Modular && money>=BudgetUpgradePrice;

        public bool UpgradeBudgetRig(int index)
        {
            if(!CanUpgradeBudgetRig(index)) return false;
            money-=BudgetUpgradePrice;
            SetEquipment(index,Equipment.Standard);
            return true;
        }

        public CoffeeLedger coffee, startCoffee;
        public int drinkPrice=12;
        public bool windowOpen, windowPending;
        public bool WindowOpen => windowOpen;
        public bool WindowPending => windowPending;
        public int WindowBudget => windowPending ? coffee.window.Budget : 0;
        public int WindowSold => coffee.window.Sold;
        public int TodayWindowSold => WindowSold-startCoffee.window.Sold;
        public long WindowRevenue => coffee.window.Revenue;
        public long TodayWindowRevenue => WindowRevenue-startCoffee.window.Revenue;

        // A subset of the window receipts, never an additional source of cash or offers.
        public WindowLedger baristaCups;
        public int baristaBulkToday;
        public int BulkRemaining => coffee.bulkRemaining;
        public long BaristaCostCents => TodayBaristaSales*300L-baristaBulkToday*50L;
        public int TodayBaristaSales => baristaCups.Sold;
        public long TodayBaristaRevenue => baristaCups.Revenue;

        public bool ServeByBarista()
        {
            if(!BaristaHired) return false;
            bool discount=CoffeePrice>WindowBudget;
            int price=discount ? WindowBudget : CoffeePrice;
            bool wholesale=BulkRemaining>0;
            if(!ServeWindow(discount)) return false;
            if(wholesale) baristaBulkToday++;
            baristaCups.Sell(price);
            return true;
        }

        bool ValidBaristaSales()
        {
            long wholesale=24L*(coffee.bulkOrders-startCoffee.bulkOrders)+startCoffee.bulkRemaining-BulkRemaining;
            if(wholesale<0 || wholesale>TodayCoffeeSold || baristaBulkToday<0 ||
                baristaBulkToday>TodayBaristaSales || baristaBulkToday>wholesale ||
                TodayBaristaSales-baristaBulkToday>TodayCoffeeSold-wholesale) return false;
            var sold=coffee.window;
            var start=startCoffee.window;
            if(baristaCups.offers!=0 || baristaCups.small<0 || baristaCups.regular<0 || baristaCups.large<0 ||
                baristaCups.small>sold.small-start.small || baristaCups.regular>sold.regular-start.regular ||
                baristaCups.large>sold.large-start.large) return false;
            return BaristaHired ? CoffeeInstalled && WindowSold-TodayBaristaSales>=BaristaUnlock
                : TodayBaristaSales==0;
        }

        public bool SetWindowOpen(bool open)
        {
            if(open && (closed || !CoffeeInstalled)) return false;
            windowOpen=open;
            if(!open) windowPending=false;
            return true;
        }

        public bool SkipWindow()
        {
            if(!windowPending) return false;
            windowPending=false;
            return true;
        }

        public bool ServeWindow(bool matchBudget=false)
        {
            if(matchBudget && CoffeePrice<=WindowBudget) return false;
            int price=matchBudget ? WindowBudget : CoffeePrice;
            if(!windowPending || !windowOpen || closed || CoffeeStock<=0 ||
                !DrinkPriceAllowed(price) || price>WindowBudget ||
                money>int.MaxValue-ReservedRefund-price) return false;
            coffee.UseServing();
            coffee.window.Sell(price);
            money+=price;
            windowPending=false;
            return true;
        }

        int ReservedRefund => TelemetryPending ? TelemetryPrice : CoffeePending ? coffee.OrderCost : 0;

        public bool CoffeeInstalled => coffee.batches>0;
        public bool CoffeePending => coffee.pending;
        public bool BulkCoffeePending => coffee.bulkPending;
        public int BulkCoffeeOrders => coffee.bulkOrders;
        public int CoffeeOrderCost => coffee.OrderCost;
        public bool CanOrderBulkCoffee => CoffeeInstalled && CoffeeStock==0 && money>=60 && CanOrderCoffee;
        public int CoffeeStock => coffee.Stock;
        public int CoffeePrice => drinkPrice;
        public int CoffeeSold => coffee.Sold;
        public int TodayCoffeeSold => CoffeeSold-startCoffee.Sold;
        public long CoffeeRevenue => coffee.Revenue;
        public long TodayCoffeeRevenue => CoffeeRevenue-startCoffee.Revenue;
        public long CoffeeSpent => coffee.Spent;
        public long TodayCoffeeSpent => CoffeeSpent-startCoffee.Spent;
        public bool CanOrderCoffee => stations.Count>0 && !Modular && !TelemetryPending && !CoffeePending &&
            delivery==Delivery.None && CoffeeStock<=12 && money>=coffee.OrderCost;
        static bool DrinkPriceAllowed(int price) => price==8 || price==12 || price==16;

        public bool SetCoffeePrice(int price)
        {
            if(!DrinkPriceAllowed(price)) return false;
            drinkPrice=price;
            return true;
        }

        public bool OrderCoffee() => StartCoffeeOrder(false);
        public bool OrderBulkCoffee() => StartCoffeeOrder(true);

        bool StartCoffeeOrder(bool bulk)
        {
            if(!(bulk ? CanOrderBulkCoffee : CanOrderCoffee)) return false;
            coffee.bulkPending=bulk;
            money-=coffee.OrderCost;
            coffee.pending=true;
            delivery=Delivery.InTransit;
            return true;
        }

        bool CoffeeShipment => CoffeePending && !Modular && !TelemetryPending && delivery!=Delivery.None;

        public bool CancelCoffee()
        {
            if(!CoffeeShipment || money>int.MaxValue-coffee.OrderCost) return false;
            money+=coffee.OrderCost;
            coffee.pending=coffee.bulkPending=false;
            transitElapsed=0;
            delivery=Delivery.None;
            return true;
        }

        public bool FitCoffee()
        {
            if(!CoffeeShipment || delivery!=Delivery.Kit || CoffeeStock>12) return false;
            if(BulkCoffeePending && (!CoffeeInstalled || CoffeeStock!=0)) return false;
            coffee.batches+=BulkCoffeePending ? 2 : 1;
            if(BulkCoffeePending)
            {
                coffee.bulkOrders++;
                coffee.bulkRemaining=24;
            }
            coffee.pending=coffee.bulkPending=false;
            delivery=Delivery.None;
            return true;
        }

        bool ValidCoffee()
        {
            if(!startCoffee.window.ValidSince(default,startPaid,false) ||
                !coffee.window.ValidSince(startCoffee.window,TodaySessions,windowPending) ||
                (windowOpen && (closed || !CoffeeInstalled)) ||
                (windowPending && (!windowOpen || CoffeeStock<=0))) return false;
            if(!DrinkPriceAllowed(CoffeePrice) || !coffee.Valid(paidVisits) || !startCoffee.Valid(startPaid) ||
                coffee.bulkOrders<startCoffee.bulkOrders ||
                coffee.batches-startCoffee.batches<2L*(coffee.bulkOrders-startCoffee.bulkOrders) ||
                coffee.small<startCoffee.small ||
                coffee.regular<startCoffee.regular || coffee.large<startCoffee.large ||
                coffee.DriverSold-startCoffee.DriverSold>TodaySessions) return false;
            if(startCoffee.Spent>0 && (completedDays==0 || startEquipment<FirstRigCost)) return false;
            if((CoffeeSpent>0 || startCoffee.Spent>0) && stations.Count==0) return false;
            return !CoffeePending || (CoffeeShipment && money<=int.MaxValue-coffee.OrderCost);
        }

        public const int TelemetryPrice=600, TelemetryFee=25;
        // One-based so that old saves have no pending T1 order.
        public int telemetryTarget;
        public bool TelemetryPending => telemetryTarget>0;
        public bool CanOrderTelemetry(int index) => !Modular && delivery==Delivery.None && !TelemetryPending &&
            index>=0 && index<stations.Count && !IsBudgetRig(index) && !stations[index].telemetry && money>=TelemetryPrice;

        public bool OrderTelemetry(int index)
        {
            if(!CanOrderTelemetry(index)) return false;
            money-=TelemetryPrice;
            telemetryTarget=index+1;
            delivery=Delivery.InTransit;
            return true;
        }

        bool ValidTelemetryOrder() => TelemetryPending && telemetryTarget<=stations.Count &&
            !IsBudgetRig(telemetryTarget-1) && !stations[telemetryTarget-1].telemetry && !Modular &&
            (delivery==Delivery.InTransit || delivery==Delivery.Box || delivery==Delivery.Kit);

        public bool InstallTelemetry(int index)
        {
            if(delivery!=Delivery.Kit || !ValidTelemetryOrder() || index!=telemetryTarget-1 ||
                IsBusy(index) || stations[index].NeedsCleaning) return false;
            var rig=stations[index];
            rig.telemetry=true;
            stations[index]=rig;
            telemetryTarget=0;
            delivery=Delivery.None;
            return true;
        }

        public bool CancelTelemetry()
        {
            if(!ValidTelemetryOrder() || money>int.MaxValue-TelemetryPrice) return false;
            money+=TelemetryPrice;
            telemetryTarget=0;
            transitElapsed=0;
            delivery=Delivery.None;
            return true;
        }

        public static int Cost(ComponentPack pack) => pack switch
        {
            ComponentPack.Steel => 600, ComponentPack.Profile => 1000,
            ComponentPack.Belt => 500, ComponentPack.Direct => 1200,
            ComponentPack.Flat => 900, ComponentPack.Wide => 1600,
            _ => 0
        };

        public ComponentPack Required => fitted switch
        {
            ComponentPack.Steel => ComponentPack.Belt,
            ComponentPack.Profile => ComponentPack.Direct,
            ComponentPack.Belt => ComponentPack.Flat,
            ComponentPack.Direct => ComponentPack.Wide,
            _ => ComponentPack.None
        };

        bool Compatible(ComponentPack pack) => Building
            ? pack != ComponentPack.None && pack == Required
            : pack == ComponentPack.Steel || pack == ComponentPack.Profile;

        public bool CanBuy(ComponentPack pack)
        {
            if (delivery != Delivery.None || !Compatible(pack)) return false;
            // Prevent a dead end when there is no operating rig to earn the remaining cost.
            if (stations.Count == 0 && !Building)
                return money >= (pack == ComponentPack.Steel ? Price : Price + UpgradePrice);
            return money >= Cost(pack);
        }

        public bool BuyPart(ComponentPack pack)
        {
            if (!CanBuy(pack)) return false;
            money -= Cost(pack);
            shipment = pack;
            delivery = Delivery.InTransit;
            return true;
        }

        public bool FitPart()
        {
            if (!Building || delivery != Delivery.Kit || !ValidBuild()) return false;
            if (shipment == ComponentPack.Flat || shipment == ComponentPack.Wide)
            {
                worksite.equipment = shipment == ComponentPack.Wide ? Equipment.DirectDrive : Equipment.Standard;
                stations.Add(worksite);
                worksite = default;
                fitted = ComponentPack.None;
            }
            else fitted = shipment;
            shipment = ComponentPack.None;
            delivery = Delivery.None;
            return true;
        }

        public int PartsPaid => Cost(shipment) + Cost(fitted) + (fitted switch
        {
            ComponentPack.Belt => Cost(ComponentPack.Steel),
            ComponentPack.Direct => Cost(ComponentPack.Profile),
            _ => 0
        });

        public bool ReturnParts()
        {
            if (!Modular || !ValidBuild() || money > int.MaxValue - PartsPaid) return false;
            money += PartsPaid;
            fitted = shipment = ComponentPack.None;
            worksite = default;
            transitElapsed = 0;
            delivery = Delivery.None;
            return true;
        }

        bool ValidBuild()
        {
            if(worksite.telemetry) return false;
            if (!Modular) return true;
            if ((delivery == Delivery.None) != (shipment == ComponentPack.None) ||
                (shipment != ComponentPack.None && !Compatible(shipment))) return false;
            if (!Building) return true;
            if (Required == ComponentPack.None || !FitsHall(worksite) ||
                worksite.sessionsSinceClean!=0 || worksite.equipment != Equipment.Standard || stations.Exists(worksite.Overlaps)) return false;
            return true;
        }

        public int NextUpgrade => stations.FindIndex(s => s.equipment == Equipment.Standard);

        // A promised standard fare must remain usable until the waiting guest leaves.
        internal bool LastStandardPromised
        {
            get
            {
                if(AgreedDeskPrice!=Fee) return false;
                int count=0;
                foreach(var rig in stations)
                    if(rig.equipment==Equipment.Standard && ++count>1) return false;
                return count==1;
            }
        }

        public bool Upgrade(int index)
        {
            if (Modular || LastStandardPromised || index < 0 || index >= stations.Count || money < UpgradePrice ||
                stations[index].equipment != Equipment.Standard) return false;
            money -= UpgradePrice;
            SetEquipment(index, IsBusy(index) ? Equipment.Pending : Equipment.DirectDrive);
            return true;
        }

        void SetEquipment(int index, Equipment equipment)
        {
            var station = stations[index];
            station.equipment = equipment;
            stations[index] = station;
        }

        public bool Order()
        {
            if (!CanOrder) return false;
            money -= Price;
            delivery = Delivery.InTransit;
            return true;
        }

        public bool AdvanceDelivery(float dt)
        {
            if (delivery != Delivery.InTransit || !(dt > 0) || float.IsInfinity(dt)) return false;
            transitElapsed += dt;
            return transitElapsed >= DeliverySeconds && Receive();
        }

        public bool Receive()
        {
            if (delivery != Delivery.InTransit) return false;
            transitElapsed = 0;
            delivery = Delivery.Box;
            return true;
        }

        public bool Unpack()
        {
            if (delivery != Delivery.Box) return false;
            delivery = Delivery.Kit;
            return true;
        }

        public bool CanPlace(Station spot) => ReadyToPlace &&
            !spot.telemetry && spot.sessionsSinceClean==0 && spot.equipment == Equipment.Standard &&
            FitsHall(spot) && !stations.Exists(spot.Overlaps);

        public bool Place(Station spot)
        {
            if (!CanPlace(spot)) return false;
            if (shipment == ComponentPack.None)
            {
                if(BudgetRigPending) spot.equipment=Equipment.Budget;
                stations.Add(spot);
            }
            else
            {
                worksite = spot;
                fitted = shipment;
                shipment = ComponentPack.None;
            }
            delivery = Delivery.None;
            return true;
        }

        public long StandardRevenue => (long)(paidVisits-premiumVisits-BudgetVisits)*Fee+standardSales.StandardDelta;
        public long PremiumRevenue => (long)premiumVisits*DirectFee+premiumSales.PremiumDelta;
        public long Revenue => BudgetRevenue + StandardRevenue + PremiumRevenue + TelemetryRevenue + CoffeeRevenue;
        // Pending purchases count once and refunds leave the total.
        public long EquipmentMargin => Revenue-EquipmentPaid;
        public long DirectUplift => PremiumRevenue-(long)premiumVisits*Fee-directAlternatives.StandardDelta;
        public int CurrentPaybackSessions(bool upgrade) => PaybackSessions(upgrade,StandardPrice,PremiumPrice);
        public static int PaybackSessions(bool upgrade) => PaybackSessions(upgrade,Fee,DirectFee);
        static int PaybackSessions(bool upgrade,int standard,int premium)
        {
            int price=upgrade?UpgradePrice:Price;
            int receipt=upgrade?premium-standard:standard;
            return (price+receipt-1)/receipt;
        }
        public int EquipmentPaid
        {
            get
            {
                int kits = stations.Count + (delivery == Delivery.None || Modular || TelemetryPending || CoffeePending ? 0 : 1);
                int upgrades = 0;
                int screens = TelemetryPending ? 1 : 0;
                foreach(var station in stations)
                {
                    if(station.equipment==Equipment.DirectDrive || station.equipment==Equipment.Pending) upgrades++;
                    if(station.telemetry) screens++;
                }
                int discount=BudgetRigPending || IsBudgetRig(0) ? BudgetUpgradePrice : 0;
                return kits*Price - discount + upgrades*UpgradePrice + PartsPaid + screens*TelemetryPrice;
            }
        }

        public bool Valid()
        {
            if (version != 1 || !Enum.IsDefined(typeof(ClubPace),pace) || !Enum.IsDefined(typeof(Delivery), delivery) ||
                stations == null || stations.Count > 32 || !ValidVisits()) return false;
            if (!(transitElapsed >= 0 && transitElapsed < DeliverySeconds) ||
                (delivery != Delivery.InTransit && transitElapsed != 0)) return false;
            if (!ValidBuild() || (telemetryTarget!=0 && (!ValidTelemetryOrder() || money>int.MaxValue-TelemetryPrice))) return false;
            if (boughtBudgetRig && pace!=ClubPace.Standard) return false;
            if (BudgetRigPending && (delivery==Delivery.None || Modular || TelemetryPending || CoffeePending)) return false;
            if (boughtBudgetRig && stations.Count>0 && !stations[0].InsideHall) return false;
            if (IsBudgetRig(0) && stations.Count==1 && paidVisits!=BudgetVisits) return false;
            if (premiumVisits < 0 || premiumVisits > paidVisits ||
                (premiumVisits > 0 && !stations.Exists(s => s.equipment == Equipment.DirectDrive))) return false;
            if (money < 0 || money != StartingFunds + Revenue - EquipmentPaid - TotalWages - TotalExpansionCost - CoffeeSpent) return false;
            if (stations.Count==0 && Modular && (shipment==ComponentPack.Profile ||
                fitted==ComponentPack.Profile || fitted==ComponentPack.Direct) &&
                (long)money+PartsPaid<Price+UpgradePrice) return false;
            for (int i = 0; i < stations.Count; i++)
            {
                if(stations[i].sessionsSinceClean<0 || stations[i].sessionsSinceClean>Station.CleaningInterval ||
                    (stations[i].NeedsCleaning && IsBusy(i))) return false;
                var equipment = stations[i].equipment;
                if(equipment==Equipment.Budget && (!boughtBudgetRig || i!=0 || stations[i].telemetry)) return false;
                if (!FitsHall(stations[i]) || !Enum.IsDefined(typeof(Equipment), equipment) ||
                    (equipment == Equipment.Pending && !IsBusy(i))) return false;
                for (int j = 0; j < i; j++)
                    if (stations[i].Overlaps(stations[j])) return false;
            }
            return true;
        }
    }
}
