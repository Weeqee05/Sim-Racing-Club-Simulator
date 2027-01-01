using System.IO;
namespace Club.Tests
{
    public class SessionChecks
    {
        static void Check(bool ok) { if (!ok) throw new System.Exception("Session invariant"); }
        static ClubState LegacyClub() => new ClubState { version=1, money=ClubState.Budget };

        static ClubState WithBudgetRig()
        {
            var s=ClubState.NewGame();
            Check(s.OrderBudgetRig() && s.AdvanceDelivery(16) && s.Unpack() && s.Place(new Station(4,2,0)));
            return s;
        }

        [NUnit.Framework.Test]
        public void BudgetDeskIsAnOptionalFirstDeliveryOnly()
        {
            Check(!LegacyClub().OrderBudgetRig());
            var s=ClubState.NewGame();
            Check(s.BuyPart(ComponentPack.Steel) && !s.OrderBudgetRig() && s.ReturnParts());
            Check(s.CanOrderBudgetRig && s.OrderBudgetRig() && s.money==1900 && s.EquipmentPaid==1200);
            Check(!s.OrderBudgetRig() && !s.Order() && !s.BuyPart(ComponentPack.Steel));
            Check(!s.AdvanceDelivery(9) && s.EndAdmissions() && s.StartNextDay());
            s=ReloadState(s);
            Check(s.BudgetRigPending && s.Remaining==7 && s.AdvanceDelivery(7) && s.Unpack());
            s=ReloadState(s);
            Check(s.ReadyToPlace && !s.Place(new Station(16,0,0)) && s.BudgetRigPending);
            Check(s.Place(new Station(4,2,0)) && !s.BudgetRigPending && s.IsBudgetRig(0));
            Check(!s.OrderBudgetRig() && s.TodayCost==0 && s.EquipmentPaid==1200 && s.Valid());
            s=ClubState.NewGame();
            Check(s.Order() && !s.OrderBudgetRig() && s.Receive() && s.Unpack());
            Check(!s.Place(new Station(4,2,0) { equipment=Equipment.Budget }));
            Check(s.Place(new Station(4,2,0)) && !s.CanOrderBudgetRig);
        }

        [NUnit.Framework.Test]
        public void FixedDeskReceiptsSurviveConversionAndDayRollover()
        {
            var s=WithBudgetRig();
            Check(s.SetPrices(90,150) && s.AdmissionDelaySeconds==7 && s.Rate(0)==60);
            Check(!s.OrderTelemetry(0) && !s.Upgrade(0) && !s.CanOrder && s.NextUpgrade==-1);
            Check(s.TryCheckIn(0) && s.Seat(0) && !s.UpgradeBudgetRig(0) && !s.TryCheckIn(0));
            s=ReloadState(s);
            Check(s.money==1960 && s.visits[0].budgetRig && s.ChargedRate(s.visits[0])==60);
            Check(s.TodayBudgetVisits==1 && s.TodayBudgetRevenue==60 && s.TodayStandardRevenue==0);
            s.Advance(s.RideSeconds);
            Check(s.EndAdmissions() && s.StartNextDay() && s.CanUpgradeBudgetRig(0));
            Check(s.UpgradeBudgetRig(0) && !s.UpgradeBudgetRig(0) && !s.IsBudgetRig(0));
            Check(s.Rate(0)==90 && s.CanOrderTelemetry(0) && s.NextUpgrade==0 && !s.OrderBudgetRig());
            Check(s.TryCheckIn(0) && s.Seat(0));
            s=ReloadState(s);
            Check(s.TodayBudgetVisits==0 && s.TodayCost==800 && s.TodayNet==-710 && s.money==1250);
            Check(s.BudgetVisits==1 && s.BudgetRevenue==60 && s.StandardRevenue==90 && s.Revenue==150);
            Check(s.EquipmentMargin==-1850 && !s.visits[0].budgetRig);
        }

        [NUnit.Framework.Test]
        public void DeskComparisonMatchesSixArrivalsAtEveryStandardTariff()
        {
            foreach(var (price,expected,groups) in new[]{(90,450,6),(100,500,4),(120,480,5)})
            foreach(bool desk in new[]{true,false})
            {
                var s=WithBudgetRig();
                Check(s.SetPrices(price,175));
                if(!desk) Check(s.UpgradeBudgetRig(0));
                int forecast=s.ProjectedRigRevenue(desk);
                Check(forecast==(desk ? 300 : expected) && s.BudgetPaybackGroups==groups);
                int opening=s.money;
                for(int i=0;i<6;i++)
                {
                    if(s.stations[0].NeedsCleaning) Check(s.Clean(0));
                    var guest=s.NextGuest;
                    if(!guest.Accepts(s.Rate(0),s.IsDirect(0)))
                    {
                        if(guest.needsDirect) s.missingDirect++;
                        else s.overBudget++;
                        continue;
                    }
                    Check(s.TryCheckIn(0) && s.Seat(0));
                    s.Advance(s.RideSeconds);
                }
                Check(s.missingDirect==1 && s.overBudget==(!desk && price==120 ? 1 : 0));
                Check(s.money-opening==forecast && s.TodayRevenue==forecast && s.Valid());
            }
        }

        [NUnit.Framework.Test]
        public void DeskComparisonLeavesLiveBookingsAndExtrasUntouched()
        {
            var s=WithBudgetRig();
            Check(s.UpgradeBudgetRig(0) && s.OrderTelemetry(0) && s.Receive() && s.Unpack() && s.InstallTelemetry(0));
            Check(s.OrderCoffee() && s.Receive() && s.Unpack() && s.FitCoffee());
            Check(s.TryCheckIn(0) && s.Seat(0) && s.TodayRevenue==137);
            Check(s.SetPrices(120,200));
            using var before=new MemoryStream();
            using var after=new MemoryStream();
            SaveSlot.Write(before,s);
            Check(s.ProjectedRigRevenue(true)==300 && s.ProjectedRigRevenue(false)==480 && s.BudgetPaybackGroups==5);
            SaveSlot.Write(after,s);
            NUnit.Framework.CollectionAssert.AreEqual(before.ToArray(),after.ToArray());
        }

        [NUnit.Framework.Test]
        public void TwoBudgetSessionsFundASeparateFullPriceRig()
        {
            var s=WithBudgetRig();
            for(int i=0;i<2;i++)
            {
                Check(!s.Order() && s.TryCheckIn(0) && s.Seat(0));
                s.Advance(s.RideSeconds);
            }
            Check(s.Order() && s.money==20 && !s.CanUpgradeBudgetRig(0) && s.EquipmentPaid==3200);
            s=ReloadState(s);
            Check(!s.BudgetRigPending && s.Receive() && s.Unpack() && s.Place(new Station(10,2,0)));
            Check(s.IsBudgetRig(0) && !s.IsBudgetRig(1) && s.Rate(1)==100);
            Check(s.TryCheckIn(0) && s.TryCheckIn(1) && s.money==180);
            s=ReloadState(s);
            Check(s.BudgetRevenue==180 && s.StandardRevenue==100 && s.TodayRevenue==280);
        }

        [NUnit.Framework.Test]
        public void BudgetDeskSupportsServiceCoffeeAndExpansionWithoutConversion()
        {
            var s=WithBudgetRig();
            Check(s.HireAttendant() && s.OrderCoffee() && s.Receive() && s.Unpack() && s.FitCoffee());
            for(int i=0;i<20;i++)
            {
                if(s.stations[0].NeedsCleaning) Check(s.ServiceRig(0));
                if(s.NextGuest.needsDirect) s.missingDirect++;
                Check(s.NextGuest.Accepts(s.Rate(0)));
                Check(s.TryCheckIn(0) && s.Seat(0));
                s.Advance(s.RideSeconds);
            }
            Check(s.Expand() && s.EndAdmissions() && s.StartNextDay());
            s=ReloadState(s);
            Check(s.Expanded && s.BudgetVisits==20 && s.EquipmentPaid==1200 && s.TodayNet==0);
            Check(s.CoffeeSold>0 && s.TotalWages==150 && !s.UpgradeBudgetRig(0));
        }

