using System;
using UnityEngine;

namespace Aurora
{
    [CreateAssetMenu(menuName = "Aurora/Haptic patterns")]
    public sealed class PulsePalette : ScriptableObject
    {
        [Serializable]
        public sealed class Pattern
        {
            public string eventId;
            public bool portalTemplate;
            [Range(100, 800)] public int milliseconds = 140;
            [Range(0, 100)] public int strength = 40;
            [Tooltip("TacSuit Pro motor indexes, 0 to 31")]
            public int[] motors = Array.Empty<int>();
        }

        public Pattern[] patterns =
        {
            new() { eventId = "aurora_launch", portalTemplate = true, milliseconds = 440, strength = 45,
                motors = new[] {21, 22, 25, 26, 29, 30} },
            new() { eventId = "aurora_boost", milliseconds = 320, strength = 62,
                motors = new[] {20, 23, 24, 27, 28, 31} },
            new() { eventId = "aurora_brake", milliseconds = 230, strength = 48,
                motors = new[] {0, 1, 2, 3, 5, 6} },
            new() { eventId = "aurora_bank_left", strength = 38,
                motors = new[] {4, 8, 12, 20, 24, 28} },
            new() { eventId = "aurora_bank_right", strength = 38,
                motors = new[] {7, 11, 15, 23, 27, 31} },
            new() { eventId = "aurora_turbulence", portalTemplate = true, milliseconds = 380, strength = 52,
                motors = new[] {0, 3, 5, 10, 12, 15, 16, 23, 24, 31} },
            new() { eventId = "aurora_impact", milliseconds = 240, strength = 74,
                motors = new[] {0, 1, 2, 3, 4, 7, 8, 11, 16, 19, 20, 23} },
            new() { eventId = "aurora_core", milliseconds = 140, strength = 48,
                motors = new[] {5, 6, 9, 10} },
            new() { eventId = "aurora_miss", milliseconds = 150, strength = 25,
                motors = new[] {12, 13, 14, 15} },
            new() { eventId = "aurora_dock", milliseconds = 360, strength = 52,
                motors = new[] {1, 2, 5, 6, 9, 10, 13, 14} }
        };
    }
}
