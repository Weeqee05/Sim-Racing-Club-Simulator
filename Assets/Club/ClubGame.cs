using System;
using System.IO;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Club.PlayMode")]

namespace Club
{
    public sealed partial class ClubGame : MonoBehaviour
    {
        enum Page { Title, Playing, Paused, Shop, Cart, Floor, Report, Prices, Staff, Day, Parts, ReturnParts, Confirm, Coffee, Options, Verify, ExitFailed }
        [SerializeField] Shader lit = null;
        ClubState state;
        ClubRoom room;
        Target computer;
        ClubView ui;
        CharacterController body;
        Page page,returnPage;
        string checkoutSource;
        internal Action ConfirmCheckout { get; private set; }
        float cleanNoticeUntil;
        int cleanedRig=-1;
        const float WipeSeconds=1.2f;
        int wiping=-1;
        float wipeElapsed;
        float pitch, yaw, speedY;
        bool english, placing;
        int turns, selectedRig;
        int resumeFrame;
        internal string slot;
        internal ClubState Current => state;
        internal void Pause() => Navigate(Page.Paused);
        string T(string ru, string en) => english ? en : ru;

        sealed class Target : IInteraction
        {
            readonly string ru, en;
            readonly Action use;
            public Target(string ru, string en, Action use)
            { this.ru = ru; this.en = en; this.use = use; }
            public string Prompt(bool english) => english ? en : ru;
            public void Use() => use();
        }

        void Start()
        {
            slot = Path.Combine(Application.persistentDataPath, "club-v1.xml");
#if UNITY_EDITOR
            if(Application.isBatchMode)
                slot=Path.Combine(Application.temporaryCachePath,"club-batch-"+Guid.NewGuid().ToString("N")+".xml");
            var temporary = UnityEditor.SessionState.GetString("Club.TemporarySlot", "");
            if (Guid.TryParseExact(temporary, "N", out var id))
            {
                slot = Path.GetFullPath(Path.Combine("Logs", "Manual-" + id.ToString("N") + ".xml"));
                Debug.Log("Club disposable slot active");
            }
#endif
            state = ClubState.NewGame();
            computer=new Target("Каталог","Catalogue",()=>Navigate(state.closed?Page.Day:Page.Shop));
            room = new ClubRoom(lit,
                computer,
                new Target("Распаковать", "Unpack", Unpack),
                new Target("Установить детали", "Fit parts", FitParts));
            body = new GameObject("Manager").AddComponent<CharacterController>();
            // The view ray must never land on the controller while it is moving.
            // Placement overlap still checks Physics.AllLayers, including this body.
            body.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            body.radius = .28f;
            body.height = 1.78f;
            body.center = Vector3.up * .9f;
            body.stepOffset = .16f;
            body.skinWidth = .035f;
            transform.SetParent(body.transform);
            transform.localPosition = Vector3.up * 1.59f;
            playerCamera=GetComponent<Camera>();
            room.StudioCamera(playerCamera);
            GetComponent<Camera>().nearClipPlane = .045f;
            GetComponent<Camera>().fieldOfView = 68;
            ui = new ClubView(gameObject);
            StartShell();
            Spawn();
            Navigate(Page.Title);
        }

        void Spawn()
        {
            transform.localPosition = Vector3.up * 1.59f;
            GetComponent<Camera>().fieldOfView = 68;
            body.enabled = false;
            body.transform.position = new Vector3(-2.7f,.03f,-2.05f);
            body.enabled = true;
            speedY = yaw = 0;
            pitch = 13;
            transform.rotation = Quaternion.Euler(pitch,yaw,0);
        }

        void Begin(ClubState next)
        {
            room.RefreshWindow(false,false,false,0);
            baristaPage=baristaReceipt=false;
            brewSeconds=0;
            windowReceiptUntil=0;
            state = next;
            inClub=true;
            closingShift=state.closed && state.visits.Count>0;
            selectedRig=0;
            cleanedRig=-1;
            turns = 0;
            placing = state.ReadyToPlace;
            Spawn();
            room.Refresh(state);
            Navigate(Page.Playing);
        }

        // Zoom just the eye onto the real monitor. The controller stays where the player stood.
        Camera deskCamera,playerCamera;
        Vector3 savedEye;
        Quaternion savedLook;
        float savedFov;
        int viewportWidth,viewportHeight;

        float deskBlend;
        bool facingDesk;
        internal bool DeskMoving => deskBlend!=(facingDesk?1f:0f);

        void FocusDesk(bool atDesk,bool animate)
        {
            if (!atDesk && !deskCamera) return;
            if (!deskCamera)
            {
                deskCamera=GetComponent<Camera>();
                savedEye=transform.localPosition;
                savedLook=transform.localRotation;
                savedFov=deskCamera.fieldOfView;
            }
            facingDesk=atDesk;
            if(animate) ui.DeskMotion(DeskMoving);
            if(!animate || !DeskMoving) StepDesk(1f);
        }

        internal void StepDesk(float seconds)
        {
            bool moving=DeskMoving;
            deskBlend=Mathf.MoveTowards(deskBlend,facingDesk?1f:0f,seconds/(facingDesk ? .36f : .28f));
            if(moving && !DeskMoving)
            {
                ui.DeskMotion(false);
                resumeFrame=Time.frameCount+1;
            }
            if(deskBlend==0)
            {
                transform.SetLocalPositionAndRotation(savedEye,savedLook);
                deskCamera.fieldOfView=savedFov;
                deskCamera=null;
                return;
            }
            viewportWidth=Screen.width;
            viewportHeight=Screen.height;
            const float distance=.53f;
            float t=Mathf.SmoothStep(0,1,deskBlend);
            var monitor=ClubRoom.ScreenCentre-Vector3.forward*distance;
            var origin=transform.parent.TransformPoint(savedEye);
            transform.SetPositionAndRotation(Vector3.Lerp(origin,monitor,t),
                Quaternion.Slerp(transform.parent.rotation*savedLook,Quaternion.identity,t));
            float fraction=(1088f/1280f)*Mathf.Min(1f,deskCamera.aspect*9f/16f);
            float fov=2*Mathf.Rad2Deg*Mathf.Atan(ClubRoom.ScreenHalfWidth*9f/16f/(distance*fraction));
            deskCamera.fieldOfView=Mathf.Lerp(savedFov,fov,t);
        }

