using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NetworkingNotes.GalleryTools
{
    /// <summary>Generates the stage material, one scene per demo, the menu scene and the build list.</summary>
    public static class GalleryBuilder
    {
        private const string Root = "Assets/NetworkingNotes";
        private const string MaterialPath = Root + "/_Common/Materials/StageLit.mat";
        private const string MenuPath = Root + "/_Common/Scenes/00_Menu.unity";

        [MenuItem("Tools/Networking Notes/Build Gallery")]
        public static void BuildAll()
        {
            List<Type> demos = TypeCache.GetTypesDerivedFrom<DemoBase>()
                .Where(type => !type.IsAbstract)
                .OrderBy(type => type.Namespace, StringComparer.Ordinal)
                .ToList();
            foreach (Type demo in demos) Validate(demo);

            Material material = StageMaterial();
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (Type demo in demos)
            {
                string folder = demo.Namespace.Substring("NetworkingNotes.D".Length);
                string path = Root + "/" + folder + "/" + folder + ".unity";
                NewScene();
                var component = new GameObject("Demo").AddComponent(demo);
                var serialized = new SerializedObject(component);
                serialized.FindProperty("stageMaterial").objectReferenceValue = material;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Save(path);
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }

            NewScene();
            new GameObject("Menu").AddComponent<DemoMenu>();
            Save(MenuPath);
            scenes.Insert(0, new EditorBuildSettingsScene(MenuPath, true));

            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            GalleryDocs.WriteAll();
            Debug.Log("Gallery built: " + demos.Count + " demos and the menu.");
        }

        /// <summary>The content test: it lives here because the test assembly cannot see the demos.</summary>
        private static void Validate(Type demo)
        {
            var host = new GameObject("Validation");
            try
            {
                DemoContent content = ((DemoBase)host.AddComponent(demo)).Describe();
                Require(demo, "title", content.Title);
                Require(demo, "scenario", content.Scenario);
                Require(demo, "problem", content.Problem);
                Require(demo, "solution", content.Solution);
                Require(demo, "when not", content.WhenNot);
                if (content.Without != null) Validate(demo, content.Without);
                Validate(demo, content.With);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        private static void Validate(Type demo, ModeInfo mode)
        {
            if (mode == null) throw new InvalidOperationException(demo.Name + ": missing mode");
            Require(demo, "summary", mode.Summary);
            Require(demo, "code", mode.Code);
            if (mode.Diagram == null || mode.Diagram.Nodes.Count == 0) throw new InvalidOperationException(demo.Name + ": empty diagram");

            var ids = new HashSet<string>();
            var cells = new HashSet<(int, int)>();
            foreach (Diagram.Node node in mode.Diagram.Nodes)
            {
                Require(demo, "box id", node.Id);
                Require(demo, "box role", node.Role);
                if (!ids.Add(node.Id)) throw new InvalidOperationException(demo.Name + ": duplicate box " + node.Id);
                if (node.Column < 0 || node.Column > 2 || node.Row < 0 || node.Row > 4 || !cells.Add((node.Column, node.Row)))
                    throw new InvalidOperationException(demo.Name + ": bad or taken cell for " + node.Id);
            }
            foreach (Diagram.Edge edge in mode.Diagram.Edges)
                if (!ids.Contains(edge.From) || !ids.Contains(edge.To))
                    throw new InvalidOperationException(demo.Name + ": link " + edge.From + " -> " + edge.To + " has no box");
        }

        private static void Require(Type demo, string field, string value)
        {
            if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException(demo.Name + ": empty " + field);
        }

        private static Material StageMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null) return material;
            CreateFolder(MaterialPath);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            material.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }

        private static void NewScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = DemoUI.BackgroundTop;
            camera.orthographic = true;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 17f, -24f), Quaternion.Euler(35f, 0f, 0f));
            camera.gameObject.AddComponent<AudioListener>();

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            // Scenes made by script have no baked ambient light
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.47f, 0.52f);
        }

        private static void Save(string path)
        {
            CreateFolder(path);
            if (!EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), path))
                throw new IOException("Could not save " + path);
        }

        private static void CreateFolder(string assetPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
            AssetDatabase.Refresh();
        }
    }
}
