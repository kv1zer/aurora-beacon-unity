using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using UnityEditor;
using UnityEngine;

namespace Aurora.Editor
{
    internal static class AuroraChecks
    {
        static int count;

        [MenuItem("Aurora/Run checks")]
        public static void Run()
        {
            count = 0;
            Require(System.Linq.Enumerable.Count(FlightModel.Route, gate => gate.Kind == GateType.Debris) == 12, "Twelve meteor hazards in the flight path");
            CheckFlight();
            CheckStation();
            CheckCapsule();
            CheckAssets();
            Debug.Log($"AURORA CHECKS PASSED: {count}");
        }

        static void CheckFlight()
        {
            var flight = new FlightModel();
            var events = new HashSet<Pulse>();
            flight.Feedback += item => events.Add(item);
            flight.Start();
            for (var i = 0; i < 11000 && !flight.Done; i++)
            {
                var gate = FlightModel.Route[flight.Next];
                var target = gate.Kind == GateType.Debris ? new Vector2(-12 * Mathf.Sign(gate.Center.x + .01f), 5) : (Vector2)gate.Center;
                var delta = target - (Vector2)flight.Position;
                var boost = flight.Next == 1 && delta.magnitude < 3;
                var brake = gate.Kind == GateType.Dock && gate.Center.z - flight.Position.z < 35;
                flight.Step(.02f, delta * .35f, boost, brake);
                if (Mathf.Abs(flight.Motion.x) > 5.001f || Mathf.Abs(flight.Motion.y) > 7.001f)
                    throw new Exception("Motion overshoot");
            }

            Require(flight.Done && flight.Success, "Assisted route reaches docking");
            Require(flight.Cores == FlightModel.RequiredCores, "Objective shows 3/3");
            Require(flight.BonusCores > 0 && flight.CollectedCores == flight.Cores + flight.BonusCores, "Additional cores go into reserve");
            Require(flight.Elapsed >= 80, "Cruise with maneuvering lasts at least 80 seconds");
            Require(FlightModel.GatePosition(FlightModel.Route[5], 5) != FlightModel.GatePosition(FlightModel.Route[5], 7),
                "Late debris moves across the route");
            Require(flight.Hull == 2, "Debris can be avoided");
            Require(flight.Speed <= 15, "Brake before docking");
            Require(events.Contains(Pulse.Turbulence) && events.Contains(Pulse.Dock), "Storm and dock cues");
            Require(events.Contains(Pulse.Boost) && events.Contains(Pulse.Brake), "Throttle cues");
            Require(events.Contains(Pulse.BankLeft) && events.Contains(Pulse.BankRight), "Directional cues");
            var stopped = flight.Position;
            flight.Step(.02f, Vector2.one, true, false);
            Require(stopped == flight.Position, "Completed mission stops moving");

            events.Clear();
            flight.Start();
            Require(flight.Next == 0 && flight.Cores == 0 && flight.BonusCores == 0 && flight.Hull == 2, "Restart resets mission and reserve");
            for (var i = 0; i < 11000 && !flight.Done; i++)
            {
                var gate = FlightModel.Route[flight.Next];
                var arrival = flight.Elapsed + (gate.Center.z - flight.Position.z) / flight.Speed;
                var target = gate.Kind == GateType.Debris ? (Vector2)FlightModel.GatePosition(gate, arrival) : Vector2.one * 7;
                flight.Step(.02f, (target - (Vector2)flight.Position) * .5f, false, false);
            }

            Require(flight.Done && !flight.Success && flight.Hull == 0, "Hull failure ends the mission");
            Require(events.Contains(Pulse.Impact) && events.Contains(Pulse.Miss) &&
                events.Contains(Pulse.Launch), "Impact, missed module and restart cues");
        }

        static void CheckStation()
        {
            var story = new StationStory();
            Require(!story.Use(StationTask.Locker).accepted, "Station requires opening the airlock");
            Require(story.Use(StationTask.Airlock).accepted && story.Boarded, "Airlock opens");
            Require(!story.Use(StationTask.Socket).accepted, "Socket needs a replacement cell");
            Require(!story.Use(StationTask.ReturnValve).accepted, "Cooling needs power");
            Require(story.Use(StationTask.LogOne).accepted && !story.Powered, "Reading the log leaves repairs untouched");
            Require(story.Use(StationTask.Locker).accepted && story.CarryingCell, "Spare cell can be carried");
            Require(!story.Use(StationTask.Locker).accepted, "No duplicate spare cell");
            Require(story.Use(StationTask.Socket).accepted && story.Powered && !story.CarryingCell, "Power consumes the spare");
            Require(story.Use(StationTask.ReturnValve).accepted && story.CoolingStep == 1, "Return valve starts the cooling procedure");
            Require(!story.Use(StationTask.Pump).accepted && story.CoolingStep == 0, "Incorrect order resets the sequence");
            Require(story.Use(StationTask.ReturnValve).accepted && story.Use(StationTask.IntakeValve).accepted &&
                story.Use(StationTask.Pump).accepted && story.Cooled, "Correct sequence restores cooling");
            Require(!story.Use(StationTask.Transmit).accepted, "Transmission needs the correct frequency");
            for (var i = 0; i < 3; i++) Require(story.Use(StationTask.Dial).accepted, "Tuning dial responds");
            Require(story.Frequency == StationStory.TargetFrequency, "Tuning reaches the rescue channel");
            Require(story.Use(StationTask.Transmit).accepted && story.Contacted && !story.Done, "Crew call opens the final act");
            Require(!story.Use(StationTask.InnerRoute).accepted, "Route transmission needs a survey");
            Require(story.Use(StationTask.Survey).accepted, "Observatory card is ready");
            Require(story.Use(StationTask.OuterRoute).accepted && story.Done && story.ChoseOuterRoute, "Outer route rescues the crew");
            var inner = new StationStory();
            foreach (var task in new[] { StationTask.Airlock, StationTask.Locker, StationTask.Socket, StationTask.ReturnValve,
                StationTask.IntakeValve, StationTask.Pump, StationTask.Dial, StationTask.Dial, StationTask.Dial,
                StationTask.Transmit, StationTask.Survey, StationTask.InnerRoute })
                Require(inner.Use(task).accepted, $"Inner route: {task}");
            Require(inner.Done && !inner.ChoseOuterRoute, "Inner route has its own ending");
            Require(!story.Use(StationTask.Dial).accepted && !story.Use(StationTask.Transmit).accepted,
                "Completed chapter holds final state");
        }

