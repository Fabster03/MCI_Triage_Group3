using System.Collections;
using MciTriage.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MciTriage.Tests
{
    /// <summary>The head (camera) cannot be moved into the car or the bus, the way WASD in the simulator does it.</summary>
    public class HeadCollisionTests
    {
        [UnityTest]
        public IEnumerator HeadIsPushedOutOfVehicles()
        {
            yield return SceneManager.LoadSceneAsync("MainScene");
            for (int i = 0; i < 5; i++) yield return null;

            var camera = SceneCamera.Get();
            Assert.IsNotNull(camera, "XR camera");
            var guard = camera.GetComponentInParent<HeadCollision>();
            Assert.IsNotNull(guard, "HeadCollision is added by the ScenarioController");
            Assert.GreaterOrEqual(guard.ObstacleCount, 2, "car and bus colliders");

            var origin = guard.transform;
            var cam = camera.transform;
            var start = origin.position;
            yield return null;
            var moved = origin.position - start;
            moved.y = 0f; // the rig may settle onto the road (gravity), only sideways pushes count
            Assert.Less(moved.magnitude, 1e-4f, "no push at the start position");

            foreach (var name in new[] { "Vehicle_Car_T13", "RoAZ_5236" })
            {
                var box = GameObject.Find("Vehicles").transform.Find(name).GetComponent<BoxCollider>();
                Assert.IsNotNull(box, name + " collider");

                // Put the head right into the middle of the vehicle, at standing height.
                var target = box.bounds.center;
                var offset = new Vector3(target.x - cam.position.x, 0f, target.z - cam.position.z);
                origin.position += offset;
                yield return null;
                yield return null;

                Assert.IsFalse(HeadCollision.PushOut(box, cam.position, origin.position.y + HeadCollision.StepHeight, HeadCollision.HeadRadius - 0.01f, out _),
                    name + ": head should be pushed out of the vehicle");
                origin.position = start;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator BarriersKeepTheTraineeInTheTunnel()
        {
            yield return SceneManager.LoadSceneAsync("MainScene");
            for (int i = 0; i < 5; i++) yield return null;

            var cam = SceneCamera.Get().transform;
            var origin = cam.GetComponentInParent<HeadCollision>().transform;
            float policeCar = GameObject.Find("PoliceCar").transform.position.z;
            float lastCars = GameObject.Find("Car_12_Pickup").transform.position.z;

            // Walk 5 cm per frame, every 50 cm across the tunnel: no gap is wide enough to get out.
            for (float x = -8f; x <= 8f; x += 0.5f)
            {
                // Front: against ambulance, fire truck and police car.
                origin.position += new Vector3(x - cam.position.x, 0f, 4f - cam.position.z);
                for (int i = 0; i < 170; i++) { origin.position += Vector3.forward * 0.05f; yield return null; }
                Assert.Less(cam.position.z, policeCar, "emergency vehicles at x = " + x);

                // Back: against the traffic jam.
                origin.position += new Vector3(x - cam.position.x, 0f, -25.7f - cam.position.z);
                for (int i = 0; i < 200; i++) { origin.position += Vector3.back * 0.05f; yield return null; }
                Assert.Greater(cam.position.z, lastCars, "traffic jam at x = " + x);
            }
        }
    }
}
