using UnityEngine;

namespace Aurora
{
    internal sealed class CueAudio
    {
        static readonly string[] Fx =
        {
            "spaceEngineSmall_002", "thrusterFire_001", "spaceEngineLow_001", "computerNoise_000",
            "computerNoise_000", "forceField_000", "impactMetal_002", "confirmation_001", "error_004", "doorOpen_001"
        };
        readonly AudioSource engine, interference, effects, bed;
        readonly AudioClip[] clips = new AudioClip[Fx.Length];
        readonly AudioClip click;
        readonly BhapticsSuit suit = new();

        public CueAudio(GameObject owner)
        {
            engine = Source(Stage.Clip("sci-fi-sounds", "engineCircular_001"));
            interference = Source(Stage.Clip("sci-fi-sounds", "forceField_000"));
            effects = owner.AddComponent<AudioSource>();
            bed = Source(Resources.Load<AudioClip>("Aurora/Art/Orbital Drift"));
            bed.volume = .29f;
            if (bed.clip) bed.Play();
            click = Stage.Clip("interface-sounds", "click_003");
            for (var i = 0; i < Fx.Length; i++)
                clips[i] = Stage.Clip(i is 7 or 8 ? "interface-sounds" : "sci-fi-sounds", Fx[i]);

            AudioSource Source(AudioClip clip)
            {
                var audio = owner.AddComponent<AudioSource>();
                audio.clip = clip;
                audio.loop = true;
                audio.playOnAwake = false;
                audio.volume = 0;
                return audio;
            }
        }

        public void Begin()
        {
            suit.Connect();
            engine.Play();
            interference.Play();
        }

        public void Stop(bool stopHaptics = true)
        {
            engine.Stop();
            interference.Stop();
            bed.volume = .31f;
            bed.pitch = 1f;
            if (stopHaptics) suit.Stop();
        }

        public void Update(FlightModel flight, bool active)
        {
            var speed = Mathf.InverseLerp(9, 37, flight.Speed);
            engine.volume = active ? .09f + speed * .17f : 0;
            engine.pitch = .68f + speed * .61f;
            interference.volume = active ? flight.Storm * .23f : 0;
            interference.pitch = .75f + flight.Speed / 105;
            bed.volume = .24f + flight.Storm * .12f;
            bed.pitch = .96f + speed * .065f;
        }

        public void Dispose() => suit.Dispose();

        public void Click() => effects.PlayOneShot(click, .50f);

        public void Echo(float side)
        {
            // Keep the side cue local to the ship. Use stereo when viewed on a monitor.
            effects.panStereo = Mathf.Clamp(side, -.85f, .85f);
            effects.PlayOneShot(clips[(int)Pulse.BankLeft], .42f);
        }

        public void Emit(Pulse pulse)
        {
            var index = (int)pulse;
            effects.panStereo = pulse == Pulse.BankLeft ? -.45f : pulse == Pulse.BankRight ? .45f : 0;
            effects.PlayOneShot(clips[index], pulse == Pulse.Impact ? .65f : .45f);
            suit.Play(pulse);
        }
    }
}