        [NUnit.Framework.Test]
        public void BudgetDeskRejectsForgedHardwareAndReceipts()
        {
            var s=WithBudgetRig();
            var rig=s.stations[0];
            rig.telemetry=true;
            s.stations[0]=rig;
            s.money-=ClubState.TelemetryPrice;
            Check(!s.Valid());
            s=WithBudgetRig();
            Check(s.TryCheckIn(0));
            s.visits[0].charged=100;
            Check(!s.Valid());
            s.visits[0].charged=60;
            s.visits[0].budgetRig=false;
            Check(!s.Valid());
            s=ClubState.NewGame();
            s.boughtBudgetRig=true;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void NewClubRestoresDeliveryAndDrivingTimers()
        {
            var s=ClubState.NewGame();
            Check(s.Valid() && s.StartingFunds==3100 && s.money==3100 && s.VisitsToExpand==20);
            Check(s.DeliverySeconds==16 && s.RideSeconds==64 && s.Order() && !s.AdvanceDelivery(7));
            s=ReloadState(s);
            Check(s.Remaining==9 && !s.AdvanceDelivery(8) && s.AdvanceDelivery(1));
            Check(s.Unpack() && s.Place(new Station(4,2,0)) && !s.CanOrder && !s.Upgrade(0));
            Check(s.TryCheckIn(0) && s.Seat(0));
            s.Advance(31);
            s=ReloadState(s);
            Check(s.visits[0].remaining==33 && s.money==1200 && s.TodayNet==-1900);
            s.Advance(32);
            Check(s.IsBusy(0));
            s.Advance(1);
            Check(!s.IsBusy(0) && s.Valid());
            s.pace=ClubPace.Original;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void NewClubCanRefundPartsAndEarnASecondRig()
        {
            var s=ClubState.NewGame();
            Check(!s.CanBuy(ComponentPack.Profile) && !s.BuyPart(ComponentPack.Profile) && s.money==3100);
            Check(s.BuyPart(ComponentPack.Steel) && s.AdvanceDelivery(16) && s.Unpack());
            Check(s.Place(new Station(4,2,0)) && s.BuyPart(ComponentPack.Belt));
            s=ReloadState(s);
            Check(s.ReturnParts() && !s.ReturnParts() && s.money==3100);
            Check(s.Order() && s.AdvanceDelivery(16) && s.Unpack() && s.Place(new Station(4,2,0)));
            for(int i=0;i<9;i++)
            {
                if(s.stations[0].NeedsCleaning) Check(s.Clean(0));
                Check(!s.Order() && s.TryCheckIn(0) && s.Seat(0));
                s.Advance(64);
            }
            Check(s.money==2000 && s.Order() && s.money==0 && s.AdvanceDelivery(16));
            Check(s.Unpack() && s.Place(new Station(10,2,0)) && s.Valid());
            Check(ReloadState(s).stations.Count==2);
        }

        [NUnit.Framework.Test]
        public void NewAnnexRequiresTwentyPaidVisitsAcrossShifts()
        {
            var s=ClubState.NewGame();
            Check(s.Order() && s.AdvanceDelivery(16) && s.Unpack() && s.Place(new Station(4,2,0)));
            for(int i=0;i<20;i++)
            {
                if(i==13)
                {
                    Check(s.money==2400 && s.EndAdmissions() && s.StartNextDay());
                    s=ReloadState(s);
                    Check(s.TodayNet==0 && s.StartingFunds==3100);
                }
                if(s.stations[0].NeedsCleaning) Check(s.Clean(0));
                Check(!s.Expand() && s.TryCheckIn(0) && s.Seat(0));
                s.Advance(s.RideSeconds);
            }
            Check(s.Expand() && s.money==700 && s.TodayNet==-1700 && s.Valid());
            Check(s.EndAdmissions() && s.StartNextDay());
            s=ReloadState(s);
            Check(s.Expanded && !s.CanExpand && s.TodayNet==0 && s.money==700);
        }

        static ClubState ReloadState(ClubState state)
        {
            using var stream=new MemoryStream();
            SaveSlot.Write(stream,state);
            stream.Position=0;
            return SaveSlot.Read(stream);
        }

        static ClubState ClubWithSessions(int count)
        {
            var s=LegacyClub();
            Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(4,2,0)));
            for(int i=0;i<count;i++)
            {
                if(s.stations[0].NeedsCleaning) Check(s.Clean(0));
                Check(s.TryCheckIn(0) && s.Seat(0));
                s.Advance(ClubState.SessionLength);
            }
            return s;
        }

        [NUnit.Framework.Test]
        public void BaristaAndAttendantChargeOnceAndExpireTogether()
        {
            var s=BaristaReady();
            int cash=s.money;
            Check(!s.WindowOpen && s.CanHireBarista && s.HireBarista() && s.WindowOpen);
            Check(s.HireAttendant() && !s.HireBarista() && !s.HireAttendant() && s.ServiceRig(0));
            Check(s.TodayWages==198 && s.TotalWages==198 && s.money==cash-198);
            Check(s.SetCoffeePrice(16) && s.TryCheckIn(0) && s.Seat(0) && s.WindowBudget==12);
            s=ReloadState(s);
            cash=s.money;
            int stock=s.CoffeeStock;
            Check(s.ServeByBarista() && !s.ServeWindow() && !s.ServeByBarista());
            Check(s.money==cash+12 && s.CoffeeStock==stock-1 && s.TodayWindowRevenue==36);
            s=ReloadState(s);
            Check(s.TodayBaristaSales==1 && s.TodayBaristaRevenue==12 && !s.ServeByBarista());
            s.Advance(s.RideSeconds);
            Check(s.EndAdmissions() && !s.CanHireBarista && s.StartNextDay());
            s=ReloadState(s);
            Check(!s.AttendantHired && !s.BaristaHired && !s.WindowOpen && s.CanHireBarista);
            Check(s.BaristaShifts==1 && s.AttendantShifts==1 && s.TotalWages==198 && s.TodayWages==0);
            Check(s.TodayNet==0 && s.money==cash+12 && s.TodayBaristaSales==0 && s.TodayBaristaRevenue==0);
            Check(s.HireBarista() && s.BaristaShifts==2 && s.TotalWages==246 && s.TodayNet==-48);
            Check(s.TryCheckIn(0) && s.WindowBudget==8 && s.SetWindowOpen(false) && !s.ServeByBarista());
            Check(ReloadState(s).TodayBaristaSales==0);
        }

        static ClubState BaristaReady()
        {
            var s=ClubWithSessions(0);
            Check(s.OrderCoffee() && s.Receive() && s.Unpack() && s.FitCoffee());
            Check(s.SetCoffeePrice(8) && s.SetWindowOpen(true));
            for(int i=0;i<3;i++)
            {
                Check(s.TryCheckIn(0) && s.Seat(0) && !s.HireBarista() && !s.ServeByBarista());
                Check(s.ServeWindow());
                s.Advance(s.RideSeconds);
            }
            Check(s.SetWindowOpen(false) && s.WindowSold==3);
            return s;
        }

