using UnityEngine;

namespace FpsPractice
{
    public static class GameSettings
    {
        public const float DefaultMovementSpeed = 8f;
        public const float MinimumMovementSpeed = 1f;
        public const float MaximumMovementSpeed = 20f;

        public static float SanitizeMovementSpeed(float value)
        {
            return Sanitize(value, DefaultMovementSpeed, MinimumMovementSpeed, MaximumMovementSpeed);
        }

        public static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static float Sanitize(float value, float fallback, float minimum, float maximum)
        {
            return IsFinite(value) ? Mathf.Clamp(value, minimum, maximum) : fallback;
        }
    }
}
