using System.Reflection;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace ForgottenVillage.Tests {
    public sealed class VillagePlayerLocomotionTests {
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject root;
        VillagePlayer player;
        VillageGame game;
        VillageUI ui;
        HouseTransitions transitions;
        GravityProvider gravity;
        CharacterController xrController;
        MonoBehaviour[] providers;

        GameObject Child(string name, Transform parent = null) {
            var child = new GameObject(name);
            child.transform.SetParent(parent ? parent : root.transform, false);
            return child;
        }

        [SetUp]
        public void SetUp() {
            // Keep the fixture inactive: EditMode tests own the poses and explicitly
            // initialize VillagePlayer, without starting devices, game saves, or UI.
            root = new GameObject("Village player locomotion fixture");
            root.SetActive(false);
            game = Child("Game").AddComponent<VillageGame>();
            ui = Child("UI").AddComponent<VillageUI>();
            ui.game = game;
            var panelObject = new GameObject("Panel", typeof(RectTransform));
            panelObject.transform.SetParent(ui.transform, false);
            ui.panel = (RectTransform)panelObject.transform;
            ui.panel.gameObject.SetActive(false);
            game.ui = ui;
            transitions = game.gameObject.AddComponent<HouseTransitions>();
            transitions.game = game;
            game.transitions = transitions;

            var playerObject = Child("Player");
            player = playerObject.AddComponent<VillagePlayer>();
            player.game = game;
            game.player = player;
            player.body = playerObject.AddComponent<CharacterController>();
            player.desktopCamera = Child("Desktop Camera", player.transform).AddComponent<Camera>();
            player.xrRig = Child("XR Rig");
            player.origin = player.xrRig.AddComponent<XROrigin>();
            player.origin.Origin = player.xrRig;
            player.origin.Camera = Child("Tracked Camera", player.xrRig.transform).AddComponent<Camera>();
            player.origin.Camera.transform.localPosition = new Vector3(.35f, 1.72f, -.4f);
            xrController = player.xrRig.AddComponent<CharacterController>();
            xrController.height = 1.72f;
            xrController.center = Vector3.up * .86f;

            var locomotion = Child("Locomotion", player.xrRig.transform);
            var transformer = locomotion.AddComponent<XRBodyTransformer>();
            transformer.xrOrigin = player.origin;
            var mediator = locomotion.AddComponent<LocomotionMediator>();
            var move = locomotion.AddComponent<ContinuousMoveProvider>();
            var turn = locomotion.AddComponent<SnapTurnProvider>();
            var teleport = locomotion.AddComponent<TeleportationProvider>();
            gravity = locomotion.AddComponent<GravityProvider>();
            providers = new MonoBehaviour[] { move, turn, teleport, gravity };
            foreach (var provider in providers) ((LocomotionProvider)provider).mediator = mediator;

            player.forceDesktop = true;
            typeof(VillagePlayer).GetMethod("Awake", PrivateInstance).Invoke(player, null);
            typeof(VillagePlayer).GetProperty("IsVR").SetValue(player, true);
            player.body.enabled = false;
            game.playing = true;
        }

        [TearDown]
        public void TearDown() {
            if (root) Object.DestroyImmediate(root);
        }

        void AssertProvidersEnabled(bool expected) {
            foreach (var provider in providers)
                Assert.That(provider.enabled, Is.EqualTo(expected), provider.GetType().Name);
        }

        void SetBusy(bool value) {
            typeof(HouseTransitions).GetProperty("Busy").SetValue(transitions, value);
        }

        void SeedFalling() {
            // XRI exposes a reset API but no velocity setter. Seed only the hidden
            // accumulated velocity; exercise its public transformation as queued work.
            typeof(GravityProvider).GetField("m_CurrentFallVelocity", PrivateInstance)
                .SetValue(gravity, Vector3.down * 18f);
            gravity.transformation.motion = Vector3.down * .6f;
        }

        void AssertFallReset() {
            var velocity = (Vector3)typeof(GravityProvider)
                .GetField("m_CurrentFallVelocity", PrivateInstance).GetValue(gravity);
            Assert.That(velocity, Is.EqualTo(Vector3.zero), "Old room fall velocity");
            Assert.That(gravity.transformation.motion, Is.EqualTo(Vector3.zero), "Queued gravity movement");
        }

        [Test]
        public void ActivityLockStopsGravityAndManualLocomotion() {
            player.ActivityLocksMovement = true;
            player.RefreshLocomotion();
            AssertProvidersEnabled(false);
        }

        [Test]
        public void OpenMenuStopsGravityAndManualLocomotion() {
            ui.panel.gameObject.SetActive(true);
            player.RefreshLocomotion();
            AssertProvidersEnabled(false);
        }

        [Test]
        public void BusyTransitionStopsGravityAndManualLocomotion() {
            SetBusy(true);
            player.RefreshLocomotion();
            AssertProvidersEnabled(false);
        }

        [Test]
        public void BeforeGameplayStopsGravityAndManualLocomotion() {
            game.playing = false;
            player.RefreshLocomotion();
            AssertProvidersEnabled(false);
        }

        [Test]
        public void ClearingLastMovementLockRestoresLocomotion() {
            player.ActivityLocksMovement = true;
            SetBusy(true);
            player.RefreshLocomotion();
            AssertProvidersEnabled(false);

            player.ActivityLocksMovement = false;
            player.RefreshLocomotion();
            AssertProvidersEnabled(false);

            SetBusy(false);
            player.RefreshLocomotion();
            AssertProvidersEnabled(true);
        }

        [Test]
        public void DesktopRefreshLeavesInactiveXrConfigurationUntouched() {
            typeof(VillagePlayer).GetProperty("IsVR").SetValue(player, false);
            providers[0].enabled = false;
            game.playing = false;
            player.RefreshLocomotion();
            Assert.That(providers[0].enabled, Is.False);
            Assert.That(gravity.enabled, Is.True);
            Assert.That(player.xrRig.activeSelf, Is.False);
        }

        [Test]
        public void MovementLockClearsFallVelocityAndPreviouslyQueuedGravity() {
            SeedFalling();
            var queuedTransformation = gravity.transformation;
            var before = player.origin.transform.position;
            player.ActivityLocksMovement = true;
            player.RefreshLocomotion();
            AssertFallReset();
            // XRBodyTransformer retains references to queued transformations.
            // Applying that same instance after the lock must not move the rig.
            queuedTransformation.Apply(new XRMovableBody(player.origin, null));
            Assert.That(player.origin.transform.position, Is.EqualTo(before));
        }

        [Test]
        public void TeleportClearsFallVelocityAndPreviouslyQueuedGravity() {
            SeedFalling();
            var queuedTransformation = gravity.transformation;
            player.Teleport(new Vector3(12f, .15f, -9f), 90f);
            AssertFallReset();
            var destination = player.origin.transform.position;
            queuedTransformation.Apply(new XRMovableBody(player.origin, null));
            Assert.That(player.origin.transform.position, Is.EqualTo(destination));
            Assert.That(gravity.enabled, Is.True, "Normal gameplay continues after teleport");
        }

        [Test]
        public void TeleportHonoursActivityLockBeforeTheNextUpdate() {
            player.ActivityLocksMovement = true;
            player.Teleport(new Vector3(2f, .15f, 3f), 180f);
            AssertProvidersEnabled(false);
        }

        [Test]
        public void VrTeleportPreservesTrackedHeightAndHorizontalCameraOffset() {
            var trackedPose = player.origin.Camera.transform.localPosition;
            var destination = new Vector3(-6f, .15f, 8f);
            player.Teleport(destination, 135f);
            var camera = player.origin.Camera.transform;
            Assert.That(Vector3.Distance(camera.position, destination + Vector3.up * trackedPose.y),
                Is.LessThan(.0001f), "The tracked head is above the requested feet position");
            Assert.That(camera.localPosition, Is.EqualTo(trackedPose), "Physical room-scale pose stays intact");
            Assert.That(player.origin.transform.position.y, Is.EqualTo(destination.y).Within(.0001f));
        }

        [Test]
        public void VrTeleportRestoresEnabledCharacterController() {
            xrController.enabled = true;
            player.Teleport(new Vector3(1f, .15f, 2f), 45f);
            Assert.That(xrController.enabled, Is.True);
            Assert.That(player.body.enabled, Is.False, "Desktop body stays inactive in VR");
        }

        [Test]
        public void VrTeleportPreservesDisabledCharacterController() {
            xrController.enabled = false;
            player.Teleport(new Vector3(1f, .15f, 2f), 45f);
            Assert.That(xrController.enabled, Is.False);
            Assert.That(player.body.enabled, Is.False, "Desktop body stays inactive in VR");
        }
    }
}