        void Navigate(Page next)
        {
            // An interrupted wipe is never serialized as completed.
            StopWipe();
            FocusDesk(next==Page.Shop || next==Page.Floor || next==Page.Report || next==Page.Day ||
                next==Page.Parts || next==Page.Prices || next==Page.Staff || next==Page.Coffee,
                (page==Page.Playing && next!=Page.Paused) || next==Page.Playing);
            if(next!=Page.Staff) baristaPage=false;
            if(next!=Page.Coffee) coffeeFromCounter=false;
            ConfirmCheckout=null;
            if(next==Page.Title) inClub=false;
            noticeUntil=0;
            sound.Menu(!inClub,next!=Page.Playing,page!=next);
            bool title = next == Page.Title || next == Page.Confirm ||
                ((next==Page.Options || next==Page.Verify) && settingsOrigin==Page.Title);
            ui.Localize(english);
            ui.DeliverySeconds=Mathf.CeilToInt(state.DeliverySeconds);
            ui.RideSeconds=Mathf.CeilToInt(state.RideSeconds);
            room.LocalizeDesk(english,state);
            room.Showcase(title);
            room.ShowCoffee(!title && state.CoffeeInstalled,state.CoffeeStock);
            RefreshHatch(!title);
            if (title)
            {
                transform.SetPositionAndRotation(new Vector3(-1.18f,1.37f,-.56f),Quaternion.Euler(10,40,0));
                GetComponent<Camera>().fieldOfView = 51;
            }
            page = next;
            room.HidePreview();
            bool running = next == Page.Playing;
            if (!Application.isBatchMode)
            {
                UnityEngine.Cursor.lockState = running ? CursorLockMode.Locked : CursorLockMode.None;
                UnityEngine.Cursor.visible = !running;
            }
            Time.timeScale = running ? 1 : 0;
            resumeFrame = Time.frameCount + 1;
            if (running) { ui.Screen(null,null); return; }
            if(next==Page.Options) { ShowOptions(); return; }
            if(next==Page.Verify) { ui.VerifyOptions(KeepOptions,RevertOptions); return; }
            if(next==Page.ExitFailed) { ExitWarning(); return; }
            string funds = "$" + state.money;
            if (next == Page.ReturnParts)
            {
                ui.Screen(T("Отменить сборку?","Cancel assembly?"),
                    T("Вернём все детали текущей сборки, включая доставку. На счёт поступит $",
                      "Return all unfinished parts, including the current shipment. Refund   $")+state.PartsPaid);
                ui.Action("keep",T("Продолжить сборку","Keep building"),()=>Navigate(Page.Shop));
                ui.Action("refund",T("Вернуть детали","Return parts"),()=>
                {
                    if (!state.ReturnParts()) return;
                    placing=false;
                    turns=0;
                    room.Refresh(state);
                    Navigate(Page.Shop);
                });
                return;
            }
            if (deskCamera)
            {
                if(next==Page.Floor) ui.FloorPlan(funds,state,selectedRig,OpenPlan,()=>ReviewUpgrade(selectedRig),
                    state.StandardPrice,state.PremiumPrice,state.Expanded,ClubState.AnnexPrice,state.VisitsToExpand,ExpandHall,
                    i=>state.stations[i].telemetry,state.telemetryTarget,OrderTiming,ReturnTiming,
                    ClubState.TelemetryPrice,ClubState.TelemetryFee,room.Vacated(selectedRig));
                else if(next==Page.Prices) ui.Prices(funds,state.StandardPrice,state.PremiumPrice,
                    ApplyPrices,Escape,state.PreviewDelay,
                    state.stations.Exists(s=>s.telemetry && s.equipment!=Equipment.Standard),room.Service.Waiting,AcceptOffer);
                else if(next==Page.Staff) ui.Staff(funds,state,ClubState.AttendantWage,state.AttendantHired,
                    state.TodayServices,ServiceStatus(),Hire,Escape,room.Service.Waiting ? 1 : 0,
                    baristaPage,SelectRole,HireBarista);
                else if(next==Page.Coffee) CoffeeDesk(funds);
                else if(next==Page.Day) DayReport(funds);
                else if(next==Page.Report) Report(funds);
                else if(next==Page.Parts || state.Modular) Parts(funds);
                else Catalogue(funds);
                DeskTabs();
                if(next==Page.Day || next==Page.Report) ui.FocusControl(next==Page.Day?"day":"report");
                return;
            }
            if (next == Page.Confirm)
            {
                ui.Screen(T("Начать заново?","Start over?"),
                    T("Новая игра заменит автосохранение при закрытии смены или выходе. Ручная запись останется до следующего сохранения вручную.", "Closing a shift or quitting replaces the autosave. Your manual slot stays until you save over it."));
                ui.Action("confirm",T("Начать","Start"), () => Begin(ClubState.NewGame()));
                ui.Action("cancel",T("Назад","Back"), () => Navigate(Page.Title));
                ui.FocusControl("cancel");
                return;
            }
            if (next == Page.Title)
            {
                ui.Screen("Sim Racing Club Simulator",T("Оборудуйте первое место в своём клубе.", "Set up your first racing station."));
                if(ClubRecovery.Available(slot))
                    ui.Action("continue",T("Продолжить","Continue"),ResumeClub);
                ui.Action("new",T("Новая игра","New game"), () =>
                {
                    if (ClubRecovery.HasAny(slot)) Navigate(Page.Confirm);
                    else Begin(ClubState.NewGame());
                });
            }
            else
            {
                string task=Objective();
                ui.Screen(T("Пауза","Paused"),task.Length==0?funds:funds+"    /    "+task);
                ui.Action("resume",T("Продолжить","Resume"), () => Navigate(Page.Playing));
                ui.Action("save",T("Сохранить","Save"), Save);
            }
            ui.Action("load",T("Загрузить вручную","Load manual save"), Load, File.Exists(slot));
            ui.Action("options",T("Настройки","Settings"),Options);
            ui.Action("language",english ? "Русский" : "English", () => {english = !english; Navigate(page);});
            if (next == Page.Paused)
                ui.Action("title",T("В меню с сохранением","Save and return"), () => { if (TrySave()) Navigate(Page.Title); });
            else if (!Application.isEditor) ui.Action("quit",T("Выход","Quit"), () => Application.Quit());
        }

        void DeskTabs()
        {
            ui.Action("seat",T("Кокпиты","Cockpits"),()=>Navigate(Page.Shop),!state.Modular);
            ui.Action("parts",T("Комплектующие","Parts"),()=>Navigate(state.Modular?Page.Shop:Page.Parts),
                state.Modular || state.delivery==Delivery.None);
            ui.Action("floor",T("План зала","Floor plan"),()=>OpenPlan(state.TelemetryPending?state.telemetryTarget-1:selectedRig),state.stations.Count>0);
            ui.Action("day",T("Смена","Shift"),()=>Navigate(Page.Day));
            ui.Action("report",T("Отчёт клуба","Club report"),()=>Navigate(Page.Report));
            ui.Action("prices",T("Тарифы","Rates"),()=>Navigate(Page.Prices));
            ui.Action("staff",T("Персонал","Staff"),()=>Navigate(Page.Staff));
            ui.Action("coffee",T("Кофе","Coffee"),()=>Navigate(Page.Coffee));
            if (state.Modular && (page==Page.Shop || page==Page.Parts))
                ui.Action("return",T("Отменить сборку и вернуть $","Cancel assembly and reclaim $")+state.PartsPaid,
                    ()=>Navigate(Page.ReturnParts));
            if (page==Page.Day && state.closed)
                ui.Action("return-floor",T("Вернуться в зал","Return to floor"),()=>Navigate(Page.Playing));
            ui.Action("back",page==Page.Shop || coffeeFromCounter?T("Выйти","Exit"):state.Modular?T("К сборке","Assembly"):T("К каталогу","Catalogue"),Escape);
        }

        string CoffeeStatus()
        {
            if(state.CoffeePending)
            {
                if(state.delivery==Delivery.Box) return T("Заказ на складе. Распакуйте коробку (E).","Unpack your order in storage (E).");
                if(state.delivery==Delivery.InTransit)
                {
                    string shipment=state.BulkCoffeePending ? T("24 порции","24 servings") :
                        state.CoffeeInstalled ? T("12 порций","12 servings") : T("Кофемашина","Coffee machine");
                    return shipment+T("   ·   До склада ","   ·   Arrives in ")+Mathf.CeilToInt(state.Remaining)+T(" с"," s");
                }
                return state.CoffeeInstalled ? T("Загрузите запас в кофемашину (E)","Restock the machine (E)") :
                    T("Установите на стойку слева от ПК (E)","Fit on the counter left of the PC (E)");
            }
            if(state.stations.Count==0) return T("Сначала установите кокпит","Install a cockpit first");
            if(state.Modular || state.delivery!=Delivery.None) return T("Завершите текущий заказ","Finish the current order first");
            if(state.CoffeeStock>12) return T("Поставка доступна при остатке до 12 порций","Reorder when 12 portions or fewer remain");
            if(!state.CanOrderCoffee) return T("Не хватает $","Short by $")+(state.CoffeeOrderCost-state.money);
            return state.CoffeeInstalled && state.CoffeeStock==0 ? T("Кофе закончился","Out of coffee") :
                T("Доставка на склад за ","Delivery to storage in ")+ui.DeliverySeconds+T(" с"," s");
        }

