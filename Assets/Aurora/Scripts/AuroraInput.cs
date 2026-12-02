using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;

namespace Aurora
{
    internal static class AuroraInput
    {
        public static bool Head(Camera camera, Vector3 fallback)
        {
            var head = InputSystem.GetDevice<XRHMD>();
            if (head == null || head.isTracked?.isPressed != true || head.centerEyePosition == null || head.centerEyeRotation == null)
            {
                camera.transform.SetLocalPositionAndRotation(fallback, Quaternion.identity);
                return false;
            }
            camera.transform.SetLocalPositionAndRotation(head.centerEyePosition.ReadValue(), head.centerEyeRotation.ReadValue());
            return true;
        }

        public static (Vector2 steer, bool boost, bool brake, bool pause, bool select, Ray ray) Read(Camera view)
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            var steer = Vector2.zero;
            var boost = false;
            var brake = false;
            var pause = false;
            var enter = false;
            if (keyboard != null)
            {
                steer = new Vector2(Axis(keyboard.aKey, keyboard.dKey) + Axis(keyboard.leftArrowKey, keyboard.rightArrowKey),
                    Axis(keyboard.sKey, keyboard.wKey) + Axis(keyboard.downArrowKey, keyboard.upArrowKey));
                boost = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                brake = keyboard.spaceKey.isPressed;
                pause = Pressed(keyboard.escapeKey);
                enter = Pressed(keyboard.enterKey);
            }
            var select = enter || Pressed(mouse?.leftButton);
            var ray = enter || mouse == null ? new Ray(view.transform.position, view.transform.forward)
                : view.ScreenPointToRay(mouse.position.ReadValue());

            AddController(XRController.leftHand, false);
            AddController(XRController.rightHand, true);
            return (steer, boost, brake, pause, select, ray);

            void AddController(XRController controller, bool primary)
            {
                if (controller == null || controller.isTracked?.isPressed != true) return;
                if (primary)
                {
                    if (controller.TryGetChildControl<Vector2Control>("thumbstick") is { } thumb)
                        steer += thumb.ReadValue();
                    boost |= IsPressed(controller, "primaryButton") || IsPressed(controller, "a");
                }
                brake |= IsPressed(controller, "gripPressed") || IsPressed(controller, "squeezePressed");
                pause |= IsPressed(controller, "menuButton") || IsPressed(controller, "secondaryButton") ||
                    IsPressed(controller, "systemButton") || IsPressed(controller, "b");
                select |= IsPressed(controller, "triggerPressed");
                if (controller.TryGetChildControl<Vector3Control>("pointerPosition") is { } position &&
                    controller.TryGetChildControl<QuaternionControl>("pointerRotation") is { } rotation)
                {
                    var trackingSpace = view.transform.parent;
                    ray = new Ray(trackingSpace.TransformPoint(position.ReadValue()),
                        trackingSpace.TransformDirection(rotation.ReadValue() * Vector3.forward));
                }
            }
        }

        static bool IsPressed(XRController controller, string control) =>
            Pressed(controller.TryGetChildControl<ButtonControl>(control));

        static bool Pressed(ButtonControl button) => button != null && (button.isPressed || button.wasPressedThisFrame);

        static float Axis(KeyControl negative, KeyControl positive) =>
            (positive.isPressed ? 1f : 0f) - (negative.isPressed ? 1f : 0f);
    }
}


