using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace MciTriage.Runtime
{
    /// <summary>
    /// Keeps the trainee's head out of vehicles and tunnel walls.
    ///
    /// Thumbstick locomotion already collides through the rig's CharacterController, but moving the head
    /// itself does not: walking around in the real room, and WASD in the XR Interaction Simulator, move the
    /// camera inside the tracking space and pass straight through every collider. After the camera has been
    /// updated, this component checks it against the scene's solid box colliders and shifts the whole
    /// XR Origin back horizontally, so the head ends up just outside the obstacle.
    ///
    /// Added at runtime by the ScenarioController, so the scene needs no changes.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class HeadCollision : MonoBehaviour
    {
        /// <summary>Obstacles lower than this above the floor (kerbs, debris) are stepped over.</summary>
        public const float StepHeight = 0.3f;

        /// <summary>Horizontal clearance kept between the head and an obstacle.</summary>
        public const float HeadRadius = 0.25f;

        private readonly List<BoxCollider> _obstacles = new List<BoxCollider>();
        private XROrigin _origin;

        public int ObstacleCount => _obstacles.Count;

        private void Start()
        {
            _origin = GetComponent<XROrigin>();
            Refresh();
        }

        /// <summary>
        /// Collects the solid box colliders of the environment (vehicles, tunnel), not those of the rig or patients.
        /// A box that already contains the head now (a trigger-like volume around the whole tunnel, say) is skipped:
        /// the trainee starts outside every real obstacle.
        /// </summary>
        public void Refresh()
        {
            _obstacles.Clear();
            var cam = _origin != null && _origin.Camera != null ? _origin.Camera : SceneCamera.Get();
            foreach (var box in FindObjectsByType<BoxCollider>(FindObjectsSortMode.None))
            {
                if (box.isTrigger || box.attachedRigidbody != null) continue;
                if (box.transform.IsChildOf(transform)) continue;
                if (box.GetComponentInParent<PatientAvatar>() != null) continue;
                if (cam != null && PushOut(box, cam.transform.position, BodyBottom(), 0f, out _)) continue;
                _obstacles.Add(box);
            }
        }

        private void LateUpdate()
        {
            var cam = _origin != null && _origin.Camera != null ? _origin.Camera : SceneCamera.Get();
            if (cam == null) return;

            // A few passes, in case the head is pushed from one box into another (car next to the wall).
            for (int pass = 0; pass < 3; pass++)
            {
                var push = Vector3.zero;
                foreach (var box in _obstacles)
                {
                    if (box == null || !box.enabled || !box.gameObject.activeInHierarchy) continue;
                    if (PushOut(box, cam.transform.position, BodyBottom(), HeadRadius, out var p) && p.sqrMagnitude > push.sqrMagnitude) push = p;
                }
                if (push == Vector3.zero) return;
                transform.position += push;
                Physics.SyncTransforms(); // the rig's CharacterController must see the new position
            }
        }

        private float BodyBottom() => transform.position.y + StepHeight;

        /// <summary>
        /// Smallest horizontal shift that moves the trainee's body out of the box: a vertical column of
        /// <paramref name="radius"/> from <paramref name="bodyBottomY"/> up to the head (a car is lower than the eyes),
        /// or false if it does not touch it. Boxes are assumed to be upright (rotated about the vertical axis only).
        /// </summary>
        public static bool PushOut(BoxCollider box, Vector3 head, float bodyBottomY, float radius, out Vector3 push)
        {
            push = Vector3.zero;
            var t = box.transform;
            var scale = t.lossyScale;
            if (Mathf.Approximately(scale.x, 0f) || Mathf.Approximately(scale.y, 0f) || Mathf.Approximately(scale.z, 0f)) return false;

            var local = t.InverseTransformPoint(head) - box.center;
            var half = box.size * 0.5f;
            float rx = radius / Mathf.Abs(scale.x), rz = radius / Mathf.Abs(scale.z);

            // The body column must reach into the box vertically: the floor and low kerbs are below it,
            // a ceiling is above the head.
            float bottom = t.InverseTransformPoint(new Vector3(head.x, bodyBottomY, head.z)).y - box.center.y;
            float top = local.y;
            if (Mathf.Min(bottom, top) > half.y || Mathf.Max(bottom, top) < -half.y) return false;

            float overlapX = half.x + rx - Mathf.Abs(local.x);
            float overlapZ = half.z + rz - Mathf.Abs(local.z);
            if (overlapX <= 0f || overlapZ <= 0f) return false;

            // Leave along the axis that needs the shorter way out (compared in metres).
            var localPush = overlapX * Mathf.Abs(scale.x) < overlapZ * Mathf.Abs(scale.z)
                ? new Vector3(local.x >= 0f ? overlapX : -overlapX, 0f, 0f)
                : new Vector3(0f, 0f, local.z >= 0f ? overlapZ : -overlapZ);
            push = t.TransformVector(localPush);
            push.y = 0f;
            return push.sqrMagnitude > 1e-8f;
        }
    }
}