        void CoffeeDesk(string funds)
        {
            void BuyCoffee()
            {
                if(page==Page.Coffee && state.OrderCoffee()) Navigate(Page.Playing);
            }
            void Refund()
            {
                if(page!=Page.Coffee || !state.CancelCoffee()) return;
                room.RefreshShipment(state);
                Navigate(Page.Coffee);
            }
            ui.Coffee(funds,state.CoffeeInstalled,state.CanOrderCoffee,state.CoffeeStock,state.CoffeePrice,
                state.CoffeeSold,state.CoffeeRevenue,state.CoffeeSpent,CoffeeStatus(),BuyCoffee,state.CoffeePending?Refund:null,
                price=>{if(page==Page.Coffee && state.SetCoffeePrice(price)) Navigate(Page.Coffee);},
                open=>{
                    if(page!=Page.Coffee || !state.SetWindowOpen(open)) return;
                    windowReceiptUntil=0;
                    Navigate(Page.Coffee);
                },
                ()=>{if(page==Page.Coffee && state.OrderBulkCoffee()) Navigate(Page.Playing);});
        }

        string CoffeeAtCounter(bool use)
        {
            if(state.CoffeePending && state.delivery==Delivery.Kit)
            {
                bool refill=state.CoffeeInstalled;
                if(use && state.FitCoffee())
                {
                    room.RefreshShipment(state);
                    room.ShowCoffee(true,state.CoffeeStock);
                    if(!refill)
                        for(int i=0;i<state.stations.Count;i++) room.FitCupHolder(i);
                    return refill?T("Запас пополнен","Coffee restocked"):T("Кофемашина установлена","Coffee machine fitted");
                }
                if(state.BulkCoffeePending) return T("E    Загрузить 24 порции","E    Restock 24 servings");
                return refill?T("E    Загрузить 12 порций","E    Restock 12 portions"):
                    T("E    Установить кофемашину","E    Fit coffee machine");
            }
            if(state.CoffeePending) return "";
            if(state.CoffeeStock<=12)
            {
                if(use)
                {
                    coffeeFromCounter=true;
                    Navigate(Page.Coffee);
                    return "";
                }
                string stock=state.CoffeeStock==0 ? T("Кофе закончился","Out of coffee") :
                    "$"+state.CoffeePrice+"   ·   "+state.CoffeeStock+"/24";
                return stock+T("   ·   E    Пополнить запас","   ·   E    Restock coffee");
            }
            return T("Кофе   $","Coffee   $")+state.CoffeePrice+
                T("   ·   Осталось: ","   ·   Remaining: ")+state.CoffeeStock;
        }

        bool baristaPage;
        void SelectRole(bool barista)
        {
            if(page!=Page.Staff) return;
            baristaPage=barista;
            Navigate(Page.Staff);
            ui.FocusControl(barista?"staff-barista":"staff-tech");
        }

        void HireBarista()
        {
            if(page==Page.Staff && baristaPage && state.HireBarista()) SelectRole(true);
        }

        void Hire()
        {
            if(page==Page.Staff && !baristaPage && state.HireAttendant()) Navigate(Page.Staff);
        }

        string ServiceStatus()
        {
            if(!state.AttendantHired) return "";
            var flow=room.Service;
            if(flow.AssignedRig>=0)
                return (flow.Servicing?T("Техник убирает место ","Cleaning rig "):
                    T("Техник идёт к месту ","Heading to rig "))+(flow.AssignedRig+1);
            if(flow.Returning) return T("Возвращается на склад","Returning to storage");
            if(flow.Blocked) return T("Нет прохода сбоку. Уберите вручную","Side access blocked. Clean manually");
            return state.stations.Exists(s=>s.NeedsCleaning)?
                T("Ожидает доступа к месту","Waiting for access"):T("На смене, ждёт работы","On shift, standing by");
        }

        void AcceptOffer()
        {
            if(page!=Page.Prices || !room.Service.Waiting || !state.AcceptDeskOffer()) return;
            Navigate(Page.Prices);
            ui.FocusControl("cancel-prices");
        }

        void ApplyPrices(int standard,int premium)
        {
            if(page!=Page.Prices || !state.SetPrices(standard,premium)) return;
            Escape();
        }

        void Review(string model,string title,string detail,int price,Action buy,int shot=0)
        {
            checkoutSource=page==Page.Floor?"fit":model=="B1"?"budget":
                page==Page.Parts || state.Modular ? (model=="S1"?"basic":"pro"):
                model=="S1"?"order":"upgrade";
            returnPage=page;
            page=Page.Cart;
            // A second submit can be queued before the old button leaves the panel.
            // Invalidate that exact checkout before changing funds, including on Esc.
            void Pay()
            {
                if(page!=Page.Cart || ConfirmCheckout!=Pay || state.money<price) return;
                ConfirmCheckout=null;
                buy();
            }
            ConfirmCheckout=Pay;
            bool fullOrder=returnPage==Page.Floor || (returnPage==Page.Shop && !state.Modular);
            ui.Basket(model,title,detail,price,state.money,shot,Pay,Escape,fullOrder,
                state.StandardPrice);
        }

        void DayReport(string funds)
        {
            bool closing=state.closed && state.visits.Count>0;
            string title=T("День ","Day ")+state.Day+"    /    "+(closing?T("Закрываемся","Closing"):
                state.closed?T("Итоги дня","Day summary"):T("Клуб открыт","Open"));
            string detail=closing?T("Вернитесь в зал, чтобы завершить оплаченные сеансы.","Return to the floor to finish paid sessions."):
                state.closed?T("До открытия можно заказать оборудование. Покупки войдут в этот день.",
                    "You can still order equipment. Costs count toward this day until you reopen."):
                state.WindowPending ? (room.Approaching ?
                    T("После закрытия гость уйдёт, а заказ у окна отменится.","Closing turns the guest away and cancels the takeaway order.") :
                    T("У окна ждут кофе. Закрытие смены отменит заказ.","A takeaway order is waiting. Closing cancels it.")) :
                room.Approaching?T("Гость ещё не оплатил сеанс. Если закрыть клуб сейчас, он уйдёт.",
                    "A guest is arriving. Closing now will turn them away without a charge."):
                T("После закрытия новые гости не придут. Оплаченные сеансы продолжатся.",
                    "Closing stops new arrivals. Paid sessions will continue.");
            var row=ui.Catalogue(title,funds,detail,"day");
            bool opening=state.closed;
            ui.Shift(row,state,closing,()=>
            {
                if(page!=Page.Day || opening!=state.closed) return;
                if(opening?state.StartNextDay():state.EndAdmissions())
                {
                    closingShift=state.closed && state.visits.Count>0;
                    Navigate(Page.Playing);
                    ShiftSave();
                }
            },state.TodayStandardRevenue,state.TodayPremiumRevenue,state.TodayWages,state.TodayExpansionCost,
                state.TodayTelemetryRevenue,state.TodayCoffeeRevenue,state.TodayCoffeeSpent);
        }

