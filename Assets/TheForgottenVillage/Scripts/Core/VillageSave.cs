using System;
using System.Collections.Generic;
using System.Linq;

namespace ForgottenVillage {
    [Serializable]
    public class VillageSave {
        public const int CurrentVersion = 9;
        public int version = CurrentVersion;
        public bool simulation;
        public bool carpenterBridgeWon, carpenterMemoryRecovered;
        // Bridge victory is retained only to migrate older earned records.
        public bool carpenterArcadeWon;
        public int carpenterBestScore;
        public bool technicianGridWon, technicianMemoryRecovered;
        public bool clockRhythmWon, clockMemoryRecovered;
        public bool elderTennisWon, elderMemoryRecovered;
        public bool alchemistDreamWon, alchemistMemoryRecovered, alchemistEvidenceInspected;
        public bool elder, photograph, faultyTest, fixedTest, timingViolation, ended;
        public bool[] clues = new bool[5];
        public bool[] puzzleSolved = new bool[5];
        public ObjectEvidence[] objects = new ObjectEvidence[5];
        public bool[] evidence = new bool[4];
        public List<string> inventory = new List<string>();
        public bool ObjectVerified(int id) => id >= 0 && id < 5 && objects != null &&
            objects.Length == 5 && objects[id] != null && objects[id].simulated == simulation && objects[id].ValidFor(id);
        public bool CanInvestigate(int id) {
            if (!elder || puzzleSolved == null || id < 0 || id >= 5 ||
                id >= puzzleSolved.Length || !puzzleSolved[id]) return false;
            switch (id) {
                case 0: return elderTennisWon && elderMemoryRecovered && photograph;
                case 1: return alchemistDreamWon && alchemistMemoryRecovered && alchemistEvidenceInspected;
                case 2: return carpenterArcadeWon && carpenterMemoryRecovered;
                case 3: return technicianGridWon;
                case 4: return clockRhythmWon && clockMemoryRecovered;
                default: return false;
            }
        }
        public bool CanClaim(int id) => CanInvestigate(id) && ObjectVerified(id) &&
            (id != 3 || technicianMemoryRecovered);
        public bool Unlocked => clues != null && clues.Length == 5 &&
            Enumerable.Range(0, 5).All(i => clues[i] && CanClaim(i));
        public bool Authorized => Unlocked && faultyTest && fixedTest && evidence != null &&
            evidence.Length == 4 && evidence.All(x => x);
        public bool PhysicalChestAuthorized => Authorized && Enumerable.Range(0, 5).All(i => ObjectVerified(i) && !objects[i].simulated);
        public void Normalize() {
            if (inventory == null) inventory = new List<string>();
            inventory = inventory.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
            if (clues == null || clues.Length != 5) clues = new bool[5];
            if (puzzleSolved == null || puzzleSolved.Length != 5) puzzleSolved = new bool[5];
            if (objects == null || objects.Length != 5) objects = new ObjectEvidence[5];
            if (evidence == null || evidence.Length != 4) evidence = new bool[4];
            if (version < 2) {
                // Keep completed engineering work; never invent camera evidence.
                for (int i = 0; i < 5; i++) puzzleSolved[i] |= clues[i];
                clues = new bool[5]; objects = new ObjectEvidence[5]; ended = false; version = 2;
            }
            if (version < 3) {
                // Retain an already earned Elder clue; an unfinished divider is not a tennis victory.
                elderTennisWon = elderMemoryRecovered = clues[0];
                photograph = clues[0]; puzzleSolved[0] = clues[0];
                inventory.Remove("The Forgotten Person / Damaged Circuit Notes");
                if (clues[0] && !inventory.Contains(VillageGame.Clues[0])) inventory.Add(VillageGame.Clues[0]);
                version = 3;
            }
            if (version < 4) {
                // Preserve an already-earned record, not incomplete RC measurements.
                alchemistDreamWon = alchemistMemoryRecovered = alchemistEvidenceInspected = clues[1];
                puzzleSolved[1] = clues[1]; version = 4;
            }
            if (version < 5) {
                // Preserve a fully earned fifth clue, never unfinished timing work.
                clockRhythmWon = clockMemoryRecovered = clues[4] && puzzleSolved[4] && ObjectVerified(4);
                puzzleSolved[4] = clockRhythmWon;
                version = 5;
            }
            if (version < 6) {
                technicianGridWon = technicianMemoryRecovered = clues[3] && puzzleSolved[3] && ObjectVerified(3) && faultyTest && fixedTest;
                puzzleSolved[3] = technicianGridWon;
                version = 6;
            }
            if(version<7){
                carpenterBridgeWon=carpenterMemoryRecovered=clues[2]&&puzzleSolved[2]&&ObjectVerified(2);
                puzzleSolved[2]=carpenterBridgeWon;version=7;
            }
            if (version < 8) {
                // Keep fully earned mouse records; incomplete bridge trials must play the new activity.
                carpenterArcadeWon = clues[2] && puzzleSolved[2] && carpenterBridgeWon &&
                    carpenterMemoryRecovered && ObjectVerified(2);
                carpenterMemoryRecovered = puzzleSolved[2] = carpenterArcadeWon;
                carpenterBestScore = 0;
                version = 8;
            }
            if (version < 9) {
                // Old first/second clues lacked object evidence: require the actual new scans.
                inventory.Remove("Analog Front-End Record");
                version = 9;
            }
            carpenterBestScore = Math.Max(0, carpenterBestScore);
            for (int i = 0; i < 5; i++) {
                if (!CanClaim(i)) { clues[i] = false; inventory.Remove(VillageGame.Clues[i]); }
                else if (clues[i] && !inventory.Contains(VillageGame.Clues[i])) inventory.Add(VillageGame.Clues[i]);
            }
            if (!Authorized) ended = false;
        }
    }
}
