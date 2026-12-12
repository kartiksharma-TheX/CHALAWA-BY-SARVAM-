using System.Collections.Generic;
using System.IO;
using Chhalawa.AI;
using Chhalawa.Interaction.Ch01;
using Chhalawa.Narrative;
using Chhalawa.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Chhalawa.EditorTools
{
    /// <summary>
    /// Populates the Chapter 1 graybox with real components and real dialogue assets.
    /// Menu: CHHALAWA/Build Chapter 1 Content. Run after Build Phase 2 Scaffolding.
    /// </summary>
    public static class Chapter1Builder
    {
        const string ScenePath = "Assets/_Project/Scenes/Ch01/Ch01_VerticalSlice.unity";
        const string ContentDir = "Assets/_Project/Content";
        const string AudioDir = "Assets/_Project/Audio";

        [MenuItem("CHHALAWA/Build Chapter 1 Content")]
        public static void Build()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogError($"[Ch01] {ScenePath} not found. Run CHHALAWA/Build Phase 2 Scaffolding first.");
                return;
            }

            EnsureFolder(ContentDir + "/Dialogues");
            EnsureFolder(ContentDir + "/Encounters");

            var sequence = CreateBhimWarningSequence();
            var library = CreateForestVoiceLibrary();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            WireBus(sequence);
            WireRoadblock();
            WireDhaba();
            WireForestGate(library);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Ch01] Chapter 1 content built. Voice clips are still missing on purpose: record them, then rerun validation.");
        }

        static void WireBus(DialogueDatabase sequence)
        {
            var bus = Find("Ch01_Bus");
            if (bus == null) return;

            var source = EnsureAudioSource(bus, spatial: true);
            var door = bus.GetComponent<BusDoorInteractable>();
            if (door == null) door = bus.AddComponent<BusDoorInteractable>();
            Wire(door, "_audio", source);
            Wire(door, "_hiss", Clip("latch_bolt"));
        }

        static void WireRoadblock()
        {
            var block = Find("Ch01_Roadblock");
            if (block == null) return;

            var source = EnsureAudioSource(block, spatial: true);
            var road = block.GetComponent<RoadblockInteractable>();
            if (road == null) road = block.AddComponent<RoadblockInteractable>();
            Wire(road, "_audio", source);
            Wire(road, "_rockSlide", Clip("wind_gust_01"));
        }

        static void WireDhaba()
        {
            var dhaba = Find("Ch01_Dhaba");
            if (dhaba == null) return;

            var source = EnsureAudioSource(dhaba, spatial: true);

            var chai = dhaba.GetComponent<ChaiStationInteractable>();
            if (chai == null) chai = dhaba.AddComponent<ChaiStationInteractable>();
            Wire(chai, "_audio", source);
            Wire(chai, "_pour", Clip("chai_pour"));

            var radioGo = new GameObject("RadioProp");
            radioGo.transform.SetParent(dhaba.transform, false);
            radioGo.transform.localPosition = new Vector3(0f, 1f, 1.2f);

            var radio = radioGo.AddComponent<RadioPickupInteractable>();
            var radioSource = EnsureAudioSource(radioGo, spatial: false);
            Wire(radio, "_audio", radioSource);
            Wire(radio, "_staticClip", Clip("radio_static_loop"));
            Wire(radio, "_radioProp", radioGo);
        }

        static void WireForestGate(EntityVoiceLibrary library)
        {
            var gate = Find("Ch01_ForestGate");
            if (gate == null) return;

            var source = EnsureAudioSource(gate, spatial: true);
            var interactable = gate.GetComponent<ForestGateInteractable>();
            if (interactable == null) interactable = gate.AddComponent<ForestGateInteractable>();
            Wire(interactable, "_audio", source);
            Wire(interactable, "_gateCreak", Clip("door_creak_01"));

            var doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/ReplayDoor.prefab");
            ReplayTest encounter = null;

            if (doorPrefab != null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(doorPrefab);
                instance.transform.position = gate.transform.position + new Vector3(2.5f, 0f, 0f);
                encounter = instance.GetComponent<ReplayTest>();
                Wire(encounter, "_library", library);
                Wire(encounter, "_placeId", "Ch01_ForestGate");
                Wire(encounter, "_voiceSource", EnsureAudioSource(instance, spatial: true));
            }

            if (encounter != null) Wire(interactable, "_encounter", encounter);
        }

        static DialogueDatabase CreateBhimWarningSequence()
        {
            string path = ContentDir + "/Dialogues/SEQ_Ch01_BhimWarning.asset";
            var existing = AssetDatabase.LoadAssetAtPath<DialogueDatabase>(path);
            if (existing != null) return existing;

            var sequence = ScriptableObject.CreateInstance<DialogueDatabase>();
            sequence.SequenceId = "SEQ_Ch01_BhimWarning";
            AssetDatabase.CreateAsset(sequence, path);

            sequence.Lines = new List<DialogueLine>
            {
                MakeLine("DLG_Ch01_001", "BHIM CHACHA",
                    "Devpani ke jungle mein shaam paanch ke baad peeche mat mudna.",
                    "Devpani ke jungle mein shaam paanch ke baad peeche mat mudna.",
                    "After five in the evening, do not look back in the Devpani forest."),
                MakeLine("DLG_Ch01_002", "AARAV",
                    "Aap roz yahi baat bolte hain?",
                    "Aap roz yahi baat bolte hain?",
                    "You say this every day?"),
                MakeLine("DLG_Ch01_003", "BHIM CHACHA",
                    "Nahi. Roz koi poochta nahi.",
                    "Nahi. Roz koi poochta nahi.",
                    "No. Nobody asks, most days.")
            };

            EditorUtility.SetDirty(sequence);
            return sequence;
        }

        static DialogueLine MakeLine(string id, string speaker, string hindi, string hinglish, string english)
        {
            string path = ContentDir + "/Dialogues/" + id + ".asset";
            var line = AssetDatabase.LoadAssetAtPath<DialogueLine>(path);
            if (line == null)
            {
                line = ScriptableObject.CreateInstance<DialogueLine>();
                AssetDatabase.CreateAsset(line, path);
            }

            line.LineId = id;
            line.Speaker = speaker;
            line.Hindi = hindi;
            line.Hinglish = hinglish;
            line.English = english;
            line.StartOffset = 0f;
            line.EndOffset = -1f;

            EditorUtility.SetDirty(line);
            return line;
        }

        static EntityVoiceLibrary CreateForestVoiceLibrary()
        {
            string path = ContentDir + "/Encounters/EVL_Ch01_ForestGate.asset";
            var existing = AssetDatabase.LoadAssetAtPath<EntityVoiceLibrary>(path);
            if (existing != null) return existing;

            var library = ScriptableObject.CreateInstance<EntityVoiceLibrary>();
            library.Lines = new List<EntityVoiceLibrary.HeardLine>
            {
                new EntityVoiceLibrary.HeardLine
                {
                    QuestionId = "SAFE_TARA_SONG",
                    PlaceId = "Ch01_ForestGate",
                    Clip = Clip("bell_single"),
                    Safe = true
                },
                new EntityVoiceLibrary.HeardLine
                {
                    QuestionId = "TRAP_WHAT_DAY",
                    PlaceId = "Ch01_ForestGate",
                    Clip = Clip("breath_cold"),
                    Safe = false
                }
            };

            AssetDatabase.CreateAsset(library, path);
            EditorUtility.SetDirty(library);
            return library;
        }

        static AudioClip Clip(string name)
        {
            if (!Directory.Exists(AudioDir)) return null;

            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == name)
                    return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }

            return null;
        }

        static AudioSource EnsureAudioSource(GameObject go, bool spatial)
        {
            var source = go.GetComponent<AudioSource>();
            if (source == null) source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatial ? 1f : 0f;
            return source;
        }

        static GameObject Find(string name)
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                var found = FindRecursive(root.transform, name);
                if (found != null) return found.gameObject;
            }

            Debug.LogWarning($"[Ch01] object {name} not found in the open scene.");
            return null;
        }

        static Transform FindRecursive(Transform parent, string name)
        {
            if (parent.name == name) return parent;
            foreach (Transform child in parent)
            {
                var found = FindRecursive(child, name);
                if (found != null) return found;
            }
            return null;
        }

        static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path)) Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
        }

        static void Wire(Object target, string field, Object value)
        {
            if (target == null) return;
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogWarning($"[Ch01] field {field} not found on {target.name}.");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Wire(Object target, string field, string value)
        {
            if (target == null) return;
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) return;
            prop.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