        void Report(string funds)
        {
            string next=ClubView.RequestText(state.NextGuest,english);
            ui.Catalogue(T("Отчёт клуба","Club report"),funds,
                T("Занято мест   ","Occupied   ")+state.visits.Count+" / "+state.stations.Count+
                T("   •   Далее — ","   •   Next — ")+next+
                T("   •   Пауза после оплаты   ","   •   After check-in   ")+
                state.AdmissionDelaySeconds+T(" с"," s"),"report");
            ui.LedgerRow("opening",T("Стартовый капитал","Starting funds"),"","$"+state.StartingFunds);
            if(state.BudgetVisits>0)
                ui.LedgerRow("b1-takings","B1    /    "+T("Сеансы","Sessions"),
                    state.BudgetVisits+" × $"+ClubState.BudgetRigFee,"$"+state.BudgetRevenue);
            ui.LedgerRow("s1-takings","S1    /    "+T("Сеансы","Sessions"),
                (state.paidVisits-state.premiumVisits-state.BudgetVisits)+T("    Тариф сейчас   $","    Current rate   $")+state.StandardPrice,"$"+state.StandardRevenue);
            string directDetail=state.premiumVisits+T("    Тариф сейчас   $","    Current rate   $")+state.PremiumPrice;
            if(state.premiumVisits>0)
                directDetail+=T("    На $","    $")+state.DirectUplift+T(" больше тарифа S1"," above the S1 rate");
            ui.LedgerRow("d1-takings","D1    /    "+T("Сеансы","Sessions"),directDetail,"$"+state.PremiumRevenue);
            if(state.TelemetryRevenue>0)
                ui.LedgerRow("t1-takings",T("Телеметрия T1","T1 telemetry"),
                    state.TelemetryRevenue/ClubState.TelemetryFee+" × $"+ClubState.TelemetryFee,"$"+state.TelemetryRevenue);
            if(state.CoffeeRevenue>0)
                ui.LedgerRow("coffee-takings",T("Кофе","Coffee"),T("Продано порций   ","Cups sold   ")+state.CoffeeSold+
                    (state.WindowSold>0 ? T("    В том числе с собой   $","    Including takeaway   $")+state.WindowRevenue : ""),"$"+state.CoffeeRevenue);
            ui.LedgerRow("total",T("Выручка",state.CoffeeRevenue>0?"Total revenue":"Session revenue"),T("Всего сеансов   ","Total sessions   ")+
                state.paidVisits,"$"+state.Revenue,true);
            ui.LedgerRow("outlay",T("Оборудование","Equipment"),
                T("С учётом заказов и возвратов","Includes orders and refunds"),
                (state.EquipmentPaid>0?"−$":"$")+state.EquipmentPaid);
            if(state.TotalWages>0)
                ui.LedgerRow("wages",T("Зарплаты","Wages"),T("Смен   ·   Техник   ","Shifts   ·   Technician   ")+
                    state.AttendantShifts+T("    Бариста   ","    Barista   ")+state.BaristaShifts,"−$"+state.TotalWages);
            if(state.Expanded)
                ui.LedgerRow("expansion",T("Расширение","Expansion"),T("Восточный зал · 20 м²","East hall · 20 m²"),
                    "−$"+state.TotalExpansionCost);
            if(state.CoffeeSpent>0)
                ui.LedgerRow("coffee-spent",T("Кофейная стойка","Coffee costs"),T("Машина и запасы","Machine and supplies"),"−$"+state.CoffeeSpent);
            long margin=state.Revenue-state.EquipmentPaid-state.CoffeeSpent-state.TotalWages-state.TotalExpansionCost;
            ui.LedgerRow("coverage",margin<0?T("До окупаемости","Left to break even"):T("Сверх затрат","Above break-even"),
                margin<0?T("Осталось покрыть выручкой","Still to recover from sessions"):T("Выручка минус все расходы","Session revenue less expenses"),
                (margin>0?"+$":"$")+Math.Abs(margin),margin>=0);
            ui.LedgerRow("available",T("На счёте","Available funds"),"",funds,true);
            ui.LedgerRow("walkouts",T("Ушли без сеанса","Guests lost"),
                T("Не хватило денег  ","Over budget  ")+state.overBudget+T("    /    Нужен D1  ","    /    D1 required  ")+
                state.missingDirect,state.Walkouts.ToString());
        }

        void Catalogue(string funds)
        {
            int direct=0, pending=0;
            foreach (var station in state.stations)
            {
                if (station.equipment == Equipment.DirectDrive) direct++;
                if (station.equipment == Equipment.Pending) pending++;
            }
            string summary = state.stations.Count==0 ?
                T("Для первого места нужен комплект S1.","Start with an S1 kit.") :
                T("В зале   ","Installed   ") + (state.IsBudgetRig(0)?"B1 × 1     ":"")+"S1 × " + (state.stations.Count-direct-(state.IsBudgetRig(0)?1:0)) + "     D1 × " + direct;
            if (pending>0) summary+=T("   ·   Оплачено улучшений  ","   ·   Upgrades pending  ") + pending;
            if(state.CoffeePending) summary+=T("   ·   Заказ кофе","   ·   Coffee order");
            else if(state.TelemetryPending)
                summary+=T("    ·    T1 для места ","    ·    T1 for rig ")+state.telemetryTarget;
            else if(state.stations.Count>0 && !state.Modular)
                summary+=T("    ·    План зала: T1","    ·    Floor plan: T1")+(state.Expanded?"":" / +20 m²");
            var options=ui.Catalogue(T("Оборудование","Equipment"),funds,summary,"seat");
            string Balance(int price) => state.money >= price ?
                T("После покупки   $","Balance after purchase   $") + (state.money-price) :
                T("Не хватает   $","Short by   $") + (price-state.money);
            string rate=T(" за сеанс"," per session");
            bool ordered=state.delivery != Delivery.None && !state.TelemetryPending && !state.CoffeePending && !state.BudgetRigPending;
            string shipment=state.BudgetRigPending ? T("Заказ B1 • завершите монтаж","B1 ordered • finish setup") :
                state.CoffeePending ? T("Сначала завершите заказ кофе","Finish the coffee order first") :
                state.TelemetryPending ? T("Сначала установите или верните T1","Install or return T1 first") : state.delivery switch
            {
                Delivery.InTransit=>T("Оплачено   /   Доставка на склад","Paid   /   Delivery to storage"),
                Delivery.Box=>T("На складе   /   Распакуйте коробку","In storage   /   Unpack the box"),
                Delivery.Kit=>T("Распаковано   /   Установите в зале","Unpacked   /   Place in the hall"),
                _=>Balance(ClubState.Price)
            };
            ui.Offer(options,"S1",T("Кокпит в сборе","Complete cockpit"),
                T("Ременной привод, педали, кресло, ПК и монитор 31,5″. Самостоятельная установка.",
                  "Belt drive, pedals, seat, PC and 31.5″ screen. Set up the kit yourself."),
                "$"+state.StandardPrice+rate,shipment,
                "order",state.BudgetRigPending || state.TelemetryPending || state.CoffeePending ? T("Доставка занята","Delivery busy") : ordered ? T("Заказ оплачен","Order paid") :
                    T("Купить S1","Buy S1"),Buy,state.CanOrder,ClubState.Price,0,Review,ordered);

            if(state.CanOrderBudgetRig)
            {
                ui.DeskOffer(()=>Review("B1",T("Настольный комплект","Desk kit"),
                    T("Стол, стул, ПК, монитор, руль и педали. Переход на S1 стоит $800.",
                      "Desk, chair, PC, monitor, wheel and pedals. Convert to S1 for $800."),
                    ClubState.BudgetRigPrice,()=>{ if(state.OrderBudgetRig()) Navigate(Page.Playing); },1));
                return;
            }
            if(state.IsBudgetRig(0)) ui.DeskOffer(()=>OpenPlan(0));
            int index=state.NextUpgrade;
            bool installed=index>=0;
            string status=state.LastStandardPromised ? T("S1 ждёт гость у стойки","Guest waiting for S1") :
                installed ? Balance(ClubState.UpgradePrice) :
                pending>0 ? T("Замена после сеанса","Fitting after session") :
                direct>0 ? T("Все места улучшены","All stations upgraded") : T("Сначала установите S1","Install an S1 first");
            bool choose=installed && state.stations.Count>1;
            string timing=choose ? T("Выберите S1 на плане.","Choose an S1 on the plan.") : installed && state.IsBusy(index) ?
                T("Замена после сеанса.","Fitted after this session.") : T("Замена на месте.","Fitted in place.");
            ui.Offer(options,"D1",T("Переход на прямой привод","Direct drive upgrade"),
                T("Профильная рама, мощная рулевая база и изогнутый экран. ","Profile frame, high-torque wheelbase and curved screen. ")+timing,
                "$"+state.PremiumPrice+rate,status,installed ? "upgrade" : "locked",
                choose ? T("Выбрать место","Choose a rig") :
                installed ? T("Улучшить место ","Upgrade rig ")+(index+1) : T("Недоступно","Unavailable"),
                ()=>{if(choose) OpenPlan(index); else ReviewUpgrade(index);},
                installed && !state.LastStandardPromised && state.money>=ClubState.UpgradePrice,ClubState.UpgradePrice,0);
        }

