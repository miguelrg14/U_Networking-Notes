using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace NetworkingNotes.GalleryTools
{
    /// <summary>Writes the README of each demo from its Describe(), so the notes on GitHub match the ones on screen.</summary>
    public static class GalleryDocs
    {
        [MenuItem("Tools/Networking Notes/Write Demo Readmes")]
        public static void WriteAll()
        {
            foreach (Type demo in TypeCache.GetTypesDerivedFrom<DemoBase>().Where(type => !type.IsAbstract))
            {
                var host = new GameObject("Docs");
                try
                {
                    string folder = demo.Namespace.Substring("NetworkingNotes.D".Length);
                    DemoContent content = ((DemoBase)host.AddComponent(demo)).Describe();
                    File.WriteAllText("Assets/NetworkingNotes/" + folder + "/README.md", Page(folder, content));
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(host);
                }
            }
            AssetDatabase.Refresh();
        }

        private static string Page(string folder, DemoContent content)
        {
            var page = new StringBuilder();
            page.Append("# ").Append(folder.Substring(0, 2)).Append(" · ").Append(content.Title).Append("\n\n");
            page.Append(content.Scenario).Append("\n\n");
            page.Append("**Problem.** ").Append(Lines(content.Problem)).Append("\n\n");
            page.Append("**Solution.** ").Append(Lines(content.Solution)).Append("\n\n");
            page.Append("**When not to use it.** ").Append(Lines(content.WhenNot)).Append("\n\n");
            page.Append("Scene: `").Append(folder).Append(".unity` · Code: [Core](Core) · Tests: [Tests](Tests)\n");
            if (content.Without != null) Section(page, folder, "Without " + content.Title, "without", content.Without);
            Section(page, folder, content.Without == null ? "How it is built" : "With " + content.Title, "with", content.With);
            return page.ToString();
        }

        /// <summary>Markdown joins single line breaks; two spaces at the end keep them.</summary>
        private static string Lines(string text) =>
            text.Replace("\r\n", "\n").Replace("\n\n", "\r").Replace("\n", "  \n").Replace("\r", "\n\n");

        private static void Section(StringBuilder page, string folder, string title, string shot, ModeInfo mode)
        {
            page.Append("\n## ").Append(title).Append("\n\n").Append(mode.Summary).Append("\n\n");
            page.Append("![").Append(title).Append("](../../../../docs/screenshots/").Append(folder).Append('_').Append(shot).Append(".jpg)\n\n");
            page.Append("```csharp\n").Append(mode.Code.Replace("\r\n", "\n").Trim('\n')).Append("\n```\n\n");
            page.Append("```mermaid\nclassDiagram\n");
            foreach (Diagram.Node node in mode.Diagram.Nodes)
                page.Append("    class ").Append(node.Id).Append(" {\n        <<").Append(node.Role).Append(">>\n    }\n");
            foreach (Diagram.Edge edge in mode.Diagram.Edges)
            {
                string label = edge.Label == "" ? edge.Kind.ToString().ToLowerInvariant() : edge.Label;
                page.Append("    ").Append(edge.From).Append(Arrow(edge.Kind)).Append(edge.To);
                page.Append(edge.Kind == LinkKind.Implements ? "\n" : " : " + label + "\n");
            }
            page.Append("```\n");
        }

        private static string Arrow(LinkKind kind)
        {
            switch (kind)
            {
                case LinkKind.Implements: return " --|> ";
                case LinkKind.Holds: return " --> ";
                default: return " ..> ";
            }
        }
    }
}
