using System;

namespace ForgottenVillage {
[Serializable]
public sealed class TennisRules {
 public const int Goal = 10;
 public const int Chances = 3;
 public enum Phase { Idle, Countdown, Rally, Won, Lost }
 public Phase phase;
 public int hits, remaining = Chances;
 public void BeginMatch() {
  hits = 0;
  remaining = Chances;
  phase = Phase.Countdown;
 }
 public void BeginRally() {
  if (phase == Phase.Countdown) phase = Phase.Rally;
 }
 public void PlayerHit() {
  if (phase == Phase.Rally && ++hits == Goal) phase = Phase.Won;
 }
 public void EndRally(bool playerMissed) {
  if (phase != Phase.Rally) return;
  phase = playerMissed && --remaining == 0 ? Phase.Lost : Phase.Countdown;
 }
}
}