        void OrderTiming(int index)
        {
            if(page!=Page.Floor || index!=selectedRig || !state.OrderTelemetry(index)) return;
            Navigate(Page.Playing);
        }

        void ReturnTiming()
        {
            if(page!=Page.Floor || !state.CancelTelemetry()) return;
            room.RefreshShipment(state);
            Navigate(Page.Floor);
        }

        void ExpandHall()
        {
            if(page!=Page.Floor || !state.Expand()) return;
            room.Refresh(state);
            Navigate(Page.Floor);
        }

        void OpenPlan(int index)
        {
            if(index<0 || index>=state.stations.Count) return;
            selectedRig=index;
            Navigate(Page.Floor);
        }

        void ReviewUpgrade(int index)
        {
            if(state.IsBudgetRig(index))
            {
                if(!state.CanUpgradeBudgetRig(index) || !room.Vacated(index)) return;
                Review("S1",T("Замена B1 на S1","Convert B1 to S1"),
                    T("Сохраняем ПК и руль. Вместо стола ставим раму и кресло. Новый тариф   $",
                      "Reuse the PC and wheel. Replace the desk with a frame and seat. New rate   $")+state.StandardPrice,
                    ClubState.BudgetUpgradePrice,()=>{
                        if(!state.UpgradeBudgetRig(index)) return;
                        room.ConvertDesk(index);
                        Navigate(Page.Floor);
                    });
                return;
            }
            bool busy=state.IsBusy(index);
            Review("D1",T("Место ","Rig ")+(index+1),
                (busy ? T("Замена после текущего сеанса.","Fitting after this session.") :
                    T("Замена сразу после оплаты.","Fitting immediately after payment."))+
                T(" Новый тариф   $"," New rate   $")+state.PremiumPrice+T(" за сеанс."," per session."),
                ClubState.UpgradePrice,()=>ApplyUpgrade(index));
        }

        void ApplyUpgrade(int index)
        {
            if(!state.Upgrade(index)) return;
            room.SyncEquipment(index);
            Navigate(Page.Shop);
        }

        void Parts(string funds)
        {
            bool controls=state.fitted==ComponentPack.Steel || state.fitted==ComponentPack.Profile;
            int step=!state.Building ? 1 : controls ? 2 : 3;
            string title=step==1 ? T("Рама и кресло","Frame and seat") :
                controls ? T("Руль и педали","Wheel and pedals") : T("ПК и монитор","PC and monitor");
            string instruction=state.delivery!=Delivery.None ? Objective() :
                step==1 ? T("Выберите раму. Она определяет совместимые детали.","Choose a frame to determine compatible parts.") :
                T("Распакуйте заказ на складе и нажмите E у рамы.","Unpack in storage, then press E at the frame.");
            var row=ui.Catalogue(title,funds,step+" / 3     "+instruction,"parts");
            void Option(bool premium,ComponentPack part,string caption,string spec)
            {
                int price=ClubState.Cost(part);
                bool fits=!state.Building || state.Required==part;
                string label=!fits ? T("Не подходит к раме","Incompatible frame") :
                    state.delivery!=Delivery.None ? T("Заказ оформлен","Order placed") :
                    state.money<price ? T("Не хватает $","Short by $")+(price-state.money) :
                    !state.CanBuy(part) ? T("Не хватит на полную сборку","Cannot afford the full build") :
                    T("После покупки   $","Balance after purchase   $")+(state.money-price);
                int total=ClubState.Price+(premium?ClubState.UpgradePrice:0);
                string estimate=state.Building && fits ?
                    T("Осталось оплатить   $","Still to pay   $")+(total-state.PartsPaid) :
                    T("Все три этапа   $","All three stages   $")+total;
                ui.Offer(row,premium?"D1":"S1",caption,spec,
                    estimate,label,premium?"pro":"basic",
                    T("В корзину","Add to cart"),()=>
                    {
                        if (!state.BuyPart(part)) return;
                        Navigate(Page.Playing);
                    },state.CanBuy(part),price,step-1,Review);
            }
            if (step==1)
            {
                Option(false,ComponentPack.Steel,T("Стальная рама","Steel frame"),
                    T("Под ременной привод и плоский экран. Сеанс $","Belt drive and flat display. Session fee $")+state.StandardPrice);
                Option(true,ComponentPack.Profile,T("Профильная рама","Profile frame"),
                    T("Под прямой привод и широкий экран. Сеанс $","Direct drive and ultrawide display. Session fee $")+state.PremiumPrice);
            }
            else if (controls)
            {
                Option(false,ComponentPack.Belt,T("Ременной привод","Belt drive"),
                    T("Руль с ременной базой, зажимы S1 и три педали.","Belt-driven wheelbase, S1 clamps and three pedals."));
                Option(true,ComponentPack.Direct,T("Прямой привод","Direct drive"),
                    T("Моторная база и педали с усиленным креплением D1.","Direct-drive base and pedals with reinforced D1 mounts."));
            }
            else
            {
                Option(false,ComponentPack.Flat,T("Плоский экран","Flat display"),
                    T("Монитор 31,5″, стойка, системный блок и кабели S1.","31.5″ monitor, stand, PC and S1 wiring."));
                Option(true,ComponentPack.Wide,T("Широкий экран","Ultrawide display"),
                    T("Изогнутый монитор, усиленная стойка и ПК с кабелями D1.","Curved screen, reinforced stand, PC and D1 wiring."));
            }
        }

        void FitParts()
        {
            if (state.FitPart()) room.Refresh(state);
        }

        void Save() => TrySave();
        bool TrySave()
        {
            try
            {
                SaveSlot.Store(slot,state);
                Navigate(Page.Paused);
                ui.Message(T("Игра сохранена","Game saved"));
                return true;
            }
            catch (Exception e)
            {
                ui.Message(T("Не удалось сохранить","Save failed") + "  " + e.GetType().Name);
                return false;
            }
        }

        void Load()
        {
            ClubState next;
            try { next = SaveSlot.Load(slot); }
            catch (Exception) { ui.Message(T("Сохранение недоступно или повреждено","Save unavailable or invalid")); return; }
            Begin(next);
        }

        void Buy()
        {
            if (!state.Order()) return;
            Navigate(Page.Playing);
        }

        void Unpack()
        {
            if (!state.Unpack()) return;
            room.RefreshShipment(state);
            placing = state.ReadyToPlace;
        }

