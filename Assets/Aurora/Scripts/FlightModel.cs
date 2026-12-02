using System;
using UnityEngine;

namespace Aurora
{
    internal enum Pulse { Launch, Boost, Brake, BankLeft, BankRight, Turbulence, Impact, Core, Miss, Dock }
    internal enum GateType { Core, Debris, Storm, Dock }
    internal enum FlightFailure { None, Hull, Ring, Modules, Speed }

    internal sealed class FlightModel
    {
        internal readonly struct Gate
        {
            public readonly GateType Kind;
            public readonly Vector3 Center;
            public readonly float Radius;
            public readonly float Drift;

            public Gate(GateType kind, float x, float y, float z, float radius, float drift = 0)
            {
                Kind = kind;
                Center = new Vector3(x, y, z);
                Radius = radius;
                Drift = drift;
            }
        }

        public static readonly Gate[] Route =
        {
            // От выхода из ангара до первого поля обломков.
            new(GateType.Core, 0, 0, 72, 4.3f),
            new(GateType.Core, -7, 3, 158, 4f),
            new(GateType.Debris, -5, 1, 268, 3.8f),
            new(GateType.Core, 7, -3, 380, 3.8f),
            new(GateType.Storm, 0, 0, 505, 33),
            new(GateType.Debris, 4, 0, 630, 4.4f, 3.4f),

            // В плотном поле обломки двигаются поперёк курса.
            new(GateType.Debris, 7, -2, 691, 3.3f, 2.8f),
            new(GateType.Core, -10, -3, 755, 3.5f),
            new(GateType.Debris, -4, 2, 815, 3.2f, 2.7f),
            new(GateType.Debris, -6, -1, 875, 4.5f, 5.2f),
            new(GateType.Storm, 0, 0, 1000, 40),
            new(GateType.Debris, 2, -2, 1060, 3.6f, 3.8f),
            new(GateType.Core, 9, 4, 1135, 3.5f),
            new(GateType.Debris, 6, 2, 1260, 4.6f, 5.4f),
            new(GateType.Debris, -5, 2, 1320, 3.6f, 3.2f),
            new(GateType.Core, -9, -4, 1380, 3.3f),

            // Последний шквал и торможение перед станцией.
            new(GateType.Storm, 0, 0, 1508, 47),
            new(GateType.Debris, 4, 2, 1572, 3.6f, 3.7f),
            new(GateType.Debris, -2, 1, 1630, 4.9f, 6.1f),
            new(GateType.Core, 9, 3, 1750, 3.4f),
            new(GateType.Debris, 2, 0, 1883, 5f, 5.5f),
            new(GateType.Debris, -3, -1, 1940, 3.5f, 3.4f),
            new(GateType.Core, -6, -1, 2000, 3.5f),
            new(GateType.Dock, 0, 0, 2150, 4.2f)
        };

        public static float DockDistance => Route[Route.Length - 1].Center.z;

        public const int RequiredCores = 3;
        public const int FullHull = 2;

        public event Action<Pulse> Feedback;
        public Vector3 Position { get; private set; }
        public Vector2 Attitude { get; private set; }
        public Vector2 Motion { get; private set; }
        public float Speed { get; private set; }
        public float Storm { get; private set; }
        public int Next { get; private set; }
        public int CollectedCores { get; private set; }
        public int Cores => Mathf.Min(CollectedCores, RequiredCores);
        public int BonusCores => Mathf.Max(0, CollectedCores - RequiredCores);
        public int Hull { get; private set; }
        public bool Done { get; private set; }
        public bool Success { get; private set; }
        public FlightFailure Failure { get; private set; }
        public float Elapsed => elapsed;
        public int Sector => Position.z < 655 ? 1 : Position.z < 1440 ? 2 : 3;

        Vector2 lateralVelocity;
        float elapsed, impact, bankCooldown;
        bool boosting, braking;

        public void Start()
        {
            Position = Vector3.zero;
            lateralVelocity = Attitude = Motion = Vector2.zero;
            Speed = 12;
            Hull = FullHull;
            Next = CollectedCores = 0;
            elapsed = impact = bankCooldown = Storm = 0;
            boosting = braking = Done = Success = false;
            Failure = FlightFailure.None;
            Feedback?.Invoke(Pulse.Launch);
        }

