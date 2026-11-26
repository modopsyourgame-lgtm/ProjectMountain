using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ProjectMountain.Tests
{
    public sealed class InteractionTests
    {
        [UnityTest]
        public IEnumerator KeyboardOpensShopAndCodexAndShopPurchaseUsesButton()
        {
            yield return SceneManager.LoadSceneAsync("ProjectMountain");
            yield return null;
            var game = Object.FindFirstObjectByType<MountainGame>();
            var player = game.Terrain.View.transform.parent;
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.position = new Vector3(game.Balance.shopPosition.x, .1f, game.Balance.shopPosition.z - 3);
            body.enabled = true;
            player.rotation = Quaternion.identity;
            Physics.SyncTransforms();
            yield return null;
            Camera view = game.Terrain.View;
            Assert.That(Physics.Raycast(view.transform.position, view.transform.forward, out var hit, game.Balance.interactionRange), Is.True);
            Assert.That(hit.collider.name, Is.EqualTo("Shop"));
            game.UseCheat(DebugCheat.Money);
            bool runInBackground = Application.runInBackground;
            var inputSettings = InputSystem.settings;
            var originalBackground = inputSettings.backgroundBehavior;
            var originalEditorRouting = inputSettings.editorInputBehaviorInPlayMode;
            Application.runInBackground = true;
            inputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            inputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                yield return null;
                var shop = GameObject.Find("ShopWindow");
                Assert.That(shop, Is.Not.Null, $"Injected E isPressed={keyboard.eKey.isPressed}, current={Keyboard.current == keyboard}, focus={Application.isFocused}.");
                Assert.That(EventSystem.current.currentInputModule, Is.Not.Null);
                var buy = shop.transform.Find("Panel/OfferShovel/Buy").GetComponent<Button>();
                Assert.That(buy.IsInteractable(), Is.True);
                buy.onClick.Invoke();
                Assert.That(game.Inventory.Owns(ToolKind.Shovel), Is.True);
                Assert.That(buy.IsInteractable(), Is.False);

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
                yield return null;
                Assert.That(shop.activeInHierarchy, Is.False);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
                yield return null;
                yield return null;
                Assert.That(GameObject.Find("CodexWindow"), Is.Not.Null);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                inputSettings.backgroundBehavior = originalBackground;
                inputSettings.editorInputBehaviorInPlayMode = originalEditorRouting;
                Application.runInBackground = runInBackground;
            }
        }
    }
}
