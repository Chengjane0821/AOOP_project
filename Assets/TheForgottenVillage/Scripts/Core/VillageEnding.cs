using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ForgottenVillage
{
    public sealed class VillageEnding : MonoBehaviour
    {
        internal const string BedroomSceneName = "Dollhouse Bedroom";
        const string BedName = "SM_LPI_Bed_Double_01.001";
        VillageGame game;
        GameObject bedroom;
        Material wallMaterial;
        Scene bedroomScene;
        Coroutine sequence;
        GameObject overlay;
        Camera view;
        Vector3 originalEye;
        Quaternion originalLook;
        bool loweringCamera;
        Image blackout;
        GameObject wakeDialogue;
        TextMeshProUGUI voice;
        public bool LocksInput { get; private set; }
        public bool IsPlaying => sequence != null;

        internal static bool HasBedroom(GameObject prefab) => prefab && prefab.transform.Find(BedName);

        public void Play(VillageGame owner, bool resume)
        {
            if (LocksInput) return;
            game = owner;
            if (!HasBedroom(game.endingBedroom))
            {
                game.ui.Show("Bedroom unavailable", "The furnished bedroom or its double bed is missing.");
                game.ui.Button("Return to Menu", game.ReturnFromEnding);
                return;
            }

            LocksInput = true;
            sequence = StartCoroutine(Sequence(resume));
        }

        IEnumerator Sequence(bool resume)
        {
            view = game.player.View;
            originalEye = view.transform.localPosition;
            originalLook = view.transform.localRotation;
            CreateOverlay(view);
            game.ui.HideForEnding();
            game.player.RefreshLocomotion();

            if (!resume)
            {
                loweringCamera = !game.player.IsVR;
                for (float elapsed = 0; elapsed < 1.8f; elapsed += Time.unscaledDeltaTime)
                {
                    float progress = Mathf.SmoothStep(0, 1, elapsed / 1.8f);
                    SetBlackout(progress);
                    if (loweringCamera)
                    {
                        view.transform.localPosition = originalEye + new Vector3(.12f, -1.2f, .1f) * progress;
                        view.transform.localRotation = originalLook * Quaternion.Euler(27 * progress, 0, 11 * progress);
                    }
                    yield return null;
                }
                SetBlackout(1);
                game.audioFeedback?.EnterBedroom();
                yield return new WaitForSecondsRealtime(.55f);
                voice.text = "Wake up...";
                wakeDialogue.SetActive(true);
                yield return new WaitForSecondsRealtime(.85f);
                voice.text = "Wake up...\nWake up.";
                yield return new WaitForSecondsRealtime(1.55f);
                wakeDialogue.SetActive(false);
            }

            RestoreDesktopCamera();
            if (game.transitions) yield return game.transitions.LeaveForEnding();
            game.audioFeedback?.EnterBedroom();
            WakeUp();
            for (float elapsed = 0; elapsed < 1.6f; elapsed += Time.unscaledDeltaTime)
            {
                float progress = Mathf.SmoothStep(0, 1, elapsed / 1.6f);
                SetBlackout(1 - progress);
                if (!game.player.IsVR)
                {
                    view.transform.localPosition = originalEye + Vector3.up * Mathf.Lerp(0, .16f, progress);
                    view.transform.localRotation = Quaternion.Euler(Mathf.Lerp(21, 12, progress), 0, 0);
                }
                yield return null;
            }
            RemoveOverlay();
            yield return new WaitForSecondsRealtime(3.2f);
            game.MarkEndingComplete();
            sequence = null;
            game.ui.Ending();
        }

        void WakeUp()
        {
            bedroomScene = SceneManager.CreateScene(BedroomSceneName);
            // The legacy one-scene village remains loaded, so stage the room clear of its geometry.
            Vector3 position = game.transitions ? Vector3.zero : new Vector3(0, 500, 0);
            bedroom = Instantiate(game.endingBedroom, position, Quaternion.identity);
            bedroom.name = "Ending Bedroom";
            SceneManager.MoveGameObjectToScene(bedroom, bedroomScene);
            SceneManager.SetActiveScene(bedroomScene);
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.45f, .39f, .34f);
            bedroom.transform.Find("SM_LPI_RoomCamAim")?.gameObject.SetActive(false);
            bedroom.transform.Find("SM_LPI_RoomCamEye_F72")?.gameObject.SetActive(false);
            CloseDollhouseCutaway();

            var bed = bedroom.transform.Find(BedName);
            Vector3 eye = bed.TransformPoint(new Vector3(0, game.player.IsVR ? 1.02f : .87f, .6f));
            game.player.PlaceEndingView(eye, 164, 21);
            loweringCamera = !game.player.IsVR;
            AddLight(new Vector3(-1.4f, 2.45f, -.25f), new Color(1f, .83f, .64f), 4f, 7f);
            AddLight(new Vector3(1.05f, 1.45f, 1.55f), new Color(1f, .67f, .39f), 1.2f, 4f);
        }

        void CloseDollhouseCutaway()
        {
            var shell = bedroom.transform.Find("SM_LPI_Room_Bedroom");
            if (!shell || !shell.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.sharedMaterial) return;

            // The show's open cutaway is behind the furnishings but directly ahead of the bed.
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Bedroom front wall";
            wall.transform.SetParent(bedroom.transform, false);
            wall.transform.localPosition = new Vector3(-.6f, 1.35f, -3.24f);
            wall.transform.localScale = new Vector3(5.6f, 2.7f, .12f);
            wallMaterial = new Material(renderer.sharedMaterial) { name = "Bedroom plaster" };
            wallMaterial.mainTexture = null;
            wallMaterial.color = new Color(.71f, .60f, .48f);
            wall.GetComponent<MeshRenderer>().sharedMaterial = wallMaterial;
        }

        void AddLight(Vector3 position, Color color, float intensity, float range)
        {
            var light = new GameObject("Bedroom light").AddComponent<Light>();
            light.transform.SetParent(bedroom.transform, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
        }

        void CreateOverlay(Camera view)
        {
            overlay = new GameObject("Ending Fade", typeof(RectTransform), typeof(Canvas));
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = view;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1100;
            overlay.transform.SetParent(view.transform, false);
            float distance = Mathf.Max(.6f, view.nearClipPlane + .15f);
            overlay.transform.localPosition = Vector3.forward * distance;
            overlay.transform.localScale = Vector3.one * (.001f * distance / .6f);
            ((RectTransform)overlay.transform).sizeDelta = new Vector2(6000, 6000);

            blackout = AddImage("Blackout", overlay.transform, new Vector2(6000, 6000), Color.black);
            var box = AddImage("Wake-up dialogue", overlay.transform, new Vector2(460, 142), new Color(.09f, .08f, .075f));
            wakeDialogue = box.gameObject;
            voice = VillageUI.Rect("Voice", box.transform, new Vector2(420, 108), Vector2.zero)
                .gameObject.AddComponent<TextMeshProUGUI>();
            voice.font = game.ui.font;
            if (game.ui.textMaterial) voice.fontSharedMaterial = game.ui.textMaterial;
            voice.fontSize = 39;
            voice.alignment = TextAlignmentOptions.Center;
            voice.color = new Color(1f, .91f, .77f);
            voice.raycastTarget = false;
            wakeDialogue.SetActive(false);
        }

        Image AddImage(string name, Transform parent, Vector2 size, Color color)
        {
            var image = VillageUI.Rect(name, parent, size, Vector2.zero).gameObject.AddComponent<Image>();
            image.material = game.ui.panelMaterial;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        void SetBlackout(float alpha) => blackout.color = new Color(0, 0, 0, alpha);

        void RestoreDesktopCamera()
        {
            if (!loweringCamera || !view) return;
            view.transform.SetLocalPositionAndRotation(originalEye, originalLook);
            loweringCamera = false;
        }

        void RemoveOverlay()
        {
            if (!overlay) return;
            overlay.SetActive(false);
            Destroy(overlay);
            overlay = null;
        }

        public IEnumerator Clear()
        {
            if (sequence != null)
                StopCoroutine(sequence);
            sequence = null;
            RemoveOverlay();
            RestoreDesktopCamera();
            if (bedroomScene.IsValid() && bedroomScene.isLoaded)
            {
                SceneManager.SetActiveScene(game.gameObject.scene);
                if (bedroom) bedroom.SetActive(false);
                yield return SceneManager.UnloadSceneAsync(bedroomScene);
            }

            if (wallMaterial) Destroy(wallMaterial);
            wallMaterial = null;
            bedroom = null;
            LocksInput = false;
        }
    }
}
