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
