using System.Collections.Generic;

namespace FpsPractice
{
    public sealed class TrainingWeaponStats
    {
        private readonly int[] distanceShots = new int[3];
        private readonly int[] distanceHits = new int[3];
        private readonly List<float> reactionTimes = new List<float>();
        private readonly List<float> killTimes = new List<float>();

        public string WeaponName { get; private set; }
        public int Shots { get; private set; }
        public int Hits { get; private set; }
        public int Kills { get; private set; }
        public float Accuracy { get { return Shots == 0 ? 0f : (float)Hits / Shots; } }
        public float ReactionMedian { get { return TrainingAnalytics.Percentile(reactionTimes, 0.5f); } }
        public float TtkMedian { get { return TrainingAnalytics.Percentile(killTimes, 0.5f); } }

        public TrainingWeaponStats(string weaponName)
        {
            WeaponName = string.IsNullOrEmpty(weaponName) ? "Unknown" : weaponName;
        }

        public void RecordMiss(float distance)
        {
            Shots++;
            AddDistance(distance, false);
        }

        public void RecordHit(TargetHitResult result, float secondsSinceSpawn, float distance)
        {
            Shots++;
            Hits++;
            if (result.Killed) Kills++;
            AddDistance(distance, true);
            if (result.FirstHit) reactionTimes.Add(secondsSinceSpawn * 1000f);
            if (result.Killed) killTimes.Add(secondsSinceSpawn * 1000f);
        }

        public float GetDistanceAccuracy(int bucket)
        {
            return bucket < 0 || bucket >= distanceShots.Length || distanceShots[bucket] == 0
                ? 0f : (float)distanceHits[bucket] / distanceShots[bucket];
        }

        public int GetDistanceShots(int bucket)
        {
            return bucket >= 0 && bucket < distanceShots.Length ? distanceShots[bucket] : 0;
        }

        private void AddDistance(float distance, bool hit)
        {
            if (distance < 0f) return;
            int bucket = distance < 10f ? 0 : distance < 25f ? 1 : 2;
            distanceShots[bucket]++;
            if (hit) distanceHits[bucket]++;
        }
    }
}
