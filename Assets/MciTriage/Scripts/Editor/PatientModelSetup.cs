using System.Collections.Generic;
using System.IO;
using System.Linq;
using MciTriage.Runtime;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MciTriage.EditorTools
{
    /// <summary>
    /// Real character models for patients (instead of the placeholder capsules).
    /// For each entry in <see cref="Models"/> an FBX (mesh + rig + Mixamo animation) is turned into a prefab
    /// with URP materials and an Animator. Menu "MCI Triage > Apply Patient Models" swaps the capsule of
    /// those patients in the open scene; <see cref="PlaceholderSceneBuilder"/> uses the prefabs as well.
    /// </summary>
    public static class PatientModelSetup
    {
        private const string MainScenePath = "Assets/Scenes/MainScene.unity";

        public sealed class ModelInfo
        {
            public string Folder;   // contains the FBX and a "textures" subfolder
            public string Fbx;      // file name of the FBX inside Folder (mesh + rig + first animation, e.g. getting up)
            public string IdleFbx;  // optional: Mixamo animation "without skin", loops after the first animation
            public string WalkFbx;  // optional: Mixamo walk exported with "In Place", played on "Ask to walk"
            public float HeadHeight; // target height of the head bone when standing (scales the model)
            // Lying patients: the FBX holds a single looping lying animation (state "Lying"), no getting up.
            // The model is scaled by its height in the bind pose (T-pose) instead of the head height.
            public bool Lying;
            public float BodyHeight; // only for Lying: body height incl. hair in metres
            public float AnimationSpeed = 1f; // playback speed of the first animation, e.g. to match the breathing rate
            public bool OpenFractureLowerLeg; // adds a placeholder open fracture (wound, bone, blood) on the upper shin
            // FBX material name -> (diffuse texture, normal map or null, alpha clip, double sided)
            public Dictionary<string, (string diffuse, string normal, bool alphaClip, bool doubleSided)> Materials;

            public string FbxPath => $"{Folder}/{Fbx}";
            public string PrefabPath => $"{Folder}/{Path.GetFileNameWithoutExtension(Fbx)}.prefab";
            public string ControllerPath => $"{Folder}/{Path.GetFileNameWithoutExtension(Fbx)}.controller";
        }

        public static readonly Dictionary<string, ModelInfo> Models = new Dictionary<string, ModelInfo>
        {
            {
                "P01", new ModelInfo
                {
                    Folder = "Assets/MciTriage/Art/Patients/P01",
                    Fbx = "testpatient001_standingup.fbx",
                    IdleFbx = "testpatient001_idle.fbx",
                    WalkFbx = "testpatient001_walking.fbx",
                    HeadHeight = 1.62f, // ~1.78 m tall man
                    Materials = new Dictionary<string, (string, string, bool, bool)>
                    {
                        { "testpatient001", ("old_lightskinned_male_diffuse", null, false, false) },
                        { "male_casualsuit04", ("male_casualsuit04_diffuse", "male_casualsuit04_normal", false, true) },
                        { "shoes05", ("shoes05_diffuse", null, false, false) },
                        { "short02", ("short02_diffuse", null, true, true) },
                        { "low-poly", ("brown_eye", null, false, false) },
                    },
                }
            },
            {
                "P02", new ModelInfo
                {
                    Folder = "Assets/MciTriage/Art/Patients/P02",
                    Fbx = "testpatient002_fallen.fbx", // Mixamo "Fallen Idle", with skin
                    Lying = true,
                    BodyHeight = 1.65f,
                    OpenFractureLowerLeg = true,
                    Materials = new Dictionary<string, (string, string, bool, bool)>
                    {
                        { "p02", ("old_lightskinned_female_diffuse", null, false, false) },
                        { "female_elegantsuit01", ("female_elegantsuit01_diffuse", "female_elegantsuit01_normal", false, true) },
                        { "braid01", ("braid01_diffuse", null, true, true) },
                        { "low-poly", ("brown_eye", null, false, false) },
                    },
                }
            },
            {
                "P03", new ModelInfo
                {
                    Folder = "Assets/MciTriage/Art/Patients/P03",
                    Fbx = "testpatient003_writhing.fbx", // Mixamo "Writhing In Pain", with skin
                    Lying = true,
                    BodyHeight = 1.82f,
                    Materials = new Dictionary<string, (string, string, bool, bool)>
                    {
                        { "p03", ("middleage_darkskinned_male_diffuse", null, false, false) },
                        { "male_casualsuit01", ("male_casualsuit01_diffuse", "male_casualsuit01_normal", false, true) },
                        { "shoes01", ("shoes01_diffuse", "shoes01_normal", false, false) },
                        { "afro01", ("afro_diffuse", null, true, true) },
                        { "eyebrow001", ("eyebrow001", null, true, true) },
                        { "low-poly", ("brown_eye", null, false, false) },
                    },
                }
            },
            {
                "P04", new ModelInfo
                {
                    Folder = "Assets/MciTriage/Art/Patients/P04",
                    Fbx = "testpatient004_laying.fbx", // Mixamo "Laying Sleeping", with skin
                    Lying = true,
                    BodyHeight = 1.68f,
                    AnimationSpeed = 0.4f, // the clip breathes 20 times per minute, P04 should breathe 8 times
                    Materials = new Dictionary<string, (string, string, bool, bool)>
                    {
                        { "p04", ("middleage_lightskinned_female_diffuse2", null, false, false) },
                        { "female_casualsuit01", ("female_casualsuit01_diffuse", "female_casualsuit01_normal", false, true) },
                        { "shoes06", ("shoes06_diffuse", null, false, false) },
                        { "short03", ("short03_diffuse", null, true, true) },
                        { "eyebrow002", ("eyebrow002", null, true, true) },
                        { "low-poly", ("blue_eye", null, false, false) },
                    },
                }
            },
            {
                "P05", new ModelInfo
                {
                    Folder = "Assets/MciTriage/Art/Patients/P05",
                    Fbx = "testpatient005_sleeping.fbx", // Mixamo "Sleeping Idle", with skin
                    Lying = true,
                    BodyHeight = 1.75f,
                    Materials = new Dictionary<string, (string, string, bool, bool)>
                    {
                        { "p05", ("old_lightskinned_male_diffuse", null, false, false) },
                        { "male_worksuit01", ("male_worksuit01_diffuse", "male_worksuit01_normal", false, true) },
                        { "shoes03", ("shoes03_diffuse", null, false, false) },
                        { "eyebrow002", ("eyebrow002", null, true, true) },
                        { "low-poly", ("brown_eye", null, false, false) },
                    },
                }
            },
        };

        private const string FirstState = "StandUp";
        private const string LyingState = "Lying";
        private static string FirstClipName(ModelInfo info) => info.Lying ? LyingState : FirstState;

        // ------------------------------------------------------------------ menu / batch entry points

        [MenuItem("MCI Triage/Apply Patient Models")]
        public static void ApplyToOpenScene()
        {
            foreach (var pair in Models)
            {
                var root = GameObject.Find("MCI_Incident/Patients/Patient_" + pair.Key);
                if (root == null)
                {
                    Debug.LogWarning($"[MCI] Patient_{pair.Key} not found in the open scene - build the placeholder incident first.");
                    continue;
                }
                var avatar = root.GetComponent<PatientAvatar>();
                var prefab = GetOrCreatePrefab(pair.Value);
                SetupAnimator(pair.Value);
                // Old body, plus leftovers of the model that lost their "Body" name (e.g. after the model
                // prefab was deleted and re-created) or whose prefab is missing.
                foreach (var child in root.transform.Cast<Transform>().ToArray())
                {
                    var go = child.gameObject;
                    if (child.name == "Body" || PrefabUtility.IsPrefabAssetMissing(go) ||
                        PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go) == pair.Value.PrefabPath)
                        Undo.DestroyObjectImmediate(go);
                }
                CreateCharacterBody(root.transform, avatar, avatar.Controller, avatar.Patient, prefab,
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/MciTriage/Art/Placeholders/Mat_TriageTag.mat"));
                EditorSceneManager.MarkSceneDirty(root.scene);
                Debug.Log($"[MCI] Patient_{pair.Key}: placeholder replaced by {pair.Value.Fbx}.");
            }
        }

        /// <summary>Batch mode: opens MainScene, swaps the patient bodies, saves.</summary>
        public static void ApplyAndSaveMainScene()
        {
            var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            ApplyToOpenScene();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ used by the scene builder

        public static GameObject TryGetPrefab(string patientId)
        {
            if (!Models.TryGetValue(patientId, out var info)) return null;
            var prefab = GetOrCreatePrefab(info);
            SetupAnimator(info);
            return prefab;
        }

        // ------------------------------------------------------------------ animator

        /// <summary>
        /// (Re)builds the states of the patient's animator controller (asset GUID stays the same):
        /// StandUp (default, once) -> Idle (loop) &lt;-> Walk (loop, bool parameter "Walking").
        /// </summary>
        private static void SetupAnimator(ModelInfo info)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(info.ControllerPath);
            var first = ImportClip(info.FbxPath, FirstClipName(info), loop: info.Lying);
            var idle = info.IdleFbx != null ? ImportClip($"{info.Folder}/{info.IdleFbx}", "Idle", true) : null;
            var walk = info.WalkFbx != null ? ImportClip($"{info.Folder}/{info.WalkFbx}", "Walk", true) : null;

            foreach (var p in controller.parameters.ToArray()) controller.RemoveParameter(p);
            if (walk != null) controller.AddParameter(PatientAvatar.WalkingParameter, AnimatorControllerParameterType.Bool);

            var sm = controller.layers[0].stateMachine;
            foreach (var st in sm.states.ToArray()) sm.RemoveState(st.state);

            var standUp = sm.AddState(FirstClipName(info), new Vector3(300, 0, 0));
            standUp.motion = first;
            standUp.speed = info.AnimationSpeed;
            sm.defaultState = standUp;
            if (idle == null)
            {
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssets();
                return;
            }

            var idleState = sm.AddState("Idle", new Vector3(300, 120, 0));
            idleState.motion = idle;
            var toIdle = standUp.AddTransition(idleState);
            toIdle.hasExitTime = true;
            toIdle.exitTime = 0.97f;
            toIdle.duration = 0.4f;

            if (walk == null) return;
            var walkState = sm.AddState("Walk", new Vector3(600, 120, 0));
            walkState.motion = walk;
            var toWalk = idleState.AddTransition(walkState);
            toWalk.hasExitTime = false;
            toWalk.duration = 0.25f;
            toWalk.AddCondition(AnimatorConditionMode.If, 0, PatientAvatar.WalkingParameter);
            var back = walkState.AddTransition(idleState);
            back.hasExitTime = false;
            back.duration = 0.3f;
            back.AddCondition(AnimatorConditionMode.IfNot, 0, PatientAvatar.WalkingParameter);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        private static AnimationClip ImportClip(string path, string name, bool loop)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            if (path.Contains("_idle") || path.Contains("_walk"))
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.motionNodeName = "";
            var clips = importer.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = name;
                c.loopTime = loop;
                c.loopPose = loop;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            return LoadClip(path);
        }

        private static AnimationClip LoadClip(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));

        /// <summary>Creates the "Body" child from a character prefab plus a triage tag on the chest.</summary>
        public static void CreateCharacterBody(Transform patientRoot, PatientAvatar avatar, ScenarioController controller,
            PatientData data, GameObject prefab, Material tagMat)
        {
            var body = (GameObject)PrefabUtility.InstantiatePrefab(prefab, patientRoot);
            body.name = "Body";
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            Undo.RegisterCreatedObjectUndo(body, "Create patient character");
            body.AddComponent<XRSimpleInteractable>();

            var animator = body.GetComponent<Animator>();
            var clip = animator.runtimeAnimatorController.animationClips[0];
            Models.TryGetValue(data.patientId, out var info);
            bool lying = info != null && info.Lying;

            // Open fracture in the start pose: on the shin that is higher (= visible, not under the body),
            // on the side of it that faces up.
            Transform woundLeg = null;
            if (info != null && info.OpenFractureLowerLeg)
            {
                clip.SampleAnimation(body, 0f);
                var left = FindBone(body.transform, "LeftLeg");
                var right = FindBone(body.transform, "RightLeg");
                woundLeg = left == null ? right : right == null ? left
                    : ShinPoint(left).y >= ShinPoint(right).y ? left : right;
                if (woundLeg != null) CreateOpenFracture(body.transform, woundLeg, info.Folder);
            }

            // Place attachments in an upright pose (standing: last frame, lying: bind/T-pose), attached to the
            // bones so they follow the animation.
            if (lying) PutInBindPose(body);
            else clip.SampleAnimation(body, clip.length);
            var chest = FindBone(body.transform, "Spine2");
            if (chest == null) chest = FindBone(body.transform, "Spine1");
            if (chest == null) chest = body.transform;
            var tag = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tag.name = "TriageTag";
            Object.DestroyImmediate(tag.GetComponent<Collider>());
            tag.transform.position = chest.position + body.transform.forward * 0.14f;
            tag.transform.rotation = body.transform.rotation;
            tag.transform.SetParent(chest, true);
            float s = chest.lossyScale.x;
            tag.transform.localScale = new Vector3(0.26f, 0.17f, 0.02f) / s;
            var tagRenderer = tag.GetComponent<Renderer>();
            tagRenderer.sharedMaterial = tagMat;
            tagRenderer.enabled = false;

            // Show the start pose in the editor (matches what is shown before START).
            clip.SampleAnimation(body, 0f);
            // Some Mixamo animations lie on a bed: move the body so that its lowest point is on the road.
            if (lying) body.transform.position += Vector3.up * (patientRoot.position.y - WorldBounds(body).min.y);
            if (woundLeg != null) CreateBloodPool(patientRoot, body.transform, woundLeg);

            // Lying face down: the chest faces the ground, so the tag goes on the back instead.
            if (lying && tag.transform.forward.y < -0.3f)
            {
                tag.transform.localPosition = -tag.transform.localPosition;
                tag.transform.localRotation *= Quaternion.Euler(0, 180, 0);
            }

            var bodyRenderer = body.GetComponentInChildren<SkinnedMeshRenderer>();
            avatar.Configure(controller, data, body.transform, bodyRenderer, tagRenderer);
            avatar.ConfigureCharacter(animator);
            EditorUtility.SetDirty(avatar);
        }

        // ------------------------------------------------------------------ asset creation

        private static GameObject GetOrCreatePrefab(ModelInfo info)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(info.PrefabPath);
            if (existing != null) return existing;

            ConfigureImporter(info);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(info.FbxPath);
            var clip = AssetDatabase.LoadAllAssetsAtPath(info.FbxPath).OfType<AnimationClip>()
                .First(c => !c.name.StartsWith("__preview"));

            // Animator controller: a single state playing the clip once.
            var controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(info.ControllerPath, clip);
            controller.layers[0].stateMachine.defaultState.name = "Animation";

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            var animator = instance.GetComponent<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            float scale = 1f;
            if (info.Lying)
            {
                // Scale by the height of the mesh in the bind pose (T-pose).
                PutInBindPose(instance);
                float height = MeasureHeight(instance);
                if (height > 0.1f) scale = Mathf.Clamp(info.BodyHeight / height, 0.5f, 2f);
            }
            else
            {
                // Scale so that the head bone ends up at the target height when standing.
                clip.SampleAnimation(instance, clip.length);
                var head = FindBone(instance.transform, "Head");
                if (head != null && head.position.y > 0.1f)
                    scale = Mathf.Clamp(info.HeadHeight / (head.position.y - instance.transform.position.y), 0.5f, 2f);
            }
            instance.transform.localScale = Vector3.one * scale;

            // Collider for grabbing (local units, compensating the scale).
            var col = instance.AddComponent<CapsuleCollider>();
            if (info.Lying)
            {
                // Lying along the ground: box around the start pose.
                clip.SampleAnimation(instance, 0f);
                Object.DestroyImmediate(col);
                var box = instance.AddComponent<BoxCollider>();
                var b = WorldBounds(instance);
                box.center = instance.transform.InverseTransformPoint(b.center);
                box.size = b.size / scale;
            }
            else
            {
                col.height = 1.8f / scale;
                col.radius = 0.3f / scale;
                col.center = new Vector3(0, 0.9f / scale, 0);
            }

            clip.SampleAnimation(instance, 0f);
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, info.PrefabPath);
            Object.DestroyImmediate(instance);
            Debug.Log($"[MCI] Created {info.PrefabPath} (scale {scale:0.00}, clip '{clip.name}' {clip.length:0.0}s).");
            return prefab;
        }

        private static void ConfigureImporter(ModelInfo info)
        {
            // Create the materials first: this can reimport the FBX, which would drop unsaved importer settings.
            foreach (var pair in info.Materials)
                GetOrCreateMaterial(info, pair.Key, pair.Value.diffuse, pair.Value.normal, pair.Value.alphaClip, pair.Value.doubleSided);

            var importer = (ModelImporter)AssetImporter.GetAtPath(info.FbxPath);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;

            var clips = importer.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.loopTime = info.Lying;
                c.loopPose = info.Lying;
                c.name = FirstClipName(info);
            }
            importer.clipAnimations = clips;

            foreach (var pair in info.Materials)
            {
                var mat = GetOrCreateMaterial(info, pair.Key, pair.Value.diffuse, pair.Value.normal, pair.Value.alphaClip, pair.Value.doubleSided);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), mat);
            }
            importer.SaveAndReimport();
        }

        private static Material GetOrCreateMaterial(ModelInfo info, string name, string diffuse, string normal, bool alphaClip, bool doubleSided)
        {
            var folder = info.Folder + "/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(info.Folder, "Materials");
            var path = $"{folder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetFloat("_Smoothness", 0.25f);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{info.Folder}/textures/{diffuse}.png");
            mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            if (normal != null)
            {
                var normalPath = $"{info.Folder}/textures/{normal}.png";
                var texImporter = (TextureImporter)AssetImporter.GetAtPath(normalPath);
                if (texImporter.textureType != TextureImporterType.NormalMap)
                {
                    texImporter.textureType = TextureImporterType.NormalMap;
                    texImporter.SaveAndReimport();
                }
                mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                mat.EnableKeyword("_NORMALMAP");
            }
            if (alphaClip)
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.5f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            if (doubleSided) mat.SetFloat("_Cull", 0f); // hair cards, open clothing edges
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // ------------------------------------------------------------------ pose helpers

        /// <summary>Moves all bones into the bind pose (Mixamo: T-pose, facing +Z).</summary>
        private static void PutInBindPose(GameObject go)
        {
            // Look at all meshes: each one only knows the bones it uses (e.g. the skin has no legs under the trousers).
            var pose = new Dictionary<Transform, Matrix4x4>();
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr.sharedMesh == null) continue;
                var bindposes = smr.sharedMesh.bindposes;
                for (int i = 0; i < smr.bones.Length && i < bindposes.Length; i++)
                    if (smr.bones[i] != null) pose[smr.bones[i]] = smr.transform.localToWorldMatrix * bindposes[i].inverse;
            }

            // Parents before children (GetComponentsInChildren is depth first).
            foreach (var t in go.GetComponentsInChildren<Transform>())
            {
                if (!pose.TryGetValue(t, out var world)) continue;
                t.SetPositionAndRotation(world.GetPosition(), world.rotation);
            }
        }

        /// <summary>World bounds of the skinned meshes in their current pose (baked, so it follows the bones).</summary>
        private static Bounds WorldBounds(GameObject go)
        {
            var bounds = new Bounds();
            bool any = false;
            foreach (var w in WorldVertices(go))
            {
                if (!any) { bounds = new Bounds(w, Vector3.zero); any = true; }
                else bounds.Encapsulate(w);
            }
            return bounds;
        }

        /// <summary>
        /// All vertices of the skinned meshes in world space, in the current pose of the bones
        /// (linear blend skinning by hand - exact, unlike BakeMesh on scaled characters in the editor).
        /// </summary>
        private static List<Vector3> WorldVertices(GameObject go)
        {
            var result = new List<Vector3>();
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (smr.sharedMesh != null) result.AddRange(SkinnedVertices(smr));
            return result;
        }

        private static Vector3[] SkinnedVertices(SkinnedMeshRenderer smr)
        {
            var mesh = smr.sharedMesh;
            var verts = mesh.vertices;
            var weights = mesh.boneWeights;
            var bones = smr.bones;
            var bind = mesh.bindposes;
            var result = new Vector3[verts.Length];
            if (weights.Length != verts.Length || bones.Length == 0)
            {
                for (int i = 0; i < verts.Length; i++) result[i] = smr.transform.TransformPoint(verts[i]);
                return result;
            }
            var m = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++)
                m[i] = bones[i] != null && i < bind.Length ? bones[i].localToWorldMatrix * bind[i] : smr.transform.localToWorldMatrix;
            for (int i = 0; i < verts.Length; i++)
            {
                var w = weights[i];
                var v = verts[i];
                result[i] = m[w.boneIndex0].MultiplyPoint3x4(v) * w.weight0 + m[w.boneIndex1].MultiplyPoint3x4(v) * w.weight1 +
                            m[w.boneIndex2].MultiplyPoint3x4(v) * w.weight2 + m[w.boneIndex3].MultiplyPoint3x4(v) * w.weight3;
            }
            return result;
        }

        /// <summary>Distance from <paramref name="origin"/> to the outermost mesh surface along <paramref name="dir"/>.</summary>
        private static float SurfaceDistance(GameObject go, Vector3 origin, Vector3 dir, float fallback)
        {
            // Outermost vertex of the posed meshes within a thin cylinder (3 cm radius, 15 cm long) around the
            // direction: that is the skin surface on this side of the bone.
            float best = -1f;
            foreach (var w in WorldVertices(go))
            {
                var d = w - origin;
                float along = Vector3.Dot(d, dir);
                if (along <= 0f || along > 0.15f) continue;
                if ((d - dir * along).sqrMagnitude < 0.03f * 0.03f) best = Mathf.Max(best, along);
            }
            return best > 0f ? best : fallback;
        }

        private static float MeasureHeight(GameObject go) => WorldBounds(go).size.y;

        private static Transform FootOf(Transform leg) =>
            leg.Cast<Transform>().FirstOrDefault(c => c.name.EndsWith("Foot")) ?? (leg.childCount > 0 ? leg.GetChild(0) : leg);

        /// <summary>Point on the shin bone a bit below the middle (knee -> ankle).</summary>
        private static Vector3 ShinPoint(Transform leg) => Vector3.Lerp(leg.position, FootOf(leg).position, 0.45f);

        // ------------------------------------------------------------------ open fracture (placeholder)

        private const float ShinFront = 0.045f; // fallback distance bone -> skin at the front of the shin (m)

        /// <summary>
        /// Wound, blood streak and protruding bone fragment on the shin, on the side that faces up in the current
        /// (start) pose so it is visible. Everything is parented to the lower-leg bone so it follows the animation.
        /// Sizes are in metres (the container compensates the bone scale).
        /// </summary>
        private static void CreateOpenFracture(Transform body, Transform leg, string assetFolder)
        {
            var foot = FootOf(leg);
            var up = (leg.position - foot.position).normalized; // along the shin, towards the knee
            var fwd = Vector3.ProjectOnPlane(Vector3.up, up);
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.ProjectOnPlane(body.forward, up); // shin pointing straight up
            fwd.Normalize();

            // Sit on the skin: find the surface of the shin on that side; the flat wound rests on it.
            var origin = ShinPoint(leg);
            float surface = SurfaceDistance(body.gameObject, origin, fwd, ShinFront);
            Debug.Log($"[MCI] Open fracture on {leg.name}: shin surface {surface * 100f:0.0} cm in front of the bone.");

            var root = new GameObject("OpenFracture");
            Undo.RegisterCreatedObjectUndo(root, "Create open fracture");
            root.transform.SetPositionAndRotation(origin + fwd * (surface + 0.002f), Quaternion.LookRotation(fwd, up));
            root.transform.SetParent(leg, true);

            var woundTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BoneFragmentFolder + "/Wound_albedo.png");
            if (woundTex != null)
            {
                // Wound texture on a patch of the skin itself, so it follows the curve of the leg.
                // The texture's "up" points away from the ground, so the painted blood runs downwards.
                var down = Vector3.ProjectOnPlane(Vector3.down, fwd);
                var texUp = down.sqrMagnitude > 0.04f ? -down.normalized : up;
                CreateWoundPatch(body, root.transform, texUp, assetFolder + "/WoundPatch.asset");
            }
            else
            {
                var blood = PlaceholderMaterial("Mat_Blood", new Color(0.33f, 0.02f, 0.02f), 0.8f);
                Part(root.transform, "Wound", PrimitiveType.Sphere, blood,
                    Vector3.zero, Quaternion.identity, new Vector3(0.055f, 0.10f, 0.02f));
                Part(root.transform, "BloodStreak", PrimitiveType.Sphere, blood,
                    new Vector3(0.008f, -0.08f, -0.003f), Quaternion.Euler(0, 0, 8), new Vector3(0.025f, 0.12f, 0.012f));
            }

            // Bone sticking out of the wound, 60 degrees steep, leaning towards the knee.
            var tilt = Quaternion.Euler(60, 0, 0);
            var fragmentMesh = AssetDatabase.LoadAllAssetsAtPath(BoneFragmentModel).OfType<Mesh>().FirstOrDefault();
            if (fragmentMesh != null)
            {
                // Real bone piece (cut from a scanned femur, see patients/props): metres, +Y out of the skin,
                // origin at the skin exit point. Plain mesh object - a nested model prefab inside the patient
                // prefab instance would be moved off the bone when the scene is saved.
                var go = new GameObject("BoneFragment", typeof(MeshFilter), typeof(MeshRenderer));
                go.GetComponent<MeshFilter>().sharedMesh = fragmentMesh;
                // Submesh 0: bone (outside + solid ring of the break), submesh 1: marrow in the middle.
                var mats = new[] { BoneFragmentMaterial(), BoneMarrowMaterial() };
                go.GetComponent<MeshRenderer>().sharedMaterials = mats.Take(Mathf.Max(1, fragmentMesh.subMeshCount)).ToArray();
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = tilt;
                go.transform.localScale = Vector3.one;
            }
            else
            {
                // Fallback: cylinder, 2 units long along its local Y -> half the length as Y scale.
                Part(root.transform, "BoneFragment", PrimitiveType.Cylinder,
                    PlaceholderMaterial("Mat_BoneFragment", new Color(0.90f, 0.86f, 0.76f), 0.3f),
                    tilt * new Vector3(0, 0.03f, 0), tilt, new Vector3(0.014f, 0.03f, 0.014f));
            }
        }

        private const string BoneFragmentFolder = "Assets/MciTriage/Art/Props/OpenFracture";
        private const string BoneFragmentModel = BoneFragmentFolder + "/BoneFragment.obj";

        /// <summary>Textured, double-sided (the broken end is open and shows the inside of the bone).</summary>
        private static Material BoneFragmentMaterial()
        {
            var path = BoneFragmentFolder + "/Mat_BoneFragment.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(BoneFragmentFolder + "/BoneFragment_diffuse.jpg");
            mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            mat.SetColor("_BaseColor", new Color(1f, 0.96f, 0.88f));
            mat.SetFloat("_Smoothness", 0.35f);
            mat.SetFloat("_Cull", 0f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material BoneMarrowMaterial()
        {
            var path = BoneFragmentFolder + "/Mat_BoneMarrow.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", new Color(0.42f, 0.06f, 0.05f));
            mat.SetFloat("_Smoothness", 0.7f);
            mat.SetFloat("_Cull", 0f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // ------------------------------------------------------------------ wound texture on the skin

        // Same values as WOUND_PATCH / WOUND_CENTER_V in patients/props/make_wound_textures.py.
        private const float WoundPatchSize = 0.16f; // m of skin covered by the wound texture
        private const float WoundCenterV = 0.62f;   // texture V where the bone leaves the skin

        /// <summary>
        /// Copies the triangles of the skin around the fracture (current pose) into a small mesh 1.5 mm above the
        /// skin, with the wound texture projected onto it. Child of <paramref name="root"/> (on the leg bone).
        /// </summary>
        private static void CreateWoundPatch(Transform body, Transform root, Vector3 texUpWorld, string meshPath)
        {
            var skin = body.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.sharedMesh != null)
                .OrderByDescending(r => r.sharedMesh.vertexCount).First();
            var world = SkinnedVertices(skin);
            var tris = skin.sharedMesh.triangles;

            // Patch frame in the root's space (metres, +Z out of the skin).
            var upL = Vector3.ProjectOnPlane(root.InverseTransformDirection(texUpWorld), Vector3.forward);
            upL = upL.sqrMagnitude > 0.01f ? upL.normalized : Vector3.up;
            var rightL = Vector3.Cross(upL, Vector3.forward);
            Vector2 Uv(Vector3 p) => new Vector2(Vector3.Dot(p, rightL) / WoundPatchSize + 0.5f,
                Vector3.Dot(p, upL) / WoundPatchSize + WoundCenterV);
            bool Inside(Vector3 p, float margin)
            {
                var uv = Uv(p);
                return uv.x > -margin && uv.x < 1 + margin && uv.y > -margin && uv.y < 1 + margin && p.z > -0.04f && p.z < 0.03f;
            }

            var map = new Dictionary<int, int>();
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var indices = new List<int>();
            int Index(int i, Vector3 p)
            {
                if (map.TryGetValue(i, out int k)) return k;
                map[i] = verts.Count;
                verts.Add(p + Vector3.forward * 0.0015f);
                uvs.Add(Uv(p));
                return verts.Count - 1;
            }
            for (int t = 0; t < tris.Length; t += 3)
            {
                var pa = root.InverseTransformPoint(world[tris[t]]);
                var pb = root.InverseTransformPoint(world[tris[t + 1]]);
                var pc = root.InverseTransformPoint(world[tris[t + 2]]);
                if (!(Inside(pa, 0.02f) || Inside(pb, 0.02f) || Inside(pc, 0.02f))) continue;
                if (!(Inside(pa, 0.3f) && Inside(pb, 0.3f) && Inside(pc, 0.3f))) continue;
                var n = Vector3.Cross(pb - pa, pc - pa);
                if (n.sqrMagnitude < 1e-14f || Mathf.Abs(n.normalized.z) < 0.3f) continue; // side of the leg
                int a = Index(tris[t], pa), b = Index(tris[t + 1], pb), c = Index(tris[t + 2], pc);
                if (n.z > 0) indices.AddRange(new[] { a, b, c });
                else indices.AddRange(new[] { a, c, b }); // face outwards
            }
            if (indices.Count == 0)
            {
                Debug.LogWarning("[MCI] Wound patch: no skin triangles found around the fracture.");
                return;
            }

            var mesh = new Mesh { name = "WoundPatch" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null) AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);

            var go = new GameObject("Wound", typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = TransparentMaterial("Mat_Wound", "Wound_albedo.png", "Wound_normal.png", 0.75f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.SetParent(root, false);
            Debug.Log($"[MCI] Wound patch: {indices.Count / 3} skin triangles.");
        }

        /// <summary>URP Lit, alpha blended, with the given textures from the OpenFracture folder.</summary>
        private static Material TransparentMaterial(string name, string baseMap, string normalMap, float smoothness)
        {
            var path = $"{BoneFragmentFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            var basePath = $"{BoneFragmentFolder}/{baseMap}";
            ConfigureTexture(basePath, false);
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath);
            mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            if (normalMap != null)
            {
                var normalPath = $"{BoneFragmentFolder}/{normalMap}";
                ConfigureTexture(normalPath, true);
                mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_BlendModePreserveSpecular", 0f); // no highlights where the texture is transparent
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetShaderPassEnabled("DepthOnly", false);
            mat.SetShaderPassEnabled("ShadowCaster", false);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void ConfigureTexture(string path, bool normalMap)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) return;
            importer.wrapMode = TextureWrapMode.Clamp;
            if (normalMap) importer.textureType = TextureImporterType.NormalMap;
            else importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        /// <summary>Blood pool on the ground below the wound (start pose), part of the body.</summary>
        private static void CreateBloodPool(Transform patientRoot, Transform body, Transform leg)
        {
            var p = ShinPoint(leg);
            var s = body.lossyScale.x;
            Transform pool;
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(BoneFragmentFolder + "/BloodPool_albedo.png") != null)
            {
                // Irregular puddle texture on a flat quad (world size 0.55 x 0.45 m).
                pool = Part(body, "BloodPool", PrimitiveType.Quad,
                    TransparentMaterial("Mat_BloodPool", "BloodPool_albedo.png", null, 0.85f),
                    Vector3.zero, Quaternion.identity, Vector3.one);
                pool.SetPositionAndRotation(new Vector3(p.x, patientRoot.position.y + 0.003f, p.z),
                    patientRoot.rotation * Quaternion.Euler(0, 25, 0) * Quaternion.Euler(90, 0, 0));
                pool.localScale = new Vector3(0.55f, 0.45f, 1f) / s;
                pool.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return;
            }
            pool = Part(body, "BloodPool", PrimitiveType.Cylinder,
                PlaceholderMaterial("Mat_Blood", new Color(0.33f, 0.02f, 0.02f), 0.8f),
                Vector3.zero, Quaternion.identity, Vector3.one);
            pool.SetPositionAndRotation(new Vector3(p.x, patientRoot.position.y + 0.004f, p.z),
                patientRoot.rotation * Quaternion.Euler(0, 25, 0));
            // World size 0.45 x 0.32 m, 4 mm high, independent of the body scale.
            pool.localScale = new Vector3(0.45f, 0.002f, 0.32f) / s;
        }

        private static Transform Part(Transform parent, string name, PrimitiveType type, Material mat,
            Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            return go.transform;
        }

        private static Material PlaceholderMaterial(string name, Color color, float smoothness)
        {
            var path = $"Assets/MciTriage/Art/Placeholders/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Transform FindBone(Transform root, string suffix) =>
            root.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.EndsWith(":" + suffix) || t.name == suffix);
    }
}
