using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Aurora
{
    public sealed class AuroraStation : MonoBehaviour
    {
        readonly StationStory story = new();
        StationInterior interior;
        StationWalk walker;
        StationInterface ui;
        AudioSource speaker;
        AudioClip click, reject, restore;
        bool paused, selectHeld, pauseHeld;
        float messageUntil;
        string message = "";

        void Start()
        {
            interior = new StationInterior(transform);
            walker = new StationWalk(transform);
            ui = new StationInterface(walker.View.transform, () => Pause(false), Back);
            speaker = gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            click = Stage.Clip("interface-sounds", "click_003");
            reject = Stage.Clip("interface-sounds", "error_004");
            restore = Stage.Clip("interface-sounds", "confirmation_001");
            Note("Диспетчер: «Эхо-7, стыковка подтверждена. Перейди на станцию и найди экипаж».", 8f);
        }

        void Update()
        {
            var trackingLost = walker.UpdateTracking();
            ui.SetTracking(walker.Tracked);
            if (trackingLost) Pause(true);

            var input = AuroraInput.Read(walker.View);
            var pressed = input.select && !selectHeld;
            var pausePressed = input.pause && !pauseHeld;
            selectHeld = input.select;
            pauseHeld = input.pause;
            if (pausePressed) Pause(!paused);
            if (paused)
            {
                ui.Point(input.ray, pressed);
                return;
            }

            SetCursor(!walker.Tracked && Application.isFocused);
            walker.Move(input.steer);
            var head = walker.View.transform;
            var gaze = new Ray(head.position, head.forward);
            var aimed = interior.Aim(walker.Tracked ? input.ray : gaze, out var task);
            if (walker.Tracked && !aimed) aimed = interior.Aim(gaze, out task);

            var use = Keyboard.current?.eKey.wasPressedThisFrame == true || (walker.Tracked && pressed);
            if (use && story.Done && Time.unscaledTime >= messageUntil)
            {
                Back();
                return;
            }
            if (use && aimed && !story.Done) Use(task);

            interior.Show(story);
            var radio = Time.unscaledTime < messageUntil ? message : "";
            var action = ActionLabel(aimed, task, radio.Length > 0);
            var objective = story.Objective + (story.CarryingCell ? "   [МОДУЛЬ В РУКАХ]" : "");
            ui.Refresh(objective, action, radio, aimed);
        }

        void Use(StationTask task)
        {
            var response = story.Use(task);
            var sound = reject;
            if (response.accepted) sound = story.Done ? restore : click;
            speaker.PlayOneShot(sound, .7f);
            Note(response.message, story.Done ? 7f : 10f);
        }

        string ActionLabel(bool aimed, StationTask task, bool radioActive)
        {
            var key = walker.Tracked ? "ТРИГГЕР" : "E";
            if (story.Done) return radioActive ? "МИССИЯ ВЫПОЛНЕНА" : $"{key} — В АНГАР";
            return aimed ? $"{key}   /   {StationStory.Caption(task)}" : "";
        }

        void Note(string line, float seconds)
        {
            message = line;
            messageUntil = Time.unscaledTime + seconds;
        }

        void Pause(bool value)
        {
            paused = value;
            ui.SetPaused(value);
            SetCursor(!value && !walker.Tracked && Application.isFocused);
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && ui != null && !paused) Pause(true);
        }

        void OnDestroy()
        {
            ui?.Dispose();
            SetCursor(false);
        }

        static void SetCursor(bool locked)
        {
            var mode = locked ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState == mode && Cursor.visible != locked) return;
            Cursor.lockState = mode;
            Cursor.visible = !locked;
        }

        static void Back()
        {
            SetCursor(false);
            SceneManager.LoadScene("AuroraFlight");
        }
    }
}
