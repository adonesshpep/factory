namespace neotonic.Models.HR
{
    public static class EvaluationScoring
    {
        // 8-10 good, 5-7 average, 1-4 weak
        public static CriterionRating RatingOf(int score) =>
            score >= 8 ? CriterionRating.Good
            : score >= 5 ? CriterionRating.Average
            : CriterionRating.Weak;

        // Each warning removes 10% of the total, each reward adds 10% of the total.
        // Kept between 0 and 100 so it always falls inside the result table.
        public static decimal FinalScore(int total, int warnings, int rewards)
        {
            var adjusted = total * (1m + 0.10m * (rewards - warnings));
            return Math.Clamp(Math.Round(adjusted, 2), 0m, 100m);
        }

        // 91-100 excellent, 71-90 good, 41-70 average, otherwise unacceptable
        public static EvaluationResult ResultOf(decimal finalScore) =>
            finalScore >= 91 ? EvaluationResult.Excellent
            : finalScore >= 71 ? EvaluationResult.Good
            : finalScore >= 41 ? EvaluationResult.Average
            : EvaluationResult.Unacceptable;
    }
}