        static void CheckCapsule()
        {
            using var listener = new UdpClient(0);
            listener.Client.ReceiveTimeout = 1500;
            var endpoint = (IPEndPoint)listener.Client.LocalEndPoint;
            using var link = new CapsuleLink();
            Require(!link.Open("bad address", 6065), "Invalid host rejected");
            Require(link.Open("127.0.0.1", endpoint.Port), "UDP sender opens");
            ReadPacket(Vector2.zero);
            link.Tick(1, new Vector2(-4.2f, 6.5f));
            ReadPacket(new Vector2(-4.2f, 6.5f));
            link.Tick(2, new Vector2(float.NaN, 900));
            ReadPacket(new Vector2(0, 7));
            link.Dispose();
            ReadPacket(Vector2.zero);
            Require(!link.Active, "UDP sender shuts down");

            void ReadPacket(Vector2 expected)
            {
                IPEndPoint source = null;
                var packet = listener.Receive(ref source);
                Require(packet.Length == 33 && packet[0] == 255 && packet[1] == 33 &&
                    packet[2] == 12 && packet[3] == 3, "Futurift UDP header");
                var body = new List<byte>();
                var index = 4;
                for (; packet[index] != 254; index++)
                {
                    var value = packet[index];
                    if (value == 253) value = (byte)(packet[++index] + 253);
                    body.Add(value);
                }
                Require(body.Count == 14, "Frame length after unescaping");
                var bytes = body.ToArray();
                var actual = new Vector2(BitConverter.ToSingle(bytes, 0), BitConverter.ToSingle(bytes, 4));
                Require(actual == expected, $"Decoded motion {expected}");
                var crc = (ushort)58005;
                foreach (var b in new[] {packet[1], packet[2], packet[3]}) Feed(b);
                for (var i = 0; i < 12; i++) Feed(bytes[i]);
                Require(crc == BitConverter.ToUInt16(bytes, 12), "Frame CRC matches");

                void Feed(byte value)
                {
                    crc ^= (ushort)(value << 8);
                    for (var bit = 0; bit < 8; bit++)
                        crc = (ushort)((crc << 1) ^ ((crc & 0x8000) != 0 ? 0x1021 : 0));
                }
            }
        }

        static void CheckAssets()
        {
            var props = Resources.LoadAll<GameObject>("Aurora");
            var clips = Resources.LoadAll<AudioClip>("Aurora/sci-fi-sounds");
            var interfaceClips = Resources.LoadAll<AudioClip>("Aurora/interface-sounds");
            Require(props.Length >= 108 && clips.Length + interfaceClips.Length == 15, "At least 108 models and 15 sounds imported");
            Require(Resources.LoadAll<GameObject>("Aurora/quaternius-ultimate-space").Length == 21, "Quaternius survey and station collection");
            Require(Resources.LoadAll<GameObject>("Aurora/poly-haven-lunar").Length == 7, "Poly Haven lunar rock collection");
            Require(Resources.Load<GameObject>("Aurora/poly-haven-workshop/metal_toolbox") != null, "Poly Haven workshop toolbox");
            foreach (var model in props)
                Require(model.GetComponentInChildren<MeshRenderer>() != null, $"Model imported: {model.name}");
            Require(Resources.Load<Texture2D>("Aurora/Art/Approach") != null, "Cinematic menu art");
            Require(Resources.Load<Shader>("Aurora/Surface") != null, "Surface shader available at runtime");
            Require(Resources.Load<Font>("Aurora/Fonts/Manrope-Bold") != null, "Display font imported");
            Require(Resources.Load<AudioClip>("Aurora/Art/Orbital Drift") != null, "Original score loop");
            foreach (var clip in clips)
                Require(clip.length > 0, $"Clip imported: {clip.name}");
            foreach (var clip in interfaceClips)
                Require(clip.length > 0, $"Clip imported: {clip.name}");
        }

        static void Require(bool condition, string name)
        {
            if (!condition) throw new Exception($"Aurora check failed: {name}");
            count++;
        }
    }
}