        public void Step(float dt, Vector2 steer, bool boost, bool brake)
        {
            if (Done || dt <= 0) return;
            dt = Mathf.Min(dt, .05f);
            steer = Vector2.ClampMagnitude(steer, 1);
            boost &= !brake;
            SignalManeuver(dt, steer.x, boost, brake);

            elapsed += dt;
            impact = Mathf.MoveTowards(impact, 0, dt * 2.8f);
            Storm = StormNear(Position.z);
            var prior = Position;
            var oldSpeed = Speed;
            var targetSpeed = brake ? 9 : boost ? 37 : 23;
            Speed = Mathf.MoveTowards(Speed, targetSpeed, dt * (brake ? 18 : 10));
            lateralVelocity = Vector2.MoveTowards(lateralVelocity, steer * 11, 34 * dt);
            var drift = Mathf.Sin(elapsed * 1.7f) * 2.45f;
            var turbulence = new Vector2(drift + Mathf.Sin(elapsed * 8), Mathf.Sin(elapsed * 10 + 1) * 1.38f) * Storm;
            var change = (lateralVelocity + turbulence) * dt;
            Position = new Vector3(Mathf.Clamp(prior.x + change.x, -15, 15),
                Mathf.Clamp(prior.y + change.y, -8, 8), prior.z + Speed * dt);

            var acceleration = (Speed - oldSpeed) / dt;
            var cue = new Vector2(-acceleration * .19f - steer.y * 1.6f + impact * 2 + turbulence.y * .6f,
                -lateralVelocity.x * .50f + turbulence.x + Mathf.Sin(elapsed * 26) * impact);
            Motion = Vector2.MoveTowards(Motion, new Vector2(Mathf.Clamp(cue.x, -5, 5), Mathf.Clamp(cue.y, -7, 7)), 15 * dt);
            Attitude = Vector2.Lerp(Attitude, new Vector2(-steer.y * 3, -steer.x * 7), 1 - Mathf.Exp(-4 * dt));

            CheckGate(prior, dt);
        }

        void SignalManeuver(float dt, float turn, bool boost, bool brake)
        {
            if (boost && !boosting) Feedback?.Invoke(Pulse.Boost);
            if (brake && !braking) Feedback?.Invoke(Pulse.Brake);
            boosting = boost;
            braking = brake;
            bankCooldown -= dt;
            if (Mathf.Abs(turn) > .64f && bankCooldown <= 0)
            {
                Feedback?.Invoke(turn < 0 ? Pulse.BankLeft : Pulse.BankRight);
                bankCooldown = 1.5f;
            }
        }

        void CheckGate(Vector3 prior, float dt)
        {
            var gate = Route[Next];
            if (Position.z < gate.Center.z) return;
            var fraction = (gate.Center.z - prior.z) / (Position.z - prior.z);
            var crossing = Vector3.Lerp(prior, Position, fraction);
            var center = GatePosition(gate, elapsed - dt + dt * fraction);
            var inside = (crossing - center).sqrMagnitude <= gate.Radius * gate.Radius;
            switch (gate.Kind)
            {
                case GateType.Core:
                    if (inside) CollectedCores++;
                    Feedback?.Invoke(inside ? Pulse.Core : Pulse.Miss);
                    break;
                case GateType.Debris when inside:
                    Hull--;
                    impact = 1;
                    Feedback?.Invoke(Pulse.Impact);
                    break;
                case GateType.Storm:
                    Feedback?.Invoke(Pulse.Turbulence);
                    break;
                case GateType.Dock:
                    if (!inside) Failure = FlightFailure.Ring;
                    else if (Cores < RequiredCores) Failure = FlightFailure.Modules;
                    else if (Speed > 15) Failure = FlightFailure.Speed;
                    Success = Failure == FlightFailure.None;
                    Done = true;
                    Feedback?.Invoke(Success ? Pulse.Dock : Pulse.Miss);
                    break;
            }
            Next++;
            if (Hull > 0) return;
            Failure = FlightFailure.Hull;
            Done = true;
        }

        public static Vector3 GatePosition(Gate gate, float time)
        {
            if (gate.Drift <= 0) return gate.Center;
            var phase = time * .83f + gate.Center.z * .021f;
            return gate.Center + new Vector3(Mathf.Sin(phase), .3f * Mathf.Cos(phase)) * gate.Drift;
        }

        static float StormNear(float distance)
        {
            var strength = 0f;
            foreach (var gate in Route)
            {
                if (gate.Kind != GateType.Storm) continue;
                var gust = 1 - Mathf.Abs(distance - gate.Center.z) / gate.Radius;
                strength = Mathf.Max(strength, gust);
            }
            return strength;
        }
    }
}




