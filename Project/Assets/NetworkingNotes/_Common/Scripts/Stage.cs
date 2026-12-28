using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NetworkingNotes
{
    /// <summary>The 3D side of a demo: labelled primitives, camera framing and tweens.</summary>
    public sealed class Stage
    {
        private sealed class Tween
        {
            public Transform Item;
            public float Time, Seconds;
            public Vector3 From, To;
            public Action Done;
            public bool Punch, Dead;
        }

        private sealed class Batch
        {
            public Mesh Mesh;
            public Material Material;
            public List<Matrix4x4> Matrices;
        }

        private const int BatchSize = 500;

        private readonly Transform root;
        private readonly Camera camera;
        private readonly Material material;
        private readonly List<Transform> items = new List<Transform>();
        private readonly Dictionary<Transform, string> labels = new Dictionary<Transform, string>();
        private readonly List<Tween> tweens = new List<Tween>();
        private readonly List<Batch> crowds = new List<Batch>();
        private float frameHeight = 10f;

        public Stage(Transform root, Camera camera, Material material)
        {
            this.root = root;
            this.camera = camera;
            this.material = material;
        }

        public Transform Add(PrimitiveType type, Vector3 position, Vector3 size, Color color, string label = "")
        {
            GameObject item = GameObject.CreatePrimitive(type);
            // Ground clicks use a plane, so nothing needs physics
            Object.Destroy(item.GetComponent<Collider>());
            item.transform.SetParent(root, false);
            item.transform.position = position;
            item.transform.localScale = size;
            item.GetComponent<Renderer>().sharedMaterial = material;
            items.Add(item.transform);
            Tint(item.transform, color);
            SetLabel(item.transform, label);
            return item.transform;
        }

        public Transform Line(Vector3 from, Vector3 to, Color color, float width = 0.05f)
        {
            Transform line = Add(PrimitiveType.Cube, from, Vector3.one, color);
            Stretch(line, from, to, width);
            return line;
        }

        public void Stretch(Transform line, Vector3 from, Vector3 to, float width = 0.05f)
        {
            Vector3 along = to - from;
            line.position = (from + to) * 0.5f;
            if (along != Vector3.zero) line.rotation = Quaternion.LookRotation(along);
            line.localScale = new Vector3(width, width, along.magnitude);
        }

        /// <summary>Draws one primitive at every matrix each frame, until Clear. The list may change meanwhile.</summary>
        public void Crowd(PrimitiveType type, Color color, List<Matrix4x4> matrices)
        {
            GameObject source = GameObject.CreatePrimitive(type);
            Mesh mesh = source.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(source);
            var copy = new Material(material) { color = color, enableInstancing = true };
            crowds.Add(new Batch { Mesh = mesh, Material = copy, Matrices = matrices });
        }

        public void Tint(Transform item, Color color)
        {
            item.GetComponent<Renderer>().material.color = color;
        }

        public void SetLabel(Transform item, string label)
        {
            if (string.IsNullOrEmpty(label)) labels.Remove(item);
            else labels[item] = label;
        }

        public void Remove(Transform item)
        {
            if (!items.Remove(item)) return;
            labels.Remove(item);
            foreach (Tween tween in tweens)
                if (tween.Item == item) tween.Dead = true;
            Destroy(item);
        }

        public void Clear()
        {
            foreach (Tween tween in tweens) tween.Dead = true;
            tweens.Clear();
            foreach (Transform item in items) Destroy(item);
            items.Clear();
            labels.Clear();
            foreach (Batch crowd in crowds) Object.Destroy(crowd.Material);
            crowds.Clear();
        }

        /// <summary>
        /// Orthographic view centred on a point, showing this many units from top to bottom.
        /// A view narrower than 4:3 zooms out so that the width of a 4:3 one stays visible.
        /// </summary>
        public void Frame(Vector3 center, float height, float pitch = 35f)
        {
            Quaternion rotation = Quaternion.Euler(pitch, 0f, 0f);
            camera.orthographic = true;
            camera.transform.SetPositionAndRotation(center - rotation * Vector3.forward * 30f, rotation);
            frameHeight = height;
        }

        /// <summary>Replaces a move in progress; the done callback of the old one is dropped.</summary>
        public void Move(Transform item, Vector3 to, float seconds, Action done = null)
        {
            foreach (Tween tween in tweens)
                if (tween.Item == item && !tween.Punch) tween.Dead = true;
            tweens.Add(new Tween { Item = item, From = item.position, To = to, Seconds = seconds, Done = done });
        }

        public void Punch(Transform item)
        {
            Vector3 size = item.localScale;
            foreach (Tween tween in tweens)
            {
                if (tween.Item != item || !tween.Punch || tween.Dead) continue;
                // Restart from the resting size, or repeated punches would grow the item
                size = tween.From;
                tween.Dead = true;
            }
            tweens.Add(new Tween { Item = item, From = size, Seconds = 0.25f, Punch = true });
        }

        public void After(float seconds, Action action)
        {
            tweens.Add(new Tween { Seconds = seconds, Done = action });
        }

        public void Tick(float dt)
        {
            // A callback may add tweens or clear the stage
            foreach (Tween tween in tweens.ToArray())
            {
                if (tween.Dead) continue;
                tween.Time += dt;
                float t = tween.Seconds > 0f ? Mathf.Clamp01(tween.Time / tween.Seconds) : 1f;
                if (tween.Punch) tween.Item.localScale = tween.From * (1f + 0.3f * Mathf.Sin(Mathf.PI * t));
                else if (tween.Item != null) tween.Item.position = Vector3.Lerp(tween.From, tween.To, Mathf.SmoothStep(0f, 1f, t));
                if (t < 1f) continue;
                tween.Dead = true;
                tween.Done?.Invoke();
            }
            tweens.RemoveAll(tween => tween.Dead);

            camera.orthographicSize = frameHeight * 0.5f * Mathf.Max(1f, 4f / 3f / camera.aspect);

            foreach (Batch crowd in crowds)
            {
                var parameters = new RenderParams(crowd.Material);
                for (int i = 0; i < crowd.Matrices.Count; i += BatchSize)
                    Graphics.RenderMeshInstanced(parameters, crowd.Mesh, 0, crowd.Matrices, Mathf.Min(BatchSize, crowd.Matrices.Count - i), i);
            }
        }

        internal void DrawLabels(Rect view, float scale)
        {
            var style = new GUIStyle(DemoUI.Caption) { alignment = TextAnchor.MiddleCenter, richText = false };
            style.normal.textColor = DemoUI.Text;
            foreach (KeyValuePair<Transform, string> label in labels)
            {
                Bounds bounds = label.Key.GetComponent<Renderer>().bounds;
                Vector3 pixel = camera.WorldToScreenPoint(bounds.center + Vector3.up * bounds.extents.y);
                var point = new Vector2(pixel.x / scale, (Screen.height - pixel.y) / scale);
                if (!view.Contains(point)) continue;
                var content = new GUIContent(label.Value);
                Vector2 size = style.CalcSize(content) + new Vector2(10f, 4f);
                var rect = new Rect(point.x - size.x * 0.5f, point.y - size.y - 2f, size.x, size.y);
                DemoUI.DrawRect(rect, DemoUI.Panel);
                GUI.Label(rect, content, style);
            }
        }

        private static void Destroy(Transform item)
        {
            Object.Destroy(item.GetComponent<Renderer>().sharedMaterial);
            Object.Destroy(item.gameObject);
        }
    }
}