        string Objective()
        {
            if(state.CoffeePending) return T("Кофе   ·   ","Coffee   ·   ")+CoffeeStatus();
            if(state.TelemetryPending)
            {
                int rig=state.telemetryTarget-1;
                string label=T("T1 · место ","T1 · rig ")+(rig+1)+"   ";
                if(state.delivery==Delivery.InTransit) return label+T("В пути","In transit")+"   "+Mathf.CeilToInt(state.Remaining)+T(" с"," s");
                if(state.delivery==Delivery.Box) return label+T("Заберите коробку на складе","Collect the box in storage");
                if(state.IsBusy(rig)) return label+T("Дождитесь конца сеанса","Wait for session end");
                if(state.stations[rig].NeedsCleaning) return label+T("Сначала нужна уборка","Clean the rig first");
                return label+T("Установите экран на кокпит","Fit the display on the rig");
            }
            switch (state.delivery)
            {
                case Delivery.InTransit: return T("Доставка на склад","Delivery to storage") + "  " + Mathf.CeilToInt(state.Remaining)+T(" с"," s");
                case Delivery.Box: return T("Распакуйте коробку на складе за стойкой","Unpack the box in storage behind the desk");
                case Delivery.Kit when state.Building: return T("Установите детали на раму в зале","Fit the parts to the frame in the hall");
                case Delivery.Kit when state.Modular: return T("Разместите раму в зале","Place the frame in the hall");
                case Delivery.Kit: return state.BudgetRigPending ? T("Поставьте стол B1 в зале","Place the B1 desk in the hall") :
                    T("Установите кокпит в зале", "Place the cockpit in the hall");
                default:
                    if (state.Building) return state.Required==ComponentPack.Belt || state.Required==ComponentPack.Direct ?
                        T("Закажите руль и педали на компьютере","Order the wheel and pedals at the desk") :
                        T("Закажите ПК и монитор на компьютере","Order the PC and monitor at the desk");
                    if (state.visits.Count > 0)
                    {
                        // Keep the next two departures visible without reordering the save.
                        float TimeLeft(int i) => state.visits[i].stage==VisitStage.Walking ?
                            float.PositiveInfinity : state.visits[i].remaining;
                        string Line(int i)
                        {
                            var visit=state.visits[i];
                            int rate=state.ChargedRate(visit);
                            string status=visit.stage==VisitStage.Walking ? T("Идёт к месту","Walking to rig") :
                                Mathf.CeilToInt(visit.remaining)+T(" с"," s");
                            return T("Место ","Rig ")+(visit.station+1)+(state.IsBudgetRig(visit.station)?"   B1":state.IsDirect(visit.station)?"   D1":"   S1")+
                                "   ·   $"+rate+(visit.telemetryPaid?" (T1)":"")+
                                (visit.coffeePaid>0?T(" + кофе $"," + coffee $")+visit.coffeePaid:"")+"   ·   "+status;
                        }
                        if(state.visits.Count==1) return Line(0);
                        int first=0,second=1;
                        if(TimeLeft(second)<TimeLeft(first)) (first,second)=(second,first);
                        for(int i=2;i<state.visits.Count;i++)
                        {
                            if(TimeLeft(i)<TimeLeft(first)) { second=first; first=i; }
                            else if(TimeLeft(i)<TimeLeft(second)) second=i;
                        }
                        return Line(first)+"\n"+Line(second)+(state.visits.Count>2 ?
                            T("\nЕщё мест   ","\nOther rigs   ")+(state.visits.Count-2) : "");
                    }
                    if(state.closed)
                    {
                        long net=state.TodayNet;
                        return T("День ","Day ")+state.Day+T("   ·   Баланс за день   ","   ·   Net   ")+
                            (net<0?"−$":net>0?"+$":"$")+Math.Abs(net);
                    }
                    if(!state.HasAvailableRig() && state.stations.Count>0 && state.AttendantHired && !room.Service.Blocked)
                        return "";
                    if(!state.HasAvailableRig() && state.stations.Count>0)
                        return T("Подойдите к кокпиту и нажмите E","Approach the rig and press E");
                    if(state.CoffeeInstalled && state.CoffeeStock==0)
                        return T("Кофе закончился   ·   E у кофемашины","Out of coffee   ·   E at the machine");
                    if(room.Service.Waiting) return "";
                    if(room.Approaching) return T("Гость идёт к стойке","Guest approaching");
                    if(room.LastMiss.HasValue) return T("Ждём следующего гостя","Waiting for next guest");
                    return state.stations.Count > 0 ? "" :
                    T("Выберите B1 или S1 на ПК", "Choose B1 or S1 at the computer");
            }
        }

        internal void Escape()
        {
            if(DeskMoving)
            {
                if(facingDesk) Navigate(Page.Playing);
                return;
            }
            if(page==Page.Verify) { RevertOptions(); return; }
            if(page==Page.Options) { CloseOptions(); return; }
            if(page==Page.ExitFailed) { Pause(); return; }
            if(page==Page.Coffee && ui.CancelCoffeeReview()) return;
            if(coffeeFromCounter) { Navigate(Page.Playing); return; }
            if(page==Page.Floor && (ui.CancelTelemetryReview() || ui.CancelExpansionReview())) return;
            if(page==Page.Staff && ui.CancelStaffConfirmation()) return;
            if (page==Page.Cart)
            {
                Navigate(returnPage);
                ui.FocusControl(checkoutSource);
            }
            else if (page==Page.Coffee || page==Page.Floor || page==Page.Parts || page==Page.ReturnParts || page==Page.Report ||
                page==Page.Day || page==Page.Prices || page==Page.Staff)
            {
                var source=page;
                Navigate(Page.Shop);
                if(source!=Page.ReturnParts) ui.FocusControl(source.ToString().ToLowerInvariant());
            }
            else if (page == Page.Paused || page == Page.Shop) Navigate(Page.Playing);
            else if (page == Page.Playing) Navigate(Page.Paused);
            else if (page == Page.Confirm) Navigate(Page.Title);
        }

