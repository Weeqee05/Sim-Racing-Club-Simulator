using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Club.Tests
{
    public class ClubEntryTests
    {
        // Original regression scenarios replay existing clubs with their original timers,
        // receipts and opening balance. New clubs are exercised through the title button.
        static ClubState LegacyClub() => new ClubState { version=1,money=ClubState.Budget };

        static void OpenExistingClub(ClubGame game,VisualElement root)
        {
            Assert.AreEqual(System.IO.Path.GetDirectoryName(System.IO.Path.Combine(Application.temporaryCachePath,"test")),
                System.IO.Path.GetDirectoryName(game.slot));
            SaveSlot.Store(game.slot,LegacyClub());
            game.Pause();
            Press(root,"load");
        }

        // Manual simulations also run with Update disabled. Advance the same camera curve.
        static void SettleDesk(ClubGame game)
        {
            for(int i=0;i<10 && game.DeskMoving;i++) game.StepDesk(.05f);
            Assert.IsFalse(game.DeskMoving,"Desk motion did not settle");
        }

        static IEnumerator WaitForDesk(ClubGame game)
        {
            double deadline=Time.realtimeSinceStartupAsDouble+5;
            while(game.DeskMoving)
            {
                Assert.Less(Time.realtimeSinceStartupAsDouble,deadline,"Desk motion stalled");
                yield return null;
            }
        }

        static void Press(VisualElement root, string id)
        {
            var game=Camera.main.GetComponent<ClubGame>();
            SettleDesk(game);
            var button = root.Q<Button>(id);
            Assert.That(button, Is.Not.Null, id);
            Assert.That(button.enabledInHierarchy, Is.True, id);
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
            SettleDesk(game);
        }

        static void Aim(Camera camera, Vector3 feet, Vector3 target)
        {
            SettleDesk(camera.GetComponent<ClubGame>());
            var motor = camera.GetComponentInParent<CharacterController>();
            motor.enabled = false;
            motor.transform.position = feet;
            motor.enabled = true;
            camera.transform.LookAt(target);
            Physics.SyncTransforms();
        }

        // In batch mode the Editor's back buffer stays at 640x480. Direct both the
        // scene camera and its UI Toolkit panel into a native-size test surface.
        static RenderTexture buffer;
        static string frames;
        static IEnumerator EnterClub()
        {
            yield return SceneManager.LoadSceneAsync("Club");
            if (!Application.isBatchMode) yield break;
            var args=System.Environment.GetCommandLineArgs();
            int dst=System.Array.IndexOf(args,"-clubFrames");
            if(dst<0) yield break;
            frames=args[dst+1];
            int width=int.Parse(args[System.Array.IndexOf(args,"-screen-width")+1]);
            int height=int.Parse(args[System.Array.IndexOf(args,"-screen-height")+1]);
            buffer=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);
            buffer.Create();
            var eye=Camera.main;
            eye.targetTexture=buffer;
            eye.aspect=(float)width/height;
            yield return null;
            var panel=eye.GetComponent<UIDocument>().panelSettings;
            panel.clearColor=false;
            panel.targetTexture=buffer;
            yield return null;
        }

        [TearDown]
        public void ReleaseSurface()
        {
            var club=Camera.main ? Camera.main.GetComponent<ClubGame>() : null;
            if(club && !string.IsNullOrEmpty(club.slot) &&
                System.IO.Path.GetDirectoryName(club.slot)==System.IO.Path.GetDirectoryName(
                    System.IO.Path.Combine(Application.temporaryCachePath,"dummy")) &&
                System.Text.RegularExpressions.Regex.IsMatch(System.IO.Path.GetFileName(club.slot),
                    @"^club-[a-z-]+[0-9a-f]{32}\.xml$"))
            {
                System.IO.File.Delete(club.slot+".auto");
                System.IO.File.Delete(club.slot+".auto.bak");
            }
            if(!buffer) return;
            var eye=Camera.main;
            if(eye)
            {
                eye.targetTexture=null;
                var doc=eye.GetComponent<UIDocument>();
                if(doc && doc.panelSettings) doc.panelSettings.targetTexture=null;
            }
            Object.Destroy(buffer);
            buffer=null;
        }

        static IEnumerator Capture(string name)
        {
            if(name!="DeskApproach") SettleDesk(Camera.main.GetComponent<ClubGame>());
#if UNITY_EDITOR
            if(buffer && (name.StartsWith("Queue") || name.StartsWith("Staff") || name=="Hire" || name.StartsWith("Desk") || name.StartsWith("Shop") || name.StartsWith("Footwell") ||
                name.StartsWith("Pace") || name.StartsWith("Route") || name.StartsWith("Settings") || name=="Title" || name=="ContinueClub" ||
                name=="ConfirmMode" || name=="Summary" || name=="ExitWarning" || name.StartsWith("Coffee") || name.StartsWith("Timing") || name=="AnnexOffer" || name=="EastOccupied" || name=="Paid"))
            {
                for(int i=0;i<5;i++) yield return null;
                Camera.main.Render();
                yield return null;
                var old=RenderTexture.active;
                var pixels=new Texture2D(buffer.width,buffer.height,TextureFormat.RGB24,false);
                try
                {
                    RenderTexture.active=buffer;
                    pixels.ReadPixels(new Rect(0,0,buffer.width,buffer.height),0,0);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(frames,name+".png"),pixels.EncodeToPNG());
                    Debug.Log($"Club frame {name} {buffer.width}x{buffer.height}");
                }
                finally {RenderTexture.active=old; Object.Destroy(pixels);}
            }
            if (!Application.isBatchMode && System.IO.File.Exists("Logs/ClubShots.request"))
            {
                // Wait for the first fully shaded frame in a cold editor session.
                for (int frame=0;frame<5;frame++) yield return null;
                float deadline=Time.realtimeSinceStartup+15;
                while (UnityEditor.ShaderUtil.anythingCompiling && Time.realtimeSinceStartup<deadline)
                    yield return null;
                yield return null;
                yield return new WaitForEndOfFrame();
                var image = new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                try
                {
                    image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);
                    image.Apply();
                    System.IO.File.WriteAllBytes("Logs/Club-" + name + ".png",image.EncodeToPNG());
                }
                finally { Object.Destroy(image); }
            }
