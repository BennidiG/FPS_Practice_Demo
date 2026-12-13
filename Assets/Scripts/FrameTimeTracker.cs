using System.Collections.Generic;
using UnityEngine;

namespace FpsPractice
{
    public sealed class FrameTimeTracker
    {
        private const int WindowSize = 240;
        private readonly List<float> samples = new List<float>(WindowSize);
        private int nextIndex;
        private int framesOver16Ms;
        private int framesOver33Ms;

        public int SampleCount { get { return samples.Count; } }
        public int FramesOver16Ms { get { return framesOver16Ms; } }
        public int FramesOver33Ms { get { return framesOver33Ms; } }

        public void AddSample(float milliseconds)
        {
            if (!GameSettings.IsFinite(milliseconds) || milliseconds <= 0f || milliseconds > 1000f) return;
            if (samples.Count < WindowSize) samples.Add(milliseconds);
            else samples[nextIndex] = milliseconds;
            nextIndex = (nextIndex + 1) % WindowSize;
            if (milliseconds > 16.667f) framesOver16Ms++;
            if (milliseconds > 33.333f) framesOver33Ms++;
        }

        public float GetPercentile(float percentile)
        {
            return TrainingAnalytics.Percentile(samples, percentile);
        }

        public float GetWorst()
        {
            return TrainingAnalytics.Percentile(samples, 1f);
        }

        public float GetAverage()
        {
            if (samples.Count == 0) return 0f;
            float total = 0f;
            for (int i = 0; i < samples.Count; i++) total += samples[i];
            return total / samples.Count;
        }

        public void Reset()
        {
            samples.Clear();
            nextIndex = 0;
            framesOver16Ms = 0;
            framesOver33Ms = 0;
        }
    }
}