        void Update()
        {
            if(page==Page.Verify) TickOptions(Time.realtimeSinceStartup);
            if(noticeUntil>0 && Time.unscaledTime>=noticeUntil) { noticeUntil=0; ui.Message(""); }
            if(DeskMoving)
            {
                if(Input.GetKeyDown(KeyCode.Escape)) Escape();
                if(DeskMoving) StepDesk(Time.unscaledDeltaTime);
                return;
            }
            if (deskCamera && (viewportWidth!=Screen.width || viewportHeight!=Screen.height)) StepDesk(0);
            if (page==Page.Title) room.AnimateShowroom(Time.unscaledTime);
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Escape();
                return;
            }
            if (page != Page.Playing || Time.frameCount <= resumeFrame) return;
            float dt = Time.deltaTime;
            float sensitivity=Applied.sensitivity*.02f;
            yaw += Input.GetAxisRaw("Mouse X") * sensitivity;
            pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * sensitivity, -80, 84);
            transform.rotation = Quaternion.Euler(pitch,yaw,0);
            Vector3 axis = new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
            speedY = body.isGrounded ? -2 : Mathf.Max(-12,speedY - dt*20);
            body.Move((Quaternion.Euler(0,yaw,0) * Vector3.ClampMagnitude(axis,1)*3 + Vector3.up*speedY)*dt);
            Act(dt, Input.GetKeyDown(KeyCode.E), Input.GetMouseButtonDown(0),Input.GetKeyDown(KeyCode.Q),Input.GetKeyDown(KeyCode.F));
        }

        internal void Act(float dt, bool use, bool install,bool decline=false,bool matchBudget=false)
        {
            if (page != Page.Playing || DeskMoving) return;
            room.ShowCoffee(state.CoffeeInstalled,state.CoffeeStock);
            RefreshHatch(true,dt);
            room.RefreshDeskGuest(state);
            if(closingShift && state.visits.Count==0)
            {
                closingShift=false;
                ShiftSave();
            }
            if (state.AdvanceDelivery(dt))
            {
                room.RefreshShipment(state);
                sound.Delivery();
            }
            if (state.ReadyToPlace && Input.GetKeyDown(KeyCode.B))
            {
                placing = !placing;
                room.HidePreview();
            }
            if(placing) StopWipe();
            showingRateHint=overHatch=false;
            string hint = placing ? Placement(install) : Interact(dt,use,decline,matchBudget);
            if(page!=Page.Playing) return;
            // A manual hand-off or decline on this frame has priority.
            if(brewSeconds>=BrewTime && AtWindow)
            {
                int charged=Mathf.Min(state.CoffeePrice,state.WindowBudget);
                if(state.ServeByBarista())
                {
                    FinishCup(charged,true);
                    if(overHatch) hint=windowReceipt;
                }
            }
            MarkCleaning();
            ui.Status("$" + state.money,state.Day,state.closed,state.visits.Count + "/" +
                state.stations.Count, wiping>=0 ? T("Обслуживание места ","Servicing rig ")+(wiping+1) : Objective(),
                hint,wiping>=0?"":GuestStatus(),(state.TelemetryPending && state.delivery==Delivery.Kit) || (!placing && overMachine));
        }

        void MarkCleaning()
        {
            // One marker, in the same priority order as the service request.
            if(!placing && wiping<0)
                for(int i=0;i<state.stations.Count;i++)
                {
                    var rig=state.stations[i];
                    if(!rig.NeedsCleaning || room.Service.AssignedRig==i) continue;
                    var point=new Vector3(rig.x*.25f,1.58f,rig.z*.25f);
                    var uv=playerCamera.WorldToViewportPoint(point);
                    if(uv.z>playerCamera.nearClipPlane && uv.x>.05f && uv.x<.95f && uv.y>.08f && uv.y<.87f &&
                        (!Physics.Linecast(transform.position,point,out var hit,Physics.DefaultRaycastLayers,
                            QueryTriggerInteraction.Ignore) || room.HitRig(hit.collider)==i))
                    {
                        ui.ServiceMarker(i+1,uv);
                        return;
                    }
                    break;
                }
            ui.ServiceMarker(0,default);
        }

        // The window shares the brewer's physical stock. Only the counter side
        // can accept the sale, and only after the pedestrian reaches the hatch.
        bool overHatch;
        float windowReceiptUntil;
        string windowReceipt;
        internal bool AtWindow => state.WindowPending && room.WindowReady;
        const float BrewTime=4f;
        float brewSeconds;
        bool baristaReceipt;
        void RefreshHatch(bool show,float dt=0)
        {
            room.RefreshWindow(show && state.CoffeeInstalled,show && state.WindowOpen,
                show && state.WindowPending,state.coffee.window.offers%3);
            bool active=show && state.BaristaHired && !state.closed;
            bool brewing=active && state.WindowOpen && AtWindow;
            brewSeconds=brewing ? Mathf.Min(BrewTime,brewSeconds+Mathf.Max(0,dt)) : 0;
            room.ShowBarista(active,state.WindowOpen,brewing?brewSeconds/BrewTime:-1);
        }

        void FinishCup(int charged,bool automatic)
        {
            room.HandOffWindowCup();
            room.ShowCoffee(true,state.CoffeeStock);
            baristaReceipt=automatic;
            windowReceipt=(automatic ? T("Бариста   +$","Barista   +$") :
                T("Кофе с собой   +$","Takeaway coffee   +$"))+charged+
                T("   ·   Осталось ","   ·   Stock ")+state.CoffeeStock;
            windowReceiptUntil=Time.time+2.2f;
            RefreshHatch(true);
        }

        string GuestStatus()
        {
            var desk=DeskStatus();
            if(placing) return desk;
            string window;
            if(AtWindow && state.BaristaHired)
                window=T("Бариста   ·   ","Barista   ·   ")+Mathf.CeilToInt(BrewTime-brewSeconds)+T(" с"," s");
            else if(!overHatch && AtWindow)
                window=T("Кофе у окна   ·   До $","Coffee window   ·   Up to $")+state.WindowBudget;
            else if(!overHatch && baristaReceipt && Time.time<windowReceiptUntil)
                window=windowReceipt;
            else return desk;
            return desk.Length==0 ? window : desk+"\n"+window;
        }

        string WindowSale(bool use,bool decline,bool matchBudget)
        {
            if(!state.WindowOpen) return state.closed ? "" : T("Откройте окно на ПК в разделе «Кофе»","Open the window under Coffee on the PC");
            if(!AtWindow)
            {
                if(Time.time<windowReceiptUntil) return windowReceipt;
                if(state.WindowPending) return T("Гость подходит к окну","Guest approaching the window");
                return state.CoffeeStock==0 ? T("Кофе закончился","Out of coffee") :
                    T("Окно открыто   ·   Нет заказа","Window open   ·   No order");
            }
            bool affordable=state.CoffeePrice<=state.WindowBudget;
            bool discount=matchBudget && !use && !decline && !affordable;
            if(!use && !decline && !discount)
            {
                string action=affordable ? T("E    Подать кофе за $","E    Sell coffee for $")+state.CoffeePrice :
                    T("E    Общая цена      F    Разово за $","E    Set price      F    Sell once for $")+state.WindowBudget;
                return action+T("      Q    Отказать","      Q    Decline");
            }
            if(use && !affordable)
            {
                coffeeFromCounter=true;
                Navigate(Page.Coffee);
                return "";
            }
            if(use || discount)
            {
                int charged=discount ? state.WindowBudget : state.CoffeePrice;
                if(!state.ServeWindow(discount)) return T("Продажа недоступна","Cannot complete sale");
                FinishCup(charged,false);
                return windowReceipt;
            }
            if(!state.SkipWindow()) return "";
            baristaReceipt=false;
            windowReceipt=T("Заказ отклонён","Order declined");
            windowReceiptUntil=Time.time+2.2f;
            RefreshHatch(true);
            return windowReceipt;
        }

        bool showingRateHint;
        string DeskStatus()
        {
            if(room.Service.Waiting)
            {
                string queue=T("У стойки 1","Waiting 1");
                var guest=state.NextGuest;
                int left=room.Service.DecisionLeft;
                string countdown=left>0 ? "   ·   "+left+T(" с"," s") : "";
                if(state.AttendantHired && (room.Service.AssignedRig>=0 || room.Service.Blocked))
                    return queue+"   ·   "+ServiceStatus()+countdown;
                int dirty=-1;
                for(int i=0;i<state.stations.Count;i++)
                {
                    if(!state.stations[i].NeedsCleaning) continue;
                    if(dirty<0) dirty=i;
                    if(!guest.Accepts(state.AdmissionRate(i),state.IsDirect(i))) continue;
                    dirty=i;
                    break;
                }
                if(dirty>=0)
                {
                    string model=state.IsBudgetRig(dirty)?"B1":state.IsDirect(dirty)?"D1":"S1";
                    return queue+T("   ·   Нужна уборка ","   ·   Clean ")+model+" №"+(dirty+1)+countdown;
                }
                if(!state.CanFitAtLowestRates)
                    return queue+(guest.needsDirect ? T("   ·   Нужен D1","   ·   D1 required") :
                        T("   ·   До $","   ·   Up to $")+guest.budget+T("   ·   Нужен S1","   ·   S1 needed"));
                if(state.AgreedDeskPrice>0)
                    return queue+T("   ·   Согласовано до $","   ·   Agreed up to $")+state.AgreedDeskPrice;
                if(showingRateHint) return T("Гость ждёт у стойки","Guest waiting at reception")+countdown;
                if(!state.CanServeNext(state.StandardPrice,state.PremiumPrice))
                    return queue+T("   ·   До $","   ·   Up to $")+guest.budget+T("   ·   ПК → Тарифы","   ·   PC → Rates")+countdown;
                return queue+(guest.needsDirect?"   ·   D1":"")+T("   ·   Бюджет $","   ·   Budget $")+guest.budget;
            }
            if(state.AttendantHired && (room.Service.AssignedRig>=0 || room.Service.Blocked))
                return ServiceStatus();
            if(state.closed) return state.visits.Count>0?
                T("Вход закрыт · ждём окончания сеансов","Closed · finishing sessions"):
                T("Клуб закрыт · откройте смену на ПК","Closed · reopen at the desk");
            for(int i=0;i<state.stations.Count;i++)
                if(state.stations[i].NeedsCleaning)
                    return T("Нужна уборка · место ","Cleaning due · rig ")+(i+1);
            if(room.LastMiss is GuestRequest missed)
                return missed.needsDirect ? T("Гость ушёл · нужен D1","Guest left · D1 required") :
                    T("Гость ушёл · бюджет $","Guest left · budget $")+missed.budget;
            return room.Approaching ? ClubView.RequestText(state.NextGuest,english) : "";
        }

        void StopWipe()
        {
            if(wiping<0) return;
            wiping=-1;
            room.Service.ManualRig=-1;
            wipeElapsed=0;
            ui.Wiping(-1);
        }

        string Wipe(int index,bool use,float dt)
        {
            if(room.Service.AssignedRig==index)
            {
                StopWipe();
                return "";
            }
            if(!room.Vacated(index))
            {
                StopWipe();
                return T("Подождите, пока гость встанет","Wait for the guest to leave");
            }
            if(wiping!=index)
            {
                StopWipe();
                if(!use) return T("E    Протереть руль и кресло","E    Wipe wheel and seat");
                wiping=index;
                room.Service.ManualRig=index;
            }
            else wipeElapsed+=Mathf.Max(0,dt);

            if(wipeElapsed<WipeSeconds)
            {
                ui.Wiping(wipeElapsed/WipeSeconds);
                return "";
            }
            StopWipe();
            if(!state.Clean(index)) return "";
            cleanedRig=index;
            cleanNoticeUntil=Time.time+1.8f;
            return T("Кокпит готов","Rig ready");
        }

        bool overMachine, coffeeFromCounter;
        string Interact(float dt,bool use,bool decline,bool matchBudget)
        {
            overMachine=false;
            if(Physics.Raycast(transform.position,transform.forward,out var hit,2.4f))
            {
                if(state.CoffeeInstalled && hit.collider==room.WindowTarget && transform.position.z>ClubRoom.WindowAim.z)
                {
                    StopWipe();
                    overHatch=true;
                    return WindowSale(use,decline,matchBudget);
                }
                if((state.CoffeeInstalled && hit.collider==room.CoffeeTarget) ||
                    (!state.CoffeeInstalled && state.CoffeePending && state.delivery==Delivery.Kit && room.AtCoffeeBay(hit)))
                {
                    StopWipe();
                    overMachine=true;
                    return CoffeeAtCounter(use);
                }
                int index=room.HitRig(hit.collider);
                if(index>=0 && state.stations[index].NeedsCleaning)
                    return Wipe(index,use,dt);
                StopWipe();
                if(index>=0 && state.TelemetryPending && state.delivery==Delivery.Kit)
                {
                    if(index+1!=state.telemetryTarget)
                        return T("Место ","Rig ")+(index+1)+T(" · T1 для места "," · T1 is for rig ")+state.telemetryTarget;
                    if(state.IsBusy(index) || !room.Vacated(index) || room.Service.AssignedRig==index)
                        return T("Дождитесь освобождения места","Wait for a clear rig");
                    if(!use) return T("E    Установить T1 на место ","E    Fit T1 on rig ")+(index+1);
                    if(state.InstallTelemetry(index))
                    {
                        room.SyncEquipment(index);
                        return T("Экран T1 установлен","T1 display installed");
                    }
                }
                if(index>=0 && index==cleanedRig && Time.time<cleanNoticeUntil && state.Available(index))
                    return T("Кокпит готов","Rig ready");
            }
            StopWipe();
            if (hit.collider && room.actions.TryGetValue(hit.collider, out var target))
            {
                // Only redirect when the guest can actually be retained with a
                // price change. Honour the existing delivery and assembly prompts.
                if(target==computer && room.Service.Waiting && !state.Modular &&
                    state.delivery==Delivery.None && state.AgreedDeskPrice==0 && state.DeskOfferPrice>0)
                {
                    showingRateHint=true;
                    if(use) Navigate(Page.Prices);
                    return T("E    Тарифы   ·   Бюджет гостя $","E    Rates   ·   Guest budget $")+state.NextGuest.budget;
                }
                if (use) target.Use();
                if(target==computer && state.closed) return T("E    Итоги дня","E    Day summary");
                if(target==computer && !use && state.Day==1)
                {
                    // Right is relative to the normal approach, facing the monitor.
                    if(state.stations.Count==0 && transform.position.z < -1f &&
                        (state.delivery==Delivery.InTransit || state.delivery==Delivery.Box))
                        return T("E    Каталог   ·   Склад справа от стойки",
                            "E    Catalogue   ·   Storage is right of the desk");
                    if(state.TodaySessions>0 && state.visits.Count==0 && state.delivery==Delivery.None &&
                        !state.Modular && state.HasAvailableRig())
                        return T("E    Открыть ПК   ·   Итоги дня во вкладке «Смена»",
                            "E    Open PC   ·   See today's totals under Shift");
                }
                return "E    " + target.Prompt(english);
            }
            if(room.Service.Waiting && state.DeskOfferPrice>0 && room.Service.AimingAtGuest(transform,hit))
            {
                int offer=state.DeskOfferPrice;
                showingRateHint=true;
                if(use && state.AcceptDeskOffer())
                {
                    room.RefreshDeskGuest(state);
                    return T("Договорились   ·   $","Agreed   ·   $")+offer;
                }
                string tier=offer==ClubState.DirectFee ? "D1" : "S1";
                return T("E    Предложить ","E    Offer ")+tier+T(" за $"," for $")+offer+
                    T(" разово"," once");
            }
            if (state.ReadyToPlace) return T("B    Разместить", "B    Place");
            return "";
        }

        internal void RotatePlacement()
        {
            if (page==Page.Playing && placing) turns=(turns+1)%4;
        }

        string Placement(bool install)
        {
            if (Input.GetKeyDown(KeyCode.R)) RotatePlacement();
            if (!Physics.Raycast(transform.position, transform.forward, out var hit, 4.5f)
                || hit.normal.y < .98f || hit.point.y > .03f)
            {
                room.HidePreview();
                return T("Наведитесь на пол зала      B    Убрать","Aim at the hall floor      B    Stow");
            }
            var spot = new Station(Mathf.RoundToInt(hit.point.x*4),Mathf.RoundToInt(hit.point.z*4),turns);
            var fit = room.Show(state,spot);
            if (fit == ClubRoom.Fit.Clear && install && state.Place(spot))
            {
                room.Refresh(state);
                placing = false;
                return T("Установлено","Installed");
            }
            string hint=fit switch
            {
                ClubRoom.Fit.Outside => T("Сдвиньте внутрь разметки","Move inside the marked area"),
                ClubRoom.Fit.Occupied => T("Пересечение с другим местом","Overlaps another rig"),
                ClubRoom.Fit.Passage => T("Пропустите гостя","Wait for the guest to pass"),
                ClubRoom.Fit.Blocked => T("Отойдите от места установки","Step away from the footprint"),
                _ => state.Modular ? T("ЛКМ    Поставить раму","LMB    Place frame") :
                    T("ЛКМ    Установить","LMB    Install")
            };
            return hint + T("      R    Поворот      B    Убрать","      R    Rotate      B    Stow");
        }

        void OnApplicationFocus(bool focus)
        {
            if(!focus && page==Page.Verify) RevertOptions();
            if (!focus && page == Page.Playing && !Application.isBatchMode) Navigate(Page.Paused);
        }

        void OnDestroy()
        {
            Time.timeScale = 1;
            if (!Application.isBatchMode) { UnityEngine.Cursor.lockState = CursorLockMode.None; UnityEngine.Cursor.visible = true; }
            Application.wantsToQuit-=PrepareExit;
            ClubDisplay.Release();
            sound?.Dispose();
            room?.Dispose();
            ui?.Dispose();
        }
    }
}
