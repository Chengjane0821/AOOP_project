using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForgottenVillage
{
    public sealed class EndingDemoLauncher : MonoBehaviour
    {
        public static bool Active { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetMode() => Active = false;

        void Awake()
        {
            Active = true;
            SceneManager.LoadSceneAsync("rpgpp_lt_scene_1.0", LoadSceneMode.Single);
        }

        internal static VillageSave CreateProgress()
        {
            var state = new VillageSave
            {
                simulation = true,
                elder = true,
                photograph = true,
                elderTennisWon = true,
                elderMemoryRecovered = true,
                alchemistDreamWon = true,
                alchemistMemoryRecovered = true,
                alchemistEvidenceInspected = true,
                carpenterArcadeWon = true,
                carpenterMemoryRecovered = true,
                technicianGridWon = true,
                technicianMemoryRecovered = true,
                clockRhythmWon = true,
                clockMemoryRecovered = true,
                faultyTest = true,
                fixedTest = true
            };
            for (int index = 0; index < state.clues.Length; index++)
            {
                state.clues[index] = state.puzzleSolved[index] = true;
                state.objects[index] = new ObjectEvidence
                {
                    requestId = Guid.NewGuid().ToString("N"),
                    objectName = ObjectQuests.Categories[index],
                    capturedUtc = DateTimeOffset.UtcNow.ToString("O"),
                    confidence = 1,
                    frames = ObjectQuests.MinimumFrames,
                    simulated = true,
                    snapshot = ""
                };
            }
            // The demonstration begins after the investigation, with the seal ready to open.
            for (int index = 0; index < state.evidence.Length; index++)
                state.evidence[index] = true;
            state.Normalize();
            return state;
        }
    }
}