        [NUnit.Framework.Test]
        public void BaristaCannotClaimUnlockSalesOrInventPriorShifts()
        {
            var s=BaristaReady();
            int cash=s.money;
            s.money=47;
            Check(!s.HireBarista() && !s.WindowOpen && s.money==47);
            s.money=cash;
            Check(s.HireBarista() && s.Valid());
            s.baristaCups.small=1;
            Check(!s.Valid());
            s.baristaCups.small=0;
            s.priorBaristaShifts=1;
            s.money-=ClubState.BaristaWage;
            Check(!s.Valid());
            s.priorBaristaShifts=0;
            s.money+=ClubState.BaristaWage;
            Check(s.Clean(0) && s.TryCheckIn(0) && s.ServeByBarista() && s.TodayBaristaRevenue==8 && s.Valid());
            s.baristaCups.small=0;
            s.baristaCups.regular=1;
            Check(!s.Valid());
            s.baristaCups.large=int.MaxValue;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void WindowSaleSharesStockButNeverBooksASecondVisit()
        {
            var s=ClubWithSessions(0);
            Check(!s.WindowOpen && !s.SetWindowOpen(true));
            Check(s.OrderCoffee() && s.Receive() && s.Unpack() && s.FitCoffee());
            Check(s.SetWindowOpen(true) && !s.WindowPending && s.WindowBudget==0);
            Check(s.TryCheckIn(0) && s.Seat(0) && s.CoffeeStock==11 && s.WindowBudget==12);
            s=ReloadState(s);
            Check(s.WindowPending && s.WindowOpen && s.SetCoffeePrice(16) && !s.ServeWindow());
            Check(s.WindowPending && s.CoffeeStock==11 && s.visits[0].coffeePaid==12);
            int before=s.money;
            Check(s.SetCoffeePrice(8) && s.ServeWindow() && !s.ServeWindow() && !s.SkipWindow());
            Check(s.money==before+8 && s.WindowSold==1 && s.TodayWindowRevenue==8);
            Check(s.CoffeeStock==10 && s.CoffeeSold==2 && s.CoffeeRevenue==20);
            Check(s.paidVisits==1 && s.visits.Count==1 && s.Walkouts==0 && s.TodayRevenue==120);
            s=ReloadState(s);
            Check(!s.WindowPending && s.WindowBudget==0 && s.visits[0].coffeePaid==12);
            s.Advance(s.RideSeconds);
            Check(s.TryCheckIn(0) && s.Seat(0) && s.WindowBudget==8 && s.SkipWindow());
            Check(!s.SkipWindow() && s.SetWindowOpen(false) && s.SetWindowOpen(true) && !s.WindowPending);
            s.Advance(s.RideSeconds);
            Check(s.EndAdmissions() && !s.WindowOpen && !s.SetWindowOpen(true) && s.StartNextDay());
            s=ReloadState(s);
            Check(s.TodayWindowSold==0 && s.TodayWindowRevenue==0 && s.WindowRevenue==8 && s.TodayNet==0);
            Check(s.SetWindowOpen(true) && s.TryCheckIn(0) && s.WindowBudget==16);
            Check(s.SetCoffeePrice(16) && s.ServeWindow() && s.TodayWindowRevenue==16);
            Check(ReloadState(s).WindowRevenue==24);
        }

        [NUnit.Framework.Test]
        public void OneWaitingOrderReservesTheLastCupUntilServedOrCancelled()
        {
            var s=WithBudgetRig();
            Check(s.OrderCoffee() && s.Receive() && s.Unpack() && s.FitCoffee() && s.SetCoffeePrice(8));
            Check(s.SetWindowOpen(true));
            for(int i=0;i<7;i++)
            {
                if(s.stations[0].NeedsCleaning) Check(s.Clean(0));
                if(s.NextGuest.needsDirect) s.missingDirect++;
                Check(s.TryCheckIn(0) && s.Seat(0));
                if(i<5) Check(s.ServeWindow());
                else Check(s.WindowBudget==16 && s.CoffeeStock==1);
                s.Advance(s.RideSeconds);
            }
            s=ReloadState(s);
            Check(s.WindowSold==5 && s.CoffeeSold==11 && s.CoffeeStock==1);
            var closing=ReloadState(s);
            Check(closing.EndAdmissions() && !closing.WindowPending && !closing.ServeWindow());
            Check(closing.CoffeeStock==1 && closing.StartNextDay() && !closing.WindowOpen && closing.Valid());
            var cancel=ReloadState(s);
            Check(cancel.SetWindowOpen(false) && cancel.SetWindowOpen(true) && !cancel.WindowPending);
            Check(cancel.TryCheckIn(0) && cancel.CoffeeStock==0 && !cancel.WindowPending && cancel.Valid());
            Check(s.ServeWindow() && s.CoffeeStock==0 && s.WindowSold==6 && s.CoffeeRevenue==96);
            Check(s.TryCheckIn(0) && !s.WindowPending && s.visits[0].coffeePaid==0 && s.Valid());
        }

        [NUnit.Framework.Test]
        public void WindowLedgerRejectsImpossibleBudgetsAndMisattributedDriverSales()
        {
            var s=ClubWithSessions(0);
            Check(s.OrderCoffee() && s.Receive() && s.Unpack() && s.FitCoffee());
            Check(s.SetWindowOpen(true) && s.TryCheckIn(0) && s.ServeWindow() && s.Valid());
            var high=ReloadState(s);
            high.coffee.window.regular--;
            high.coffee.window.large++;
            high.money+=4;
            Check(!high.Valid());
            var forged=ReloadState(s);
            forged.coffee.window.offers=int.MaxValue;
            Check(!forged.Valid());
            s.visits[0].coffeePaid=0;
            s.visits[0].coffeeGuest=0;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void CoffeeDeliveryIsExclusiveAndRefundableAcrossShifts()
        {
            Check(!ClubState.NewGame().OrderCoffee());
            var s=ClubWithSessions(0);
            Check(s.OrderCoffee() && !s.OrderTelemetry(0) && !s.Order() && !s.BuyPart(ComponentPack.Steel));
            Check(!s.AdvanceDelivery(2) && !s.FitCoffee() && s.CancelCoffee() && s.money==3000);
            Check(s.OrderCoffee() && s.AdvanceDelivery(3) && !s.FitCoffee() && s.Unpack());
            Check(!s.ReadyToPlace && !s.Place(new Station(10,2,0)) && s.EquipmentPaid==2000);
            Check(s.EndAdmissions() && s.StartNextDay());
            s=ReloadState(s);
            Check(s.CancelCoffee() && !s.CancelCoffee() && s.TodayCoffeeSpent==-240 && s.TodayNet==240);
            Check(s.OrderTelemetry(0) && !s.OrderCoffee() && s.CancelTelemetry() && s.Valid());
        }

        static ClubState EmptyMachine()
        {
            var s=WithBudgetRig();
            Check(!s.OrderBulkCoffee() && s.OrderCoffee() && s.Receive() && s.Unpack() && s.FitCoffee());
            Check(!s.CanOrderBulkCoffee && s.SetCoffeePrice(8) && s.SetWindowOpen(true));
            for(int i=0;i<7;i++)
            {
                if(s.stations[0].NeedsCleaning) Check(s.Clean(0));
                if(s.NextGuest.needsDirect) s.missingDirect++;
                Check(s.TryCheckIn(0) && s.Seat(0));
                if(i<5) Check(s.ServeWindow());
                s.Advance(s.RideSeconds);
            }
            Check(s.ServeWindow() && s.CoffeeStock==0 && s.Valid());
            return s;
        }

        [NUnit.Framework.Test]
        public void BaristaUsesWholesaleStockBeforeStandardRefill()
        {
            var s=EmptyMachine();
            Check(s.OrderBulkCoffee() && s.Receive() && s.Unpack() && s.FitCoffee());
            Check(s.HireBarista());
            int wholesale=0, regular=0;
            for(int i=0;i<60 && s.CoffeeStock>0;i++)
            {
                if(s.NextGuest.needsDirect) { s.missingDirect++; continue; }
                if(s.stations[0].NeedsCleaning) Check(s.Clean(0));
                Check(s.TryCheckIn(0) && s.Seat(0));
                if(s.WindowPending)
                {
                    if(s.BulkRemaining>0) wholesale++;
                    else regular++;
                    Check(s.ServeByBarista());
                }
                s.Advance(s.RideSeconds);
                Check(s.Valid());
                if(s.CoffeeStock<=12 && s.BulkRemaining>0 && s.CoffeeSpent==300)
                {
                    int reserve=s.BulkRemaining;
                    Check(s.OrderCoffee() && s.Receive() && s.Unpack() && s.FitCoffee());
                    s=ReloadState(s);
                    Check(s.BulkRemaining==reserve && s.CoffeeStock==reserve+12);
                }
            }
            Check(wholesale>0 && regular>0 && s.BaristaCostCents==250*wholesale+300*regular);
            Check(s.EndAdmissions() && s.StartNextDay() && s.BaristaCostCents==0 && s.Valid());
        }

        [NUnit.Framework.Test]
        public void BulkRefundCarriesExactChargeAcrossDays()
        {
            var s=EmptyMachine();
            int cash=s.money;
            Check(s.OrderBulkCoffee() && s.money==cash-60 && !s.OrderCoffee() && !s.OrderBulkCoffee());
            Check(s.EndAdmissions() && s.StartNextDay());
            s=ReloadState(s);
            Check(s.BulkCoffeePending && s.CoffeeOrderCost==60 && s.CancelCoffee() && !s.CancelCoffee());
            Check(s.TodayCoffeeSpent==-60 && s.money==cash && s.CoffeeOrderCost==36 && s.Valid());
        }

        [NUnit.Framework.Test]
        public void BulkBoxFillsTwoBatchesAndRejectsForgedDiscounts()
        {
            var s=EmptyMachine();
            Check(s.OrderBulkCoffee() && s.Receive() && s.Unpack() && s.FitCoffee() && !s.FitCoffee());
            s=ReloadState(s);
            Check(s.BulkCoffeeOrders==1 && s.CoffeeSpent==300 && s.CoffeeStock==24 && !s.CanOrderCoffee);
            s.coffee.bulkPending=true;
            Check(!s.Valid());
            s.coffee.bulkPending=false;
            s.coffee.bulkOrders++;
            s.money+=12;
            Check(!s.Valid());
        }
        [NUnit.Framework.Test]
        public void CoffeeDemandAndRestockSurviveReload()
        {
            var s=ClubWithSessions(0);
            Check(s.OrderCoffee() && s.Receive() && s.Unpack() && s.FitCoffee() && !s.FitCoffee());
            Check(s.CoffeeStock==12 && s.OrderCoffee() && s.Receive() && s.Unpack() && s.FitCoffee());
            Check(s.CoffeeStock==24 && !s.CanOrderCoffee && s.CoffeeSpent==276 && !s.SetCoffeePrice(9));
            foreach(int drink in new[]{16,12,0,0,12,16})
            {
                if(s.stations[0].NeedsCleaning) Check(s.Clean(0));
                Check(s.SetCoffeePrice(drink==0?12:drink) && s.TryCheckIn(0) && s.Seat(0));
                Check(s.SetCoffeePrice(8) && !s.TryCheckIn(0));
                s=ReloadState(s);
                Check(s.visits[0].coffeePaid==drink && s.ChargedRate(s.visits[0])==100);
                s.Advance(30);
            }
            Check(s.TodayCoffeeRevenue==56 && s.TodayCoffeeSold==4 && s.CoffeeStock==20 && s.money==3380);
            Check(s.EndAdmissions() && s.StartNextDay());
            s=ReloadState(s);
            Check(s.TodayNet==0 && s.CoffeeRevenue==56 && s.TodayCoffeeSold==0 && s.CoffeePrice==8);
        }

        [NUnit.Framework.Test]
        public void TelemetryPrecedesCoffeeAndInvalidReceiptsFailValidation()
        {
            var s=ClubWithSessions(0);
            Check(s.Upgrade(0) && s.OrderTelemetry(0) && s.Receive() && s.Unpack() && s.InstallTelemetry(0));
            Check(s.OrderCoffee() && s.Receive() && s.Unpack() && s.FitCoffee() && s.SetCoffeePrice(8));
            Check(s.TryCheckIn(0) && s.Seat(0) && s.ChargedRate(s.visits[0])==200 && s.CoffeeSold==0);
            s.Advance(30);
            Check(s.TryCheckIn(0) && s.Seat(0) && s.CoffeeStock==12);
            s.Advance(30);
            Check(s.SetPrices(90,150) && s.TryCheckIn(0));
            s=ReloadState(s);
            Check(s.ChargedRate(s.visits[0])==175 && s.visits[0].coffeePaid==8 && s.CoffeeSold==1);
            s.visits[0].coffeePaid=16;
            Check(!s.Valid());
            s.visits[0].coffeePaid=8;
            s.coffee.batches=int.MaxValue;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void TelemetrySharesDeliveryAndRefundsOnceAtEveryStage()
        {
            var s=ClubWithSessions(0);
            Check(!s.CanOrderTelemetry(-1) && !s.OrderTelemetry(1));
            foreach(var stage in new[]{Delivery.InTransit,Delivery.Box,Delivery.Kit})
            {
                Check(s.OrderTelemetry(0) && s.telemetryTarget==1 && s.money==2400);
                Check(!s.Order() && !s.BuyPart(ComponentPack.Steel) && !s.OrderTelemetry(0));
                Check(!s.AdvanceDelivery(1) && !s.InstallTelemetry(0) && s.Available(0));
                if(stage!=Delivery.InTransit) Check(s.AdvanceDelivery(2) && s.Available(0));
                if(stage==Delivery.Kit) Check(s.Unpack() && !s.Available(0));
                s=ReloadState(s);
                Check(s.delivery==stage && s.TelemetryPending && s.EquipmentPaid==2600);
                Check(!s.ReadyToPlace && !s.Place(new Station(10,2,0)) && !s.ReturnParts());
                Check(s.CancelTelemetry() && !s.CancelTelemetry() && s.money==3000 && s.Available(0));
                Check(s.Valid() && !s.TelemetryPending && s.delivery==Delivery.None && s.transitElapsed==0);
            }
            Check(s.OrderTelemetry(0) && s.EndAdmissions() && s.StartNextDay());
            s=ReloadState(s);
            Check(s.CancelTelemetry() && s.TodayCost==-600 && s.TodayNet==600);
            Check(s.BuyPart(ComponentPack.Steel) && !s.CanOrderTelemetry(0) && s.Receive() && s.Unpack());
            Check(s.Place(new Station(10,2,0)) && !s.OrderTelemetry(0) && s.ReturnParts());
            Check(s.Order() && !s.OrderTelemetry(0) && !s.CancelTelemetry());
        }

        [NUnit.Framework.Test]
        public void UnpackedTelemetryReservesOnlyItsTargetAndAllowsCleaning()
        {
            var s=ClubWithSessions(2);
            Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(10,2,0)));
            Check(s.TryCheckIn(0) && s.Seat(0) && s.OrderTelemetry(0));
            Check(s.Receive() && !s.InstallTelemetry(0) && s.Unpack());
            Check(!s.InstallTelemetry(1) && !s.InstallTelemetry(0) && s.Available(1));
            s=ReloadState(s);
            s.Advance(ClubState.SessionLength);
            Check(s.stations[0].NeedsCleaning && !s.InstallTelemetry(0) && s.Clean(0));
            Check(!s.Available(0) && !s.TryCheckIn(0) && s.Available(1));
            Check(s.InstallTelemetry(0) && !s.CancelTelemetry() && !s.InstallTelemetry(0));
            s=ReloadState(s);
            Check(s.stations[0].telemetry && !s.stations[1].telemetry && s.Available(0));
            Check(!s.OrderTelemetry(0) && s.OrderTelemetry(1) && s.telemetryTarget==2);
            Check(s.money==100 && s.Receive() && s.Unpack() && !s.InstallTelemetry(0));
            Check(s.InstallTelemetry(1) && s.EquipmentPaid==5200 && s.Valid());
        }

        [NUnit.Framework.Test]
        public void TelemetryLocksReceiptsAndSurvivesAPendingUpgradeAndRepricing()
        {
            var s=ClubWithSessions(0);
            Check(s.OrderTelemetry(0) && s.Receive() && s.Unpack() && s.InstallTelemetry(0));
            Check(s.TryCheckIn(0) && !s.TryCheckIn(0) && s.Seat(0) && s.Upgrade(0));
            Check(s.Rate(0)==100 && s.visits[0].telemetryPaid && s.ChargedRate(s.visits[0])==125);
            s=ReloadState(s);
            Check(s.StandardRevenue==100 && s.TodayTelemetryRevenue==25 && s.money==725);
            s.Advance(ClubState.SessionLength);
            Check(s.IsDirect(0) && s.stations[0].telemetry && s.EndAdmissions() && s.StartNextDay());
            // Budget $175 buys the rig alone. The following guest can spend $200.
            Check(s.NextGuest.budget==175 && s.TryCheckIn(0) && s.Seat(0));
            Check(!s.visits[0].telemetryPaid && s.ChargedRate(s.visits[0])==175);
            s.Advance(ClubState.SessionLength);
            Check(s.TryCheckIn(0) && s.visits[0].telemetryPaid && s.SetPrices(120,200));
            s=ReloadState(s);
            Check(s.ChargedRate(s.visits[0])==200 && s.PremiumRevenue==350 && s.TodayTelemetryRevenue==25);
            Check(s.TodayRevenue==375 && s.TodayNet==375 && s.TelemetryRevenue==50 && s.Revenue==500);
            Check(s.money==1100 && s.EquipmentMargin==-3900);
        }

        [NUnit.Framework.Test]
        public void TelemetryNeverExceedsBudgetEvenAfterARejectedArrival()
        {
            var s=ClubWithSessions(3);
            Check(s.Clean(0) && s.Upgrade(0) && s.SetPrices(100,200));
            Check(s.OrderTelemetry(0) && s.Receive() && s.Unpack() && s.InstallTelemetry(0));
            Check(!s.NextGuest.Accepts(s.Rate(0)));
            s.overBudget++;
            Check(!s.NextGuest.Accepts(s.Rate(0)));
            s.overBudget++;
            Check(s.NextGuest.needsDirect && s.NextGuest.budget==200 && s.TryCheckIn(0));
            s=ReloadState(s);
            Check(s.ChargedRate(s.visits[0])==200 && !s.visits[0].telemetryPaid && s.TelemetryRevenue==0);
            s.visits[0].telemetryPaid=true;
            s.telemetrySales++;
            s.money+=ClubState.TelemetryFee;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void RejectForgedTelemetryOrdersAndReceipts()
        {
            var s=ClubWithSessions(0);
            Check(s.Order() && s.Receive() && s.Unpack());
            var fake=new Station(10,2,0) {telemetry=true};
            Check(!s.Place(fake) && s.Valid());
            s=ClubWithSessions(0);
            Check(s.OrderTelemetry(0));
            s.telemetryTarget=-1;
            Check(!s.Valid() && !s.CancelTelemetry());
            s.telemetryTarget=2;
            Check(!s.Valid() && !s.CancelTelemetry());
            s.telemetryTarget=1;
            s.shipment=ComponentPack.Steel;
            Check(!s.Valid() && !s.CancelTelemetry());
            s.shipment=ComponentPack.None;
            Check(s.Receive() && s.Unpack() && s.InstallTelemetry(0) && s.TryCheckIn(0) && s.Valid());
            s.visits[0].telemetryPaid=false;
            Check(!s.Valid());
            s.visits[0].telemetryPaid=true;
            s.telemetrySales++;
            s.money+=ClubState.TelemetryFee;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void AnnexChargesOnceAtClosingAndCarriesAcrossShifts()
        {
            var s=ClubWithSessions(9);
            Check(!s.CanExpand && !s.Expand() && s.money==3900);
            Check(s.Clean(0) && s.TryCheckIn(0) && s.Seat(0));
            s.Advance(ClubState.SessionLength);
            Check(s.HireAttendant() && s.EndAdmissions() && s.CanExpand && s.Expand());
            s=ReloadState(s);
            Check(s.Expanded && !s.CanExpand && !s.Expand() && s.money==1450);
            Check(s.TodayExpansionCost==2400 && s.TodayCost==2000 && s.EquipmentMargin==-1000);
            Check(s.TodayNet==-3550 && s.StartNextDay());
            s=ReloadState(s);
            Check(s.TotalExpansionCost==2400 && s.TodayExpansionCost==0 && s.TodayNet==0);
            Check(!s.Expand() && s.money==1450 && s.TotalWages==150);
        }

        [NUnit.Framework.Test]
        public void AnnexRequiresAvailableCashAndContainsTheEntireKit()
        {
            var s=ClubWithSessions(10);
            var corner=new Station(19,-2,0);
            Check(s.Order() && s.Receive() && s.Unpack() && !s.Place(corner));
            Check(!s.CanExpand && !s.Expand() && s.money==2000);
            for(int i=0;i<4;i++)
            {
                if(s.stations[0].NeedsCleaning) Check(s.Clean(0));
                Check(s.TryCheckIn(0) && s.Seat(0));
                s.Advance(ClubState.SessionLength);
            }
            Check(s.Expand() && s.money==0 && s.FitsHall(new Station(13,4,0)));
            Check(!s.FitsHall(new Station(14,4,0)) && !s.FitsHall(new Station(18,0,0)));
            Check(s.FitsHall(new Station(29,4,0)) && !s.FitsHall(new Station(30,4,0)));
            Check(s.FitsHall(new Station(27,6,1)) && !s.FitsHall(new Station(28,6,1)));
            Check(!s.FitsHall(new Station(27,7,1)) && !s.FitsHall(new Station(int.MaxValue,0,1)));
            Check(!s.Place(new Station(20,0,1)) && s.Place(corner));
            s=ReloadState(s);
            Check(s.stations.Count==2 && s.TryCheckIn(1) && s.Valid());
        }

        [NUnit.Framework.Test]
        public void AnnexWorksiteSurvivesReloadAndCannotCrossDivider()
        {
            var s=ClubWithSessions(14);
            Check(s.BuyPart(ComponentPack.Steel) && s.Receive() && s.Unpack());
            var spot=new Station(21,0,1);
            Check(!s.Place(spot) && s.Expand() && s.Place(spot));
            s=ReloadState(s);
            Check(s.BuyPart(ComponentPack.Belt) && s.Receive() && s.Unpack());
            s.worksite.x=20;
            Check(!s.Valid() && !s.FitPart());
            s.worksite=spot;
            Check(s.FitPart() && s.BuyPart(ComponentPack.Flat) && s.Receive() && s.Unpack());
            s=ReloadState(s);
            Check(s.FitPart() && s.stations.Count==2 && s.money==0 && s.Valid());
            s.annexDay=0;
            s.money+=ClubState.AnnexPrice;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void AnnexRejectsImpossiblePurchaseDaysAndMissingPayment()
        {
            var s=ClubWithSessions(9);
            s.annexDay=1;
            s.money-=ClubState.AnnexPrice;
            Check(!s.Valid());
            s=ClubWithSessions(10);
            s.annexDay=1;
            Check(!s.Valid());
            s.money-=ClubState.AnnexPrice;
            Check(s.Valid());
            s.annexDay=2;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void AttendantRequiresAnOpenClubAnInstalledRigAndEnoughCash()
        {
            var s=LegacyClub();
            Check(!s.CanHireAttendant && !s.HireAttendant() && s.money==ClubState.Budget);
            Check(s.Order() && s.Receive() && s.Unpack() && !s.HireAttendant());
            Check(s.Place(new Station(4,2,0)) && s.Upgrade(0) && s.EndAdmissions());
            Check(!s.CanHireAttendant && !s.HireAttendant() && s.TotalWages==0);
            Check(s.StartNextDay() && s.money==1200);
            for(int shift=0;shift<8;shift++)
            {
                Check(s.CanHireAttendant && s.HireAttendant() && !s.CanHireAttendant);
                Check(!s.HireAttendant() && s.TodayNet==-150 && s.TodayCost==0);
                Check(s.EndAdmissions() && s.StartNextDay() && !s.AttendantHired);
            }
            s=ReloadState(s);
            Check(s.money==0 && !s.CanHireAttendant && !s.HireAttendant());
            Check(s.TotalWages==1200 && s.TodayWages==0 && s.TodayNet==0 && s.EquipmentMargin==-3800);
        }

        [NUnit.Framework.Test]
        public void HiringDuringAssemblyLeavesTheIncompleteRigRefundable()
        {
            var s=LegacyClub();
            Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(3,2,0)));
            for(int i=0;i<8;i++)
            {
                Check(s.TryCheckIn(0) && s.Seat(0));
                s.Advance(ClubState.SessionLength);
                if(s.stations[0].NeedsCleaning) Check(s.Clean(0));
            }
            Check(s.BuyPart(ComponentPack.Profile) && s.Receive() && s.Unpack() && s.Place(new Station(10,2,0)));
            Check(s.BuyPart(ComponentPack.Direct) && s.Receive() && s.Unpack() && s.FitPart());
            Check(s.CanBuy(ComponentPack.Wide) && s.HireAttendant() && !s.CanBuy(ComponentPack.Wide));
            s=ReloadState(s);
            Check(s.money==1450 && s.PartsPaid==2200 && s.ReturnParts() && !s.ReturnParts());
            Check(s.money==3650 && s.TotalWages==150 && s.AttendantHired && s.Available(0) && s.Valid());
        }

        [NUnit.Framework.Test]
        public void PaidAttendantFinishesLastRigAfterClosingWithoutRenewingOnReload()
        {
            var s=LegacyClub();
            Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(4,2,0)));
            Check(s.HireAttendant() && s.TodayWages==150 && s.money==2850);
            Check(!s.ServiceRig(-1) && !s.ServiceRig(1) && !s.ServiceRig(0));
            for(int i=0;i<Station.CleaningInterval;i++)
            {
                Check(s.TryCheckIn(0) && s.Seat(0) && !s.ServiceRig(0));
                if(i+1<Station.CleaningInterval) s.Advance(ClubState.SessionLength);
            }
            Check(s.EndAdmissions() && !s.StartNextDay() && s.AttendantHired);
            s=ReloadState(ReloadState(s));
            Check(s.TodayServices==0 && s.TotalWages==150 && !s.HireAttendant());
            s.Advance(ClubState.SessionLength);
            Check(s.ServiceRig(0) && !s.ServiceRig(0) && s.Available(0));
            s=ReloadState(s);
            Check(s.TodayServices==1 && s.TodayCost==2000 && s.TodayNet==-1850 && s.money==3150);
            Check(s.StartNextDay() && !s.AttendantHired && s.TodayServices==0 && s.TodayWages==0);
            s=ReloadState(s);
            Check(s.TodayNet==0 && s.TotalWages==150 && s.money==3150 && s.CanHireAttendant);
            Check(s.HireAttendant() && s.TotalWages==300 && s.money==3000 && s.Valid());
        }

        [NUnit.Framework.Test]
        public void CarriedDirtCanBeServicedOnceAndManualCleaningEarnsNoService()
        {
            var s=LegacyClub();
            foreach(int x in new[]{3,10})
                Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(x,2,0)));
            for(int i=0;i<Station.CleaningInterval;i++)
            {
                Check(s.TryCheckIn(0) && s.Seat(0) && s.TryCheckIn(1) && s.Seat(1));
                s.Advance(ClubState.SessionLength);
            }
            Check(s.EndAdmissions() && s.StartNextDay() && !s.ServiceRig(0) && !s.Available(0));
            Check(s.HireAttendant() && s.Clean(1) && !s.ServiceRig(1) && s.TodayServices==0);
            Check(s.ServiceRig(0) && !s.Clean(0));
            s=ReloadState(s);
            Check(s.TodayServices==1 && s.TodaySessions==0 && s.TodayNet==-150);
        }

