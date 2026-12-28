using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace NetworkingNotes
{
    /// <summary>Base of every demo: owns the mode, the stage and the panels.</summary>
    public abstract class DemoBase : MonoBehaviour
    {
        [SerializeField] private Material stageMaterial;

        // GUI callbacks run in Update: changing state inside OnGUI can change the number of controls
        private readonly Queue<Action> actions = new Queue<Action>();
        private DemoPanels panels;
        private Camera view;

        protected DemoMode Mode { get; private set; }
        protected Stage Stage { get; private set; }

        /// <summary>Pure data: must not touch the stage or the core.</summary>
        public abstract DemoContent Describe();

        /// <summary>Create the core objects and the stage for this mode.</summary>
        protected abstract void Build(DemoMode mode);

        protected virtual void Tick(float dt) { }

        /// <summary>Only the helpers below and GUILayout labels.</summary>
        protected virtual void DrawControls() { }

        /// <summary>Left click on the plane y = 0, outside the panels.</summary>
        protected virtual void OnGroundClick(Vector3 point) { }

        /// <summary>A short sequence that makes the technique or the defect visible, for screenshots.</summary>
        protected virtual void Showcase() { }

        protected void Rebuild()
        {
            Stage.Clear();
            panels.Clear(Mode);
            Build(Mode);
        }

        protected void Flash(object actor)
        {
            string name = actor.GetType().Name;
            int generic = name.IndexOf('`');
            panels.Flash(generic < 0 ? name : name.Substring(0, generic));
        }

        protected void Flash(string id) => panels.Flash(id);

        protected void Log(string message, LogKind kind = LogKind.Info) => panels.Log(message, kind);

        protected void Metric(string name, string value, bool bad = false) => panels.Metric(Mode, name, value, bad);

        /// <summary>Adds a point to a chart. Call it every frame; the last 12 seconds are shown.</summary>
        protected void Plot(string name, float value, float max) => panels.Plot(Mode, name, value, max);

        protected void Button(string label, Action onClick, bool enabled = true) => panels.Button(label, onClick, enabled);

        protected void Slider(string label, float value, float min, float max, Action<float> onChange) =>
            panels.Slider(label, value, min, max, onChange);

        protected void Choice(string label, int selected, string[] options, Action<int> onChange) =>
            panels.Choice(label, selected, options, onChange);

        protected void Toggle(string label, bool value, Action<bool> onChange) => panels.Toggle(label, value, onChange);

        internal void SetMode(DemoMode mode)
        {
            Mode = mode;
            Rebuild();
        }

        internal void RunShowcase() => Showcase();

        internal void ShowColumns(bool visible) => panels.ShowColumns = visible;

        private void Awake()
        {
            // The texts are in English, so the numbers use its decimal point on any computer
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            DemoContent content = Describe();
            view = Camera.main;
            Stage = new Stage(transform, view, stageMaterial);
            int number = int.Parse(GetType().Namespace.Substring("NetworkingNotes.D".Length, 2));
            panels = new DemoPanels(content, DemoMenu.GroupOf(number.ToString()).TrimEnd('S'), actions.Enqueue);
            Mode = content.Without == null ? DemoMode.With : DemoMode.Without;
            Rebuild();
        }

        private void Update()
        {
            // Only the actions queued so far; what they queue waits for the next frame
            for (int i = actions.Count; i > 0; i--) actions.Dequeue()();
            view.rect = panels.CameraRect;
            Stage.Tick(Time.deltaTime);
            Tick(Time.deltaTime);
        }

        private void OnGUI()
        {
            Vector2 screen = DemoUI.BeginScaled();
            float scale = Screen.height / screen.y;
            panels.HandleKeys(Mode, SetMode, Rebuild);
            if (Event.current.type == EventType.Repaint) Stage.DrawLabels(panels.StageRect, scale);
            panels.Draw(screen, Mode, SetMode, Rebuild, DrawControls);

            // Whatever the panels did not use is a click on the stage
            Event current = Event.current;
            if (current.type != EventType.MouseDown || current.button != 0 || GUIUtility.hotControl != 0) return;
            if (!panels.StageRect.Contains(current.mousePosition)) return;
            var pixel = new Vector3(current.mousePosition.x * scale, Screen.height - current.mousePosition.y * scale);
            Ray ray = view.ScreenPointToRay(pixel);
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) return;
            Vector3 point = ray.GetPoint(distance);
            actions.Enqueue(() => OnGroundClick(point));
        }
    }
}
