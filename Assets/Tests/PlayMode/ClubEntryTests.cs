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
        static void Press(VisualElement root, string id)
        {
            var button = root.Q<Button>(id);
            Assert.That(button, Is.Not.Null, id);
            Assert.That(button.enabledInHierarchy, Is.True, id);
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        static void Aim(Camera camera, Vector3 feet, Vector3 target)
        {
            var motor = camera.GetComponentInParent<CharacterController>();
            motor.enabled = false;
            motor.transform.position = feet;
            motor.enabled = true;
            camera.transform.LookAt(target);
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator OrderInstallAndServe()
        {
            yield return SceneManager.LoadSceneAsync("Club");
            yield return null;
            var camera = Camera.main;
            var game = camera.GetComponent<ClubGame>();
            var root = game.GetComponent<UIDocument>().rootVisualElement;
            game.slot = System.IO.Path.Combine(Application.temporaryCachePath,
                "club-test-" + System.Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                Press(root, "new");
                game.Act(0,true,false);
                Press(root, "order");
                Assert.AreEqual(3000,game.Current.money);
                Assert.AreEqual(Delivery.InTransit,game.Current.delivery);
                game.Act(3.1f,false,false);
                Assert.AreEqual(Delivery.Box,game.Current.delivery);
                Aim(camera,new Vector3(-1.15f,.03f,1),GameObject.Find("Delivery").transform.position);
                game.Act(0,true,false);
                Assert.AreEqual(Delivery.Kit,game.Current.delivery);
                Aim(camera,new Vector3(-1,.03f,-1),new Vector3(1,0,.5f));
                game.Act(0,false,true);
                Assert.AreEqual(1,game.Current.stations.Count);
                var flow = Object.FindAnyObjectByType<VisitorFlow>();
                for (int n=0;n<100 && !game.Current.IsBusy(0);n++) flow.Tick(.05f);
                Assert.AreEqual(3100,game.Current.money);
                Assert.AreEqual(VisitStage.Walking,game.Current.visits[0].stage);
                var actor = GameObject.Find("Visitor").transform;
                var desk = actor.position;
                flow.Tick(.2f);
                Assert.AreNotEqual(desk,actor.position);
                for (int n=0;n<160 && game.Current.visits[0].stage == VisitStage.Walking;n++) flow.Tick(.05f);
                Assert.AreEqual(VisitStage.Driving,game.Current.visits[0].stage);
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
            }
            finally
            {
                System.IO.File.Delete(game.slot);
            }
        }

        [UnityTest]
        public IEnumerator TitleToReception()
        {
            yield return SceneManager.LoadSceneAsync("Club");
            yield return null;
            var camera = Camera.main;
            var root = camera.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(Time.timeScale, Is.Zero);
            Press(root,"new");
            yield return null;
            if (root.Q<Button>("confirm") != null) Press(root,"confirm");
            yield return null;
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(camera.GetComponentInParent<CharacterController>(), Is.Not.Null);
            Assert.That(Physics.Raycast(camera.transform.position, camera.transform.forward,
                out var hit, 2.4f), Is.True);
            Assert.That(hit.collider.gameObject.name, Is.EqualTo("Admin terminal"));
            Assert.That(GameObject.Find("Delivery"), Is.Null);
        }
    }
}