        [NUnit.Framework.Test]
        public void LegacyPayrollDefaultsAndInvalidShiftRecords()
        {
            const string old="<ClubState><version>1</version><money>3000</money>"+
                "<stations><Station><x>4</x><z>2</z></Station></stations></ClubState>";
            using var stream=new MemoryStream(System.Text.Encoding.UTF8.GetBytes(old));
            var s=SaveSlot.Read(stream);
            Check(!s.TelemetryPending && !s.stations[0].telemetry && s.TelemetryRevenue==0);
            Check(!s.Expanded && s.TotalExpansionCost==0 && s.TodayExpansionCost==0);
            Check(!s.AttendantHired && s.TotalWages==0 && s.TodayServices==0 && s.CanHireAttendant);
            s.servicesThisShift=1;
            Check(!s.Valid());
            s.servicesThisShift=0;
            Check(s.HireAttendant() && s.Valid());
            s.money+=ClubState.AttendantWage;
            Check(!s.Valid());
            s.money-=ClubState.AttendantWage;
            s.servicesThisShift=-1;
            Check(!s.Valid());
            s.servicesThisShift=1;
            Check(!s.Valid());
            s.servicesThisShift=0;
            s.priorAttendantShifts=1;
            s.money-=ClubState.AttendantWage;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void PricesChangeTogetherAndOnlyInstalledTiersBoostDemand()
        {
            var s=LegacyClub();
            Check(!s.SetPrices(90,180) && !s.SetPrices(110,150));
            Check(s.StandardPrice==100 && s.PremiumPrice==175);
            Check(s.SetPrices(90,150) && s.AdmissionDelaySeconds==7);
            foreach(int x in new[]{3,10})
                Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(x,2,0)));
            Check(s.AdmissionDelaySeconds==6 && s.PreviewDelay(100,150)==7 && s.Rate(0)==90);
            Check(s.CurrentPaybackSessions(false)==23 && s.CurrentPaybackSessions(true)==30);
            for(int i=0;i<9;i++)
            {
                Check(s.TryCheckIn(0) && s.Seat(0));
                s.Advance(ClubState.SessionLength);
                if(s.stations[0].NeedsCleaning) Check(s.Clean(0));
            }
            Check(s.Upgrade(1) && s.AdmissionDelaySeconds==5 && s.EndAdmissions());
            Check(s.SetPrices(120,200) && !s.TryCheckIn(0) && s.TodayRevenue==810);
            s=ReloadState(s);
            Check(s.closed && s.Rate(0)==120 && s.Rate(1)==200 && s.StartNextDay());
            Check(s.AdmissionDelaySeconds==4 && s.PreviewDelay(90,150)==2);
            Check(s.SetPrices(90,150) && s.AdmissionDelaySeconds==2 && s.TodayNet==0);
        }

        [NUnit.Framework.Test]
        public void ActiveReceiptsAndMixedShiftTotalsSurviveRepricingAndReload()
        {
            var s=LegacyClub();
            Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(4,2,0)));
            Check(s.SetPrices(120,175) && s.TryCheckIn(0) && s.SetPrices(90,150));
            Check(s.ChargedRate(s.visits[0])==120 && s.Rate(0)==90 && s.Seat(0));
            s.Advance(30);
            Check(s.TryCheckIn(0) && s.Upgrade(0) && s.Seat(0) && !s.IsDirect(0));
            s=ReloadState(s);
            Check(s.ChargedRate(s.visits[0])==90 && s.TodayStandardRevenue==210);
            s.Advance(30);
            Check(s.IsDirect(0) && s.TryCheckIn(0) && !s.TryCheckIn(0) && s.Seat(0));
            Check(s.SetPrices(120,200) && s.EndAdmissions());
            s=ReloadState(s);
            Check(s.ChargedRate(s.visits[0])==150 && s.Rate(0)==200 && s.DirectUplift==60);
            Check(s.TodayPremiumRevenue==150 && s.TodayRevenue==360 && s.money==1560);
            s.Advance(30);
            Check(s.Clean(0) && s.StartNextDay() && s.TryCheckIn(0));
            s=ReloadState(s);
            Check(s.TodayStandardRevenue==0 && s.TodayPremiumRevenue==200 && s.TodayNet==200);
            Check(s.StandardRevenue==210 && s.PremiumRevenue==350 && s.DirectUplift==140);
            Check(s.EquipmentMargin==-3240 && s.money==1760);
        }

        [NUnit.Framework.TestCase(90,150,450,750,6)]
        [NUnit.Framework.TestCase(100,175,500,875,5)]
        [NUnit.Framework.TestCase(120,200,480,600,15)]
        [NUnit.Framework.TestCase(100,200,500,600,18)]
        public void CompareTheSameSixArrivalsBeforeReplacingAnS1(int standard,int premium,int s1,int d1,int groups)
        {
            foreach(bool direct in new[]{false,true})
            {
                var s=LegacyClub();
                Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(4,2,0)));
                Check(s.SetPrices(standard,premium) && (!direct || s.Upgrade(0)));
                int opening=s.money;
                Check(s.ProjectedDirectRevenue==d1 && s.ProjectedRigRevenue(false)==s1 && s.DirectPaybackGroups==groups);
                for(int i=0;i<ClubState.DemandCycle;i++)
                {
                    if(s.stations[0].NeedsCleaning) Check(s.Clean(0));
                    var guest=s.NextGuest;
                    if(!guest.Accepts(s.Rate(0),direct))
                    {
                        if(guest.needsDirect) s.missingDirect++;
                        else s.overBudget++;
                        continue;
                    }
                    Check(s.TryCheckIn(0) && s.Seat(0));
                    s.Advance(s.RideSeconds);
                }
                Check(s.money-opening==(direct ? d1 : s1) && s.Valid());
            }
        }

        [NUnit.Framework.Test]
        public void WholeFloorQuoteMatchesSixReceiptsWithoutDoubleCounting()
        {
            var s=ClubWithSessions(14);
            Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(10,2,0)));
            Check(s.Upgrade(1) && s.SetPrices(120,200));
            Check(s.PreviewFloor(100,175).receipts==750 && s.PreviewFloor(120,200).receipts==760);
            Check(s.OrderTelemetry(0) && s.Receive() && s.Unpack() && s.InstallTelemetry(0));
            int cash=s.money;
            var quote=s.PreviewFloor(120,200);
            Check(quote.sessions==5 && quote.receipts==835 && quote.timing==75 && s.money==cash);
            // Arrivals 2 through 7. Two direct, three standard and one too expensive.
            foreach(int i in new[]{1,-1,0,1,0,0})
            {
                if(i<0)
                {
                    Check(!s.CanServeNext(120,200));
                    s.overBudget++;
                    continue;
                }
                if(s.stations[i].NeedsCleaning) Check(s.Clean(i));
                s.waitingAtDesk=true;
                Check(s.TryCheckIn(i) && s.Seat(i));
                s.Advance(s.RideSeconds);
            }
            Check(s.money-cash==quote.receipts && s.Valid());
        }

        [NUnit.Framework.Test]
        public void AffordableDeskAndAgreementsAreMutuallyExclusiveInTheQuote()
        {
            var s=WithBudgetRig();
            Check(s.PreviewFloor(120,200).receipts==300);
            for(int i=0;i<2;i++)
            {
                Check(s.TryCheckIn(0) && s.Seat(0));
                s.Advance(s.RideSeconds);
            }
            Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(10,2,0)));
            var mix=s.PreviewFloor(120,200);
            Check(mix.receipts==540 && mix.extra==0 && mix.offers==0 && mix.sessions==5);
            var one=ClubState.NewGame();
            Check(one.Order() && one.Receive() && one.Unpack() && one.Place(new Station(4,2,0)));
            var high=one.PreviewFloor(120,200);
            Check(high.receipts==480 && high.extra==100 && high.offers==1);
            for(int i=0;i<8;i++)
            {
                if(one.stations[0].NeedsCleaning) Check(one.Clean(0));
                if(one.NextGuest.needsDirect) {one.missingDirect++;continue;}
                Check(one.TryCheckIn(0) && one.Seat(0));
                one.Advance(one.RideSeconds);
            }
            Check(one.Upgrade(0));
            var direct=one.PreviewFloor(120,200);
            Check(direct.receipts==600 && direct.extra==350 && direct.offers==2 && one.Valid());
        }

        [NUnit.Framework.Test]
        public void DeskAgreementSurvivesCleaningAndReloadWithoutRepricingOtherVisits()
        {
            var s=ClubWithSessions(3);
            Check(s.SetPrices(120,200) && s.DeskOfferPrice==0 && !s.AcceptDeskOffer());
            s.waitingAtDesk=true;
            int cash=s.money;
            Check(s.DeskOfferPrice==100 && s.AcceptDeskOffer() && !s.AcceptDeskOffer());
            Check(!s.TryCheckIn(0) && s.money==cash && s.stations[0].NeedsCleaning);
            Check(s.LastStandardPromised && !s.Upgrade(0) && s.money==cash);
            s=ReloadState(s);
            Check(s.AgreedDeskPrice==100 && s.DeskOfferPrice==0 && !s.AcceptDeskOffer());
            Check(s.AdmissionRate(0)==100 && s.Rate(0)==120 && !s.CanServeNext(120,200));
            Check(s.ProjectedRigRevenue(false)==480 && s.DirectPaybackGroups==15);
            Check(s.Clean(0) && s.TryCheckIn(0) && !s.TryCheckIn(0));
            s=ReloadState(s);
            Check(!s.waitingAtDesk && s.AgreedDeskPrice==0 && s.AdmissionRate(0)==120);
            Check(s.money==cash+100 && s.TodayStandardRevenue==400 && s.visits[0].charged==100);
            Check(s.MatchedTakings==100 && !s.LastStandardPromised);
            Check(s.Seat(0));
            s.Advance(s.RideSeconds);
            Check(s.EndAdmissions() && s.StartNextDay() && s.MatchedTakings==0 && s.Valid());
        }

        [NUnit.Framework.TestCase(200,175,false)]
        [NUnit.Framework.TestCase(150,150,true)]
        public void DirectAgreementHonoursALowerListPriceAndCapsExtras(int list,int fare,bool telemetry)
        {
            var s=ClubWithSessions(1);
            Check(s.Upgrade(0) && s.OrderTelemetry(0) && s.Receive() && s.Unpack() && s.InstallTelemetry(0));
            Check(s.OrderCoffee() && s.Receive() && s.Unpack() && s.FitCoffee() && s.SetPrices(120,200));
            s.waitingAtDesk=true;
            int cash=s.money;
            Check(!s.TryCheckIn(0) && s.DeskOfferPrice==175 && s.AcceptDeskOffer());
            Check(s.SetPrices(120,list) && s.PremiumPrice==list);
            s=ReloadState(s);
            Check(s.AgreedDeskPrice==175 && s.AdmissionRate(0)==fare && s.TryCheckIn(0));
            s=ReloadState(s);
            Check(s.money==cash+175 && s.visits[0].telemetryPaid==telemetry && s.CoffeeSold==0);
            Check(s.TodayPremiumRevenue==fare && s.ChargedRate(s.visits[0])==175 && s.AgreedDeskPrice==0);
        }

        [NUnit.Framework.Test]
        public void DecisionClockNeedsTheRightTierAndSurvivesReload()
        {
            var s=ClubWithSessions(9);
            Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(10,2,0)));
            Check(s.Upgrade(1) && s.SetPrices(120,200));
            s.waitingAtDesk=true;
            Check(s.DeskOfferPrice==100 && s.Available(1) && !s.ReadyForOffer(100));
            Check(s.Clean(0) && s.ReadyForOffer(100));
            s.deskDecisionElapsed=7.5f;
            s=ReloadState(s);
            Check(s.deskDecisionElapsed==7.5f && s.AcceptDeskOffer() && s.deskDecisionElapsed==0);
            Check(s.TryCheckIn(0) && s.Valid());
            foreach(var invalid in new[]{float.NaN,-1,1,12})
            {
                s.deskDecisionElapsed=invalid;
                Check(!s.Valid());
            }
        }

        [NUnit.Framework.Test]
        public void NoDeskOfferForAnAffordableAlternativeOrMissingHardware()
        {
            var s=ClubWithSessions(1);
            Check(s.SetPrices(120,200));
            s.waitingAtDesk=true;
            Check(!s.AcceptDeskOffer() && s.DeskOfferPrice==0);
            s=ClubWithSessions(3);
            Check(s.Upgrade(0) && s.SetPrices(120,200));
            s.waitingAtDesk=true;
            Check(!s.AcceptDeskOffer() && s.DeskOfferPrice==0 && !s.CanFitAtLowestRates);
            s.agreedDeskPrice=100;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void LeavingOrClosingCancelsTheAgreementWithoutASale()
        {
            foreach(bool close in new[]{true,false})
            {
                var s=ClubWithSessions(3);
                Check(s.SetPrices(120,200));
                s.waitingAtDesk=true;
                int cash=s.money;
                Check(s.AcceptDeskOffer());
                if(close) Check(s.EndAdmissions());
                else
                {
                    s.waitingAtDesk=false;
                    Check(!s.Valid());
                    s.ClearDeskOffer();
                }
                s=ReloadState(s);
                Check(s.money==cash && s.paidVisits==3 && s.AgreedDeskPrice==0 && !s.AcceptDeskOffer());
            }
        }

        [NUnit.Framework.Test]
        public void AHighDirectOnlyPriceStillHasThreePayingGuestsPerCycle()
        {
            var s=LegacyClub();
            Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(4,2,0)));
            Check(s.Upgrade(0) && s.SetPrices(120,200));
            int[] budgets={200,175,200,100,175,200};
            for(int i=0;i<budgets.Length;i++)
            {
                var guest=s.NextGuest;
                Check(guest.budget==budgets[i] && guest.PrefersDirect==(i==2 || i==5));
                Check(guest.Accepts(120,false)==(i!=3 && i!=5));
                Check(guest.Accepts(150,true)==(i!=3));
                Check(s.CanFitAtLowestRates==(i!=3));
                Check(s.CanServeNext(120,200)==guest.Accepts(200,true));
                if(guest.Accepts(s.Rate(0),s.IsDirect(0)))
                {
                    Check(s.TryCheckIn(0) && s.Seat(0));
                    s.Advance(30);
                }
                else s.overBudget++;
                if(i==4) Check(s.paidVisits==2 && s.Walkouts==3 && s.EndAdmissions() && s.StartNextDay());
                s=ReloadState(s);
            }
            Check(s.overBudget==3 && s.missingDirect==0 && s.premiumVisits==3);
            Check(s.Revenue==600 && s.TodayRevenue==200 && s.NextGuest.Accepts(200));
        }

        [NUnit.Framework.Test]
        public void RejectInvalidPriceBandsAndMismatchedActiveReceipts()
        {
            var s=ClubState.NewGame();
            Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(4,2,0)));
            Check(s.SetPrices(90,150) && s.TryCheckIn(0));
            s.visits[0].charged=100;
            Check(!s.Valid());
            s.visits[0].charged=90;
            s.standardTariff=91;
            Check(!s.Valid());
            Check(s.SetPrices(100,175) && s.Valid());
            s.startStandardSales.discounted=1;
            Check(!s.Valid());
            s.startStandardSales.discounted=0;
            s.premiumSales.raised=int.MaxValue;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void PaidSessionsCoverHardwareOnceAndPendingUpgradesRespectTheOldFare()
        {
            var state=LegacyClub();
            Check(ClubState.PaybackSessions(false)==20 && ClubState.PaybackSessions(true)==24);
            Check(state.EquipmentMargin==0 && state.Order() && state.EquipmentMargin==-2000);
            Check(state.AdvanceDelivery(4) && state.Unpack() && state.Place(new Station(3,2,0)));
            for(int i=1;i<=20;i++)
            {
                if(state.stations[0].NeedsCleaning) Check(state.Clean(0));
                Check(state.TryCheckIn(0) && state.Seat(0));
                Check(state.EquipmentMargin==i*100-2000 && state.DirectUplift==0);
                if(i==20) Check(state.Upgrade(0) && state.EquipmentMargin==-1800 && state.Rate(0)==100);
                state.Advance(31);
            }
            Check(state.Rate(0)==175 && state.TryCheckIn(0) && state.Seat(0));
            Check(state.DirectUplift==75 && state.EquipmentMargin==-1625);
            state.Advance(31);
            Check(state.EndAdmissions() && state.StartNextDay());
            Check(state.TodayRevenue==0 && state.EquipmentMargin==-1625 && state.DirectUplift==75);
        }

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
        public void TransitTimingAndCancellation()
        {
            var s=LegacyClub();
            Check(s.BuyPart(ComponentPack.Steel) && !s.AdvanceDelivery(2f));
            Check(s.ReturnParts() && s.Valid() && s.Remaining==0 && s.Order());
            Check(!s.AdvanceDelivery(-1f) && !s.AdvanceDelivery(float.NaN) &&
                !s.AdvanceDelivery(float.PositiveInfinity) && s.Remaining==3);
            Check(!s.AdvanceDelivery(2.5f) && s.Remaining==.5f);
            foreach(float bad in new[] {float.NaN,float.PositiveInfinity,-.1f,3f})
            {
                s.transitElapsed=bad;
                Check(!s.Valid());
            }
            s.transitElapsed=2.5f;
            Check(s.AdvanceDelivery(.5f) && !s.AdvanceDelivery(3) && s.Valid());
            s.transitElapsed=.1f;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void PaidSessionsAndOrdersCrossTheDayBoundaryOnlyOnce()
        {
            var s=LegacyClub();
            Check(!s.StartNextDay() && s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(4,2,0)));
            Check(s.TryCheckIn(0) && s.EndAdmissions() && !s.EndAdmissions() && !s.StartNextDay());
            Check(s.Seat(0) && s.Upgrade(0) && s.TodayRevenue==100 && s.Valid());
            s.Advance(ClubState.SessionLength);
            Check(!s.TryCheckIn(0) && s.Rate(0)==ClubState.DirectFee && s.TodayCost==3800);
            Check(s.StartNextDay() && s.TodayNet==0 && s.Valid());
            Check(s.TryCheckIn(0) && s.TodayDirect==1 && s.TodaySessions==1);
            Check(s.TodayNet==ClubState.DirectFee && s.Revenue==275 && s.Valid());
            var refund=ClubState.NewGame();
            Check(refund.BuyPart(ComponentPack.Steel) && refund.EndAdmissions() && refund.StartNextDay());
            int cost=refund.EquipmentPaid;
            Check(refund.ReturnParts() && refund.TodayNet==cost && refund.Valid());
            s.startPaid++;
            Check(!s.Valid());
            s.startPaid--;
            s.startLost=1;
            Check(!s.Valid());
            s.startLost=0;
            s.startEquipment=int.MaxValue;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void RegularsCountOnlyPaidVisitsFromPreviousShifts()
        {
            var s=ClubState.NewGame();
            Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(4,2,0)));
            for(int i=0;i<3;i++) Check(s.EndAdmissions() && s.StartNextDay());
            Check(s.AdmissionDelaySeconds==7f);
            void FinishSession()
            {
                Check(s.TryCheckIn(0) && !s.TryCheckIn(0) && s.Seat(0));
                s.Advance(s.RideSeconds);
            }
            FinishSession();
            FinishSession();
            Check(s.EndAdmissions() && s.StartNextDay());
            Check(s.startPaid==2 && s.AdmissionDelaySeconds==7f);
            FinishSession();
            Check(s.EndAdmissions() && s.AdmissionDelaySeconds==7f);
            Check(s.StartNextDay() && s.AdmissionDelaySeconds==6f);
            using var stream=new MemoryStream();
            SaveSlot.Write(stream,s);
            stream.Position=0;
            var restored=SaveSlot.Read(stream);
            Check(restored.startPaid==3 && restored.AdmissionDelaySeconds==6f);
            Check(restored.EndAdmissions() && restored.StartNextDay() && restored.AdmissionDelaySeconds==6f);
        }

        [NUnit.Framework.Test]
        public void RegularsReduceAdmissionDelayByAtMostThreeSeconds()
        {
            var s=ClubState.NewGame();
            Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(4,2,0)));
            foreach(float delay in new[]{6f,5f,4f,4f})
            {
                for(int i=0;i<3;i++)
                {
                    Check(s.TryCheckIn(0) && s.Seat(0));
                    s.Advance(s.RideSeconds);
                }
                Check(s.Clean(0) && s.EndAdmissions() && s.StartNextDay() && s.Valid());
                Check(s.AdmissionDelaySeconds==delay);
            }
        }

        [NUnit.Framework.Test]
        public void CleaningBlocksOnlyTheUsedRig()
        {
            var s=LegacyClub();
            foreach(int x in new[]{3,10})
                Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(x,2,0)));
            for(int i=0;i<3;i++)
            {
                Check(s.TryCheckIn(0) && !s.Clean(0) && s.Seat(0));
                s.Advance(ClubState.SessionLength);
            }
            Check(s.Valid() && !s.TryCheckIn(0) && s.TryCheckIn(1) && s.money==1400);
            Check(!s.HasAvailableRig() && !s.Clean(1) && !s.Clean(-1) && !s.Clean(2));
            Check(s.Clean(0) && !s.Clean(0) && s.Available(0) && s.money==1400);
            var rig=s.stations[0];
            rig.sessionsSinceClean=4;
            s.stations[0]=rig;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void DemandRespectsBudgetAndTrainingRequirements()
        {
            var s=ClubState.NewGame();
            Check(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(5,2,0)));
            for(int i=0;i<6;i++)
            {
                var guest=s.NextGuest;
                Check(guest.Accepts(ClubState.DirectFee)==(i!=3));
                Check(guest.Accepts(ClubState.Fee)==(i!=5));
                if(i==3) s.overBudget++;
                else if(i==5) s.missingDirect++;
                else
                {
                    Check(s.TryCheckIn(0) && s.Seat(0));
                    s.Advance(s.RideSeconds);
                    if(s.stations[0].NeedsCleaning) Check(s.Clean(0));
                }
                Check(s.Valid());
            }
            Check(s.Walkouts==2 && s.paidVisits==4 && s.Revenue==400);
            s.overBudget=-1;
            Check(!s.Valid());
            s.overBudget=int.MaxValue;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void EquipmentAndLegacyOrders()
        {
            const string old="<ClubState><version>1</version><money>3000</money>"+
                "<delivery>InTransit</delivery><stations/><paidVisits>0</paidVisits><visits/></ClubState>";
            using (var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(old)))
            {
                var state=SaveSlot.Read(stream);
                Check(state.Day==1 && !state.closed && state.TodayCost==2000 && state.TodayNet==-2000);
                Check(state.Walkouts==0 && state.NextGuest.preference==ClubState.Fee);
                Check(state.Remaining==3 && state.AdvanceDelivery(3) && state.Unpack());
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
            var two=LegacyClub();
            foreach(int x in new[]{1,9})
                Check(two.Order() && two.Receive() && two.Unpack() && two.Place(new Station(x,0,0)));
            Check(!two.Upgrade(0) && two.money==1000);
            Check(two.TryCheckIn(0) && two.TryCheckIn(1) && two.money==1200 && two.Valid());
        }

        [NUnit.Framework.TestCase(false)]
        [NUnit.Framework.TestCase(true)]
        public void PartsMustMatchAndSurviveReload(bool premium)
        {
            var s=LegacyClub();
            var frame=premium ? ComponentPack.Profile : ComponentPack.Steel;
            var drive=premium ? ComponentPack.Direct : ComponentPack.Belt;
            var screen=premium ? ComponentPack.Wide : ComponentPack.Flat;
            void Reload()
            {
                using var stream=new MemoryStream();
                SaveSlot.Write(stream,s);
                stream.Position=0;
                s=SaveSlot.Read(stream);
            }
            Check(!s.BuyPart(drive) && s.BuyPart(frame) && !s.Order());
            Reload();
            Check(s.Receive() && s.Unpack() && s.Place(new Station(5,2,1)));
            Reload();
            Check(s.worksite.turns==1 && !s.TryCheckIn(0) && !s.CanOrder);
            Check(!s.BuyPart(premium ? ComponentPack.Belt : ComponentPack.Direct));
            Check(s.BuyPart(drive) && s.Receive() && !s.FitPart());
            Reload();
            Check(s.Unpack() && !s.Place(new Station(6,0,0)) && s.FitPart());
            Reload();
            Check(!s.FitPart() && !s.BuyPart(premium ? ComponentPack.Flat : ComponentPack.Wide));
            Check(s.BuyPart(screen) && s.Receive() && s.Unpack());
            Reload();
            Check(s.FitPart() && !s.FitPart() && s.stations.Count==1 && !s.Modular);
            Check(s.money==(premium?1200:3000) && s.Rate(0)==(premium?175:100));
            Check(s.TryCheckIn(0) && s.Valid());
            Reload();
            Check(!s.TryCheckIn(0) && s.BuyPart(ComponentPack.Steel) && s.Receive() && s.Unpack());
            Check(!s.Place(new Station(5,2,1)));
            s.shipment=ComponentPack.Wide;
            Check(!s.Valid());
        }

        [NUnit.Framework.Test]
        public void RefundOnlyTheUnfinishedJobOnce()
        {
            var s=LegacyClub();
            Check(s.Order() && !s.ReturnParts() && s.Receive() && s.Unpack() && s.Place(new Station(1,0,0)));
            Check(s.TryCheckIn(0) && s.Seat(0));
            Check(s.BuyPart(ComponentPack.Profile) && s.ReturnParts() && s.money==3100);
            Check(s.BuyPart(ComponentPack.Steel) && s.Receive() && s.Unpack() && s.Place(new Station(8,0,0)));
            Check(s.BuyPart(ComponentPack.Belt) && s.Receive() && s.Unpack() && s.FitPart());
            Check(s.BuyPart(ComponentPack.Flat) && s.Receive() && s.PartsPaid==2000);
            Check(s.ReturnParts() && !s.ReturnParts() && !s.Unpack() && !s.FitPart());
            Check(s.money==3100 && s.Valid() && s.IsBusy(0) && s.stations.Count==1);
        }

        [NUnit.Framework.Test]
        public void LegacyUpgradeAndOrderKeepTheirOwnTimersAndBackup()
        {
            // Version 1 prior to modular construction. Eight standard sessions paid,
            // with one still running when the owner bought the upgrade and another S1.
            const string old="<ClubState><version>1</version><money>0</money>"+
                "<delivery>InTransit</delivery><stations><Station><x>1</x><z>0</z><turns>0</turns>"+
                "<equipment>Pending</equipment></Station></stations><paidVisits>8</paidVisits>"+
                "<premiumVisits>0</premiumVisits><visits><Visit><station>0</station>"+
                "<stage>Driving</stage><remaining>6.5</remaining></Visit></visits></ClubState>";
            string path=Path.GetTempFileName();
            try
            {
                File.WriteAllText(path,old);
                var s=SaveSlot.Load(path);
                Check(s.StartingFunds==5000 && s.DeliverySeconds==3 && s.RideSeconds==30 && s.VisitsToExpand==10);
                Check(s.money==0 && s.IsBusy(0) && !s.TryCheckIn(0) && s.Revenue==800);
                Check(s.StandardPrice==100 && s.PremiumPrice==175 && s.SetPrices(90,200));
                Check(s.ChargedRate(s.visits[0])==100 && s.TodayStandardRevenue==800 && s.SetPrices(100,175));
                Check(!s.Modular && s.EquipmentPaid==5800 && s.Remaining==3);
                s.Advance(2);
                Check(!s.AdvanceDelivery(2));
                SaveSlot.Store(path,s);
                Check(File.ReadAllText(path+".bak")==old);
                var previous=SaveSlot.Load(path+".bak");
                Check(previous.visits[0].remaining==6.5f && previous.Remaining==3);
                s.money++;
                NUnit.Framework.Assert.Throws<InvalidDataException>(()=>SaveSlot.Store(path,s));
                Check(File.ReadAllText(path+".bak")==old);
                s=SaveSlot.Load(path);
                Check(s.money==0 && s.visits[0].remaining==4.5f && s.Remaining==1);
                Check(s.AdvanceDelivery(1) && s.Rate(0)==100 && s.Unpack());
                Check(s.Place(new Station(9,0,0)) && s.Valid());
                var receipt=s.visits[0];
                s.Advance(4.5f);
                Check(s.ChargedRate(receipt)==100);
                Check(!s.IsBusy(0) && s.Rate(0)==175 && s.TryCheckIn(0));
                Check(s.premiumVisits==1 && s.money==175 && s.Valid());
            }
            finally
            {
                File.Delete(path);
                File.Delete(path+".bak");
            }
        }

        [NUnit.Framework.Test]
        public void PaymentIsUniqueAndTimed()
        {
            var state=LegacyClub();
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
