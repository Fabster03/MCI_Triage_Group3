using System.Collections.Generic;
using System.Linq;
using MciTriage.Runtime;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MciTriage.EditorTools
{
    /// <summary>
    /// Places the patients around the crashed vehicles so the trainee has to search for them,
    /// gives bus and car box colliders (no walking through them) and sets the standing eye height
    /// used by the XR Interaction Simulator / non-floor tracking.
    /// Menu: MCI Triage → Apply Scene Layout. Safe to run again (e.g. after a scene merge or a rebuild).
    /// </summary>
    public static class SceneLayoutTool
    {
        private const string MainScenePath = "Assets/Scenes/MainScene.unity";

        /// <summary>Eye height above the rig origin (rig stands at ~0.12 m, road at 0) → about 1.67 m eye height.</summary>
        public const float CameraYOffset = 1.55f;

        /// <summary>World position on the road and yaw in degrees.</summary>
        public static readonly Dictionary<string, (Vector3 pos, float yaw)> PatientSpots = new Dictionary<string, (Vector3, float)>
        {
            // At the car (car: x -0.2..3.5, z -10.7..-6.1, front towards the bus).
            { "P01", (new Vector3(4.6f, 0f, -7.6f), -28f) },  // car driver, walks around beside his car, faces the trainee
            { "P05", (new Vector3(-0.25f, 0f, -10.0f), 200f) }, // trapped under the front-left of the car
            // Around the bus (bus: x -0.2..3.2, z -23.5..-11.1).
            { "P03", (new Vector3(-1.3f, 0f, -15.5f), 85f) },  // bus driver, on the road along the left side of the bus
            { "P02", (new Vector3(4.4f, 0f, -16.8f), 100f) },  // right side of the bus, hidden behind the car from the start
            { "P04", (new Vector3(3.72f, 0f, -22.7f), 0f) },  // beside the rear of the bus, hidden by the SUV, reachable from behind
        };

        /// <summary>
        /// Board to the right of the start, turned towards the trainee, so it does not block the view
        /// down the tunnel (it used to hide P01 standing next to the car).
        /// </summary>
        public static readonly Vector3 BoardPosition = new Vector3(-1.4f, 1.55f, -1.5f);
        public static readonly Vector3 StartPosition = new Vector3(0f, 0f, 1f);

        [MenuItem("MCI Triage/Apply Scene Layout")]
        public static void Apply()
        {
            int patients = PlacePatients();
            int colliders = AddVehicleColliders();
            bool camera = SetCameraHeight();
            bool board = PlaceBoard();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[MCI] Scene layout applied: {patients} patients placed, {colliders} vehicle colliders, " +
                      $"camera height {(camera ? "set" : "not found")}, board {(board ? "placed" : "not found")}. Save the scene to keep it.");
        }

        /// <summary>Batch mode: opens MainScene, applies the layout and saves.</summary>
        public static void ApplyAndSaveMainScene()
        {
            var scene = EditorSceneManager.OpenScene(MainScenePath);
            Apply();
            EditorSceneManager.SaveScene(scene);
        }

        private static int PlacePatients()
        {
            int count = 0;
            foreach (var avatar in Object.FindObjectsByType<PatientAvatar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (avatar.Patient == null || !PatientSpots.TryGetValue(avatar.PatientId, out var spot)) continue;
                var t = avatar.transform;
                Undo.RecordObject(t, "Apply Scene Layout");
                t.SetPositionAndRotation(spot.pos, Quaternion.Euler(0f, spot.yaw, 0f));
                count++;
            }
            return count;
        }

        private static bool PlaceBoard()
        {
            var board = Object.FindFirstObjectByType<ScenarioBoard>(FindObjectsInactive.Include);
            if (board == null) return false;
            var t = board.transform;
            Undo.RecordObject(t, "Apply Scene Layout");
            // World-space canvases face away from the viewer along +forward.
            var away = BoardPosition - StartPosition;
            away.y = 0;
            t.SetPositionAndRotation(BoardPosition, Quaternion.LookRotation(away.normalized, Vector3.up));
            return true;
        }

        private static int AddVehicleColliders()
        {
            var vehicles = GameObject.Find("Vehicles");
            if (vehicles == null) return 0;
            int count = 0;
            foreach (Transform vehicle in vehicles.transform)
            {
                var local = LocalBounds(vehicle);
                if (Vector3.Scale(local.size, vehicle.lossyScale).sqrMagnitude < 0.25f) continue; // e.g. the CrashDeformers group

                var box = vehicle.GetComponent<BoxCollider>();
                if (box == null) box = Undo.AddComponent<BoxCollider>(vehicle.gameObject);
                else Undo.RecordObject(box, "Apply Scene Layout");
                box.center = local.center;
                box.size = local.size;
                count++;
            }
            return count;
        }

        /// <summary>Bounds of all visible meshes (no shadow planes) in the vehicle's local space.</summary>
        private static Bounds LocalBounds(Transform root)
        {
            var toLocal = root.worldToLocalMatrix;
            bool any = false;
            var bounds = new Bounds();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || renderer.name.ToLowerInvariant().Contains("shadow")) continue;
                Mesh mesh = renderer is SkinnedMeshRenderer smr ? smr.sharedMesh
                    : renderer.GetComponent<MeshFilter>() != null ? renderer.GetComponent<MeshFilter>().sharedMesh : null;
                if (mesh == null) continue;
                var m = toLocal * renderer.transform.localToWorldMatrix;
                var b = mesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(corner);
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                    else bounds.Encapsulate(p);
                }
            }
            return bounds;
        }

        private static bool SetCameraHeight()
        {
            var origin = Object.FindFirstObjectByType<XROrigin>();
            if (origin == null) return false;
            var so = new SerializedObject(origin);
            so.FindProperty("m_CameraYOffset").floatValue = CameraYOffset;
            so.ApplyModifiedProperties();

            // XROrigin only moves the offset object once a tracking mode is known (headset or simulator).
            // Set it directly as well, so the eye height is also right without any XR device.
            var offset = origin.CameraFloorOffsetObject;
            if (offset != null)
            {
                Undo.RecordObject(offset.transform, "Apply Scene Layout");
                var p = offset.transform.localPosition;
                offset.transform.localPosition = new Vector3(p.x, CameraYOffset, p.z);
            }
            return true;
        }
    }
}
