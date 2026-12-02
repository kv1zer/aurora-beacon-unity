using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Aurora
{
    internal sealed class BhapticsSuit : IDisposable
    {
        readonly PulsePalette palette = Resources.Load<PulsePalette>("Aurora/Pulse Palette");
        bool started;

        public void Connect()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (started || !palette) return;
            var id = Environment.GetEnvironmentVariable("AURORA_BHAPTICS_APP_ID");
            var key = Environment.GetEnvironmentVariable("AURORA_BHAPTICS_API_KEY");
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(key)) return;
            try
            {
                started = Native.Start(key, id, "");
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
            {
                Debug.LogWarning("bHaptics SDK is unavailable: " + ex.Message);
            }
#endif
        }

        public void Play(Pulse pulse)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (!started || !Native.Connected()) return;
            var index = (int)pulse;
            if (index >= palette.patterns.Length) return;
            var pattern = palette.patterns[index];
            var request = 8600 + index;
            if (pattern.portalTemplate && Native.PlayEvent(pattern.eventId, request, .65f, 1f, 0, 0) >= 0)
                return;

            var force = new int[32];
            foreach (var motor in pattern.motors)
                if (motor >= 0 && motor < force.Length) force[motor] = pattern.strength;
            Native.PlayMotors(request, 0, pattern.milliseconds, force, force.Length);
#endif
        }

        public void Stop()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (started && Native.Connected()) Native.StopAll();
#endif
        }

        public void Dispose()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (!started) return;
            Stop();
            Native.Shutdown();
            started = false;
#endif
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        static class Native
        {
            const string Library = "bhaptics_library";

            [DllImport(Library, EntryPoint = "registryAndInit", CallingConvention = CallingConvention.Cdecl)]
            [return: MarshalAs(UnmanagedType.I1)]
            internal static extern bool Start(string key, string id, string initialData);

            [DllImport(Library, EntryPoint = "wsIsConnected", CallingConvention = CallingConvention.Cdecl)]
            [return: MarshalAs(UnmanagedType.I1)]
            internal static extern bool Connected();

            [DllImport(Library, EntryPoint = "playParam", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int PlayEvent(string name, int request, float intensity, float length, float angle, float offset);

            [DllImport(Library, EntryPoint = "playDot", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int PlayMotors(int request, int position, int milliseconds, int[] motors, int count);

            [DllImport(Library, EntryPoint = "stopAll", CallingConvention = CallingConvention.Cdecl)]
            [return: MarshalAs(UnmanagedType.I1)]
            internal static extern bool StopAll();

            [DllImport(Library, EntryPoint = "bHapticsShutdown", CallingConvention = CallingConvention.Cdecl)]
            internal static extern void Shutdown();
        }
#endif
    }
}
