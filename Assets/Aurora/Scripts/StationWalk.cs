using UnityEngine;
using UnityEngine.InputSystem;

namespace Aurora
{
    internal sealed class StationWalk
    {
        readonly CharacterController body;
        readonly Transform rig;
        float heading, pitch, heightOffset;
        bool stepHeld;
        public Camera View { get; }
        public bool Tracked { get; private set; }

        public StationWalk(Transform station)
        {
            var player = Stage.Group("Station walker", station, new Vector3(0, .06f, .14f));
            player.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            body = player.gameObject.AddComponent<CharacterController>();
            body.height = 1.78f;
            body.radius = .27f;
            body.center = Vector3.up * .89f;
            body.stepOffset = .18f;
            rig = Stage.Group("Head room", player, Vector3.zero);
            View = Stage.Camera(rig, false);
            View.farClipPlane = 70;
        }

        public bool UpdateTracking()
        {
            var wasTracked = Tracked;
            Tracked = AuroraInput.Head(View, Vector3.up * 1.64f);
            if (Tracked)
            {
                if (!wasTracked) heightOffset = 1.64f - View.transform.localPosition.y;
                rig.localPosition = Vector3.up * heightOffset;
                KeepViewClear();
            }
            else
            {
                rig.localPosition = Vector3.zero;
                View.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
            return wasTracked && !Tracked;
        }

        void KeepViewClear()
        {
            var origin = body.transform.position + Vector3.up * 1.64f;
            var offset = View.transform.position - origin;
            var distance = offset.magnitude;
            if (distance < .001f) return;
            var direction = offset / distance;
            if (Physics.SphereCast(origin, .12f, direction, out var hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                View.transform.position = origin + direction * Mathf.Max(0, hit.distance - .015f);
        }

        public void Move(Vector2 input)
        {
            var movement = Tracked ? Step(input) : Walk(input);
            body.transform.rotation = Quaternion.Euler(0, heading, 0);
            body.Move(movement + Vector3.down * (4f * Time.deltaTime));
        }

        Vector3 Walk(Vector2 input)
        {
            var mouse = Mouse.current?.delta.ReadValue() ?? Vector2.zero;
            heading += mouse.x * .12f;
            pitch = Mathf.Clamp(pitch - mouse.y * .12f, -72f, 72f);
            View.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            var local = Vector3.ClampMagnitude(new Vector3(input.x, 0, input.y), 1f);
            return Quaternion.Euler(0, heading, 0) * local * (2.65f * Time.deltaTime);
        }

        Vector3 Step(Vector2 input)
        {
            if (input.magnitude < .40f) stepHeld = false;
            if (stepHeld || input.magnitude <= .67f) return Vector3.zero;
            stepHeld = true;
            if (Mathf.Abs(input.x) > Mathf.Abs(input.y))
            {
                heading += Mathf.Sign(input.x) * 30f;
                return Vector3.zero;
            }
            var forward = Vector3.ProjectOnPlane(View.transform.forward, Vector3.up).normalized;
            return forward * Mathf.Sign(input.y) * 1.22f;
        }
    }
}

