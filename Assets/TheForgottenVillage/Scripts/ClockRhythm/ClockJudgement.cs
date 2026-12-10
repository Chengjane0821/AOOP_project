using System;

namespace ForgottenVillage {
    public enum ClockHit { Miss, Good, Perfect }

    // Pure timing rules: shared by live input and deterministic checks.
    public static class ClockJudgement {
        public const double PerfectWindow = .16;
        public const double GoodWindow = .34;
        public const double PreviewSeconds = 2.6;
        public static ClockHit Judge(double error) {
            double distance = Math.Abs(error);
            return distance <= PerfectWindow ? ClockHit.Perfect :
                distance <= GoodWindow ? ClockHit.Good : ClockHit.Miss;
        }
        public static bool Passed(int hits, int total) => total >= ClockChart.RequiredHits && hits >= ClockChart.RequiredHits;
    }
}