#endif
            yield break;
        }

        [UnityTest]
        public IEnumerator CheckoutEscapeAndReload()
        {
            yield return EnterClub();
            yield return null;
            var game=Camera.main.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-checkout-"+System.Guid.NewGuid().ToString("N")+".xml");
            void CheckEscape(string id)
            {
                var button=root.Q<Button>(id);
                var key=button.Q<Label>("escape-hint");
                Assert.AreEqual("Esc",key.text);
                Assert.IsTrue(button.worldBound.Contains(key.worldBound.center));
                Assert.Greater(key.worldBound.width,30);
                Assert.GreaterOrEqual(key.worldBound.yMin,root.worldBound.yMin);
                Assert.LessOrEqual(key.worldBound.yMax,root.worldBound.yMax);
            }
            try
            {
                Press(root,"new");
                var eye=Camera.main;
                var from=eye.transform.position;
                var look=eye.transform.rotation;
                float fov=eye.fieldOfView;
                game.Act(0,true,false);
                Assert.IsTrue(game.DeskMoving);
                Assert.AreEqual(DisplayStyle.None,root.style.display.value);
                game.StepDesk(.12f);
                if(buffer)
                {
                    bool updates=game.enabled;
                    game.enabled=false;
                    try { yield return Capture("DeskApproach"); }
                    finally { game.enabled=updates; }
                }
                Assert.Greater(Vector3.Distance(from,eye.transform.position),.01f);
                game.Escape();
                game.Act(0,true,false);
                game.Escape();
                yield return WaitForDesk(game);
                Assert.AreEqual(from,eye.transform.position);
                Assert.AreEqual(fov,eye.fieldOfView);
                Assert.AreEqual(1f,Time.timeScale);
                game.Act(0,true,false);
                yield return WaitForDesk(game);
                Assert.AreEqual(DisplayStyle.Flex,root.style.display.value);
                yield return null;
                yield return null;
                var display=root.Q("computer").worldBound;
                var screen=eye.WorldToViewportPoint(ClubRoom.ScreenCentre+Vector3.right*ClubRoom.ScreenHalfWidth);
                Assert.That(screen.x,Is.EqualTo(display.xMax/root.worldBound.width).Within(.002f));
                Assert.That(screen.y,Is.EqualTo(.5f).Within(.002f));
                Assert.IsTrue(root.Q<Button>("seat").ClassListContains("current"));
                float right=display.xMin;
                foreach(string id in new [] {"seat","parts","floor","day","report","prices","staff"})
                {
                    var tab=root.Q<Button>(id);
                    Assert.GreaterOrEqual(tab.worldBound.xMin,right-.01f,id);
                    Assert.GreaterOrEqual(tab.contentRect.width,tab.MeasureTextSize(tab.text,0,
                        VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x-1,id);
                    right=tab.worldBound.xMax;
                }
                Assert.LessOrEqual(right,display.xMax);
                Assert.IsFalse(root.Q<Button>("floor").enabledInHierarchy);
                Press(root,"report");
                Assert.IsTrue(root.Q<Button>("report").ClassListContains("current"));
                Press(root,"day");
                Assert.IsNotNull(root.Q<Button>("close-day"));
                yield return null;
                yield return null;
                Assert.AreSame(root.Q<Button>("day"),root.focusController.focusedElement);
                game.Escape();
                yield return null;
                yield return null;
                Assert.AreSame(root.Q<Button>("day"),root.focusController.focusedElement);
                Assert.IsFalse(game.Current.closed);
                Press(root,"parts");
                Assert.IsNotNull(root.Q<Button>("basic"));
                game.Escape();
                Assert.AreEqual("$2000",root.Q<Label>("order-price").text);
                game.Escape();
                yield return WaitForDesk(game);
                Assert.AreEqual(3100,game.Current.money);
                Assert.AreEqual(Delivery.None,game.Current.delivery);
                Assert.AreEqual(from,eye.transform.position);
                Assert.Less(Quaternion.Angle(look,eye.transform.rotation),.02f);
                Assert.AreEqual(fov,eye.fieldOfView);
                game.Act(0,true,false);
                Press(root,"order");
                yield return null;
                yield return null;
                CheckEscape("edit");
                Assert.AreEqual("S10",root.Q<Image>("product").image.name);
                var cancelled=game.ConfirmCheckout;
                game.Escape();
                Assert.IsNull(game.ConfirmCheckout);
                yield return null;
                yield return null;
                Assert.AreSame(root.Q<Button>("order"),root.focusController.focusedElement);
                Press(root,"order");
                cancelled();
                Assert.AreEqual(3100,game.Current.money);
                var repeated=game.ConfirmCheckout;
                Press(root,"pay");
                repeated();
                Assert.AreEqual(1100,game.Current.money);
                Assert.AreEqual(Delivery.InTransit,game.Current.delivery);
                game.Act(.75f,false,false);
                float remaining=game.Current.Remaining;
                game.Pause();
                Press(root,"save");
                game.Pause();
                Press(root,"load");
                Assert.AreEqual(1100,game.Current.money);
                Assert.AreEqual(Delivery.InTransit,game.Current.delivery);
                Assert.AreEqual(remaining,game.Current.Remaining,.001f);
                game.Act(0,true,false);
                yield return WaitForDesk(game);
                yield return null;
                yield return null;
                CheckEscape("back");
                Assert.IsFalse(root.Q<Button>("order").enabledInHierarchy);
                StringAssert.Contains("оплачен",root.Q<Label>("section-summary").text);
                StringAssert.Contains("Оплачено",root.Q<Label>("order-status").text);
                yield return Capture("Paid");
                game.Escape();
                SettleDesk(game);
                game.Act(remaining+.01f,false,false);
                Assert.AreEqual(Delivery.Box,game.Current.delivery);
                Assert.AreEqual(1,System.Array.FindAll(Object.FindObjectsByType<Transform>(),
                    node=>node.name=="Delivery").Length);
                game.Act(0,true,false);
                StringAssert.Contains("Распакуйте",root.Q<Label>("order-status").text);
                yield return Capture("Ready");
                game.Escape();
                Assert.AreEqual(1100,game.Current.money);
                Debug.Log($"Club checkout {eye.pixelWidth}x{eye.pixelHeight} Esc / double submit / paid reload passed");
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        [UnityTest]
        public IEnumerator OrderInstallAndServe()
        {
            yield return EnterClub();
            yield return null;
            var camera = Camera.main;
            var game = camera.GetComponent<ClubGame>();
            var root = game.GetComponent<UIDocument>().rootVisualElement;
            game.slot = System.IO.Path.Combine(Application.temporaryCachePath,
                "club-test-" + System.Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                OpenExistingClub(game,root);
                game.Act(0,true,false);
                Press(root,"order");
                Press(root,"pay");
                Assert.AreEqual(3000,game.Current.money);
                Assert.AreEqual(Delivery.InTransit,game.Current.delivery);
                var terminal=GameObject.Find("Reception screen").GetComponent<UIDocument>().rootVisualElement;
                Assert.AreEqual("В пути",terminal.Q<Label>("desk-state").text);
                Assert.AreEqual("Оплачено",terminal.Q<Label>("desk-price").text);
                game.Act(3.1f,false,false);
                Assert.AreEqual(Delivery.Box,game.Current.delivery);
                Assert.AreEqual("На складе",terminal.Q<Label>("desk-state").text);
                game.Act(0,false,false);
                yield return Capture("Delivered");
                Aim(camera,new Vector3(-1.15f,.03f,1),GameObject.Find("Delivery").transform.position);
                if (System.IO.File.Exists("Logs/ClubShots.request"))
                {
                    game.enabled=false;
                    game.Act(0,false,false);
                    yield return Capture("Locker");
                    game.enabled=true;
                }
                game.Act(0,true,false);
                Assert.AreEqual(Delivery.Kit,game.Current.delivery);
                Assert.AreEqual("Распаковано",terminal.Q<Label>("desk-state").text);
                Aim(camera,new Vector3(-1,.03f,-1),new Vector3(1,0,.5f));
                game.Act(0,false,true);
                Assert.AreEqual(1,game.Current.stations.Count);
                Assert.AreEqual("$1800",terminal.Q<Label>("desk-price").text);
                var flow = Object.FindAnyObjectByType<VisitorFlow>();
                if (System.IO.File.Exists("Logs/ClubShots.request"))
                {
                    game.enabled=false;
                    flow.enabled=false;
                    Aim(camera,new Vector3(-.17f,.02f,.038f),new Vector3(.995f,.814f,.673f));
                    game.Act(0,false,false);
                    yield return Capture("Station");
                    var pc=GameObject.Find("Station").transform.Find("PC cradle");
                    Assert.IsNotNull(pc);
                    Assert.Less(pc.GetComponentsInChildren<Renderer>().Length,12);
                    Aim(camera,new Vector3(2.43f,.02f,-.83f),pc.position+Vector3.up*.36f);
                    game.Act(0,false,false);
                    yield return Capture("Hardware");
                    game.enabled=true;
                    flow.enabled=true;
                }
                bool doorSeen=false;
                var door=GameObject.Find("Automatic door").transform;
                Assert.IsFalse(GameObject.Find("Entry").GetComponent<Renderer>().enabled);
                Assert.IsTrue(GameObject.Find("Entry").GetComponent<BoxCollider>().enabled);
                var street=GameObject.Find("Evening avenue").GetComponent<MeshRenderer>();
                Assert.AreEqual(4096,street.sharedMaterial.GetTexture("_EmissionMap").width);
                Assert.IsNull(street.GetComponent<Collider>());
                Assert.Greater(GameObject.Find("Sliding pane 8BAFBE").GetComponent<MeshRenderer>()
                    .sharedMaterial.renderQueue,2500);
                for (int n=0;n<110 && !game.Current.IsBusy(0);n++)
                {
                    flow.Tick(.05f);
                    if(door.localPosition.x<1.1f) continue;
                    if(!doorSeen)
                    {
                        doorSeen=true;
                        if(System.IO.File.Exists("Logs/ClubShots.request"))
                        {
                            game.enabled=flow.enabled=false;
                            Aim(camera,new Vector3(-.48f,.02f,.073f),new Vector3(-1.06f,1.08f,-2.61f));
                            game.Act(0,false,false);
                            yield return Capture("Arrival");
                            game.enabled=flow.enabled=true;
                        }
                    }
                }
                Assert.IsTrue(doorSeen);
                Assert.AreEqual(3100,game.Current.money);
                Assert.AreEqual(VisitStage.Walking,game.Current.visits[0].stage);
                var actor = GameObject.Find("Visitor").transform;
                var desk = actor.position;
                flow.Tick(.2f);
                Assert.AreNotEqual(desk,actor.position);
                for (int n=0;n<160 && game.Current.visits[0].stage == VisitStage.Walking;n++) flow.Tick(.05f);
                Assert.AreEqual(VisitStage.Driving,game.Current.visits[0].stage);
                Assert.AreEqual(0f,door.localPosition.x);
                if (System.IO.File.Exists("Logs/ClubShots.request"))
                {
                    game.enabled=false;
                    flow.enabled=false;
                    var pose=actor.GetComponent<DriverPose>();
                    pose.Drive(pose.wheel.parent,1.25f);
                    Aim(camera,new Vector3(-.56f,.02f,.18f),new Vector3(-1.76f,1.25f,-2.6f));
                    game.Act(0,false,false);
                    yield return Capture("Frontage");
                    // Traverse the public aisle parallel to the glazing at standing eye height.
                    Aim(camera,new Vector3(-1.04f,.02f,.18f),new Vector3(-2.24f,1.25f,-2.6f));
                    var manager=camera.GetComponentInParent<CharacterController>();
                    var origin=manager.transform.position;
                    double passStart=Time.realtimeSinceStartupAsDouble;
                    for(int frame=1;frame<=120;frame++)
                    {
                        manager.Move(Vector3.right*.008f);
                        yield return null;
                    }
                    double passTime=Time.realtimeSinceStartupAsDouble-passStart;
                    float travel=manager.transform.position.x-origin.x;
                    Assert.Greater(travel,.84f);
                    Debug.Log($"Club frontage {Screen.width}x{Screen.height}, {travel:F2} m, 120 frames, {120/passTime:F1} FPS (Editor, scripted strafe)");
                    yield return Capture("SideView");
                    Aim(camera,new Vector3(-2.73f,.02f,-1.56f),new Vector3(-2.36f,1.34f,-6.8f));
                    game.Act(0,false,false);
                    yield return Capture("Street");
                    Aim(camera,new Vector3(-.755f,.03f,-1.076f),new Vector3(1.235f,.972f,.46f));
                    game.Act(0,false,false);
                    yield return Capture("Session");
                    double start=Time.realtimeSinceStartupAsDouble;
                    int frames=0;
                    while (frames<180 && Time.realtimeSinceStartupAsDouble-start<3)
                    {
                        pose.Drive(pose.wheel.parent,1.25f+(float)(Time.realtimeSinceStartupAsDouble-start));
                        yield return null;
                        frames++;
                    }
                    double elapsed=Time.realtimeSinceStartupAsDouble-start;
                    Debug.Log($"Club render sample {Screen.width}x{Screen.height}, {frames} frames in {elapsed:F2}s, {frames/elapsed:F1} FPS (Editor, scripted pose)");
                    pose.Drive(pose.wheel.parent,1.25f);
                    Aim(camera,new Vector3(.144f,-.308f,.96f),new Vector3(1,1.015f,.268f));
                    yield return Capture("Driver");
                    float originalFov=camera.fieldOfView;
                    camera.fieldOfView=54;
                    Aim(camera,new Vector3(-.72f,-.39f,1.27f),new Vector3(1,.796f,.452f));
                    yield return Capture("Club");
                    Aim(camera,new Vector3(-.83f,-.37f,-.636f),new Vector3(1.08f,.869f,.478f));
                    yield return Capture("Apex");
                    camera.fieldOfView=35;
                    Aim(camera,new Vector3(.31f,-.345f,.535f),new Vector3(.97f,1.105f,.084f));
                    yield return Capture("Portrait");
                    camera.fieldOfView=originalFov;
                    var mount=pose.wheel.parent;
                    Aim(camera,mount.TransformPoint(new Vector3(.095f,-.37f,-.208f)),
                        mount.TransformPoint(new Vector3(0,1.21f,.478f)));
                    yield return Capture("Track");
                    pose.Drive(mount,3.15f);
                    yield return Capture("Bend");
                    game.enabled=true;
                    flow.enabled=true;
                }
                flow.Tick(8);
                game.Pause();
                Press(root,"save");
                Assert.IsTrue(System.IO.File.Exists(game.slot));
                var original = game.Current;
                Press(root,"load");
                Assert.AreNotSame(original,game.Current);
                Assert.AreEqual(22,game.Current.visits[0].remaining,.01f);
                Assert.AreEqual(1,game.Current.stations.Count);
                Assert.IsFalse(game.Current.TryCheckIn(0));
                flow.Tick(22);
                Assert.IsFalse(game.Current.IsBusy(0));
                Assert.AreEqual(3100,game.Current.money);
                var departing=GameObject.Find("Departing visitor");
                Assert.IsNotNull(departing);
                var seated=departing.transform.position;
                for(int n=0;n<25;n++) flow.Tick(.05f);
                Assert.Greater(Vector3.Distance(seated,departing.transform.position),.45f);
                // Reload retires the old visitor through Object.Destroy at frame end.
                // Flush it before querying the next arrival, even without screenshots.
                yield return null;
                if (System.IO.File.Exists("Logs/ClubShots.request"))
                {
                    game.enabled=false;
                    flow.enabled=false;
                    Aim(camera,new Vector3(-1.55f,.01f,-2.16f),departing.transform.position+Vector3.up*1.14f);
                    game.Act(0,false,false);
                    yield return Capture("Exit");
                    Aim(camera,new Vector3(.635f,-.04f,.789f),new Vector3(1.74f,1.24f,-2.32f));
                    yield return Capture("Lounge");
                    Aim(camera,new Vector3(1.91f,-.18f,-.705f),new Vector3(2,.94f,-2.4f));
                    yield return Capture("Seating");
                    flow.enabled=true;
                    game.enabled=true;
                }
                bool passedWindow=false;
                for(int n=0;n<240;n++)
                {
                    flow.Tick(.05f);
                    if(!passedWindow && departing && departing.transform.position.x< -2.45f &&
                        departing.transform.position.z< -3.65f)
                    {
                        passedWindow=true;
                        Assert.Less(departing.transform.forward.x,-.95f);
                        game.enabled=flow.enabled=false;
                        Aim(camera,new Vector3(-.56f,.02f,.18f),new Vector3(-1.76f,1.25f,-2.6f));
                        game.Act(0,false,false);
                        yield return Capture("Pavement");
                        if(System.IO.File.Exists("Logs/ClubShots.request"))
                        {
                            double start=Time.realtimeSinceStartupAsDouble;
                            for(int frame=0;frame<120;frame++)
                            {
                                flow.Tick(1f/120);
                                yield return null;
                            }
                            double duration=Time.realtimeSinceStartupAsDouble-start;
                            Debug.Log($"Club pavement {Screen.width}x{Screen.height}, 120 frames, {120/duration:F1} FPS (Editor, moving guests)");
                        }
                        game.enabled=flow.enabled=true;
                    }
                    if(departing && departing.transform.position.z>-3.65f && !game.Current.IsBusy(0))
                        Assert.IsNull(GameObject.Find("Visitor"),"Allow the departing guest to clear the threshold");
                }
                yield return null;
                Assert.IsTrue(passedWindow && !departing);
                Assert.AreEqual(3200,game.Current.money);
            }
            finally
            {
                System.IO.File.Delete(game.slot);
            }
        }

        [UnityTest]
        public IEnumerator RotatedDriverTracksWheelAndPedals()
        {
            yield return EnterClub();
            yield return null;
            var game=Camera.main.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var state=LegacyClub();
            Assert.IsTrue(state.Order() && state.Receive() && state.Unpack());
            Assert.IsTrue(state.Place(new Station(6,1,1)) && state.TryCheckIn(0) && state.Seat(0));
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-pose-"+System.Guid.NewGuid().ToString("N")+".xml");
            try
            {
                SaveSlot.Store(game.slot,state);
                game.Pause();
                Press(root,"load");
                var pose=GameObject.Find("Visitor").GetComponent<DriverPose>();
                var flow=Object.FindAnyObjectByType<VisitorFlow>();
                var rig=pose.wheel.parent;
                var skin=pose.GetComponent<SkinnedMeshRenderer>();
                Assert.AreEqual(46,skin.bones.Length);
                Assert.AreEqual(6,skin.sharedMesh.subMeshCount);
                Assert.Greater(skin.sharedMesh.vertexCount,16000);
                foreach(var material in skin.sharedMaterials)
                    Assert.IsNotNull(material.GetTexture("_BaseMap"),material.name);
                var mesh=skin.sharedMesh;
                var vertices=mesh.vertices;
                var normals=mesh.normals;
                var faces=mesh.GetTriangles(0);
                int outward=0;
                for(int j=0;j<faces.Length;j+=3)
                {
                    int a=faces[j],b=faces[j+1],c=faces[j+2];
                    var face=Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]);
                    if(Vector3.Dot(face,normals[a]+normals[b]+normals[c])>0) outward++;
                }
                Assert.Greater(outward,.95f*faces.Length/3,"Inverted skin winding");
                var baked=new Mesh();
                skin.BakeMesh(baked);
                Assert.That(baked.bounds.size.y,Is.InRange(.9f,1.85f));
                Object.Destroy(baked);
                Assert.Less(rig.GetComponentsInChildren<MeshRenderer>().Length,48);
                var contact=rig.Find("Station contacts").GetComponent<MeshRenderer>();
                Assert.AreEqual("Club/Contact",contact.sharedMaterial.shader.name);
                Assert.IsTrue(contact.sharedMaterial.shader.isSupported);
                Assert.IsFalse(contact.TryGetComponent<Collider>(out _));
                Assert.IsNotNull(GameObject.Find("Room contacts"));
                Assert.IsNotNull(ClubRoom.Monitor(rig).sharedMaterial.GetTexture("_Dawn"));
                var traffic=ClubRoom.Monitor(rig).sharedMaterial.GetTexture("_Traffic") as Texture2D;
                Assert.IsNotNull(traffic);
                Assert.AreEqual(2048,traffic.width);
                Assert.AreEqual(256,traffic.height);
                Assert.Greater(traffic.mipmapCount,1);
                var atlas=ClubRoom.Monitor(rig).sharedMaterial.GetTexture("_Instruments") as RenderTexture;
                Assert.IsTrue(atlas && atlas.IsCreated() && atlas.useMipMap);
                Assert.AreEqual(1536,atlas.width);
                var panel=ClubRoom.Monitor(rig).GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.That(panel.size.x,Is.InRange(.69f,.71f));
                Assert.Less(panel.size.z,.001f,"S1 flat screen");
                Assert.IsFalse(rig.Find("D1").gameObject.activeSelf);
                var monitor=ClubRoom.Monitor(rig);
                Assert.AreEqual("Club/Pass at dusk",monitor.sharedMaterial.shader.name);
                var frame=new MaterialPropertyBlock();
                var before=pose.wheel.rotation;
                float maxTurn=0;
                for (int sample=0;sample<12;sample++)
                {
                    flow.Tick(.15f);
                    maxTurn=Mathf.Max(maxTurn,Quaternion.Angle(before,pose.wheel.rotation));
                    for (int i=0;i<2;i++)
                    {
                        Assert.Less(Vector3.Distance(pose.limbs[i].hand.position,pose.Grip(i)),.002f);
                        Assert.Less(Vector3.Distance(pose.FootContact(i),pose.PedalContact(i)),.003f);
                    }
                }
                monitor.GetPropertyBlock(frame);
                Assert.AreEqual(1.8f,frame.GetFloat("_Travel"),.001f);
                Assert.Greater(maxTurn,12f);
                if(buffer)
                {
                    var cam=Camera.main.transform;
                    var pos=cam.position;
                    var rotation=cam.rotation;
                    bool moves=game.enabled, running=flow.enabled;
                    game.enabled=flow.enabled=false;
                    try
                    {
                        cam.position=rig.TransformPoint(new Vector3(.89f,.59f,.12f));
                        cam.LookAt(rig.TransformPoint(new Vector3(.05f,.39f,.65f)));
                        pose.Drive(rig,1.06f);
                        yield return Capture("FootwellBrake");
                        pose.Drive(rig,3.18f);
                        yield return Capture("FootwellGas");
                    }
                    finally
                    {
                        cam.SetPositionAndRotation(pos,rotation);
                        game.enabled=moves;
                        flow.enabled=running;
                    }
                }
                Assert.AreEqual(3100,game.Current.money);
                pose.Drive(rig,2.23f);
                Assert.IsTrue(pose.headphones.activeInHierarchy);
                Assert.Greater(pose.face.GetBlendShapeWeight(0),99);
                Assert.Less(pose.eyes[0].localScale.y,.15f);
                pose.Drive(rig,1.8f);
                Assert.Less(pose.face.GetBlendShapeWeight(0),1);
                Assert.Greater(pose.eyes[0].localScale.y,.95f);
                var frozen=pose.wheel.rotation;
                flow.Tick(0);
                monitor.GetPropertyBlock(frame);
                Assert.AreEqual(1.8f,frame.GetFloat("_Travel"),.001f);
                Assert.Less(Quaternion.Angle(frozen,pose.wheel.rotation),.1f);
                game.Act(0,true,false);
                Press(root,"order");
                Press(root,"pay");
                game.Act(3.1f,false,false);
                Assert.AreEqual(Delivery.Box,game.Current.delivery);
                Assert.IsTrue(rig.gameObject.activeInHierarchy);
                flow.Tick(.1f);
                Assert.AreSame(rig,pose.wheel.parent);
                Debug.Log("Club rig renderers: "+rig.GetComponentsInChildren<MeshRenderer>().Length);
            }
            finally { System.IO.File.Delete(game.slot); }
        }

        [UnityTest]
        public IEnumerator CancelUnfinishedStationInEnglish()
        {
            yield return EnterClub();
            yield return null;
            var camera=Camera.main;
            var game=camera.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-return-"+System.Guid.NewGuid().ToString("N")+".xml");
            Press(root,"language");
            OpenExistingClub(game,root);
            game.enabled=false;
            game.Act(0,true,false);
            Press(root,"parts");
            Press(root,"basic");
            Press(root,"pay");
            game.Act(3.1f,false,false);
            Aim(camera,new Vector3(-1.15f,.03f,1),GameObject.Find("Delivery").transform.position);
            game.Act(0,true,false);
            Aim(camera,new Vector3(-1,.03f,-1),new Vector3(1,0,.5f));
            game.Act(0,false,true);
            Assert.IsNotNull(GameObject.Find("Worksite"));
            Aim(camera,new Vector3(-2.7f,.03f,-2.05f),new Vector3(-2.7f,1.29f,-.65f));
            game.Act(0,true,false);
            Assert.IsFalse(root.Q<Button>("pro").enabledInHierarchy);
            StringAssert.Contains("$600",root.Q<Button>("return").text);
            yield return Capture("PartsEN");
            Press(root,"return");
            Press(root,"keep");
            Assert.AreEqual(4400,game.Current.money);
            Press(root,"return");
            Press(root,"refund");
            Assert.AreEqual(5000,game.Current.money);
            Assert.IsNull(GameObject.Find("Worksite"));
            Assert.IsTrue(game.Current.Valid());
            Press(root,"order");
            Press(root,"pay");
            Assert.AreEqual(3000,game.Current.money);
        }

        [UnityTest]
        public IEnumerator AssemblePremiumFromThreeDeliveries()
        {
            yield return EnterClub();
            yield return null;
            var camera=Camera.main;
            var game=camera.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-parts-"+System.Guid.NewGuid().ToString("N")+".xml");
            try
            {
                OpenExistingClub(game,root);
                game.enabled=false;
                var flow=Object.FindAnyObjectByType<VisitorFlow>();
                flow.enabled=false;
                for(int step=0;step<3;step++)
                {
                    Aim(camera,new Vector3(-2.7f,.03f,-2.05f),new Vector3(-2.7f,1.29f,-.65f));
                    game.Act(0,true,false);
                    if (step==0) Press(root,"parts");
                    Assert.AreEqual(step==0,root.Q<Button>("basic").enabledInHierarchy);
                    yield return Capture("Parts"+step);
                    if (step>0)
                    {
                        Press(root,"report");
                        Assert.AreEqual("−$"+game.Current.PartsPaid,root.Q<Label>("outlay").text);
                        Press(root,"back");
                    }
                    Press(root,"pro");
                    Press(root,"pay");
                    Assert.AreEqual(Delivery.InTransit,game.Current.delivery);
                    game.Act(1.2f,false,false);
                    game.Pause();
                    game.Act(4,false,false);
                    Press(root,"save");
                    Press(root,"load");
                    flow.enabled=false;
                    Assert.AreEqual(1.8f,game.Current.Remaining,.001f);
                    game.Act(1.7f,false,false);
                    Assert.AreEqual(Delivery.InTransit,game.Current.delivery);
                    game.Act(.11f,false,false);
                    Assert.AreEqual(Delivery.Box,game.Current.delivery);
                    var parcel=GameObject.Find("Delivery");
                    Aim(camera,new Vector3(-1.15f,.03f,1),parcel.transform.position);
                    var slip=GameObject.Find("Packing slip").GetComponent<UIDocument>().rootVisualElement;
                    Assert.AreEqual(new[]{"Рама и кресло","Руль и педали","ПК и монитор"}[step],
                        slip.Q<Label>("packing-list").text);
                    Assert.AreEqual(.153f,parcel.GetComponent<BoxCollider>().bounds.min.y,.002f);
                    game.Act(0,false,false);
                    yield return Capture("Parcel"+step);
                    game.Act(0,true,false);
                    Assert.AreEqual(Delivery.Kit,game.Current.delivery);
                    if (step==0)
                    {
                        Aim(camera,new Vector3(-1,.03f,-1),new Vector3(-.5f,0,-.5f));
                        game.Act(0,false,true);
                        Assert.IsNull(GameObject.Find("Preview"));
                        Assert.AreEqual(Delivery.Kit,game.Current.delivery);
                        Assert.IsNotNull(GameObject.Find("Footprint"));
                        yield return Capture("Outside");
                        Aim(camera,new Vector3(1,.03f,-.35f),new Vector3(1,0,.5f));
                        game.Act(0,false,true);
                        Assert.AreEqual(Delivery.Kit,game.Current.delivery);
                        Assert.IsNull(GameObject.Find("Preview"));
                        Aim(camera,new Vector3(-1,.03f,-1),new Vector3(1,0,.5f));
                        game.RotatePlacement();
                        game.Act(0,false,false);
                        var ghost=GameObject.Find("Preview").transform;
                        Assert.IsTrue(ghost.Find("D1").gameObject.activeSelf);
                        Assert.Greater(Vector3.Dot(ghost.forward,Vector3.right),.99f);
                        yield return Capture("Preview");
                        for(int n=0;n<3;n++) game.RotatePlacement();
                        game.Act(0,false,true);
                        Assert.IsNull(GameObject.Find("Footprint"));
                    }
                    else
                    {
                        Aim(camera,new Vector3(-.17f,.03f,.038f),new Vector3(1,.814f,.5f));
                        game.Act(0,true,false);
                    }
                    Assert.AreEqual(Delivery.None,game.Current.delivery);
                    game.Pause();
                    Press(root,"save");
                    Press(root,"load");
                    flow.enabled=false;
                    Assert.AreEqual(step==2?1:0,game.Current.stations.Count);
                    if (step<2)
                    {
                        flow.Tick(10);
                        Assert.AreEqual(0,game.Current.paidVisits);
                        var site=GameObject.Find("Worksite");
                        Assert.IsNotNull(site);
                        Assert.AreEqual(step==1,site.transform.Find("Steering")!=null);
                        Assert.IsNull(site.transform.Find("PC cradle"));
                    }
                    Aim(camera,new Vector3(-.42f,.03f,-1.32f),new Vector3(1,.72f,.5f));
                    game.Act(0,false,false);
                    yield return Capture("Build"+step);
                }
                Assert.IsNull(GameObject.Find("Worksite"));
                Assert.AreEqual(1200,game.Current.money);
                Assert.AreEqual(Equipment.DirectDrive,game.Current.stations[0].equipment);
                for(int n=0;n<120;n++) flow.Tick(.05f);
                Assert.AreEqual(1375,game.Current.money);
                Assert.IsTrue(game.Current.Valid());
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        [UnityTest]
        public IEnumerator PickSpecificRigFromFloorPlan()
        {
            yield return EnterClub();
            yield return null;
            var game=Camera.main.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-plan-"+System.Guid.NewGuid().ToString("N")+".xml");
            try
            {
                var state=LegacyClub();
                foreach(int x in new[]{3,10})
                    Assert.IsTrue(state.Order() && state.Receive() && state.Unpack() && state.Place(new Station(x,2,0)));
                for(int i=0;i<8;i++)
                {
                    Assert.IsTrue(state.TryCheckIn(0) && state.Seat(0));
                    state.Advance(ClubState.SessionLength);
                    if(state.stations[0].NeedsCleaning) Assert.IsTrue(state.Clean(0));
                }
                Assert.IsTrue(state.TryCheckIn(0) && state.Seat(0));
                SaveSlot.Store(game.slot,state);
                game.Pause();
                Press(root,"load");
                var flow=Object.FindAnyObjectByType<VisitorFlow>();
                flow.enabled=false;
                game.Act(0,true,false);
                Press(root,"upgrade");
                Press(root,"rig-1");
                yield return null;
                yield return null;
                var selected=root.Q<Button>("rig-1");
                Assert.AreSame(selected,root.focusController.focusedElement);
                Assert.IsFalse(selected.worldBound.Overlaps(root.Q<Button>("rig-0").worldBound));
                Assert.AreEqual("Место 2",root.Q<Label>("station-number").text);
                Assert.AreEqual("D1   +$75 за сеанс",root.Q<Label>("uplift").text);
                yield return Capture("Floor");
                Press(root,"fit");
                Assert.AreEqual("$100",root.Q<Label>("projected").text);
                Press(root,"edit");
                Assert.AreEqual(1900,game.Current.money);
                Assert.AreEqual("Место 2",root.Q<Label>("station-number").text);
                Press(root,"fit");
                Press(root,"pay");
                Assert.AreEqual(100,game.Current.money);
                Assert.IsTrue(game.Current.IsBusy(0));
                Assert.AreEqual(Equipment.Standard,game.Current.stations[0].equipment);
                Assert.AreEqual(Equipment.DirectDrive,game.Current.stations[1].equipment);
                Press(root,"back");
                game.Pause();
                Press(root,"save");
                Press(root,"language");
                Press(root,"load");
                flow.enabled=false;
                game.Act(0,true,false);
                Press(root,"floor");
                Press(root,"rig-1");
                Assert.AreEqual("Rig 2",root.Q<Label>("station-number").text);
                Assert.AreEqual("$175 per session",root.Q<Label>("active-fee").text);
                Assert.IsFalse(root.Q<Button>("fit").enabledInHierarchy);
                yield return Capture("FloorEN");
                Press(root,"rig-0");
                Assert.IsFalse(root.Q<Button>("fit").enabledInHierarchy);
                Assert.AreEqual(100,game.Current.money);
                Assert.IsTrue(game.Current.Valid());
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        [UnityTest]
        public IEnumerator LoadRestoresDistinctDriversWithTrackedEyesAndGrip()
        {
            yield return EnterClub();
            yield return null;
            var camera=Camera.main;
            var game=camera.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=flow.enabled=false;
            var state=LegacyClub();
            Assert.IsTrue(state.Order() && state.Receive() && state.Unpack() && state.Place(new Station(4,2,0)));
            var meshes=new System.Collections.Generic.HashSet<Mesh>();
            var skins=new System.Collections.Generic.HashSet<Texture>();
            foreach(string name in new[]{"Driver","Rider","Coach"})
            {
                Assert.IsTrue(state.TryCheckIn(0) && state.Seat(0));
                game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                    "club-driver-"+System.Guid.NewGuid().ToString("N")+".xml");
                try
                {
                    SaveSlot.Store(game.slot,state);
                    game.Pause();
                    Press(root,"load");
                    flow.enabled=false;
                    yield return null;
                    var pose=GameObject.Find("Visitor").GetComponent<DriverPose>();
                    Assert.IsTrue(meshes.Add(pose.face.sharedMesh));
                    StringAssert.StartsWith(name,pose.face.sharedMesh.name);
                    foreach(var mat in pose.face.sharedMaterials)
                        Assert.IsNotNull(mat.GetTexture("_BaseMap"),mat.name);
                    Assert.IsTrue(skins.Add(pose.face.sharedMaterials[0].GetTexture("_BaseMap")));
                    Assert.IsNotNull(pose.face.sharedMaterials[1].GetTexture("_OcclusionMap"));
                    var rig=pose.wheel.parent;
                    pose.Drive(rig,.65f);
                    var gaze=pose.eyes[0].localRotation;
                    float sweep=0;
                    for(int frame=1;frame<=60;frame++)
                    {
                        pose.Drive(rig,.65f+frame/30f);
                        sweep=Mathf.Max(sweep,Quaternion.Angle(gaze,pose.eyes[0].localRotation));
                    }
                    Assert.Greater(sweep,3f);
                    pose.Drive(rig,1.25f);
                    for(int i=0;i<2;i++)
                        Assert.Less(Vector3.Distance(pose.limbs[i].hand.position,pose.Grip(i)),.002f);
                    float fov=camera.fieldOfView;
                    Aim(camera,new Vector3(-.755f,.03f,-1.076f),new Vector3(1.235f,.972f,.46f));
                    game.Act(0,false,false);
                    yield return Capture(name+"Seat");
                    camera.fieldOfView=35;
                    Aim(camera,new Vector3(.31f,-.345f,.535f),new Vector3(.97f,1.105f,.084f));
                    yield return Capture(name+"Face");
                    camera.fieldOfView=fov;
                }
                finally
                {
                    System.IO.File.Delete(game.slot);
                    System.IO.File.Delete(game.slot+".bak");
                }
                state.Advance(ClubState.SessionLength);
                if(state.stations[0].NeedsCleaning) Assert.IsTrue(state.Clean(0));
            }
        }

        [UnityTest]
        public IEnumerator ChangePricesFromDeskAndKeepPaidReceipts()
        {
            yield return EnterClub();
            yield return null;
            var camera=Camera.main;
            var game=camera.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-rates-"+System.Guid.NewGuid().ToString("N")+".xml");
            void Desk()
            {
                Aim(camera,new Vector3(-2.7f,.03f,-2.05f),new Vector3(-2.7f,1.29f,-.65f));
                game.Act(0,true,false);
                Press(root,"prices");
            }
            try
            {
                OpenExistingClub(game,root);
                Desk();
                Assert.IsFalse(root.Q<Button>("apply-prices").enabledInHierarchy);
                Press(root,"s1-90");
                game.Escape();
                yield return null;
                yield return null;
                Assert.AreSame(root.Q<Button>("prices"),root.focusController.focusedElement);
                Assert.AreEqual(100,game.Current.StandardPrice);
                Press(root,"prices");
                Press(root,"s1-120");
                Press(root,"d1-200");
                StringAssert.Contains("4 из 6",root.Q<Label>("s1-effect").text);
                StringAssert.Contains("$480",root.Q<Label>("s1-effect").text);
                StringAssert.Contains("3 из 6",root.Q<Label>("d1-effect").text);
                StringAssert.Contains("$600",root.Q<Label>("d1-effect").text);
                yield return Capture("DeskRatesRU");
                Press(root,"apply-prices");
                Assert.AreEqual(5000,game.Current.money);
                Press(root,"order");
                StringAssert.Contains("17",root.Q<Label>("break-even").text);
                Press(root,"pay");
                game.Act(3.1f,false,false);
                Aim(camera,new Vector3(-1.15f,.03f,1),GameObject.Find("Delivery").transform.position);
                game.Act(0,true,false);
                Aim(camera,new Vector3(-1,.03f,-1),new Vector3(1,0,.5f));
                game.Act(0,false,true);
                flow.enabled=false;
                for(int i=0;i<220;i++) flow.Tick(.05f);
                Assert.AreEqual(3120,game.Current.money);
                Desk();
                Press(root,"s1-90");
                Press(root,"apply-prices");
                game.Escape();
                game.Pause();
                Press(root,"save");
                Press(root,"language");
                Press(root,"load");
                flow.enabled=false;
                Assert.AreEqual(90,game.Current.Rate(0));
                Assert.AreEqual(200,game.Current.PremiumPrice);
                game.Act(0,false,false);
                StringAssert.Contains("S1   ·   $120",root.Q<Label>("session-lines").text);
                Desk();
                Assert.IsTrue(root.Q<Button>("s1-90").ClassListContains("selected"));
                Press(root,"d1-150");
                StringAssert.Contains("5 of 6",root.Q<Label>("d1-effect").text);
                StringAssert.Contains("$750",root.Q<Label>("d1-effect").text);
                StringAssert.Contains("5 of 6 guests",root.Q<Label>("waiting-quote").text);
                StringAssert.Contains("$450",root.Q<Label>("waiting-quote").text);
                yield return Capture("DeskRatesEN");
                Press(root,"cancel-prices");
                Assert.AreEqual(200,game.Current.PremiumPrice);
                game.Escape();
                for(int i=0;i<1150 && game.Current.paidVisits<2;i++) flow.Tick(.05f);
                Assert.AreEqual(3210,game.Current.money);
                Desk();
                Press(root,"report");
                Assert.AreEqual("$210",root.Q<Label>("s1-takings").text);
                Press(root,"day");
                Assert.AreEqual("+$210",root.Q<Label>("day-sales").text);
                yield return Capture("RatesShift");
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        [UnityTest]
        public IEnumerator CloseFromTerminalReloadFinishAndReopen()
        {
            yield return EnterClub();
            yield return null;
            var camera=Camera.main;
            var game=camera.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-day-"+System.Guid.NewGuid().ToString("N")+".xml");
            void Desk()
            {
                Aim(camera,new Vector3(-2.7f,.03f,-2.05f),new Vector3(-2.7f,1.29f,-.65f));
                game.Act(0,true,false);
            }
            void Run(int frames)
            {
                for(int i=0;i<frames;i++) flow.Tick(.05f);
            }
            try
            {
                OpenExistingClub(game,root);
                Desk();
                Press(root,"order");
                Press(root,"pay");
                game.Act(3.1f,false,false);
                Aim(camera,new Vector3(-1.15f,.03f,1),GameObject.Find("Delivery").transform.position);
                game.Act(0,true,false);
                Aim(camera,new Vector3(-1,.03f,-1),new Vector3(1,0,.5f));
                game.Act(0,false,true);
                flow.enabled=false;
                Run(220);
                Assert.AreEqual(3100,game.Current.money);
                Desk();
                yield return Capture("Management");
                Press(root,"day");
                Assert.AreEqual("−$1900",root.Q<Label>("day-net").text);
                yield return Capture("Day");
                game.Escape();
                Assert.IsFalse(game.Current.closed);
                Press(root,"day");
                Press(root,"close-day");
                Assert.IsTrue(game.Current.closed && game.Current.IsBusy(0));
                Assert.IsTrue(SaveSlot.Load(game.slot+".auto").IsBusy(0));
                Desk();
                Assert.IsFalse(root.Q<Button>("open-day").enabledInHierarchy);
                yield return Capture("Closing");
                Press(root,"return-floor");
                Assert.AreEqual(1f,Time.timeScale);
                game.Pause();
                Press(root,"save");
                float left=game.Current.visits[0].remaining;
                Press(root,"load");
                flow.enabled=false;
                Assert.AreEqual(left,game.Current.visits[0].remaining,.001f);
                Assert.IsTrue(game.Current.closed);
                Run(930);
                Assert.IsTrue(game.Current.visits.Count==0 && !flow.Approaching);
                Assert.AreEqual(3100,game.Current.money);
                game.Act(0,false,false);
                var desk=GameObject.Find("Reception screen").GetComponent<UIDocument>().rootVisualElement;
                Assert.IsFalse(SaveSlot.Load(game.slot+".auto").IsBusy(0));
                Assert.AreEqual("$3100",desk.Q<Label>("desk-price").text);
                StringAssert.Contains("Итоги дня",desk.Q<Label>("desk-action").text);
                yield return Capture("ClosedDesk");
                Desk();
                yield return Capture("Summary");
                Press(root,"back");
                Assert.IsNotNull(root.Q<Button>("order"));
                Assert.IsTrue(game.Current.closed);
                game.Escape();
                game.Pause();
                Press(root,"language");
                Press(root,"resume");
                Desk();
                yield return Capture("SummaryEN");
                Press(root,"open-day");
                Assert.AreEqual(2,SaveSlot.Load(game.slot+".auto").Day);
                Assert.AreEqual("$1800",desk.Q<Label>("desk-price").text);
                Assert.AreEqual(2,game.Current.Day);
                Assert.AreEqual(0,game.Current.TodayRevenue);
                Assert.AreEqual(3100,game.Current.money);
                Run(230);
                Assert.AreEqual(3200,game.Current.money);
                Desk();
                Press(root,"day");
                Assert.AreEqual("$3100",root.Q<Label>("day-start").text);
                Assert.AreEqual("+$100",root.Q<Label>("day-net").text);
                yield return Capture("NextDay");
                Press(root,"back");
                Press(root,"back");
                game.Pause();
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
                Assert.IsTrue(game.Current.Day==2 && !game.Current.closed && game.Current.Valid());
                Run(450);
                for(int i=0;i<350 && !flow.Approaching;i++) flow.Tick(.05f);
                Assert.IsTrue(flow.Approaching);
                Run(34);
                Desk();
                Press(root,"day");
                Press(root,"close-day");
                Run(180);
                Assert.IsFalse(flow.Approaching);
                Assert.AreEqual(3200,game.Current.money);
                Assert.AreEqual(0,game.Current.Walkouts);
                Assert.IsTrue(game.Current.closed && game.Current.Valid());
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        [UnityTest]
        public IEnumerator HireOnShiftAndServiceAfterReload()
        {
            yield return EnterClub();
            yield return null;
            var camera=Camera.main;
            var game=camera.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-staff-"+System.Guid.NewGuid().ToString("N")+".xml");
            void Desk()
            {
                Aim(camera,new Vector3(-2.7f,.03f,-2.05f),new Vector3(-2.7f,1.29f,-.65f));
                game.Act(0,true,false);
            }
            void Run(int ticks)
            {
                for(int i=0;i<ticks;i++) flow.Tick(.05f);
            }
            try
            {
                OpenExistingClub(game,root);
                Desk();
                Press(root,"staff");
                Assert.IsFalse(root.Q<Button>("hire-staff").enabledInHierarchy);
                game.Escape();
                Press(root,"order");
                Press(root,"pay");
                game.Act(3.1f,false,false);
                Aim(camera,new Vector3(-1.15f,.03f,1),GameObject.Find("Delivery").transform.position);
                game.Act(0,true,false);
                Aim(camera,new Vector3(-1,.03f,-1),new Vector3(1,0,.5f));
                game.Act(0,false,true);
                flow.enabled=false;
                Run(3100);
                Assert.IsTrue(game.Current.stations[0].NeedsCleaning);
                Desk();
                Press(root,"staff");
                Assert.AreEqual("$3150",root.Q<Label>("staff-after").text);
                yield return Capture("Staff");
                Press(root,"hire-staff");
                yield return null;
                yield return null;
                Assert.AreSame(root.Q<Button>("cancel-hire"),root.focusController.focusedElement);
                yield return Capture("Hire");
                game.Escape();
                Assert.AreEqual(3300,game.Current.money);
                Press(root,"hire-staff");
                Press(root,"confirm-hire");
                Assert.IsTrue(game.Current.AttendantHired);
                Assert.IsFalse(root.Q<Button>("hire-staff").enabledInHierarchy);
                game.Escape();
                game.Escape();
                Run(18);
                Assert.AreEqual(0,flow.AssignedRig);
                game.Pause();
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
                Assert.AreEqual(3150,game.Current.money);
                Assert.IsTrue(game.Current.AttendantHired && game.Current.TodayServices==0);
                for(int i=0;i<200 && !flow.Servicing;i++) flow.Tick(.05f);
                Assert.IsTrue(flow.Servicing);
                Run(34);
                Aim(camera,new Vector3(-.58f,.03f,-1.37f),new Vector3(.68f,1.04f,.56f));
                game.Act(0,true,false);
                StringAssert.Contains("Техник",root.Q<Label>("guest-request").text);
                yield return Capture("Technician");
                Aim(camera,new Vector3(1.94f,.03f,-1.35f),new Vector3(.58f,1.05f,.58f));
                game.Act(0,false,false);
                yield return Capture("ServiceSide");
                Desk();
                Press(root,"day");
                Assert.AreEqual("−$150",root.Q<Label>("day-wages").text);
                Assert.AreEqual("−$1850",root.Q<Label>("day-net").text);
                yield return Capture("Payroll");
                Press(root,"close-day");
                Run(220);
                Assert.IsTrue(game.Current.Available(0));
                Assert.AreEqual(1,game.Current.TodayServices);
                Assert.IsTrue(game.Current.Valid());
                game.Pause();
                Press(root,"language");
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
                Desk();
                Press(root,"staff");
                Assert.AreEqual("1",root.Q<Label>("staff-services").text);
                yield return Capture("StaffEN");
                Press(root,"report");
                Assert.AreEqual("−$150",root.Q<Label>("wages").text);
                yield return Capture("Expenses");
                Press(root,"day");
                Press(root,"open-day");
                Run(2);
                Assert.IsFalse(game.Current.AttendantHired);
                Assert.AreEqual(3150,game.Current.money);
                Assert.AreEqual(0,game.Current.TodayWages);
                Assert.AreEqual(150,game.Current.TotalWages);
                Run(210);
                Assert.AreEqual(3250,game.Current.money);
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        [UnityTest]
        public IEnumerator OneTechnicianQueuesTwoRigsAndRespectsManualWork()
        {
            yield return EnterClub();
            yield return null;
            var camera=Camera.main;
            var game=camera.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-service-queue-"+System.Guid.NewGuid().ToString("N")+".xml");
            var club=LegacyClub();
            foreach(var rig in new[]{new Station(2,1,0),new Station(10,2,1)})
                Assert.IsTrue(club.Order() && club.Receive() && club.Unpack() && club.Place(rig));
            void Charge(int index,int count)
            {
                for(int i=0;i<count;i++)
                {
                    if(club.stations[index].NeedsCleaning) Assert.IsTrue(club.Clean(index));
                    Assert.IsTrue(club.TryCheckIn(index) && club.Seat(index));
                    club.Advance(ClubState.SessionLength);
                }
            }
            Charge(0,9);
            Assert.IsTrue(club.Upgrade(1));
            Charge(1,3);
            Assert.IsTrue(club.HireAttendant() && club.EndAdmissions());
            try
            {
                SaveSlot.Store(game.slot,club);
                game.Pause();
                Press(root,"load");
                flow.enabled=false;
                flow.ManualRig=0;
                for(int i=0;i<220 && !flow.Servicing;i++) flow.Tick(.05f);
                Assert.AreEqual(1,flow.AssignedRig);
                Assert.IsTrue(flow.Servicing);
                for(int i=0;i<35;i++) flow.Tick(.05f);
                Aim(camera,new Vector3(1.5f,.03f,-1.57f),new Vector3(2.52f,1.06f,.72f));
                game.Act(0,false,false);
                yield return Capture("ServiceD1");
                Assert.AreEqual(0,game.Current.TodayServices);
                flow.ManualRig=-1;
                for(int i=0;i<650;i++) flow.Tick(.05f);
                Assert.AreEqual(2,game.Current.TodayServices);
                Assert.AreEqual(club.money,game.Current.money);
                Assert.IsTrue(game.Current.Available(0) && game.Current.Available(1) && game.Current.Valid());
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        // Detail inspection at the driver's shoulder, separate from the standing aisle view.
        static IEnumerator InspectTiming(Camera eye,Transform mount,string label)
        {
            var original=eye.transform.position;
            var rotation=eye.transform.rotation;
            try
            {
                eye.transform.position=mount.TransformPoint(new Vector3(.325f,1.134f,-.174f));
                eye.transform.LookAt(mount.Find("T1/Swivel head").position);
                yield return Capture(label);
            }
            finally { eye.transform.SetPositionAndRotation(original,rotation); }
        }

        [UnityTest]
        public IEnumerator TimingSurvivesDriveUpgradeAtTheGuestBudgetLimit()
        {
            yield return EnterClub();
            yield return null;
            var eye=Camera.main;
            var game=eye.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-t1-upgrade-"+System.Guid.NewGuid().ToString("N")+".xml");
            void Desk()
            {
                Aim(eye,new(-2.7f,.03f,-2.05f),ClubRoom.ScreenCentre);
                game.Act(0,true,false);
                SettleDesk(game);
            }
            try
            {
                // Prepare a club with every optional report line and a full-price next guest.
                var s=LegacyClub();
                Assert.IsTrue(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(10,2,0)));
                Assert.IsTrue(s.OrderTelemetry(0) && s.Receive() && s.Unpack() && s.InstallTelemetry(0));
                for(int i=0;i<24;i++)
                {
                    if(s.NextGuest.needsDirect) {s.missingDirect++; continue;}
                    if(i==22) Assert.IsTrue(s.OrderCoffee() && s.Receive() && s.Unpack() && s.FitCoffee());
                    Assert.IsTrue(s.TryCheckIn(0) && s.Seat(0));
                    s.Advance(ClubState.SessionLength);
                    if(s.stations[0].NeedsCleaning) Assert.IsTrue(s.Clean(0));
                }
                Assert.IsTrue(s.HireAttendant() && s.Expand() && s.Valid());
                SaveSlot.Store(game.slot,s);
                game.Pause();
                Press(root,"load");
                flow.enabled=false;
                Desk();
                Press(root,"floor");
                Press(root,"fit");
                Press(root,"pay");
                Press(root,"prices");
                Press(root,"d1-200");
                StringAssert.Contains("T1",root.Q<Label>("d1-effect").text);
                yield return Capture("TimingRates");
                Press(root,"apply-prices");
                Press(root,"floor");
                StringAssert.Contains("$200",root.Q<Label>("telemetry-status").text);
                Assert.IsFalse(root.Q<Button>("telemetry").enabledInHierarchy);
                yield return Capture("TimingLimit");
                game.Escape();
                game.Escape();
                Assert.IsTrue(game.Current.IsDirect(0) && game.Current.stations[0].telemetry);
                Assert.AreEqual(222,game.Current.money);
                for(int i=0;i<400 && !game.Current.visits.Exists(v=>v.stage==VisitStage.Driving);i++) flow.Tick(.05f);
                Assert.IsTrue(game.Current.visits.Exists(v=>v.stage==VisitStage.Driving));
                Assert.AreEqual(422,game.Current.money);
                Assert.AreEqual(12,game.Current.CoffeeRevenue);
                Assert.AreEqual(400,game.Current.TelemetryRevenue);
                Assert.IsFalse(game.Current.visits[0].telemetryPaid);
                var mount=Object.FindAnyObjectByType<TimingDisplay>().transform;
                Assert.IsTrue(mount.Find("D1").gameObject.activeInHierarchy);
                Assert.IsTrue(mount.Find("T1").gameObject.activeInHierarchy);
                yield return InspectTiming(eye,mount,"TimingD1");
                Desk();
                Press(root,"report");
                Assert.AreEqual("$422",root.Q<Label>("available").text);
                yield return Capture("TimingLedger");
                yield return null;
                Assert.Less(root.Q<Label>("walkouts").worldBound.yMax,root.Q<Button>("back").worldBound.yMin);
                Press(root,"day");
                Assert.AreEqual("$400",root.Q<Label>("day-telemetry").text);
                Assert.AreEqual("$422",root.Q<Label>("day-end").text);
                yield return Capture("TimingFullShift");
                Assert.IsTrue(game.Current.Valid());
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        static void SampleCamera(Camera eye,string label)
        {
            if(!buffer) return;
            var start=Time.realtimeSinceStartupAsDouble;
            for(int i=0;i<40;i++) eye.Render();
            double elapsed=Time.realtimeSinceStartupAsDouble-start;
            Debug.Log($"Club sample {label} {buffer.width}x{buffer.height} 40 camera renders {elapsed*25:F2} ms/render");
        }

        [UnityTest]
        public IEnumerator LastCoffeeChangesCounterAndClosesSales()
        {
            yield return EnterClub();
            yield return null;
            var eye=Camera.main;
            var game=eye.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-last-coffee-"+System.Guid.NewGuid().ToString("N")+".xml");
            void Counter()
            {
                Aim(eye,new(-3.06f,.03f,-1.68f),new(-3.46f,1.22f,-.78f));
                game.Act(0,false,false);
            }
            try
            {
                var s=LegacyClub();
                Assert.IsTrue(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(4,2,0)));
                Assert.IsTrue(s.OrderCoffee() && s.Receive() && s.Unpack() && s.FitCoffee());
                Assert.IsTrue(s.SetPrices(90,175) && s.SetCoffeePrice(8));
                while(s.CoffeeStock>1)
                {
                    if(s.NextGuest.needsDirect) {s.missingDirect++;continue;}
                    if(s.stations[0].NeedsCleaning) Assert.IsTrue(s.Clean(0));
                    Assert.IsTrue(s.TryCheckIn(0) && s.Seat(0));
                    Assert.AreEqual(8,s.visits[0].coffeePaid);
                    s.Advance(ClubState.SessionLength);
                }
                SaveSlot.Store(game.slot,s);
                game.Pause();
                Press(root,"load");
                flow.enabled=false;
                Counter();
                var machine=GameObject.Find("Coffee station").transform;
                Assert.IsTrue(machine.Find("Paper cups").gameObject.activeSelf);
                yield return Capture("CoffeeLast");
                int funds=game.Current.money;
                game.Act(0,true,false);
                Press(root,"coffee-order");
                game.Escape();
                Assert.IsNotNull(root.Q<Button>("coffee-order"));
                game.Escape();
                Assert.AreEqual(1,Time.timeScale);
                Assert.AreEqual(funds,game.Current.money);
                for(int i=0;i<400 && game.Current.CoffeeStock!=0;i++) flow.Tick(.05f);
                Counter();
                Assert.AreEqual(0,game.Current.CoffeeStock);
                Assert.IsFalse(machine.Find("Paper cups").gameObject.activeSelf);
                Assert.IsTrue(machine.Find("Refill").gameObject.activeSelf);
                Assert.AreEqual(96,game.Current.CoffeeRevenue);
                yield return Capture("CoffeeEmpty");
                for(int i=0;i<850 && game.Current.visits.Count>0;i++) flow.Tick(.05f);
                Assert.IsTrue(game.Current.Clean(0));
                for(int i=0;i<500 && game.Current.visits.Count==0;i++) flow.Tick(.05f);
                Assert.AreEqual(1,game.Current.visits.Count);
                Assert.AreEqual(0,game.Current.visits[0].coffeePaid);
                Assert.AreEqual(96,game.Current.CoffeeRevenue);
                Counter();
                funds=game.Current.money;
                game.Act(0,true,false);
                Press(root,"coffee-order");
                Press(root,"coffee-pay");
                Counter();
                game.Act(0,true,false);
                Assert.AreEqual(1,Time.timeScale);
                Assert.AreEqual(funds-36,game.Current.money);
                Assert.IsTrue(game.Current.CoffeePending);
                game.Act(4,false,false);
                Assert.AreEqual(Delivery.Box,game.Current.delivery);
                yield return Capture("CoffeeCollect");
                Assert.IsTrue(game.Current.Valid());
                void Desk()
                {
                    Aim(eye,new(-2.7f,.03f,-2.05f),ClubRoom.ScreenCentre);
                    game.Act(0,true,false);
                    Press(root,"coffee");
                }
                void ReturnOrder()
                {
                    Press(root,"coffee-refund");
                    Assert.AreEqual(funds,game.Current.money);
                    Assert.IsFalse(game.Current.CoffeePending);
                }
                Desk();
                ReturnOrder();
                yield return Capture("CoffeeWholesale");
                Press(root,"coffee-bulk");
                game.Escape();
                Assert.AreEqual(funds,game.Current.money);
                Press(root,"coffee-bulk");
                Press(root,"coffee-pay");
                Assert.AreEqual(funds-60,game.Current.money);
                game.Pause();
                Press(root,"language");
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
                yield return null;
                Assert.IsTrue(game.Current.BulkCoffeePending);
                Desk();
                ReturnOrder();
                Press(root,"coffee-bulk");
                yield return Capture("CoffeeCaseEN");
                Press(root,"coffee-pay");
                Aim(eye,new(-2.7f,.03f,-2.05f),ClubRoom.ScreenCentre);
                game.Act(0,false,false);
                yield return Capture("CoffeeMonitor24");
                game.Act(game.Current.DeliverySeconds,false,false);
                var box=GameObject.Find("Delivery").transform;
                Aim(eye,new(-1.83f,.03f,1.23f),box.position);
                game.Act(0,false,false);
                yield return Capture("CoffeeBox24");
                Aim(eye,new(-1.26f,.03f,1.12f),box.position);
                game.Act(0,true,false);
                Assert.AreEqual(Delivery.Kit,game.Current.delivery);
                Assert.AreEqual(0,game.Current.CoffeeStock);
                Counter();
                game.Act(0,true,false);
                game.Act(0,true,false);
                Assert.AreEqual(funds-60,game.Current.money);
                Assert.AreEqual(24,game.Current.CoffeeStock);
                Assert.AreEqual(1,game.Current.BulkCoffeeOrders);
                Assert.AreEqual(300,game.Current.CoffeeSpent);
                Assert.IsTrue(game.Current.Valid());
                Assert.IsNotNull(GameObject.Find("Reserve coffee"));
                yield return Capture("CoffeeReserve");
                Desk();
                Press(root,"window-toggle");
                game.Escape();
                game.Escape();
                SettleDesk(game);
                flow.enabled=false;
                for(int n=0;n<4;n++)
                {
                    if(n==3)
                    {
                        Desk();
                        Press(root,"staff");
                        Press(root,"staff-barista");
                        Press(root,"hire-barista");
                        Press(root,"confirm-barista");
                        game.Escape();
                        game.Escape();
                        SettleDesk(game);
                        flow.enabled=false;
                    }
                    for(int i=0;i<1800 && !game.AtWindow;i++)
                    {
                        flow.Tick(.05f);
                        game.Act(.05f,false,false);
                        if(game.Current.stations[0].NeedsCleaning) Assert.IsTrue(game.Current.Clean(0));
                    }
                    Assert.IsTrue(game.AtWindow);
                    Aim(eye,new(-3.12f,.03f,-1.39f),ClubRoom.WindowAim);
                    game.Act(n==3?4:0,n!=3,false);
                    Assert.AreEqual(n+1,game.Current.WindowSold);
                }
                Assert.AreEqual(250,game.Current.BaristaCostCents);
                Desk();
                Press(root,"staff");
                Press(root,"staff-barista");
                Assert.AreEqual("−$42.50",root.Q<Label>("barista-net").text);
                yield return Capture("CoffeeWholesaleNet");
                Assert.IsTrue(game.Current.Valid());
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        [UnityTest]
        public IEnumerator CoffeeRefundUsesTheNewShift()
        {
            yield return EnterClub();
            yield return null;
            var game=Camera.main.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            game.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-refund-"+System.Guid.NewGuid().ToString("N")+".xml");
            try
            {
                var state=LegacyClub();
                Assert.IsTrue(state.Order() && state.Receive() && state.Unpack() && state.Place(new Station(4,2,0)));
                Assert.IsTrue(state.OrderCoffee() && state.Receive() && state.EndAdmissions() && state.StartNextDay());
                SaveSlot.Store(game.slot,state);
                game.Pause();
                Press(root,"load");
                Object.FindAnyObjectByType<VisitorFlow>().enabled=false;
                game.Act(0,true,false);
                Press(root,"coffee");
                Press(root,"coffee-refund");
                Assert.IsNull(GameObject.Find("Delivery"));
                Press(root,"day");
                Assert.AreEqual("+$240",root.Q<Label>("day-coffee-spent").text);
                Assert.AreEqual("+$240",root.Q<Label>("day-net").text);
                Assert.AreEqual("$3000",root.Q<Label>("day-end").text);
                Assert.IsTrue(game.Current.Valid());
                yield return Capture("CoffeeRefund");
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        [UnityTest]
        public IEnumerator HireBaristaAfterThreeWalkups()
        {
            yield return EnterClub();
            yield return null;
            var eye=Camera.main;
            var game=eye.GetComponent<ClubGame>();
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-barista-"+System.Guid.NewGuid().ToString("N")+".xml");
            void Use(Vector3 feet,Vector3 point)
            {
                Aim(eye,feet,point);
                game.Act(0,true,false);
            }
            void Desk() => Use(new(-2.7f,.03f,-2.05f),ClubRoom.ScreenCentre);
            void Box()
            {
                game.Act(game.Current.DeliverySeconds,false,false);
                Use(new(-1.26f,.03f,1.12f),GameObject.Find("Delivery").transform.position);
            }
            void LeaveDesk()
            {
                game.Escape();
                game.Escape();
                SettleDesk(game);
                flow.enabled=false;
            }
            void WaitForWalkup()
            {
                for(int i=0;i<2100 && !game.AtWindow;i++)
                {
                    flow.Tick(.05f);
                    game.Act(.05f,false,false);
                }
                Assert.IsTrue(game.AtWindow,"Walk-up after sale "+game.Current.WindowSold);
            }
            try
            {
                Press(root,"new");
                Desk();
                Press(root,"order");
                Press(root,"pay");
                Box();
                Aim(eye,new(1,.03f,-1.5f),new(1,0,.5f));
                game.Act(0,false,true);
                Desk();
                Press(root,"coffee");
                Press(root,"coffee-order");
                Press(root,"coffee-pay");
                Box();
                Use(new(-3.4f,.03f,-1.9f),new(-3.45f,.86f,-.62f));
                Desk();
                Press(root,"staff");
                Press(root,"staff-barista");
                Assert.IsFalse(root.Q<Button>("hire-barista").enabledInHierarchy);
                Press(root,"coffee");
                Press(root,"coffee-16");
                Press(root,"window-toggle");
                LeaveDesk();
                for(int n=1;n<=3;n++)
                {
                    WaitForWalkup();
                    Aim(eye,new(-3.12f,.03f,-1.39f),ClubRoom.WindowAim);
                    bool discount=game.Current.WindowBudget<16;
                    game.Act(0,!discount,false,false,discount);
                    Assert.AreEqual(n,game.Current.WindowSold);
                }
                Desk();
                Press(root,"coffee");
                Press(root,"window-toggle");
                Assert.IsFalse(game.Current.WindowOpen);
                Press(root,"staff");
                Press(root,"hire-staff");
                Press(root,"confirm-hire");
                Press(root,"staff-barista");
                int balance=game.Current.money;
                yield return Capture("StaffBarista");
                Press(root,"hire-barista");
                game.Escape();
                Assert.AreEqual(balance,game.Current.money);
                Press(root,"hire-barista");
                Press(root,"confirm-barista");
                Assert.AreEqual(balance-48,game.Current.money);
                Assert.IsTrue(game.Current.WindowOpen);
                LeaveDesk();
                game.Pause();
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
                yield return null;
                var s=game.Current;
                Assert.IsTrue(s.BaristaHired && s.AttendantHired && s.Valid());
                Assert.AreEqual(balance-48,s.money);
                Assert.AreEqual(198,s.TodayWages);
                Aim(eye,new(-2.12f,.03f,-1.43f),new(-3.58f,1.29f,-2.24f));
                WaitForWalkup();
                Assert.AreEqual(12,s.WindowBudget);
                int before=s.money, stock=s.CoffeeStock;
                for(int i=0;i<70;i++)
                {
                    flow.Tick(.05f);
                    game.Act(.05f,false,false);
                }
                Assert.IsNotNull(GameObject.Find("Barista"));
                Assert.IsNotNull(GameObject.Find("Service cup"));
                yield return Capture("StaffBrew");
                Aim(eye,new(-2.75f,.03f,-3.87f),new(-3.57f,1.39f,-2.55f));
                game.Act(0,false,false);
                yield return Capture("StaffWindow");
                game.Pause();
                game.Act(5,false,false);
                Assert.AreEqual(before,s.money);
                Press(root,"language");
                Press(root,"resume");
                flow.enabled=false;
                game.Act(.55f,false,false);
                Assert.AreEqual(before+12,s.money);
                Assert.AreEqual(stock-1,s.CoffeeStock);
                Assert.AreEqual(1,s.TodayBaristaSales);
                Assert.AreEqual(12,s.TodayBaristaRevenue);
                Assert.IsNull(GameObject.Find("Service cup"));
                Assert.IsNotNull(GameObject.Find("Window cup"));
                yield return Capture("StaffTransfer");
                Assert.IsTrue(s.Valid());
                WaitForWalkup();
                Desk();
                Press(root,"coffee");
                StringAssert.Contains("$8",root.Q<Label>("window-status").text);
                yield return Capture("StaffOrder");
                LeaveDesk();
                Aim(eye,new(-3.12f,.03f,-1.39f),ClubRoom.WindowAim);
                int charge=Mathf.Min(16,s.WindowBudget);
                before=s.money;
                game.Act(4,charge==16,false,false,charge<16);
                Assert.AreEqual(before+charge,s.money);
                Assert.AreEqual(5,s.WindowSold);
                Assert.AreEqual(1,s.TodayBaristaSales,"Manual hand-off wins the tie");
                Desk();
                Press(root,"staff");
                Press(root,"staff-barista");
                Assert.IsFalse(root.Q<Button>("hire-barista").enabledInHierarchy);
                Assert.AreEqual("−$39",root.Q<Label>("barista-net").text);
                yield return Capture("StaffBaristaEN");
                Press(root,"day");
                Assert.AreEqual("−$198",root.Q<Label>("day-wages").text);
                Press(root,"close-day");
                var saved=SaveSlot.Load(game.slot+".auto");
                Assert.IsTrue(saved.closed && saved.Valid());
                Assert.AreEqual(12,saved.TodayBaristaRevenue);
                Assert.AreEqual(198,saved.TotalWages);
                Assert.IsNull(GameObject.Find("Barista"));
            }
            finally
            {
                foreach(var suffix in new[]{"",".bak",".auto",".auto.bak"})
                    System.IO.File.Delete(game.slot+suffix);
            }
        }

        [UnityTest]
        public IEnumerator ServeStreetCoffeeFromNewClub()
        {
            yield return EnterClub();
            yield return null;
            var eye=Camera.main;
            var game=eye.GetComponent<ClubGame>();
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-hatch-"+System.Guid.NewGuid().ToString("N")+".xml");
            void Look(Vector3 feet,Vector3 point,bool use=true)
            {
                Aim(eye,feet,point);
                game.Act(0,use,false);
            }
            void Desk() => Look(new(-2.7f,.03f,-2.05f),ClubRoom.ScreenCentre);
            void Box()
            {
                game.Act(game.Current.DeliverySeconds,false,false);
                Look(new(-1.26f,.03f,1.12f),GameObject.Find("Delivery").transform.position);
                Assert.AreEqual(Delivery.Kit,game.Current.delivery);
            }
            // Start at the desk after a PC visit or a reload. Use the player's
            // controller so a shelf blocking the aisle cannot pass this check.
            void Window()
            {
                SettleDesk(game);
                var motor=eye.GetComponentInParent<CharacterController>();
                Assert.IsTrue(motor.enabled);
                for(int i=0;i<60;i++)
                {
                    var pos=motor.transform.position;
                    Vector3 delta=new(-3.12f-pos.x,0,-1.39f-pos.z);
                    if(delta.magnitude<.025f) break;
                    motor.Move(Vector3.ClampMagnitude(delta,.05f));
                }
                var end=motor.transform.position;
                Assert.That(end.x,Is.EqualTo(-3.12f).Within(.05f),"Window access X");
                Assert.That(end.z,Is.EqualTo(-1.39f).Within(.05f),"Window access Z");
                eye.transform.LookAt(ClubRoom.WindowAim);
                Physics.SyncTransforms();
                game.Act(0,false,false);
            }
            void WaitForGuest()
            {
                for(int i=0;i<2100 && !game.AtWindow;i++)
                {
                    flow.Tick(.05f);
                    game.Act(.05f,false,false);
                }
                Assert.IsTrue(game.AtWindow,"The visitor must reach the counter before serving");
                Window();
            }
            void Reload()
            {
                game.Pause();
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
            }
            try
            {
                Press(root,"new");
                Desk();
                Press(root,"order");
                Press(root,"pay");
                Box();
                Aim(eye,new(1,.03f,-1.5f),new(1,0,.5f));
                game.Act(0,false,true);
                Desk();
                Press(root,"coffee");
                Press(root,"coffee-order");
                Press(root,"coffee-pay");
                Box();
                Look(new(-3.4f,.03f,-1.9f),new(-3.45f,.86f,-.62f));
                Assert.IsTrue(game.Current.CoffeeInstalled);
                Desk();
                Press(root,"coffee");
                Press(root,"coffee-16");
                Press(root,"window-toggle");
                Assert.IsTrue(game.Current.WindowOpen && !game.Current.WindowPending);
                game.Escape();
                game.Escape();
                SettleDesk(game);
                for(int i=0;i<320 && !game.Current.WindowPending;i++) flow.Tick(.05f);
                Assert.IsTrue(game.Current.WindowPending && !game.AtWindow);
                game.Act(0,false,false);
                for(int i=0;i<80;i++) flow.Tick(.05f);
                Assert.IsFalse(game.AtWindow,"Do not advance a walk-up twice on the same simulation tick");
                Window();
                game.Act(0,true,false);
                Assert.AreEqual(0,game.Current.WindowSold);
                WaitForGuest();
                Assert.AreEqual(976,game.Current.money);
                Assert.AreEqual(11,game.Current.CoffeeStock);
                Assert.AreEqual(12,game.Current.WindowBudget);
                Assert.AreEqual("F",((Label)root.Q("keys")[2]).text);
                StringAssert.Contains("$12",((Label)root.Q("keys")[3]).text);
                flow.enabled=false;
                yield return Capture("CoffeeWalkUp");
                double start=Time.realtimeSinceStartupAsDouble;
                for(int i=0;i<120;i++)
                {
                    flow.Tick(Time.deltaTime);
                    game.Act(Time.deltaTime,false,false);
                    yield return null;
                }
                Debug.Log($"Window view {eye.pixelWidth}x{eye.pixelHeight}, {120/(Time.realtimeSinceStartupAsDouble-start):F1} FPS (120 Editor frames, scripted customer)");
                Assert.IsTrue(game.AtWindow);
                Reload();
                yield return null;
                Assert.IsTrue(game.Current.WindowPending);
                Assert.AreEqual(12,game.Current.WindowBudget);
                WaitForGuest();
                game.Act(0,true,false);
                SettleDesk(game);
                StringAssert.Contains("$12",root.Q<Label>("window-status").text);
                yield return Capture("CoffeeWindowPrice");
                game.Escape();
                Window();
                Assert.AreEqual(16,game.Current.visits[0].coffeePaid);
                flow.enabled=false;
                game.Act(0,false,false,matchBudget:true);
                game.Act(0,false,false,matchBudget:true);
                Assert.AreEqual(16,game.Current.CoffeePrice);
                StringAssert.Contains("+$12",((Label)root.Q("keys")[0]).text);
                var s=game.Current;
                Assert.AreEqual(988,s.money);
                Assert.AreEqual(10,s.CoffeeStock);
                Assert.AreEqual(1,s.WindowSold);
                Assert.AreEqual(1,s.paidVisits);
                Assert.AreEqual(28,s.CoffeeRevenue);
                Assert.IsTrue(s.Valid());
                for(int i=0;i<10;i++) flow.Tick(.05f);
                Assert.IsNotNull(GameObject.Find("Window cup"));
                yield return Capture("CoffeeHandoff");
                for(int i=0;i<178;i++) flow.Tick(.05f);
                Assert.IsNull(GameObject.Find("Window customer"));
                Assert.AreEqual(988,s.money);
                Reload();
                Assert.AreEqual(16,game.Current.CoffeePrice);
                Assert.AreEqual(12,game.Current.WindowRevenue);
                Assert.IsFalse(game.Current.WindowPending);
                Desk();
                Press(root,"coffee");
                Press(root,"coffee-12");
                game.Escape();
                game.Escape();
                SettleDesk(game);
                flow.enabled=false;
                WaitForGuest();
                Assert.AreEqual(8,game.Current.WindowBudget);
                eye.transform.LookAt(ClubRoom.ScreenCentre);
                game.Act(0,false,false);
                StringAssert.Contains("$8",root.Q<Label>("guest-request").text);
                Window();
                int before=game.Current.money, stock=game.Current.CoffeeStock;
                game.Act(0,false,false,true);
                Assert.IsFalse(game.Current.WindowPending);
                Assert.AreEqual(before,game.Current.money);
                Assert.AreEqual(stock,game.Current.CoffeeStock);
                Assert.AreEqual(0,game.Current.Walkouts);
                game.Pause();
                Press(root,"language");
                Press(root,"resume");
                Desk();
                Press(root,"coffee");
                StringAssert.Contains("$12",root.Q<Label>("window-sales").text);
                yield return Capture("CoffeeWindowEN");
                Press(root,"report");
                Assert.AreEqual("$40",root.Q<Label>("coffee-takings").text);
                Press(root,"day");
                Press(root,"close-day");
                var saved=SaveSlot.Load(game.slot+".auto");
                Assert.IsTrue(saved.closed && !saved.WindowOpen && saved.Valid());
                Assert.AreEqual(1,saved.TodayWindowSold);
                Assert.AreEqual(12,saved.TodayWindowRevenue);
                Assert.AreEqual(2,saved.paidVisits);
                Assert.AreEqual(1100,saved.money);
            }
            finally
            {
                foreach(var suffix in new[]{"",".bak",".auto",".auto.bak"})
                    System.IO.File.Delete(game.slot+suffix);
            }
        }

        [UnityTest]
        public IEnumerator CoffeeFromFirstRigToRestock()
        {
            yield return EnterClub();
            yield return null;
            var eye=Camera.main;
            var game=eye.GetComponent<ClubGame>();
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-coffee-"+System.Guid.NewGuid().ToString("N")+".xml");
            void Look(Vector3 feet,Vector3 point,bool use=false)
            {
                Aim(eye,feet,point);
                game.Act(0,use,false);
            }
            void Counter() => Look(new(-2.98f,.03f,-2.04f),new(-3.23f,1.18f,-.55f));
            void Desk() => Look(new(-2.7f,.03f,-2.05f),ClubRoom.ScreenCentre,true);
            void Coffee() {Desk();Press(root,"coffee");}
            void Receive()
            {
                game.Act(3.1f,false,false);
                Assert.AreEqual(Delivery.Box,game.Current.delivery);
                Look(new(-1.26f,.03f,1.12f),GameObject.Find("Delivery").transform.position,true);
                Assert.AreEqual(Delivery.Kit,game.Current.delivery);
            }
            void Reload(bool english=false)
            {
                game.Pause();
                if(english) Press(root,"language");
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
            }
            try
            {
                OpenExistingClub(game,root);
                Desk();
                Press(root,"order");
                Press(root,"pay");
                Receive();
                Aim(eye,new(1,.03f,-1.5f),new(1,0,.5f));
                game.Act(0,false,true);
                Assert.AreEqual(1,game.Current.stations.Count);
                flow.enabled=false;
                Counter();
                yield return Capture("CoffeeBefore");
                SampleCamera(eye,"BareCounter");
                Coffee();
                StringAssert.Contains("23",root.Q<Label>("coffee-projection").text);
                yield return Capture("CoffeeOffer");
                Press(root,"coffee-order");
                game.Escape();
                Assert.AreEqual(3000,game.Current.money);
                Press(root,"coffee-order");
                yield return Capture("CoffeeConfirmation");
                Press(root,"coffee-pay");
                Assert.AreEqual(2760,game.Current.money);
                Reload();
                Coffee();
                Press(root,"coffee-refund");
                Assert.AreEqual(3000,game.Current.money);
                Press(root,"coffee-order");
                Press(root,"coffee-pay");
                Receive();
                Reload();
                Assert.IsFalse(game.Current.ReadyToPlace);
                Look(new(-3.4f,.03f,-1.9f),new(-3.45f,.86f,-.62f));
                yield return Capture("CoffeePlace");
                game.Act(0,true,false);
                Assert.IsTrue(game.Current.CoffeeInstalled);
                Assert.AreEqual(12,game.Current.CoffeeStock);
                Counter();
                yield return Capture("CoffeeAfter");
                SampleCamera(eye,"Brewer");
                Coffee();
                Press(root,"coffee-16");
                Assert.AreEqual(16,game.Current.CoffeePrice);
                StringAssert.Contains("18",root.Q<Label>("coffee-projection").text);
                yield return Capture("CoffeeRates");
                game.Escape();
                game.Escape();
                for(int i=0;i<400 && !game.Current.visits.Exists(v=>v.stage==VisitStage.Driving);i++) flow.Tick(.05f);
                Assert.AreEqual(2876,game.Current.money);
                Assert.AreEqual(11,game.Current.CoffeeStock);
                Assert.AreEqual(16,game.Current.visits[0].coffeePaid);
                Assert.IsNotNull(GameObject.Find("Takeaway"));
                Reload(true);
                Assert.IsNotNull(GameObject.Find("Takeaway"));
                Look(new(.055f,.03f,-.12f),new(.87f,.96f,.6f));
                yield return Capture("CoffeeDriver");
                Look(new(-3.06f,.03f,-1.68f),new(-3.46f,1.22f,-.78f));
                yield return Capture("CoffeeMachine");
                game.Act(0,true,false);
                Assert.IsTrue(root.Q<Button>("coffee-order").enabledInHierarchy);
                Assert.IsFalse(root.Q<Button>("coffee-bulk").enabledInHierarchy);
                Press(root,"coffee-order");
                game.Escape();
                game.Escape();
                SettleDesk(game);
                Assert.AreEqual(1,Time.timeScale);
                Assert.AreEqual(2876,game.Current.money);
                Look(new(-3.06f,.03f,-1.68f),new(-3.46f,1.22f,-.78f),true);
                Press(root,"coffee-8");
                Assert.AreEqual(16,game.Current.visits[0].coffeePaid);
                StringAssert.Contains("42",root.Q<Label>("coffee-projection").text);
                yield return Capture("CoffeeSupply");
                Press(root,"coffee-order");
                Press(root,"coffee-pay");
                game.Act(0,false,false);
                Assert.IsTrue(game.Current.CoffeePending);
                yield return Capture("CoffeeRestockETA");
                Receive();
                Look(new(-3.41f,.03f,-1.71f),new(-3.45f,1.14f,-.61f),true);
                Assert.AreEqual(23,game.Current.CoffeeStock);
                Assert.AreEqual(2840,game.Current.money);
                Reload();
                Assert.AreEqual(8,game.Current.CoffeePrice);
                Assert.AreEqual(23,game.Current.CoffeeStock);
                Assert.IsFalse(game.Current.CanOrderCoffee);
                Desk();
                Press(root,"report");
                Assert.AreEqual("$16",root.Q<Label>("coffee-takings").text);
                Assert.AreEqual("−$276",root.Q<Label>("coffee-spent").text);
                yield return Capture("CoffeeReport");
                Press(root,"day");
                Assert.AreEqual("$2840",root.Q<Label>("day-end").text);
                yield return Capture("CoffeeShift");
                game.Escape();
                game.Escape();
                flow.enabled=false;
                flow.Tick(ClubState.SessionLength+.1f);
                Assert.IsNull(GameObject.Find("Takeaway"));
                Assert.AreEqual(23,game.Current.CoffeeStock);
                Assert.IsTrue(game.Current.Valid());
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        [UnityTest]
        public IEnumerator TimingKitFromFloorPlanToPaidSession()
        {
            yield return EnterClub();
            yield return null;
            var eye=Camera.main;
            var game=eye.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-t1-"+System.Guid.NewGuid().ToString("N")+".xml");
            void Look(Vector3 feet,Vector3 point,bool interact=false)
            {
                Aim(eye,feet,point);
                game.Act(0,interact,false);
            }
            void Desk() => Look(new(-2.7f,.03f,-2.05f),ClubRoom.ScreenCentre,true);
            void Parcel() => Look(new(-1.28f,.03f,1.12f),GameObject.Find("Delivery").transform.position,true);
            void SelectSecond()
            {
                Desk();
                Press(root,"floor");
                Press(root,"rig-1");
            }
            void Checkpoint()
            {
                game.Pause();
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
            }
            void Aisle() => Look(new(1.55f,.03f,-1.33f),new(2.5f,1.04f,.73f));
            try
            {
                OpenExistingClub(game,root);
                foreach(float x in new[]{.5f,2.5f})
                {
                    Desk();
                    Press(root,"order");
                    Press(root,"pay");
                    game.Act(3.1f,false,false);
                    Parcel();
                    Aim(eye,new Vector3(x,.03f,-1.5f),new Vector3(x,0,.5f));
                    game.Act(0,false,true);
                }
                Assert.AreEqual(2,game.Current.stations.Count);
                flow.enabled=false;
                Aisle();
                yield return Capture("TimingBefore");
                SampleCamera(eye,"S1");
                SelectSecond();
                yield return Capture("TimingPlan");
                Press(root,"telemetry");
                Assert.AreEqual("$400",root.Q<Label>("telemetry-after").text);
                yield return Capture("TimingReview");
                game.Escape();
                Assert.AreEqual(1000,game.Current.money);
                Press(root,"telemetry");
                Press(root,"confirm-telemetry");
                Assert.AreEqual(400,game.Current.money);
                Assert.AreEqual(2,game.Current.telemetryTarget);
                Checkpoint();
                SelectSecond();
                Press(root,"return-telemetry");
                Assert.AreEqual(1000,game.Current.money);
                Press(root,"telemetry");
                Press(root,"confirm-telemetry");
                game.Act(3.1f,false,false);
                Assert.AreEqual(Delivery.Box,game.Current.delivery);
                Look(new(-1.62f,.03f,1.21f),GameObject.Find("Delivery").transform.position);
                yield return Capture("TimingBox");
                Parcel();
                Assert.AreEqual(Delivery.Kit,game.Current.delivery);
                Checkpoint();
                Assert.IsFalse(game.Current.Available(1));
                Desk();
                Press(root,"floor");
                Assert.IsNotNull(root.Q<Button>("rig-1").Q<Label>("t1-reserved"));
                Assert.IsNull(root.Q<Button>("rig-0").Q<Label>("t1-reserved"));
                yield return Capture("TimingReserved");
                game.Escape();
                game.Escape();
                Look(new(.5f,.03f,-1.5f),new(.5f,.9f,.5f),true);
                Assert.IsFalse(game.Current.stations[0].telemetry);
                var prompt=root.Q("keys");
                Assert.AreEqual("Место 1 · T1 для места 2",prompt.Q<Label>().text);
                Assert.IsTrue(prompt.ClassListContains("context"));
                Assert.AreEqual(2,game.Current.telemetryTarget);
                yield return Capture("TimingWrong");
                Aisle();
                Assert.AreEqual("Установить T1 на место 2",((Label)prompt[1]).text);
                yield return Capture("TimingPrompt");
                game.Act(0,true,false);
                Assert.IsTrue(game.Current.stations[1].telemetry);
                Aisle();
                yield return Capture("TimingAfter");
                SampleCamera(eye,"S1+T1");
                Checkpoint();
                var display=Object.FindAnyObjectByType<TimingDisplay>();
                Assert.IsNotNull(display);
                for(int i=0;i<400 && !game.Current.visits.Exists(v=>v.stage==VisitStage.Driving);i++) flow.Tick(.05f);
                Assert.IsTrue(game.Current.IsBusy(1));
                Assert.AreEqual(525,game.Current.money);
                Assert.AreEqual(25,game.Current.TelemetryRevenue);
                for(int i=0;i<48;i++) flow.Tick(.05f);
                Aisle();
                yield return Capture("TimingGuest");
                var rig=display.transform;
                var mesh=rig.Find("T1/Swivel head/Telemetry").GetComponent<MeshFilter>().sharedMesh;
                var idle=mesh.vertices;
                yield return InspectTiming(eye,rig,"TimingDetail");
                for(int i=0;i<16;i++) flow.Tick(.05f);
                CollectionAssert.AreNotEqual(idle,mesh.vertices);
                game.Pause();
                Press(root,"language");
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
                Assert.AreEqual(125,game.Current.ChargedRate(game.Current.visits[0]));
                SelectSecond();
                yield return Capture("TimingPlanEN");
                Press(root,"report");
                Assert.AreEqual("$25",root.Q<Label>("t1-takings").text);
                yield return Capture("TimingReport");
                Press(root,"day");
                Assert.AreEqual("$25",root.Q<Label>("day-telemetry").text);
                yield return Capture("TimingShift");
                Assert.IsTrue(game.Current.Valid());
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        [UnityTest]
        public IEnumerator EastHallFromFirstOrderToPaidSeatAndService()
        {
            yield return EnterClub();
            yield return null;
            var camera=Camera.main;
            var motor=camera.GetComponentInParent<CharacterController>();
            var game=camera.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-east-"+System.Guid.NewGuid().ToString("N")+".xml");
            void Desk()
            {
                Aim(camera,new Vector3(-2.7f,.03f,-2.05f),new Vector3(-2.7f,1.29f,-.65f));
                game.Act(0,true,false);
            }
            void Order()
            {
                Press(root,"order");
                Press(root,"pay");
                game.Act(3.1f,false,false);
                Aim(camera,new Vector3(-1.15f,.03f,1),GameObject.Find("Delivery").transform.position);
                game.Act(0,true,false);
            }
            void View()
            {
                Aim(camera,new Vector3(1.88f,.03f,-1.35f),new Vector3(6,1.19f,.34f));
                game.Act(0,false,false);
            }
            void WalkEast()
            {
                for(int i=0;i<40;i++) motor.Move(Vector3.right*.1f);
            }
            try
            {
                Assert.AreEqual("UniversalRenderPipelineAsset",
                    UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.GetType().Name);
                OpenExistingClub(game,root);
                Desk();
                Order();
                Aim(camera,new Vector3(-1,.03f,-1),new Vector3(1,0,.5f));
                game.Act(0,false,true);
                Desk();
                Press(root,"floor");
                Assert.IsFalse(root.Q<Button>("expand").enabledInHierarchy);
                yield return Capture("AnnexLocked");
                game.Escape();
                game.Escape();
                // Advance actual guest paths and wipe the first rig from its rear aisle.
                flow.enabled=false;
                for(int i=0;i<22000 && game.Current.paidVisits<17;i++)
                {
                    flow.Tick(.05f);
                    if(!game.Current.stations[0].NeedsCleaning) continue;
                    Aim(camera,new Vector3(1,.03f,-1.56f),new Vector3(1,.92f,.5f));
                    game.Act(0,true,false);
                    game.Act(1.25f,false,false);
                }
                Assert.AreEqual(4700,game.Current.money);
                View();
                yield return Capture("EastBefore");
                WalkEast();
                Assert.Less(motor.transform.position.x,4);
                game.Pause();
                Press(root,"save");
                Press(root,"resume");
                Desk();
                Press(root,"floor");
                Press(root,"expand");
                yield return Capture("AnnexOffer");
                game.Escape();
                Assert.AreEqual(4700,game.Current.money);
                Press(root,"expand");
                Press(root,"confirm-expand");
                Assert.AreEqual(2300,game.Current.money);
                Assert.IsTrue(game.Current.Expanded);
                yield return Capture("AnnexPurchased");
                Press(root,"day");
                Assert.AreEqual("−$2400",root.Q<Label>("day-expansion").text);
                game.Escape();
                game.Escape();
                flow.enabled=false;
                View();
                yield return Capture("EastAfter");
                WalkEast();
                Assert.Greater(motor.transform.position.x,5);
                // Reload the smaller hall, then expand once more from that save.
                game.Pause();
                Press(root,"load");
                Assert.IsFalse(game.Current.Expanded);
                View();
                WalkEast();
                Assert.Less(motor.transform.position.x,4);
                Desk();
                Press(root,"floor");
                Press(root,"expand");
                Press(root,"confirm-expand");
                Press(root,"staff");
                Press(root,"hire-staff");
                Press(root,"confirm-hire");
                Press(root,"seat");
                Order();
                Aim(camera,new Vector3(4,.03f,-1),new Vector3(6,0,.5f));
                game.Act(0,false,true);
                Assert.AreEqual(2,game.Current.stations.Count);
                Assert.AreEqual(24,game.Current.stations[1].x);
                Assert.AreEqual(150,game.Current.money);
                game.Pause();
                Press(root,"language");
                Press(root,"save");
                Press(root,"load");
                Desk();
                Press(root,"floor");
                Press(root,"rig-1");
                yield return Capture("AnnexPlanEN");
                Press(root,"report");
                Assert.AreEqual("−$2400",root.Q<Label>("expansion").text);
                yield return Capture("AnnexReport");
                Press(root,"day");
                yield return Capture("AnnexShift");
                game.Escape();
                game.Escape();
                flow.enabled=false;
                for(int i=0;i<1200 && !game.Current.visits.Exists(v=>v.station==1 && v.stage==VisitStage.Driving);i++)
                    flow.Tick(.05f);
                Assert.IsTrue(game.Current.visits.Exists(v=>v.station==1 && v.stage==VisitStage.Driving));
                View();
                yield return Capture("EastOccupied");
                bool reached=false;
                for(int i=0;i<5600 && !reached;i++)
                {
                    flow.Tick(.05f);
                    reached=flow.AssignedRig==1 && flow.Servicing;
                }
                Assert.IsTrue(reached,"Technician must reach the new wing");
                for(int i=0;i<35;i++) flow.Tick(.05f);
                Aim(camera,new Vector3(4.33f,.03f,-1.47f),new Vector3(5.9f,1.03f,.52f));
                game.Act(0,false,false);
                yield return Capture("AnnexService");
                for(int i=0;i<50;i++) flow.Tick(.05f);
                Assert.IsFalse(game.Current.stations[1].NeedsCleaning);
                Assert.IsTrue(game.Current.Valid());
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        [UnityTest]
        public IEnumerator BlockedTechnicianLeavesManualCleaningAndPaidAccess()
        {
            yield return EnterClub();
            yield return null;
            var camera=Camera.main;
            var game=camera.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-tight-"+System.Guid.NewGuid().ToString("N")+".xml");
            var club=LegacyClub();
            // A legal gap of 25 cm on each side leaves the centre wheel inaccessible.
            foreach(int x in new[]{4,-1,9})
            {
                Assert.IsTrue(club.Order() && club.Receive() && club.Unpack() && club.Place(new Station(x,2,0)));
                if(x!=4) continue;
                for(int cycle=0;cycle<15;cycle++)
                {
                    if(club.stations[0].NeedsCleaning) Assert.IsTrue(club.Clean(0));
                    Assert.IsTrue(club.TryCheckIn(0) && club.Seat(0));
                    club.Advance(ClubState.SessionLength);
                }
            }
            Assert.IsTrue(club.HireAttendant() && club.Valid());
            try
            {
                SaveSlot.Store(game.slot,club);
                game.Pause();
                Press(root,"load");
                flow.enabled=false;
                flow.Tick(.05f);
                Assert.IsTrue(flow.Blocked && !game.Current.Available(0));
                game.Act(0,true,false);
                Press(root,"staff");
                StringAssert.Contains("вручную",root.Q<Label>("staff-status").text);
                yield return Capture("SideAccess");
                game.Escape();
                game.Escape();
                Aim(camera,new Vector3(1,.03f,-1.56f),new Vector3(1,.92f,.5f));
                game.Act(0,false,false);
                yield return Capture("TightRow");
                game.Act(0,true,false);
                game.Act(1.25f,false,false);
                Assert.IsTrue(game.Current.Available(0));
                for(int i=0;i<650 && !game.Current.IsBusy(0);i++) flow.Tick(.05f);
                Assert.IsTrue(game.Current.IsBusy(0) && !flow.Blocked);
                Assert.AreEqual(club.money+club.StandardPrice,game.Current.money);
                Assert.AreEqual(0,game.Current.TodayServices);
                Assert.IsTrue(game.Current.Valid());
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        [UnityTest]
        public IEnumerator CleanAtTheSeatAfterReload()
        {
            yield return EnterClub();
            yield return null;
            var camera=Camera.main;
            var game=camera.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-clean-"+System.Guid.NewGuid().ToString("N")+".xml");
            try
            {
                game.enabled=flow.enabled=false;
                OpenExistingClub(game,root);
                game.Act(0,true,false);
                Press(root,"order");
                Press(root,"pay");
                game.Act(3.1f,false,false);
                Aim(camera,new Vector3(-1.15f,.03f,1),GameObject.Find("Delivery").transform.position);
                game.Act(0,true,false);
                Aim(camera,new Vector3(-1,.03f,-1),new Vector3(1,0,.5f));
                game.Act(0,false,true);
                flow.enabled=false;
                for(int i=0;i<3100;i++) flow.Tick(.05f);
                Assert.AreEqual(3300,game.Current.money);
                Assert.IsTrue(game.Current.stations[0].NeedsCleaning && !flow.Approaching);
                game.Pause();
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
                Assert.IsTrue(game.Current.stations[0].NeedsCleaning);
                game.Act(0,true,false);
                Press(root,"floor");
                yield return Capture("ServiceMap");
                game.Escape();
                game.Escape();
                Aim(camera,new Vector3(-.65f,.02f,-.36f),new Vector3(1,.89f,.5f));
                game.Act(0,false,false);
                StringAssert.Contains("уборка",root.Q<Label>("guest-request").text);
                var marker=root.Q<Label>("service-marker");
                Assert.AreEqual(DisplayStyle.Flex,marker.style.display.value);
                Assert.AreEqual("1  Уборка",marker.text);
                yield return Capture("Cleaning");
                game.Act(0,true,false);
                Assert.AreEqual(DisplayStyle.None,marker.style.display.value);
                game.Act(.4f,false,false);
                Assert.IsTrue(game.Current.stations[0].NeedsCleaning);
                StringAssert.Contains("руль",root.Q<Label>("wipe-stage").text);
                Aim(camera,new Vector3(-.65f,.02f,-.36f),new Vector3(-1,2,-1));
                game.Act(1.5f,false,false);
                Assert.AreEqual(DisplayStyle.None,marker.style.display.value);
                Assert.IsTrue(game.Current.stations[0].NeedsCleaning);
                Assert.AreEqual(DisplayStyle.None,root.Q("cleaning").style.display.value);
                Aim(camera,new Vector3(-.65f,.02f,-.36f),new Vector3(1,.89f,.5f));
                game.Act(0,true,false);
                game.Act(.78f,false,false);
                Assert.IsFalse(game.Current.Available(0));
                StringAssert.Contains("кресло",root.Q<Label>("wipe-stage").text);
                yield return Capture("Wiping");
                game.Pause();
                Press(root,"language");
                Press(root,"resume");
                game.Act(0,false,false);
                StringAssert.Contains("Cleaning due",root.Q<Label>("guest-request").text);
                Assert.AreEqual("1  Clean",marker.text);
                Assert.AreEqual(DisplayStyle.None,root.Q("cleaning").style.display.value);
                game.Act(0,true,false);
                game.Act(.48f,true,false);
                Assert.IsFalse(game.Current.Available(0));
                StringAssert.Contains("wheel",root.Q<Label>("wipe-stage").text);
                game.Act(.31f,false,false);
                float width=root.Q("wipe-progress").style.width.value.value;
                Assert.That(width,Is.InRange(65f,67f));
                StringAssert.Contains("seat",root.Q<Label>("wipe-stage").text);
                Assert.IsFalse(game.Current.TryCheckIn(0));
                yield return Capture("WipingEN");
                game.Act(.42f,false,false);
                Assert.AreEqual(DisplayStyle.None,marker.style.display.value);
                Assert.AreEqual(DisplayStyle.None,root.Q("cleaning").style.display.value);
                Assert.IsTrue(game.Current.Available(0));
                game.Act(0,true,false);
                yield return Capture("Wiped");
                game.Pause();
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
                Assert.IsTrue(game.Current.Available(0));
                Aim(camera,new Vector3(-.65f,.02f,-.36f),new Vector3(1,.89f,.5f));
                Assert.AreEqual(3300,game.Current.money);
                for(int i=0;i<230;i++) flow.Tick(.05f);
                Assert.AreEqual(3400,game.Current.money);
                Assert.IsTrue(game.Current.IsBusy(0) && game.Current.Valid());
                game.Act(0,false,false);
                yield return Capture("Serviced");
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        [UnityTest]
        public IEnumerator UnsuitableRigCostsOneGuestAndNeverCharges()
        {
            yield return EnterClub();
            yield return null;
            var game=Camera.main.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=flow.enabled=false;
            foreach(bool premiumOnly in new[]{true,false})
            {
                var state=LegacyClub();
                Assert.IsTrue(state.Order() && state.Receive() && state.Unpack() && state.Place(new Station(5,2,0)));
                int paid=premiumOnly?3:5;
                for(int i=0;i<paid;i++)
                {
                    Assert.IsTrue(state.TryCheckIn(0) && state.Seat(0));
                    state.Advance(ClubState.SessionLength);
                    if(state.stations[0].NeedsCleaning) Assert.IsTrue(state.Clean(0));
                }
                if(premiumOnly) Assert.IsTrue(state.Upgrade(0));
                game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                    "club-demand-"+System.Guid.NewGuid().ToString("N")+".xml");
                try
                {
                    SaveSlot.Store(game.slot,state);
                    game.Pause();
                    if(!premiumOnly) Press(root,"language");
                    Press(root,"load");
                    flow.enabled=false;
                    var live=game.Current;
                    Assert.IsFalse(live.NextGuest.Accepts(live.Rate(0)));
                    for(int i=0;i<54;i++) flow.Tick(.05f);
                    Aim(Camera.main,new Vector3(-.48f,.02f,.073f),new Vector3(-1.06f,1.08f,-2.61f));
                    game.Act(0,false,false);
                    var request=root.Q<Label>("guest-request");
                    StringAssert.Contains(premiumOnly?"$100":"D1 only",request.text);
                    Assert.AreEqual(premiumOnly?"Гость идёт к стойке":"Guest approaching",
                        root.Q<Label>("session-lines").text);
                    if(premiumOnly) yield return Capture("Budget");
                    for(int i=0;i<70 && live.Walkouts==0;i++) flow.Tick(.05f);
                    Assert.AreEqual(1,live.Walkouts);
                    Assert.AreEqual(premiumOnly?1:0,live.overBudget);
                    Assert.AreEqual(premiumOnly?0:1,live.missingDirect);
                    Assert.AreEqual(paid,live.paidVisits);
                    Assert.AreEqual(0,live.visits.Count);
                    Assert.AreEqual(state.money,live.money);
                    Assert.IsTrue(live.Valid());
                    Assert.IsNotNull(GameObject.Find("Unserved visitor"));
                    game.Act(0,false,false);
                    StringAssert.Contains(premiumOnly?"Гость ушёл":"Guest left",request.text);
                    for(int i=0;i<27;i++) flow.Tick(.05f);
                    game.Act(0,false,false);
                    if(premiumOnly) yield return Capture("Walkout");
                    for(int i=0;i<44;i++) flow.Tick(.05f);
                    yield return null;
                    Assert.IsNull(GameObject.Find("Unserved visitor"));
                    Assert.AreEqual(state.money,live.money);
                    Aim(Camera.main,new Vector3(-2.7f,.03f,-2.05f),new Vector3(-2.7f,1.29f,-.65f));
                    game.Act(0,true,false);
                    Press(root,"report");
                    Assert.AreEqual("1",root.Q<Label>("walkouts").text);
                    yield return Capture(premiumOnly?"Lost":"LostEN");
                    Press(root,"back");
                    Press(root,"back");
                    game.Pause();
                    Press(root,"save");
                    Press(root,"load");
                    flow.enabled=false;
                    live=game.Current;
                    Assert.AreEqual(1,live.Walkouts);
                    Assert.IsTrue(live.NextGuest.Accepts(live.Rate(0)));
                    for(int i=0;i<180;i++) flow.Tick(.05f);
                    Assert.AreEqual(paid+1,live.paidVisits);
                    Assert.AreEqual((paid+1)%3,live.visits[0].appearance);
                    Assert.AreEqual(state.money+live.Rate(0),live.money);
                    Assert.AreEqual(VisitStage.Driving,live.visits[0].stage);
                    Assert.IsTrue(live.Valid());
                }
                finally
                {
                    System.IO.File.Delete(game.slot);
                    System.IO.File.Delete(game.slot+".bak");
                }
            }
        }

        [UnityTest]
        public IEnumerator GuestsChooseReachableTierAndPayOnce()
        {
            yield return EnterClub();
            yield return null;
            var game=Camera.main.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var state=LegacyClub();
            foreach (int x in new[]{3,10})
                Assert.IsTrue(state.Order() && state.Receive() && state.Unpack() && state.Place(new Station(x,2,0)));
            for(int i=0;i<8;i++)
            {
                Assert.IsTrue(state.TryCheckIn(0) && state.Seat(0));
                state.Advance(ClubState.SessionLength);
                if(state.stations[0].NeedsCleaning) Assert.IsTrue(state.Clean(0));
            }
            Assert.IsTrue(state.Upgrade(1) && state.money==0);
            Assert.IsTrue(state.EndAdmissions() && state.StartNextDay());
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-choice-"+System.Guid.NewGuid().ToString("N")+".xml");
            try
            {
                SaveSlot.Store(game.slot,state);
                game.Pause();
                Press(root,"load");
                var flow=Object.FindAnyObjectByType<VisitorFlow>();
                flow.enabled=false;
                var live=game.Current;
                for(int n=0;n<100 && live.visits.Count==0;n++) flow.Tick(.05f);
                Assert.IsFalse(live.IsBusy(0));
                Assert.IsTrue(live.IsBusy(1));
                Assert.AreEqual(175,live.money);
                Assert.AreEqual(5f,live.AdmissionDelaySeconds);
                for(int n=0;n<99;n++) flow.Tick(.05f);
                Assert.IsFalse(flow.Approaching);
                for(int n=0;n<2;n++) flow.Tick(.05f);
                Assert.IsTrue(flow.Approaching);
                Assert.AreEqual(175,live.money);
                for(int n=0;n<139;n++) flow.Tick(.05f);
                Assert.IsTrue(live.IsBusy(0) && live.IsBusy(1));
                Assert.AreEqual(275,live.money);
                Assert.AreEqual(1,live.premiumVisits);
                Assert.IsTrue(live.Valid());
                game.enabled=false;
                Aim(Camera.main,new Vector3(-.81f,.03f,-1.68f),new Vector3(1.57f,.88f,.49f));
                game.Act(0,false,false);
                var lines=root.Q<Label>("session-lines").text.Split('\n');
                Assert.AreEqual(2,lines.Length);
                StringAssert.Contains("D1   ·   $175",lines[0]);
                StringAssert.Contains("S1   ·   $100",lines[1]);
                Assert.AreEqual(DisplayStyle.None,root.Q("keys").style.display.value);
                yield return Capture("Mixed");
                Aim(Camera.main,new Vector3(-2.7f,.03f,-2.05f),new Vector3(-2.7f,1.29f,-.65f));
                game.Act(0,true,false);
                Press(root,"prices");
                var mix=root.Q<Label>("waiting-quote");
                StringAssert.Contains("$750",mix.text);
                Press(root,"s1-120");
                Press(root,"d1-200");
                StringAssert.Contains("5 из 6",mix.text);
                StringAssert.Contains("$760 (+$10)",mix.text);
                Assert.AreEqual(275,live.money);
                Assert.AreEqual(100,live.StandardPrice);
                yield return Capture("DeskRateMix");
                Press(root,"cancel-prices");
                Press(root,"report");
                Assert.AreEqual("$900",root.Q<Label>("s1-takings").text);
                StringAssert.Contains("Пауза после оплаты   "+live.AdmissionDelaySeconds+" с",
                    root.Q<Label>("section-summary").text);
                Assert.AreEqual("$175",root.Q<Label>("d1-takings").text);
                Assert.AreEqual("$1075",root.Q<Label>("total").text);
                Assert.AreEqual("−$5800",root.Q<Label>("outlay").text);
                Assert.AreEqual("$275",root.Q<Label>("available").text);
                Assert.AreEqual("$4725",root.Q<Label>("coverage").text);
                yield return Capture("Report");
                Press(root,"back");
                Press(root,"back");
                Assert.AreEqual(275,live.money);
            }
            finally { System.IO.File.Delete(game.slot); }
        }

        [UnityTest]
        public IEnumerator PlantedFootStaysStillAtDifferentFrameRates()
        {
            yield return EnterClub();
            yield return null;
            var game=Camera.main.GetComponent<ClubGame>();
            game.enabled=false;
            var pose=GameObject.Find("Showroom driver").GetComponent<DriverPose>();
            pose.transform.SetPositionAndRotation(new Vector3(-1.16f,0,-1.75f),Quaternion.Euler(0,90,0));
            pose.Stride(0);
            foreach(int fps in new[]{30,60,120})
            {
                int planted=0;
                for(int frame=0;frame<fps;frame++)
                {
                    Vector3 left=pose.FootContact(0),right=pose.FootContact(1);
                    float distance=VisitorFlow.WalkSpeed/fps;
                    pose.transform.position+=pose.transform.forward*distance;
                    pose.Stride(distance);
                    float drift=Mathf.Min(Vector3.Distance(left,pose.FootContact(0)),
                        Vector3.Distance(right,pose.FootContact(1)));
                    if(drift<.001f) planted++;
                }
                Assert.That(planted,Is.GreaterThanOrEqualTo(fps-1),$"Support at {fps} Hz");
            }
        }

        [UnityTest]
        public IEnumerator KeepWalkToAndFromStationClear()
        {
            yield return EnterClub();
            yield return null;
            var camera=Camera.main;
            var game=camera.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-walk-"+System.Guid.NewGuid().ToString("N")+".xml");
            try
            {
                var state=LegacyClub();
                Assert.IsTrue(state.Order() && state.Receive() && state.Unpack());
                Assert.IsTrue(state.Place(new Station(9,4,0)) && state.TryCheckIn(0));
                Assert.IsTrue(state.Order() && state.Receive() && state.Unpack());
                SaveSlot.Store(game.slot,state);
                game.Pause();
                Press(root,"load");
                var flow=Object.FindAnyObjectByType<VisitorFlow>();
                game.enabled=flow.enabled=false;
                var footprint=new Station(7,-4,1);
                Assert.IsTrue(game.Current.CanPlace(footprint));
                Assert.IsTrue(flow.UsesFootprint(footprint));
                Aim(camera,new Vector3(-.3f,.03f,-1),new Vector3(1.75f,0,-1));
                game.RotatePlacement();
                game.Act(0,false,true);
                Assert.AreEqual(Delivery.Kit,game.Current.delivery);
                Assert.IsNull(GameObject.Find("Preview"));
                for (int n=0;n<160;n++) flow.Tick(.05f);
                Assert.AreEqual(VisitStage.Driving,game.Current.visits[0].stage);
                Assert.IsFalse(flow.UsesFootprint(footprint));
                game.Act(0,false,false);
                Assert.IsNotNull(GameObject.Find("Preview"));
                flow.Tick(ClubState.SessionLength);
                Assert.IsTrue(flow.UsesFootprint(footprint));
                game.Act(0,false,true);
                Assert.AreEqual(Delivery.Kit,game.Current.delivery);
                for (int n=0;n<200 && flow.UsesFootprint(footprint);n++) flow.Tick(.05f);
                game.Act(0,false,true);
                Assert.AreEqual(2,game.Current.stations.Count);
                Assert.AreEqual(1100,game.Current.money);
                Assert.IsTrue(game.Current.Valid());
            }
            finally { System.IO.File.Delete(game.slot); }
        }

        [UnityTest]
        public IEnumerator SecondStationWhileServing()
        {
            yield return EnterClub();
            yield return null;
            var camera=Camera.main;
            var game=camera.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-pair-"+System.Guid.NewGuid().ToString("N")+".xml");
            try
            {
                var state=LegacyClub();
                Assert.IsTrue(state.Order() && state.Receive() && state.Unpack());
                Assert.IsTrue(state.Place(new Station(3,2,0)) && state.TryCheckIn(0) && state.Seat(0));
                SaveSlot.Store(game.slot,state);
                game.Pause();
                Press(root,"language");
                Press(root,"load");
                game.Act(0,true,false);
                StringAssert.Contains("Upgrade",root.Q<Button>("upgrade").text);
                yield return Capture("ChoiceEN");
                Press(root,"order");
                Press(root,"pay");
                Assert.AreEqual(1100,game.Current.money);
                var deskUI=GameObject.Find("Reception screen").GetComponent<UIDocument>().rootVisualElement;
                Assert.AreEqual("Paid",deskUI.Q<Label>("desk-price").text);
                game.Act(3.1f,false,false);
                Aim(camera,new Vector3(-1.15f,.03f,1),GameObject.Find("Delivery").transform.position);
                game.Act(0,true,false);
                Aim(camera,new Vector3(2.5f,.03f,-1.45f),new Vector3(2.5f,0,.5f));
                game.Act(0,false,true);
                Assert.AreEqual(2,game.Current.stations.Count);
                var flow=Object.FindAnyObjectByType<VisitorFlow>();
                flow.enabled=false;
                for(int i=0;i<185;i++) flow.Tick(.05f);
                Assert.AreEqual(2,game.Current.visits.Count);
                Assert.AreEqual(2,game.Current.paidVisits);
                var seats=System.Array.FindAll(Object.FindObjectsByType<DriverPose>(),p=>p.name!="Pedestrian");
                Assert.AreEqual(2,seats.Length);
                Assert.AreSame(ClubRoom.Monitor(seats[0].wheel.parent).sharedMaterial,
                    ClubRoom.Monitor(seats[1].wheel.parent).sharedMaterial);
                Assert.AreEqual(1200,game.Current.money);
                Assert.IsTrue(game.Current.IsBusy(0) && game.Current.IsBusy(1));
                Assert.IsTrue(game.Current.visits.TrueForAll(v=>v.stage==VisitStage.Driving));
                game.Pause();
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
                Assert.AreEqual(2,game.Current.visits.Count);
                Assert.AreEqual(1200,game.Current.money);
                game.enabled=false;
                Aim(camera,new Vector3(-.81f,.03f,-1.68f),new Vector3(1.57f,.88f,.49f));
                game.Act(0,false,false);
                Assert.AreEqual("$1200",root.Q<Label>("balance").text);
                StringAssert.Contains("2/2",root.Q<Label>("occupancy").text);
                yield return Capture("Pair");
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

#if UNITY_EDITOR
        // Optional product photography, never written into Resources by a test.
        // Isolate the installed rig without changing the player's camera or world lighting.
        static void CataloguePhotos(Transform rig,string tier)
        {
            if(!System.IO.File.Exists("Logs/ClubProducts.request")) return;
            var pieces=rig.GetComponentsInChildren<MeshRenderer>();
            var layers=System.Array.ConvertAll(pieces,p=>p.gameObject.layer);
            var studio=new GameObject("Product camera");
            var camera=studio.AddComponent<Camera>();
            camera.enabled=false;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color32(222,229,232,255);
            camera.cullingMask=1<<30;
            camera.orthographic=true;
            camera.nearClipPlane=.05f;
            camera.farClipPlane=12;
            var rt=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
            var old=RenderTexture.active;
            var photo=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=rt;
                foreach(var renderer in pieces) renderer.gameObject.layer=30;
                void Take(int index,Vector3 target,Vector3 offset,float scale)
                {
                    var centre=rig.TransformPoint(target);
                    camera.transform.position=centre+rig.TransformDirection(offset);
                    camera.transform.LookAt(centre);
                    camera.orthographicSize=scale;
                    camera.nearClipPlane=index==0?.05f:offset.magnitude-(index==1?.29f:.42f);
                    camera.Render();
                    RenderTexture.active=rt;
                    photo.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                    photo.Apply();
                    System.IO.File.WriteAllBytes("Logs/Product-"+tier+index+".png",photo.EncodeToPNG());
                }
                Take(0,new(0,.681f,0),new(3.6f,1.35f,-2.1f),.995f);
                if(tier=="B1") return;
                Take(1,new(.027f,.922f,.068f),new(.327f,.183f,-.61f),.224f);
                Take(2,new(0,1.218f,.46f),new(.236f,.168f,-.93f),.316f);
            }
            finally
            {
                for(int i=0;i<pieces.Length;i++) pieces[i].gameObject.layer=layers[i];
                camera.targetTexture=null;
                RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(photo);
                Object.Destroy(studio);
            }
        }
#endif

        [UnityTest]
        public IEnumerator CompareRigTiersAtTheSameStation()
        {
            yield return EnterClub();
            yield return null;
            var camera=Camera.main;
            var game=camera.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-showcase-"+System.Guid.NewGuid().ToString("N")+".xml");
            OpenExistingClub(game,root);
            game.Act(0,true,false);
            Press(root,"order");
            Press(root,"pay");
            game.Act(3.1f,false,false);
            Aim(camera,new Vector3(-1.15f,.03f,1),GameObject.Find("Delivery").transform.position);
            game.Act(0,true,false);
            Aim(camera,new Vector3(-1,.03f,-1),new Vector3(1,0,.5f));
            game.Act(0,false,true);
            flow.enabled=false;
            var rig=GameObject.Find("Station").transform;
            var pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            Assert.AreEqual("UniversalRenderPipelineAsset",pipeline.GetType().Name);
            foreach(var tier in new[]{"S1","D1"})
            {
                if(tier=="D1")
                {
                    Aim(camera,new Vector3(-2.7f,.03f,-2.05f),new Vector3(-2.7f,1.29f,-.65f));
                    game.Act(0,true,false);
                    Press(root,"upgrade");
                    Press(root,"pay");
                    Press(root,"back");
                    flow.enabled=false;
                    Assert.AreEqual(1200,game.Current.money);
                }
                Assert.IsTrue(rig.Find(tier).gameObject.activeInHierarchy);
                Assert.AreEqual(tier=="D1",rig.Find("Steering/GT rim").gameObject.activeInHierarchy);
                Assert.AreEqual(tier=="S1",rig.Find("Steering/Round rim").gameObject.activeInHierarchy);
                var renderers=rig.GetComponentsInChildren<MeshRenderer>();
                int triangles=0;
                foreach(var r in renderers)
                {
                    Assert.IsNotNull(r.sharedMaterial);
                    Assert.AreNotEqual("Default-Material",r.sharedMaterial.name);
                    Assert.IsTrue(r.sharedMaterial.shader.isSupported,r.name);
                    var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                    triangles+=(int)mesh.GetIndexCount(0)/3;
                    Assert.Greater(mesh.vertexCount,0,r.name);
                }
                Debug.Log($"Club spec {tier} {renderers.Length} batches, {triangles} triangles, FOV {camera.fieldOfView}, {pipeline.name}");
                float fov=camera.fieldOfView;
                Aim(camera,new Vector3(-.17f,.02f,.038f),new Vector3(.995f,.814f,.673f));
                game.Act(0,false,false);
                yield return Capture(tier+"Rig");
                Aim(camera,new Vector3(2.13f,.02f,1.34f),new Vector3(1,.778f,.244f));
                yield return Capture(tier+"Seat");
                Aim(camera,new Vector3(-.04f,.02f,-.585f),new Vector3(1,.803f,.6f));
                yield return Capture(tier+"Rear");
#if UNITY_EDITOR
                CataloguePhotos(rig,tier);
#endif
                // Inspection camera for manufacturing details, separate from the standing view.
                camera.fieldOfView=44;
                Aim(camera,new Vector3(.77f,-.416f,-.075f),new Vector3(1,.93f,.45f));
                yield return Capture(tier+"Wheel");
                Aim(camera,new Vector3(.42f,-.964f,.855f),new Vector3(1,.375f,1.18f));
                yield return Capture(tier+"Pedals");
                camera.fieldOfView=fov;
            }
        }

        [UnityTest]
        public IEnumerator UpgradeFromCatalogueBetweenSessions()
        {
            yield return EnterClub();
            yield return null;
            var camera=Camera.main;
            var game=camera.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-upgrade-"+System.Guid.NewGuid().ToString("N")+".xml");
            try
            {
                var state=LegacyClub();
                Assert.IsTrue(state.Order() && state.Receive() && state.Unpack());
                Assert.IsTrue(state.Place(new Station(5,2,0)) && state.TryCheckIn(0) && state.Seat(0));
                SaveSlot.Store(game.slot,state);
                game.Pause();
                Press(root,"load");
                var flow=Object.FindAnyObjectByType<VisitorFlow>();
                flow.enabled=false;
                game.Act(0,true,false);
                Assert.IsTrue(root.Q<Button>("order").enabledInHierarchy);
                Assert.IsTrue(root.Q<Button>("upgrade").enabledInHierarchy);
                yield return Capture("Choice");
                Press(root,"upgrade");
                StringAssert.Contains("30",root.Q<Label>("break-even").text);
                StringAssert.Contains("S1 $500",root.Q<Label>("upgrade-comparison").text);
                StringAssert.Contains("D1 $875",root.Q<Label>("upgrade-comparison").text);
                yield return Capture("DeskUpgradeD1");
                Press(root,"pay");
                Assert.IsNull(root.Q<Button>("upgrade"));
                Assert.IsFalse(root.Q<Button>("order").enabledInHierarchy);
                Assert.AreEqual(1300,game.Current.money);
                Assert.AreEqual(Equipment.Pending,game.Current.stations[0].equipment);
                Assert.AreEqual(100,game.Current.Rate(0));
                yield return Capture("Pending");
                Press(root,"back");
                game.Pause();
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
                Assert.AreEqual(Equipment.Pending,game.Current.stations[0].equipment);
                var mount=GameObject.Find("Station").transform;
                Assert.IsTrue(mount.Find("S1").gameObject.activeSelf);
                flow.Tick(30);
                Assert.IsFalse(game.Current.IsBusy(0));
                Assert.AreEqual(Equipment.DirectDrive,game.Current.stations[0].equipment);
                Assert.IsFalse(mount.Find("S1").gameObject.activeSelf);
                Assert.IsTrue(mount.Find("D1").gameObject.activeSelf);
                Assert.IsNotNull(mount.Find("D1/D1 667283"));
                var panel=ClubRoom.Monitor(mount).GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.That(panel.size.x,Is.InRange(.93f,1f));
                Assert.That(panel.size.z,Is.InRange(.105f,.13f),"Ultrawide curvature");
                for(int n=0;n<250 && (game.Current.visits.Count==0 || game.Current.visits[0].stage!=VisitStage.Driving);n++)
                    flow.Tick(.05f);
                Assert.AreEqual(1,game.Current.visits.Count);
                Assert.AreEqual(VisitStage.Driving,game.Current.visits[0].stage);
                Assert.AreEqual(1475,game.Current.money);
                Assert.AreEqual(1,game.Current.premiumVisits);
                game.Pause();
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
                Assert.AreEqual(1475,game.Current.money);
                Assert.IsFalse(game.Current.TryCheckIn(0));
                Assert.IsFalse(game.Current.Upgrade(0));
                Assert.AreEqual(Equipment.DirectDrive,game.Current.stations[0].equipment);
                game.enabled=false;
                Aim(camera,new Vector3(-.755f,.03f,-1.076f),new Vector3(1.235f,.972f,.46f));
                game.Act(0,false,false);
                yield return Capture("Direct");
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        [UnityTest]
        public IEnumerator SettingsFromTitleAndPause()
        {
            yield return EnterClub();
            yield return null;
            var game=Camera.main.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            game.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,"club-options-"+System.Guid.NewGuid().ToString("N")+".xml");
            void Fit(string id)
            {
                var box=root.Q(id).worldBound;
                Assert.Greater(box.width,1,id);
                Assert.GreaterOrEqual(box.yMin,0,id);
                Assert.LessOrEqual(box.yMax,root.worldBound.yMax+1,id);
                Assert.LessOrEqual(box.xMax,root.worldBound.xMax+1,id);
            }
            try
            {
                Assert.IsTrue(game.PrepareExit());
                Assert.IsFalse(ClubRecovery.HasAny(game.slot));
                Press(root,"options");
                yield return Capture("SettingsRU");
                Fit("music"); Fit("options-apply"); Fit("options-reset");
                Press(root,"fps-prev");
                StringAssert.Contains("100",root.Q<Label>("fps-value").text);
                Press(root,"fps-prev");
                StringAssert.Contains("60",root.Q<Label>("fps-value").text);
                Press(root,"fps-prev");
                StringAssert.Contains("Без",root.Q<Label>("fps-value").text);
                Press(root,"options-reset");
                Press(root,"fullscreen");
                Press(root,"options-apply");
                yield return Capture("ConfirmMode");
                Assert.IsFalse(game.Applied.fullscreen);
                Assert.AreEqual(0,Time.timeScale);
                game.TickOptions(Time.realtimeSinceStartup+16);
                Assert.IsTrue(game.Applied.fullscreen);
                Assert.IsFalse(System.IO.File.Exists(game.OptionsPath));
                Press(root,"resolution-prev");
                Press(root,"options-apply");
                game.Escape();
                Assert.AreEqual(1920,game.Applied.width);
                root.Q<SliderInt>("music").value=0;
                root.Q<SliderInt>("effects").value=42;
                var channels=game.GetComponents<AudioSource>();
                Assert.AreEqual(2,channels.Length);
                Assert.AreEqual(0,System.Array.Find(channels,c=>c.loop).volume);
                Assert.AreEqual(.42f,System.Array.Find(channels,c=>!c.loop).volume,.001f);
                root.Q<SliderInt>("sensitivity").value=145;
                Press(root,"quality-prev");
                Press(root,"resolution-prev");
                Press(root,"fullscreen");
                Press(root,"fps-prev");
                Press(root,"options-apply");
                Press(root,"options-keep");
                var p=ClubPreferences.Read(game.OptionsPath,ClubDisplay.Modes());
                Assert.AreEqual(0,p.music);
                Assert.AreEqual(42,p.effects);
                Assert.AreEqual(145,p.sensitivity);
                Assert.AreEqual(1,p.quality);
                Assert.AreEqual(1600,p.width);
                Assert.IsFalse(p.fullscreen);
                Assert.AreEqual(100,p.fps);
                Assert.IsFalse(ClubRecovery.HasAny(game.slot));
                Press(root,"language");
                Press(root,"new");
                game.Pause();
                yield return Capture("SettingsPause");
                Fit("title");
                Press(root,"options");
                yield return Capture("SettingsEN");
                Fit("sensitivity"); Fit("options-apply");
                Assert.AreEqual(145,root.Q<SliderInt>("sensitivity").value);
                Press(root,"options-reset");
                Assert.AreEqual(.8f,System.Array.Find(channels,c=>!c.loop).volume,.001f);
                game.Escape();
                Assert.AreEqual(0,System.Array.Find(channels,c=>c.loop).volume);
                Assert.AreEqual(.42f,System.Array.Find(channels,c=>!c.loop).volume,.001f);
                Assert.AreEqual(100,game.Applied.fps);
                Press(root,"options");
                Press(root,"fps-next");
                Press(root,"options-apply");
                Assert.AreEqual(120,game.Applied.fps);
                Assert.AreEqual(0,Time.timeScale);
                Press(root,"resume");
                Assert.AreEqual(1,Time.timeScale);
            }
            finally
            {
                System.IO.File.Delete(game.OptionsPath);
                System.IO.File.Delete(game.OptionsPath+".bak");
            }
        }

        [UnityTest]
        public IEnumerator ExitResumeAndSeparateManualSlot()
        {
            yield return EnterClub();
            yield return null;
            var game=Camera.main.GetComponent<ClubGame>();
            game.enabled=false;
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            string path=System.IO.Path.Combine(Application.temporaryCachePath,"club-exit-"+System.Guid.NewGuid().ToString("N")+".xml");
            game.slot=path;
            try
            {
                Press(root,"new");
                game.Pause();
                Press(root,"title");
                Assert.IsTrue(game.PrepareExit());
                Assert.IsFalse(System.IO.File.Exists(path+".auto"));
                yield return Capture("ContinueClub");
                Press(root,"new");
                Press(root,"cancel");
                Press(root,"continue");
                game.Act(0,true,false);
                Press(root,"order");
                Press(root,"pay");
                Assert.IsTrue(game.PrepareExit());
                Assert.AreEqual(3100,SaveSlot.Load(path).money);
                Assert.AreEqual(1100,ClubRecovery.Resume(path).money);
                Assert.AreEqual(Delivery.InTransit,ClubRecovery.Resume(path).delivery);
                game.slot=System.IO.Path.Combine(path,"not-a-directory");
                Assert.IsFalse(game.PrepareExit());
                Assert.IsNotNull(root.Q<Button>("retry"));
                yield return Capture("ExitWarning");
                game.slot=path;
                Press(root,"cancel");
                Press(root,"load");
                Assert.AreEqual(3100,game.Current.money);
            }
            finally
            {
                foreach(string suffix in new[]{"",".bak",".auto",".auto.bak"}) System.IO.File.Delete(path+suffix);
            }
        }

        [UnityTest]
        public IEnumerator WaitForAnAffordableSeatWhilePremiumIsFree()
        {
            yield return EnterClub();
            yield return null;
            var eye=Camera.main;
            var game=eye.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-vacancy-"+System.Guid.NewGuid().ToString("N")+".xml");
            try
            {
                var s=ClubState.NewGame();
                Assert.IsTrue(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(4,2,0)));
                for(int i=0;i<36;i++)
                {
                    if(s.NextGuest.needsDirect) {s.missingDirect++;continue;}
                    Assert.IsTrue(s.TryCheckIn(0) && s.Seat(0));
                    s.Advance(s.RideSeconds);
                    if(s.stations[0].NeedsCleaning) Assert.IsTrue(s.Clean(0));
                }
                Assert.IsTrue(s.Order() && s.Receive() && s.Unpack() && s.Place(new Station(10,2,0)) && s.Upgrade(1));
                for(int i=0;i<3;i++)
                {
                    Assert.IsTrue(s.TryCheckIn(0) && s.Seat(0));
                    s.Advance(s.RideSeconds);
                }
                Assert.IsTrue(s.stations[0].NeedsCleaning && s.Available(1) && s.NextGuest.budget==100 && s.Valid());
                SaveSlot.Store(game.slot,s);
                game.Pause();
                Press(root,"load");
                flow.enabled=false;
                var live=game.Current;
                for(int n=0;n<360;n++) flow.Tick(.05f);
                Assert.AreEqual(s.Walkouts,live.Walkouts,"An unaffordable vacant rig is not a price rejection");
                Assert.IsTrue(flow.Waiting && live.money==s.money && live.DeskOfferPrice==0);
                Aim(eye,new(-.65f,.02f,-.36f),new(1,.89f,.5f));
                game.Act(0,false,false);
                StringAssert.Contains("уборка S1 №1",root.Q<Label>("guest-request").text);
                yield return Capture("QueueCleanRig");
                game.Act(0,true,false);
                game.Act(1.3f,false,false);
                Assert.IsTrue(live.Available(0));
                for(int n=0;n<45;n++) flow.Tick(.05f);
                Assert.IsTrue(live.IsBusy(0) && live.Available(1) && live.Valid());
                Assert.AreEqual(s.money+100,live.money);
                Assert.AreEqual(0,live.MatchedTakings);
                Assert.AreEqual(s.Walkouts,live.Walkouts);
                for(int n=0;n<90 && live.visits[0].stage==VisitStage.Walking;n++) flow.Tick(.05f);
                Assert.AreEqual(VisitStage.Driving,live.visits[0].stage);
                // The driving stage begins just before the driver lowers into the seat.
                for(int n=0;n<30;n++) flow.Tick(.05f);
                Assert.AreEqual(s.money+100,live.money);
                game.Act(0,false,false);
                yield return Capture("QueueServed");
            }
            finally
            {
                foreach(var suffix in new[]{"",".bak",".auto",".auto.bak"})
                    System.IO.File.Delete(game.slot+suffix);
            }
        }

        [UnityTest]
        public IEnumerator MeetTheGuestOrLoseTheFare()
        {
            yield return EnterClub();
            yield return null;
            var eye=Camera.main;
            var game=eye.GetComponent<ClubGame>();
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-meet-"+System.Guid.NewGuid().ToString("N")+".xml");
            void Load()
            {
                game.Pause();
                Press(root,"load");
                flow.enabled=false;
            }
            void Approach()
            {
                for(int i=0;i<250 && !flow.Waiting;i++) flow.Tick(.05f);
                Assert.IsTrue(flow.Waiting);
                for(int i=0;i<30;i++) flow.Tick(.05f);
                Assert.That(flow.DecisionLeft,Is.InRange(10,11));
            }
            void Face(Vector3 feet,bool press)
            {
                Aim(eye,feet,new(-2.05f,1.33f,-1.52f));
                game.Act(0,press,false);
            }
            try
            {
                // A free S1 and a guest who cannot afford the posted price.
                var seed=ClubState.NewGame();
                Assert.IsTrue(seed.Order() && seed.Receive() && seed.Unpack() && seed.Place(new Station(4,2,0)));
                for(int i=0;i<3;i++)
                {
                    Assert.IsTrue(seed.TryCheckIn(0) && seed.Seat(0));
                    seed.Advance(seed.RideSeconds);
                }
                Assert.IsTrue(seed.Clean(0) && seed.SetPrices(120,175));
                SaveSlot.Store(game.slot,seed);
                Load();
                Approach();
                var s=game.Current;
                Face(new(.55f,.03f,-.4f),true);
                Assert.AreEqual(0,s.AgreedDeskPrice);
                // The glass between the player outside and the visitor blocks a sale.
                Face(new(-2.16f,.03f,-3.36f),true);
                Assert.AreEqual(0,s.AgreedDeskPrice);
                for(int i=0;i<230 && s.Walkouts==0;i++) flow.Tick(.05f);
                Assert.AreEqual(1,s.overBudget);
                Assert.AreEqual(seed.money,s.money);
                Assert.IsTrue(!s.waitingAtDesk && s.Valid());
                Load();
                Approach();
                s=game.Current;
                var position=new Vector3(-.85f,.03f,-.47f);
                Face(position,false);
                StringAssert.Contains("$100",((Label)root.Q("keys")[1]).text);
                yield return Capture("QueueInPerson");
                double sampleStart=Time.realtimeSinceStartupAsDouble;
                for(int frame=0;frame<120;frame++)
                {
                    float step=Mathf.Min(Time.deltaTime,.03f);
                    flow.Tick(step);
                    game.Act(step,false,false);
                    yield return null;
                }
                Debug.Log($"Reception {eye.pixelWidth}x{eye.pixelHeight}, {120/(Time.realtimeSinceStartupAsDouble-sampleStart):F1} FPS (120 Editor frames at desk)");
                float elapsed=s.deskDecisionElapsed;
                Assert.Greater(elapsed,1f);
                game.Pause();
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
                s=game.Current;
                Assert.AreEqual(elapsed,s.deskDecisionElapsed,.001f);
                Assert.AreEqual(Mathf.CeilToInt(12-elapsed),flow.DecisionLeft);
                Face(position,false);
                game.Pause();
                game.Act(13,true,false);
                Assert.IsTrue(s.waitingAtDesk && s.AgreedDeskPrice==0);
                Press(root,"resume");
                flow.enabled=false;
                Face(position,true);
                Assert.AreEqual(100,s.AgreedDeskPrice);
                Assert.AreEqual(seed.money,s.money);
                for(int i=0;i<9;i++) flow.Tick(.05f);
                game.Act(0,true,false);
                yield return Capture("QueueHandshake");
                for(int i=0;i<24;i++) flow.Tick(.05f);
                Assert.AreEqual(4,s.paidVisits);
                Assert.AreEqual(100,s.MatchedTakings);
                Assert.AreEqual(400,s.TodayRevenue);
                Assert.AreEqual(1500,s.money);
                Assert.IsTrue(s.Valid() && !flow.Waiting && s.StandardPrice==120);
                Aim(eye,new(-2.7f,.03f,-2.05f),ClubRoom.ScreenCentre);
                game.Act(0,true,false);
                Press(root,"day");
                Assert.AreEqual("1   ·   $100",root.Q<Label>("day-matched").text);
                Assert.AreEqual("+$400",root.Q<Label>("day-sales").text);
                yield return Capture("QueueDay");
            }
            finally
            {
                foreach(var suffix in new[]{"",".bak",".auto",".auto.bak"})
                    System.IO.File.Delete(game.slot+suffix);
            }
        }

        [UnityTest]
        public IEnumerator OfferOneFareAtReception()
        {
            yield return EnterClub();
            yield return null;
            var eye=Camera.main;
            var game=eye.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-offer-"+System.Guid.NewGuid().ToString("N")+".xml");
            void Desk(bool open=true)
            {
                Aim(eye,new(-2.7f,.03f,-2.05f),ClubRoom.ScreenCentre);
                game.Act(0,open,false);
                SettleDesk(game);
            }
            void Run(int ticks)
            {
                for(int i=0;i<ticks;i++) flow.Tick(.05f);
                game.Act(0,false,false);
            }
            void Guest()
            {
                Aim(eye,new(-.85f,.03f,-.47f),new(-2.05f,1.33f,-1.44f));
                game.Act(0,false,false);
            }
            void Leave()
            {
                game.Escape();
                game.Escape();
                SettleDesk(game);
                flow.enabled=false;
            }
            try
            {
                Press(root,"new");
                Desk();
                Press(root,"order");
                Press(root,"pay");
                var s=game.Current;
                game.Act(s.DeliverySeconds,false,false);
                Aim(eye,new(-1.15f,.03f,1),GameObject.Find("Delivery").transform.position);
                game.Act(0,true,false);
                Aim(eye,new(.5f,.03f,-1.5f),new(.5f,0,.5f));
                game.Act(0,false,true);
                Desk();
                Press(root,"prices");
                Press(root,"s1-120");
                var preview=root.Q<Label>("waiting-quote");
                StringAssert.Contains("$480 (−$20)",preview.text);
                StringAssert.Contains("+$100",preview.text);
                yield return Capture("DeskRateS1");
                Press(root,"apply-prices");
                game.Escape();
                SettleDesk(game);
                flow.enabled=false;
                for(int i=0;i<5000 && s.DeskOfferPrice==0;i++) flow.Tick(.05f);
                Assert.IsTrue(flow.Waiting && s.paidVisits==3);
                Run(24);
                Assert.AreEqual(1460,s.money);
                Guest();
                yield return Capture("QueueBefore");
                Desk(false);
                var screen=GameObject.Find("Reception screen").GetComponent<UIDocument>().rootVisualElement;
                Assert.AreEqual("$100",screen.Q<Label>("desk-price").text);
                yield return Capture("QueueMonitor");
                Desk();
                Assert.IsTrue(root.Q<Button>("desk-offer").enabledInHierarchy);
                Press(root,"s1-90");
                Assert.IsFalse(root.Q<Button>("desk-offer").enabledInHierarchy);
                Leave();
                Assert.AreEqual(0,s.AgreedDeskPrice);
                Assert.AreEqual(120,s.StandardPrice);
                game.Pause();
                Press(root,"save");
                Press(root,"resume");
                flow.enabled=false;
                Desk();
                yield return Capture("QueueOffer");
                Press(root,"desk-offer");
                Assert.AreEqual(100,s.AgreedDeskPrice);
                Assert.AreEqual(1460,s.money);
                Assert.IsNull(root.Q<Button>("desk-offer"));
                StringAssert.Contains("$100",root.Q<Label>("waiting-quote").text);
                Leave();
                Guest();
                Run(9);
                yield return Capture("QueueNod");
                game.Pause();
                Press(root,"language");
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
                yield return null;
                s=game.Current;
                Assert.AreEqual(100,s.AgreedDeskPrice);
                Desk();
                Press(root,"prices");
                yield return Capture("QueueAgreed");
                Leave();
                for(int i=0;i<900 && !s.stations[0].NeedsCleaning;i++) flow.Tick(.05f);
                Assert.IsTrue(s.stations[0].NeedsCleaning);
                Run(260);
                Assert.AreEqual(0,flow.DecisionLeft);
                Assert.AreEqual(1460,s.money);
                Desk();
                Press(root,"staff");
                Press(root,"hire-staff");
                Press(root,"confirm-hire");
                Leave();
                for(int i=0;i<550 && s.paidVisits==3;i++) flow.Tick(.05f);
                Assert.AreEqual(4,s.paidVisits);
                Assert.AreEqual(1410,s.money);
                Assert.AreEqual(100,s.ChargedRate(s.visits[0]));
                Assert.IsTrue(s.AgreedDeskPrice==0 && s.StandardPrice==120 && s.Valid());
                for(int i=0;i<1900 && s.paidVisits==4;i++) flow.Tick(.05f);
                Assert.AreEqual(1530,s.money);
                Assert.AreEqual(120,s.ChargedRate(s.visits[0]));
                Assert.IsTrue(s.Valid() && s.Walkouts==0);
            }
            finally
            {
                foreach(var suffix in new[]{"",".bak",".auto",".auto.bak"})
                    System.IO.File.Delete(game.slot+suffix);
            }
        }

        [UnityTest]
        public IEnumerator PriceForWaitingGuestAndHireBeforeCleaning()
        {
            yield return EnterClub();
            yield return null;
            var eye=Camera.main;
            var game=eye.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-queue-"+System.Guid.NewGuid().ToString("N")+".xml");
            void Desk()
            {
                Aim(eye,new(-2.7f,.03f,-2.05f),ClubRoom.ScreenCentre);
                game.Act(0,true,false);
                SettleDesk(game);
            }
            void Until(System.Func<bool> done,string step)
            {
                for(int i=0;i<1800 && !done();i++) flow.Tick(.05f);
                Assert.IsTrue(done(),step);
            }
            try
            {
                Press(root,"new");
                Desk();
                Press(root,"order");
                Press(root,"pay");
                var s=game.Current;
                game.Act(s.DeliverySeconds,false,false);
                Aim(eye,new(-1.15f,.03f,1),GameObject.Find("Delivery").transform.position);
                game.Act(0,true,false);
                Aim(eye,new(.5f,.03f,-1.5f),new(.5f,0,.5f));
                game.Act(0,false,true);
                Assert.AreEqual(1100,s.money);
                for(int n=1;n<=3;n++)
                {
                    Until(()=>flow.Waiting,"Waiting at reception "+n);
                    Assert.AreEqual(n,s.paidVisits);
                    Assert.AreEqual(1100+n*100,s.money);
                    Assert.AreEqual(1,s.visits.Count);
                    Assert.IsTrue(s.Valid());
                    if(n<3) Until(()=>!flow.Waiting,"Next check-in");
                }
                Assert.AreEqual(100,s.NextGuest.budget);
                var waiting=GameObject.Find("Waiting visitor");
                Assert.IsNotNull(waiting);
                Aim(eye,new(.06f,.03f,-1.26f),new(-2.23f,1.32f,-1.3f));
                game.Act(0,false,false);
                StringAssert.Contains("$100",root.Q<Label>("guest-request").text);
                yield return Capture("QueueDesk");
                Desk();
                Press(root,"prices");
                Press(root,"s1-120");
                StringAssert.Contains("Снизьте",root.Q<Label>("waiting-quote").text);
                Assert.AreEqual(100,s.StandardPrice);
                yield return Capture("QueueQuote");
                Press(root,"apply-prices");
                game.Escape();
                SettleDesk(game);
                Assert.AreEqual(120,s.StandardPrice);
                Assert.AreEqual(100,s.ChargedRate(s.visits[0]));
                game.Act(0,false,false);
                void CheckPricePrompt()
                {
                    var hint=((Label)root.Q("keys")[1]).text;
                    StringAssert.Contains("Тарифы",hint);
                    StringAssert.Contains("$100",hint);
                    Assert.AreEqual(hint.IndexOf("$100"),hint.LastIndexOf("$100"));
                    StringAssert.DoesNotContain("$100",root.Q<Label>("guest-request").text);
                }
                CheckPricePrompt();
                yield return Capture("QueueShortcut");
                Aim(eye,new(-2.7f,.03f,-2.05f),new(0,1.32f,-1.8f));
                game.Act(0,false,false);
                StringAssert.Contains("$100",root.Q<Label>("guest-request").text);
                Aim(eye,new(-2.7f,.03f,-2.05f),ClubRoom.ScreenCentre);
                game.Act(0,false,false);
                CheckPricePrompt();
                Desk();
                Assert.IsNotNull(root.Q<Button>("s1-90"));
                game.Escape();
                Assert.IsNotNull(root.Q<Button>("prices"));
                Assert.AreEqual(1400,s.money);
                game.Escape();
                SettleDesk(game);
                Desk();
                Press(root,"s1-90");
                Press(root,"apply-prices");
                Assert.AreEqual(90,s.StandardPrice);
                Assert.AreEqual(100,s.ChargedRate(s.visits[0]));
                game.Escape();
                SettleDesk(game);
                Until(()=>s.stations[0].NeedsCleaning,"Dirty after third visit");
                for(int i=0;i<175;i++) flow.Tick(.05f);
                Assert.IsTrue(flow.Waiting);
                Assert.AreEqual(1400,s.money);
                game.Act(0,false,false);
                StringAssert.Contains("уборка",root.Q<Label>("guest-request").text);
                game.Pause();
                Press(root,"save");
                Press(root,"load");
                yield return null;
                flow.enabled=false;
                s=game.Current;
                Assert.IsTrue(flow.Waiting && s.waitingAtDesk && s.stations[0].NeedsCleaning);
                waiting=GameObject.Find("Waiting visitor");
                Assert.IsNotNull(waiting);
                Assert.AreEqual(100,s.NextGuest.budget);
                Assert.AreEqual(3,s.paidVisits);
                Assert.AreEqual(1400,s.money);
                Desk();
                Press(root,"staff");
                Assert.AreEqual("1",root.Q<Label>("staff-waiting").text);
                Assert.AreEqual("0",root.Q<Label>("staff-ready").text);
                yield return Capture("QueueStaff");
                Press(root,"hire-staff");
                Press(root,"confirm-hire");
                Assert.AreEqual(1250,s.money);
                game.Escape();
                game.Escape();
                SettleDesk(game);
                Until(()=>s.paidVisits==4,"Admit after technician");
                Assert.AreEqual(1340,s.money);
                Assert.AreEqual(1,s.TodayServices);
                Assert.AreEqual("Visitor",waiting.name);
                Assert.IsFalse(s.waitingAtDesk);
                Assert.AreEqual(0,s.Walkouts);
                Assert.IsTrue(s.Valid());
                Until(()=>flow.Waiting,"Guest for the next seat");
                Desk();
                Press(root,"day");
                Press(root,"close-day");
                flow.Tick(.1f);
                Assert.IsFalse(flow.Approaching);
                Assert.AreEqual(1340,s.money);
                Assert.AreEqual(0,s.Walkouts);
                Assert.IsTrue(s.closed && s.Valid());
                var restored=SaveSlot.Load(game.slot+".auto");
                Assert.IsTrue(restored.Valid() && restored.closed && !restored.waitingAtDesk);
                Assert.AreEqual(4,restored.paidVisits);
                Assert.AreEqual(1340,restored.money);
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".auto");
                System.IO.File.Delete(game.slot+".auto.bak");
            }
        }

        [UnityTest]
        public IEnumerator WalkWestPastTheCycleStand()
        {
            yield return EnterClub();
            yield return null;
            var eye=Camera.main;
            var game=eye.GetComponent<ClubGame>();
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            var motor=eye.GetComponentInParent<CharacterController>();
            game.enabled=flow.enabled=false;
            Press(game.GetComponent<UIDocument>().rootVisualElement,"new");
            Aim(eye,new(-1.1f,.03f,-4.15f),new(-2.64f,1.18f,-6.66f));
            for(int i=0;i<135;i++) flow.Tick(.05f);
            var walker=GameObject.Find("Pedestrian");
            Assert.IsNotNull(walker);
            Assert.Less(walker.transform.position.z,-5.7f);
            yield return Capture("RouteNeighbour");
            for(int i=0;i<100;i++) motor.Move(new Vector3(-.06f,-.04f,0));
            Assert.Less(motor.transform.position.x,-7);
            for(int i=0;i<15;i++) motor.Move(new Vector3(0,-.04f,-.06f));
            eye.transform.LookAt(new Vector3(-9.22f,1.28f,-2.68f));
            yield return Capture("RouteWorkshop");
            for(int i=0;i<75;i++) motor.Move(new Vector3(-.06f,-.04f,0));
            Assert.That(motor.transform.position.x,Is.InRange(-10.9f,-10.3f));
            Assert.That(motor.transform.position.y,Is.InRange(-.1f,.16f));
            Assert.AreEqual(0,game.Current.paidVisits);
        }

        [UnityTest]
        public IEnumerator WalkThroughFrontDoorAndReturn()
        {
            yield return EnterClub();
            yield return null;
            var eye=Camera.main;
            var game=eye.GetComponent<ClubGame>();
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            var motor=eye.GetComponentInParent<CharacterController>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-door-"+System.Guid.NewGuid().ToString("N")+".xml");
            Press(root,"new");
            var door=GameObject.Find("Automatic door").transform;
            void Walk(int steps,float direction)
            {
                for(int i=0;i<steps;i++)
                {
                    flow.Tick(.02f);
                    Physics.SyncTransforms();
                    motor.Move(new Vector3(0,-.04f,direction*.06f));
                }
            }
            Aim(eye,new(-1.1f,.03f,-.88f),new(-1.1f,1.45f,-5));
            Walk(54,-1);
            Assert.Less(motor.transform.position.z,-3.85f,"Exit blocked");
            Walk(54,0);
            Assert.Less(door.localPosition.x,.05f);
            Assert.That(motor.transform.position.y,Is.InRange(-.1f,.16f));
            yield return Capture("RoutePavement");
            Walk(50,-1);
            Assert.That(motor.transform.position.z,Is.InRange(-5.65f,-4.8f),"Check kerb");
            eye.transform.LookAt(new Vector3(-1.6f,1.3f,-.6f));
            yield return Capture("RouteEntrance");
            Walk(81,1);
            Assert.Greater(motor.transform.position.z,-.95f,"Return blocked");
            Walk(54,0);
            Assert.Less(door.localPosition.x,.05f);
            Assert.AreEqual(3100,game.Current.money);
        }

        [UnityTest]
        public IEnumerator FirstDeskToCockpit()
        {
            yield return EnterClub();
            yield return null;
            var eye=Camera.main;
            var game=eye.GetComponent<ClubGame>();
            var root=eye.GetComponent<UIDocument>().rootVisualElement;
            game.enabled=Object.FindAnyObjectByType<VisitorFlow>().enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-b1-"+System.Guid.NewGuid().ToString("N")+".xml");
            try
            {
                Press(root,"new");
                game.Act(0,true,false);
                Press(root,"budget");
                Assert.AreEqual("B10",root.Q<Image>("product").image.name);
                Assert.AreEqual("$1900",root.Q<Label>("projected").text);
                game.Escape();
                Assert.AreEqual(3100,game.Current.money);
                Press(root,"budget");
                Press(root,"pay");
                Assert.AreEqual(1900,game.Current.money);
                Assert.IsTrue(game.Current.BudgetRigPending);
                game.Act(game.Current.DeliverySeconds,false,false);
                Aim(eye,new(-1.15f,.03f,1),GameObject.Find("Delivery").transform.position);
                game.Act(0,true,false);
                Aim(eye,new(.5f,.03f,-1.5f),new(.5f,0,.5f));
                game.Act(0,false,true);
                Assert.IsTrue(game.Current.IsBudgetRig(0));
                Assert.AreEqual(60,game.Current.Rate(0));
                Aim(eye,new(2.08f,.03f,-1.42f),new(.5f,.76f,.5f));
                yield return Capture("DeskInstalled");
#if UNITY_EDITOR
                CataloguePhotos(GameObject.Find("Station").transform,"B1");
#endif
                game.Pause();
                Press(root,"save");
                Press(root,"load");
                Assert.IsTrue(game.Current.IsBudgetRig(0));
                Aim(eye,new(-2.7f,.03f,-2.05f),ClubRoom.ScreenCentre);
                game.Act(0,true,false);
                Press(root,"budget");
                yield return Capture("DeskPlan");
                Press(root,"fit");
                StringAssert.Contains("24",root.Q<Label>("break-even").text);
                StringAssert.Contains("B1 $300",root.Q<Label>("upgrade-comparison").text);
                StringAssert.Contains("S1 $500",root.Q<Label>("upgrade-comparison").text);
                yield return Capture("DeskUpgrade");
                Assert.AreEqual("$1100",root.Q<Label>("projected").text);
                Press(root,"pay");
                Assert.AreEqual(1100,game.Current.money);
                Assert.AreEqual(Equipment.Standard,game.Current.stations[0].equipment);
                Assert.IsTrue(game.Current.Valid());
                Assert.AreEqual(1,game.Current.stations.Count);
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        // Drive the public desk and world interactions throughout. Advance visitor and
        // delivery updates in fixed steps for CI. The opt-in clock run yields every frame.
        [UnityTest,Timeout(2700000)]
        public IEnumerator ReinvestOperatingCash()
        {
            yield return EnterClub();
            yield return null;
            var eye=Camera.main;
            var root=eye.GetComponent<UIDocument>().rootVisualElement;
            var game=eye.GetComponent<ClubGame>();
            var flow=Object.FindAnyObjectByType<VisitorFlow>();
            game.enabled=flow.enabled=false;
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-pace-"+System.Guid.NewGuid().ToString("N")+".xml");
            bool clock=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-clubLongRun")>=0;
            float elapsed=0;
            double began=Time.realtimeSinceStartupAsDouble;
            void Log(string stage)=>Debug.Log($"Pace {stage} clock={clock} sim={elapsed:F1} wall={Time.realtimeSinceStartupAsDouble-began:F1} guests={game.Current.paidVisits} stock={game.Current.CoffeeStock} services={game.Current.TodayServices} funds={game.Current.money}");
            IEnumerator Until(System.Func<bool> condition,float limit)
            {
                SettleDesk(game);
                flow.enabled=clock;
                float end=elapsed+limit;
                int steps=0;
                while(!condition())
                {
                    Assert.AreEqual(1f,Time.timeScale);
                    Assert.Less(elapsed,end,"No further progress at "+game.Current.paidVisits);
                    if(clock || ++steps%160==0) yield return null;
                    float dt=clock?Time.deltaTime:.05f;
                    game.Act(dt,false,false);
                    if(!clock) flow.Tick(dt);
                    elapsed+=dt;
                }
            }
            void Desk()
            {
                Aim(eye,new(-2.7f,.03f,-2.05f),ClubRoom.ScreenCentre);
                game.Act(0,true,false);
                SettleDesk(game);
            }
            IEnumerator Receive()
            {
                Assert.AreEqual(Delivery.InTransit,game.Current.delivery);
                yield return Until(()=>game.Current.delivery==Delivery.Box,19);
                Aim(eye,new(-1.15f,.03f,1),GameObject.Find("Delivery").transform.position);
                game.Act(0,false,false);
                if(game.Current.stations.Count==0) yield return Capture("PaceStorage");
                game.Act(0,true,false);
                Assert.AreEqual(Delivery.Kit,game.Current.delivery);
            }
            IEnumerator BuyRig(float x)
            {
                Press(root,"order");
                Press(root,"pay");
                yield return Receive();
                Aim(eye,new(x,.03f,-1.5f),new(x,0,.5f));
                game.Act(0,false,true);
                Assert.AreEqual(Delivery.None,game.Current.delivery);
            }
            try
            {
                Press(root,"new");
                Assert.AreEqual(3100,game.Current.money);
                Desk();
                Press(root,"parts");
                Assert.IsFalse(root.Q<Button>("pro").enabledInHierarchy);
                game.Escape();
                yield return BuyRig(.5f);
                Assert.AreEqual(1100,game.Current.money);
                Desk();
                Assert.IsFalse(root.Q<Button>("order").enabledInHierarchy);
                Assert.IsFalse(root.Q<Button>("upgrade").enabledInHierarchy);
                Press(root,"D1-photo-2");
                Assert.AreEqual("D12",root.Q<Image>("D1-preview").image.name);
                StringAssert.Contains("$900",root.Q<Label>("order-status").text);
                StringAssert.Contains("64",root.Q<Label>("order-rate").text);
                yield return Capture("PaceChoices");
                game.Escape();
                yield return Until(()=>game.Current.visits.Exists(v=>v.stage==VisitStage.Driving),30);
                Log("first");
                Desk();
                Press(root,"staff");
                Press(root,"hire-staff");
                Press(root,"confirm-hire");
                Assert.AreEqual(1050,game.Current.money);
                Press(root,"coffee");
                Press(root,"coffee-order");
                Press(root,"coffee-pay");
                yield return Receive();
                Aim(eye,new(-3.4f,.03f,-1.9f),new(-3.45f,.86f,-.62f));
                game.Act(0,true,false);
                Assert.AreEqual(12,game.Current.CoffeeStock);
                Assert.AreEqual(810,game.Current.money);
                Desk();
                Press(root,"prices");
                Press(root,"s1-120");
                Press(root,"apply-prices");
                game.Escape();
                yield return Until(()=>game.Current.money>=ClubState.UpgradePrice,1300);
                Log("upgrade-ready");
                Assert.Greater(game.Current.TodayServices,0);
                Assert.Greater(game.Current.CoffeeSold,0);
                yield return Until(()=>game.Current.money>=ClubState.Price,400);
                Log("second-ready");
                Desk();
                yield return BuyRig(2.5f);
                Assert.AreEqual(2,game.Current.stations.Count);
                int balance=game.Current.money;
                game.Pause();
                Press(root,"save");
                Press(root,"load");
                flow.enabled=false;
                Assert.AreEqual(balance,game.Current.money);
                Assert.IsTrue(game.Current.AttendantHired);
                Desk();
                Press(root,"day");
                yield return Capture("PaceDay");
                Press(root,"floor");
                Assert.IsFalse(root.Q<Button>("expand").enabledInHierarchy);
                game.Escape();
                game.Escape();
                yield return Until(()=>game.Current.paidVisits>=20,900);
                Log("traffic-ready");
                yield return Until(()=>game.Current.CanExpand,1300);
                Log("expansion-ready");
                int before=game.Current.money;
                Desk();
                Press(root,"floor");
                Press(root,"expand");
                Press(root,"confirm-expand");
                Assert.AreEqual(before-2400,game.Current.money);
                Assert.IsTrue(game.Current.Expanded);
                Press(root,"report");
                yield return Capture("PaceLedger");
                game.Escape();
                game.Escape();
                game.Pause();
                Press(root,"save");
                Press(root,"load");
                Assert.IsTrue(game.Current.Expanded && game.Current.Valid());
                Assert.AreEqual(before-2400,game.Current.money);
                Log("reloaded");
            }
            finally
            {
                System.IO.File.Delete(game.slot);
                System.IO.File.Delete(game.slot+".bak");
            }
        }

        // Use production timers, movement collisions and guest navigation at normal speed.
        [UnityTest,Category("Realtime")]
        public IEnumerator FirstShiftAtNormalSpeed()
        {
            yield return EnterClub();
            yield return null;
            var eye=Camera.main;
            var game=eye.GetComponent<ClubGame>();
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            var motor=eye.GetComponentInParent<CharacterController>();
            game.slot=System.IO.Path.Combine(Application.temporaryCachePath,"club-route-"+System.Guid.NewGuid().ToString("N")+".xml");
            double start=Time.realtimeSinceStartupAsDouble;
            void Mark(string step)=>Debug.Log($"First shift {step} {Time.realtimeSinceStartupAsDouble-start:F2}s ${game.Current.money}");
            IEnumerator Walk(float x,float z)
            {
                double until=Time.realtimeSinceStartupAsDouble+5;
                while(true)
                {
                    Vector3 p=motor.transform.position;
                    Vector3 to=new Vector3(x-p.x,0,z-p.z);
                    if(to.magnitude<.055f) break;
                    Assert.Less(Time.realtimeSinceStartupAsDouble,until,"Blocked at "+p);
                    motor.Move(Vector3.ClampMagnitude(to,3*Time.deltaTime));
                    yield return null;
                }
            }
            void AimAt(Vector3 point)
            {
                eye.transform.LookAt(point);
                Physics.SyncTransforms();
                game.Act(0,false,false);
            }
            try
            {
                Press(root,"new");
                yield return Capture("RouteStart");
                Assert.AreEqual(1f,Time.timeScale);
                game.Act(0,true,false);
                yield return WaitForDesk(game);
                Press(root,"order");
                Press(root,"pay");
                start=Time.realtimeSinceStartupAsDouble;
                Assert.AreEqual(1100,game.Current.money);
                yield return Capture("RoutePaid");
                while(game.Current.delivery!=Delivery.Box && Time.realtimeSinceStartupAsDouble-start<30)
                    yield return null;
                Assert.AreEqual(Delivery.Box,game.Current.delivery);
                Mark("box");
                yield return Capture("RouteDelivered");
                Assert.AreEqual("E",root.Q("keys").Q<Label>(className:"key").text);
                Assert.AreEqual(2,root.Q("keys").childCount);
                StringAssert.Contains("справа",((Label)root.Q("keys")[1]).text);
                yield return Walk(-.92f,-2);
                yield return Walk(-.92f,1);
                yield return Walk(-1.2f,1);
                AimAt(GameObject.Find("Delivery").transform.position);
                game.Act(0,true,false);
                Assert.AreEqual(Delivery.Kit,game.Current.delivery);
                Mark("unpacked");
                yield return Walk(-.92f,1);
                yield return Walk(-.92f,-1);
                AimAt(new Vector3(1,0,.5f));
                game.Act(0,false,true);
                Assert.AreEqual(1,game.Current.stations.Count);
                Mark("installed");
                while(game.Current.paidVisits==0 && Time.realtimeSinceStartupAsDouble-start<48)
                    yield return null;
                Assert.AreEqual(1200,game.Current.money);
                Mark("paid");
                while(game.Current.visits[0].stage!=VisitStage.Driving && Time.realtimeSinceStartupAsDouble-start<60)
                    yield return null;
                Assert.AreEqual(VisitStage.Driving,game.Current.visits[0].stage);
                double seated=Time.realtimeSinceStartupAsDouble;
                Mark("seated");
                yield return Walk(-.92f,-2.05f);
                yield return Walk(-2.7f,-2.05f);
                while(game.Current.IsBusy(0) && Time.realtimeSinceStartupAsDouble-seated<96) yield return null;
                Assert.IsFalse(game.Current.IsBusy(0));
                Assert.GreaterOrEqual(Time.realtimeSinceStartupAsDouble-seated,63.5);
                Mark("finished");
                yield return Capture("RouteFinished");
                StringAssert.Contains("Смена",((Label)root.Q("keys")[1]).text);
                game.Act(0,true,false);
                Press(root,"day");
                Press(root,"close-day");
                Assert.IsTrue(game.Current.closed);
                Assert.AreEqual(1200,ClubRecovery.Resume(game.slot).money);
                game.Act(0,true,false);
                yield return Capture("RouteSummary");
                Press(root,"open-day");
                Assert.AreEqual(2,ClubRecovery.Resume(game.slot).Day);
                Mark("reopened");
            }
            finally
            {
                System.IO.File.Delete(game.slot+".auto");
                System.IO.File.Delete(game.slot+".auto.bak");
            }
        }

        [UnityTest]
        public IEnumerator TitleToReception()
        {
            yield return EnterClub();
            yield return null;
            var camera = Camera.main;
            var root = camera.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(Time.timeScale, Is.Zero);
            var showcase=GameObject.Find("Showroom driver");
            Assert.IsNotNull(showcase.GetComponent<SkinnedMeshRenderer>());
            yield return Capture("Title");
            camera.GetComponent<ClubGame>().slot=System.IO.Path.Combine(Application.temporaryCachePath,
                "club-title-"+System.Guid.NewGuid().ToString("N")+".xml");
            Press(root,"new");
            yield return null;
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(camera.GetComponentInParent<CharacterController>(), Is.Not.Null);
            Assert.That(Physics.Raycast(camera.transform.position, camera.transform.forward,
                out var hit, 2.4f), Is.True);
            Assert.That(hit.collider.gameObject.name, Is.EqualTo("Admin terminal"));
            Assert.That(GameObject.Find("Delivery"), Is.Null);
            Assert.IsFalse(showcase.activeInHierarchy);
            var seat=GameObject.Find("Lounge seat").GetComponent<BoxCollider>();
            Assert.Less(seat.bounds.max.z,-2f,"Keep the front of the chairs outside the aisle");
            foreach(string part in new[]{"modern_arm_chair_01_legs","modern_arm_chair_01_pillow","potted_plant_04"})
            {
                var furniture=GameObject.Find("Hall "+part);
                Assert.IsNotNull(furniture,part);
                var finish=furniture.GetComponent<Renderer>().sharedMaterial;
                Assert.IsNotNull(finish.GetTexture("_BaseMap"),part);
                Assert.IsNotNull(finish.GetTexture("_BumpMap"),part);
            }
            var game=camera.GetComponent<ClubGame>();
            var labels=GameObject.Find("Key legends").GetComponent<UIDocument>();
            Assert.AreEqual(87,labels.rootVisualElement.Query<Label>().ToList().Count);
            var keys=GameObject.Find("Keyboard 303842");
            Assert.AreSame(labels.panelSettings.targetTexture,keys.GetComponent<Renderer>().sharedMaterial.mainTexture);
            Assert.That(keys.GetComponent<Renderer>().bounds.size.x,Is.InRange(.34f,.36f));
            var doc=GameObject.Find("Reception screen").GetComponent<UIDocument>();
            var texture=doc.panelSettings.targetTexture;
            Assert.IsTrue(texture.IsCreated());
            Assert.AreEqual(new Vector2Int(1280,720),new Vector2Int(texture.width,texture.height));
            Assert.IsTrue(texture.useMipMap);
            var glass=GameObject.Find("Hall Terminal");
            Assert.AreSame(texture,glass.GetComponent<Renderer>().sharedMaterial.GetTexture("_EmissionMap"));
            Assert.AreEqual(4,glass.GetComponent<MeshFilter>().sharedMesh.vertexCount);
            var action=doc.rootVisualElement.Q<Label>("desk-action");
            StringAssert.Contains("Открыть",action.text);
            var masonry=GameObject.Find("Hall 676362").GetComponent<Renderer>().sharedMaterial;
            Assert.AreEqual("dark_brick_wall_diff_1k",masonry.GetTexture("_BaseMap").name);
            Assert.AreEqual("dark_brick_wall_nor_gl_1k",masonry.GetTexture("_BumpMap").name);
            Assert.AreEqual(1f/1.05f,masonry.GetTextureScale("_BaseMap").x,.001f);
            game.Act(0,false,false);
            var objective=root.Q<Label>("session-lines");
            StringAssert.Contains("S1",objective.text);
            StringAssert.Contains("$"+ClubState.Price,objective.text);
            StringAssert.Contains("стойки",objective.text);
            var prompt=root.Q("keys");
            Assert.AreEqual("E",prompt.Q<Label>(className:"key").text);
            Assert.AreEqual("Открыть каталог",((Label)prompt[1]).text);
            yield return Capture("Desk");
            StringAssert.Contains("0/0",root.Q<Label>("occupancy").text);
            game.Act(0,true,false);
            yield return WaitForDesk(game);
            StringAssert.Contains("Купить",root.Q<Button>("order").text);
            yield return null;
            yield return null;
            var buy=root.Q<Button>("order");
            var budget=root.Q<Button>("budget");
            Assert.AreSame(buy,root.focusController.focusedElement);
            StringAssert.Contains("D1",root.Q<Label>("section-summary").text);
            Assert.IsTrue(budget.enabledInHierarchy);
            Assert.AreEqual("$1200",root.Q<Label>("budget-price").text);
            StringAssert.Contains("$60",root.Q<Label>("budget-rate").text);
            StringAssert.Contains("$1900",root.Q<Label>("budget-status").text);
            Assert.That(budget.worldBound.y,Is.EqualTo(buy.worldBound.y).Within(1f));
            Assert.LessOrEqual(buy.worldBound.xMax,budget.worldBound.xMin);
            yield return Capture("Shop");
            Press(root,"S1-photo-1");
            yield return null;
            var left=root.Q<Image>("S1-preview");
            var right=root.Q<Image>("B1-preview");
            Assert.AreEqual("S11",left.image.name);
            Assert.AreEqual("B10",right.image.name);
            Assert.IsTrue(budget.enabledInHierarchy);
            Assert.AreEqual(3100,game.Current.money);
            Assert.Greater(left.worldBound.width,350);
            foreach(string model in new[]{"S1"})
            {
                var photo=root.Q<Image>(model+"-preview");
                float bottom=photo.worldBound.yMin-1;
                for(int i=0;i<3;i++)
                {
                    var button=root.Q<Button>(model+"-photo-"+i);
                    Assert.GreaterOrEqual(button.worldBound.xMin,photo.worldBound.xMax-1);
                    Assert.GreaterOrEqual(button.worldBound.yMin,bottom);
                    bottom=button.worldBound.yMax;
                }
                Assert.LessOrEqual(bottom,photo.worldBound.yMax+1);
            }
            yield return Capture("Gallery");
            Press(root,"order");
            Assert.AreEqual("S10",root.Q<Image>("product").image.name);
            Assert.AreEqual(3100,game.Current.money);
            Assert.AreEqual("$1100",root.Q<Label>("projected").text);
            StringAssert.Contains("Склад за стойкой",root.Q<Label>("delivery-info").text);
            StringAssert.Contains("$"+ClubState.Price,root.Q<Button>("pay").text);
            yield return null;
            yield return null;
            Assert.AreSame(root.Q<Button>("edit"),root.focusController.focusedElement);
            Assert.AreEqual(3100,game.Current.money);
            StringAssert.Contains("20",root.Q<Label>("break-even").text);
            yield return Capture("Basket");
            Press(root,"edit");
            Assert.AreEqual(Delivery.None,game.Current.delivery);
            Press(root,"back");
            Assert.AreEqual(3100,game.Current.money);
            game.Pause();
            yield return Capture("Pause");
            Press(root,"language");
            Press(root,"resume");
            StringAssert.Contains("Open",action.text);
            game.Act(0,false,false);
            StringAssert.Contains("front desk",objective.text);
            Assert.AreEqual("Open catalogue",((Label)prompt[1]).text);
            yield return Capture("DeskEN");
            game.Act(0,true,false);
            yield return WaitForDesk(game);
            StringAssert.Contains("Buy",root.Q<Button>("order").text);
            yield return Capture("ShopEN");
            Assert.AreEqual("Club report",root.Q<Button>("report").text);
            Press(root,"report");
            Assert.AreEqual("$0",root.Q<Label>("total").text);
            Assert.AreEqual("$3100",root.Q<Label>("available").text);
            Press(root,"back");
            Press(root,"back");
            Assert.AreEqual(Delivery.None,game.Current.delivery);
            game.Pause();
            Press(root,"language");
            Press(root,"resume");
            StringAssert.Contains("Открыть",action.text);
            if (System.IO.File.Exists("Logs/ClubShots.request"))
            {
                game.enabled=false;
                var motor=camera.GetComponentInParent<CharacterController>();
                Assert.AreEqual(1,Object.FindObjectsByType<CharacterController>().Length);
                Aim(camera,new Vector3(-1.17f,.02f,-2.03f),hit.collider.transform.position);
                game.Act(0,false,false);
                yield return Capture("Entrance");
                float darkest=1, brightest=0;
                // Sample a flat patch of the action strip as it crosses subpixels.
                // Isolate flicker from the expected perspective change of glyphs.
                var sample=new Texture2D(5,5,TextureFormat.RGB24,false);
                try
                {
                    for (int i=0;i<90;i++)
                    {
                        motor.Move(Vector3.left*.024f);
                        camera.transform.LookAt(hit.collider.transform.position);
                        Physics.Raycast(camera.transform.position,camera.transform.forward,out var focus,2.4f);
                        Assert.AreSame(hit.collider,focus.collider,
                            $"step {i} from {camera.transform.position} to {hit.collider.transform.position}, hit {focus.point}");
                        game.Act(0,false,false);
                        yield return null;
                        if (i%3==0 && !Application.isBatchMode)
                        {
                            yield return new WaitForEndOfFrame();
                            var p=camera.WorldToScreenPoint(new Vector3(-2.7f+.38f*(286/640f-1),1.29f-.38f*(567-360)/640f,-.687f));
                            sample.ReadPixels(new Rect(Mathf.Round(p.x)-2,Mathf.Round(p.y)-2,5,5),0,0,false);
                            float mean=0;
                            foreach(var pixel in sample.GetPixels32()) mean+=pixel.b/(255f*25); // The action strip is now blue.
                            darkest=Mathf.Min(darkest,mean);
                            brightest=Mathf.Max(brightest,mean);
                        }
                        if (i==24 || i==65 || i==89)
                            yield return Capture("Walk"+i);
                    }
                }
                finally { Object.Destroy(sample); }
                if (!Application.isBatchMode)
                {
                    Debug.Log($"Club walk 90 frames, action strip blue channel {darkest:F3} to {brightest:F3}");
                    Assert.Greater(darkest,.55f);
                    Assert.Less(brightest-darkest,.10f,"Terminal action strip flicker");
                }
                game.enabled=true;
            }
        }
    }
}
