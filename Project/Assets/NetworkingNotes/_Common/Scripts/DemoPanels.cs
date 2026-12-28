using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NetworkingNotes
{
    /// <summary>
    /// Everything around the stage: texts and code on the left; diagram, metrics and log on the right;
    /// name of the technique and mode switch on top; demo controls and navigation at the bottom.
    /// Keys: N / PageDown next, B / PageUp previous, M menu, H panels, R reset, Tab switches mode.
    /// </summary>
    internal sealed class DemoPanels
    {
        private sealed class MetricRow
        {
            public string Name;
            public readonly string[] Values = new string[2];
            public readonly bool[] Bad = new bool[2];
        }

        /// <summary>One value over time, with a curve for each mode.</summary>
        private sealed class Chart
        {
            public string Name;
            public float Max;
            public readonly List<Vector2>[] Points = { new List<Vector2>(), new List<Vector2>() };
        }

        private const float ChartHeight = 72f, ChartSeconds = 12f, ChartStep = 0.05f;
        private const float LeftWidth = 360f;
        private const float RightWidth = 440f;
        private const float NavHeight = 46f;
        private const float HeadingHeight = 62f;
        private const float BoxWidth = 116f, BoxHeight = 42f, ColumnGap = 28f, RowGap = 24f;
        private const float DiagramWidth = BoxWidth * 3 + ColumnGap * 2;
        private const float FlashGap = 0.12f, FlashTime = 0.7f;
        private const int LogLines = 8;

        private static readonly string[] tabNames = { "Problem", "Solution", "When not" };
        private static readonly string[] arrows = { "\u25B2", "\u25BA", "\u25BC", "\u25C4" };

        private readonly DemoContent content;
        private readonly string group;
        private readonly Action<Action> defer;

        private readonly List<string> waiting = new List<string>();
        private readonly Dictionary<string, float> litAt = new Dictionary<string, float>();
        private readonly Dictionary<string, int> acted = new Dictionary<string, int>();
        private readonly List<KeyValuePair<string, LogKind>> log = new List<KeyValuePair<string, LogKind>>();
        private readonly List<MetricRow> metrics = new List<MetricRow>();
        private readonly List<Chart> charts = new List<Chart>();
        private float nextFlash, builtAt;

        private int tab;
        private Vector2 leftScroll, rightScroll;
        private float controlsHeight;
        private bool rowOpen;
        private float rowUsed, rowWidth;

        public bool ShowColumns = true;
        public Rect StageRect { get; private set; }
        public Rect CameraRect { get; private set; } = new Rect(0, 0, 1, 1);

        public DemoPanels(DemoContent content, string group, Action<Action> defer)
        {
            this.content = content;
            this.group = group;
            this.defer = defer;
        }

        public void Clear(DemoMode mode)
        {
            waiting.Clear();
            litAt.Clear();
            acted.Clear();
            log.Clear();
            foreach (MetricRow row in metrics) row.Values[(int)mode] = null;
            metrics.RemoveAll(row => row.Values[0] == null && row.Values[1] == null);
            foreach (Chart chart in charts) chart.Points[(int)mode].Clear();
            charts.RemoveAll(chart => chart.Points[0].Count + chart.Points[1].Count == 0);
            builtAt = Time.time;
        }

        public void Flash(string id)
        {
            // A waiting id is not queued twice, or per-frame calls would grow the queue for ever
            if (!waiting.Contains(id)) waiting.Add(id);
        }

        public void Log(string message, LogKind kind)
        {
            log.Add(new KeyValuePair<string, LogKind>(message, kind));
            if (log.Count > LogLines) log.RemoveAt(0);
        }

        public void Metric(DemoMode mode, string name, string value, bool bad)
        {
            MetricRow row = metrics.Find(m => m.Name == name);
            if (row == null) metrics.Add(row = new MetricRow { Name = name });
            row.Values[(int)mode] = value;
            row.Bad[(int)mode] = bad;
        }

        public void Plot(DemoMode mode, string name, float value, float max)
        {
            Chart chart = charts.Find(c => c.Name == name);
            if (chart == null) charts.Add(chart = new Chart { Name = name });
            chart.Max = max;
            List<Vector2> points = chart.Points[(int)mode];
            float time = Time.time - builtAt;
            if (points.Count > 0 && time - points[points.Count - 1].x < ChartStep) return;
            points.Add(new Vector2(time, value));
            // The other mode is compared from its start, so only the current one may forget
            if (points.Count > ChartSeconds / ChartStep) points.RemoveAt(0);
        }

        public void HandleKeys(DemoMode mode, Action<DemoMode> setMode, Action reset)
        {
            Event current = Event.current;
            if (current.type != EventType.KeyDown) return;
            switch (current.keyCode)
            {
                case KeyCode.N:
                case KeyCode.PageDown: defer(() => LoadRelative(+1)); break;
                case KeyCode.B:
                case KeyCode.PageUp: defer(() => LoadRelative(-1)); break;
                case KeyCode.M: defer(LoadMenu); break;
                case KeyCode.H: defer(() => ShowColumns = !ShowColumns); break;
                case KeyCode.R: defer(reset); break;
                case KeyCode.Tab:
                    if (content.Without != null) defer(() => setMode(mode == DemoMode.With ? DemoMode.Without : DemoMode.With));
                    break;
                default: return;
            }
            current.Use();
        }

        public void Draw(Vector2 screen, DemoMode mode, Action<DemoMode> setMode, Action reset, Action drawControls)
        {
            PlayFlashes();
            ModeInfo info = mode == DemoMode.With ? content.With : content.Without;
            float x = ShowColumns ? LeftWidth : 0f;
            float width = screen.x - (ShowColumns ? LeftWidth + RightWidth : 0f);

            var summary = new GUIStyle(DemoUI.Body) { alignment = TextAnchor.UpperCenter, richText = false };
            float summaryHeight = summary.CalcHeight(new GUIContent(info.Summary), width - 24f);
            float top = HeadingHeight + (content.Without != null ? 38f : 4f) + summaryHeight + 8f;
            float bottom = controlsHeight + NavHeight + 16f;
            StageRect = new Rect(x, top, width, Mathf.Max(1f, screen.y - top - bottom));
            CameraRect = ShowColumns
                ? new Rect(x / screen.x, bottom / screen.y, width / screen.x, StageRect.height / screen.y)
                : new Rect(0, 0, 1, 1);

            // The camera does not clear outside its rectangle, so the strips around it are opaque
            Color strip = ShowColumns ? DemoUI.Background : DemoUI.Panel;
            DemoUI.DrawRect(new Rect(x, 0, width, top), strip);
            DemoUI.DrawRect(new Rect(x, screen.y - bottom, width, bottom), strip);

            DrawHeading(x, width);
            DrawModeSwitch(x, width, mode, setMode);
            GUI.Label(new Rect(x + 12f, top - summaryHeight - 6f, width - 24f, summaryHeight), info.Summary, summary);
            DrawDemoControls(new Rect(x + 12f, screen.y - bottom + 6f, width - 24f, 600f), drawControls);
            DrawNavigation(x, width, screen.y, reset);

            if (!ShowColumns) return;
            DrawLeft(new Rect(0, 0, LeftWidth, screen.y), info);
            DrawRight(new Rect(screen.x - RightWidth, 0, RightWidth, screen.y), info.Diagram);
        }

        public void Button(string label, Action onClick, bool enabled)
        {
            var text = new GUIContent(label);
            float width = DemoUI.ButtonStyle.CalcSize(text).x;
            Place(width);
            GUI.enabled = enabled;
            if (GUILayout.Button(text, DemoUI.ButtonStyle, GUILayout.Width(width))) defer(onClick);
            GUI.enabled = true;
        }

        public void Toggle(string label, bool value, Action<bool> onChange)
        {
            var text = new GUIContent(label + (value ? ": on" : ": off"));
            GUIStyle style = value ? DemoUI.ChipOnStyle : DemoUI.ChipStyle;
            float width = style.CalcSize(text).x;
            Place(width);
            if (GUILayout.Button(text, style, GUILayout.Width(width))) defer(() => onChange(!value));
        }

        public void Choice(string label, int selected, string[] options, Action<int> onChange)
        {
            EndRow();
            Caption(label);
            for (int i = 0; i < options.Length; i++)
            {
                var text = new GUIContent(options[i]);
                // Measured with the bold style so that selecting a chip does not move the others
                float width = DemoUI.ChipOnStyle.CalcSize(text).x;
                Place(width);
                int index = i;
                if (GUILayout.Button(text, i == selected ? DemoUI.ChipOnStyle : DemoUI.ChipStyle, GUILayout.Width(width)) && i != selected)
                    defer(() => onChange(index));
            }
            EndRow();
        }

        public void Slider(string label, float value, float min, float max, Action<float> onChange)
        {
            EndRow();
            Caption(label + "  " + value.ToString("0.##"));
            Place(180f);
            float next = GUILayout.HorizontalSlider(value, min, max, GUILayout.Width(180f));
            if (next != value) defer(() => onChange(next));
            EndRow();
        }

        private void Caption(string label)
        {
            var style = new GUIStyle(DemoUI.Small) { padding = new RectOffset(0, 6, 8, 0), wordWrap = false };
            var text = new GUIContent(label);
            float width = style.CalcSize(text).x;
            Place(width);
            GUILayout.Label(text, style, GUILayout.Width(width));
        }

        /// <summary>Flows controls into centred rows as wide as the space between the columns.</summary>
        private void Place(float width)
        {
            width += 8f;
            if (rowOpen && rowUsed + width > rowWidth) EndRow();
            if (!rowOpen)
            {
                GUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                rowOpen = true;
                rowUsed = 0f;
            }
            rowUsed += width;
        }

        private void EndRow()
        {
            if (!rowOpen) return;
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
            rowOpen = false;
        }

        private void DrawDemoControls(Rect area, Action drawControls)
        {
            rowWidth = area.width;
            GUILayout.BeginArea(area);
            GUILayout.BeginVertical();
            drawControls();
            EndRow();
            GUILayout.EndVertical();
            if (Event.current.type == EventType.Repaint) controlsHeight = GUILayoutUtility.GetLastRect().height;
            GUILayout.EndArea();
        }

        /// <summary>The technique is the subject of the demo, so its name stays on top even without the columns.</summary>
        private void DrawHeading(float x, float width)
        {
            var caption = new GUIStyle(DemoUI.Caption) { alignment = TextAnchor.MiddleCenter };
            var name = new GUIStyle(DemoUI.H1) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(x, 8f, width, 14f), group, caption);
            GUI.Label(new Rect(x, 22f, width, 38f), content.Title, name);
        }

        private void DrawModeSwitch(float x, float width, DemoMode mode, Action<DemoMode> setMode)
        {
            if (content.Without == null) return;
            float chip = Mathf.Min(260f, width * 0.5f - 12f);
            var on = new GUIStyle(DemoUI.ChipOnStyle);
            while (on.fontSize > 9 && on.CalcSize(new GUIContent("Without " + content.Title)).x > chip) on.fontSize--;
            var off = new GUIStyle(DemoUI.ChipStyle) { fontSize = on.fontSize };
            float left = x + width * 0.5f - chip - 4f;
            for (int i = 0; i < 2; i++)
            {
                var target = (DemoMode)i;
                var rect = new Rect(left + i * (chip + 8f), HeadingHeight + 4f, chip, 30f);
                string label = (target == DemoMode.With ? "With " : "Without ") + content.Title;
                if (GUI.Button(rect, label, target == mode ? on : off) && target != mode)
                    defer(() => setMode(target));
            }
        }

        private void DrawNavigation(float x, float width, float screenHeight, Action reset)
        {
            int count = SceneManager.sceneCountInBuildSettings;
            int current = SceneManager.GetActiveScene().buildIndex;
            var position = current > 0 && count > 1 ? current + " / " + (count - 1) : "";

            float left = x + (width - 424f) * 0.5f;
            float y = screenHeight - NavHeight + 6f;
            var center = new GUIStyle(DemoUI.Small) { alignment = TextAnchor.MiddleCenter };

            if (NavButton(ref left, y, 70f, "Prev", "B")) defer(() => LoadRelative(-1));
            GUI.Label(new Rect(left, y, 50f, 30f), position, center);
            left += 54f;
            if (NavButton(ref left, y, 70f, "Next", "N")) defer(() => LoadRelative(+1));
            if (NavButton(ref left, y, 74f, "Menu", "M")) defer(LoadMenu);
            if (NavButton(ref left, y, 70f, "Reset", "R")) defer(reset);
            if (NavButton(ref left, y, 70f, "Panels", "H")) defer(() => ShowColumns = !ShowColumns);
        }

        private static bool NavButton(ref float x, float y, float width, string label, string key)
        {
            bool clicked = GUI.Button(new Rect(x, y, width, 30f),
                label + " <color=" + DemoUI.MutedHex + ">" + key + "</color>", DemoUI.ButtonStyle);
            x += width + 4f;
            return clicked;
        }

        private static void LoadMenu()
        {
            if (SceneManager.sceneCountInBuildSettings > 0) SceneManager.LoadScene(0);
        }

        private static void LoadRelative(int direction)
        {
            int count = SceneManager.sceneCountInBuildSettings;
            int current = SceneManager.GetActiveScene().buildIndex;
            if (count <= 1 || current < 0) return;
            int next = current + direction;
            // Index 0 is the menu: wrap around the demo scenes only
            if (next < 1) next = count - 1;
            if (next >= count) next = 1;
            SceneManager.LoadScene(next);
        }

        private void DrawLeft(Rect column, ModeInfo info)
        {
            DemoUI.DrawRect(column, DemoUI.Background);
            const float inner = LeftWidth - 36f;
            var body = new GUIStyle(DemoUI.Body) { richText = false };

            GUILayout.BeginArea(new Rect(column.x + 18f, column.y + 16f, inner, column.height - 24f));
            leftScroll = GUILayout.BeginScrollView(leftScroll, false, false, GUIStyle.none, GUIStyle.none);
            GUILayout.Label("SCENE", DemoUI.Caption);
            GUILayout.Space(6f);
            GUILayout.Label(content.Scenario, body, GUILayout.Width(inner));
            GUILayout.Space(12f);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < tabNames.Length; i++)
            {
                int index = i;
                if (GUILayout.Button(tabNames[i], i == tab ? DemoUI.ChipOnStyle : DemoUI.ChipStyle)) defer(() => tab = index);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(8f);
            string text = tab == 0 ? content.Problem : tab == 1 ? content.Solution : content.WhenNot;
            GUILayout.Label(text, body, GUILayout.Width(inner));
            GUILayout.Space(16f);
            GUILayout.Label("CODE", DemoUI.Caption);
            GUILayout.Space(6f);
            GUILayout.Label(info.Code, DemoUI.CodeStyle, GUILayout.Width(inner));
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawRight(Rect column, Diagram diagram)
        {
            DemoUI.DrawRect(column, DemoUI.Background);
            // The area is wider than the diagram: links that go around a column use the margins
            GUILayout.BeginArea(new Rect(column.x + 4f, column.y + 16f, column.width - 8f, column.height - 24f));
            rightScroll = GUILayout.BeginScrollView(rightScroll, false, false, GUIStyle.none, GUIStyle.none);
            GUILayout.BeginHorizontal();
            GUILayout.Space(14f);
            GUILayout.BeginVertical(GUILayout.Width(DiagramWidth));

            GUILayout.Label("CLASSES", DemoUI.Caption);
            GUILayout.Space(12f);
            DrawDiagram(diagram);
            DrawMetrics();
            foreach (Chart chart in charts) DrawChart(chart);
            DrawLog();

            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawMetrics()
        {
            if (metrics.Count == 0) return;
            GUILayout.Space(18f);
            bool both = content.Without != null;
            float nameWidth = both ? DiagramWidth - 200f : DiagramWidth - 100f;

            GUILayout.BeginHorizontal();
            GUILayout.Label("METRICS", DemoUI.Caption, GUILayout.Width(nameWidth));
            if (both) GUILayout.Label("Without", DemoUI.Small, GUILayout.Width(100f));
            GUILayout.Label("With", DemoUI.Small, GUILayout.Width(100f));
            GUILayout.EndHorizontal();

            foreach (MetricRow row in metrics)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(row.Name, DemoUI.Body, GUILayout.Width(nameWidth));
                for (int i = both ? 0 : 1; i < 2; i++)
                {
                    var style = new GUIStyle(DemoUI.Body) { fontStyle = FontStyle.Bold, richText = false };
                    style.normal.textColor = row.Values[i] == null ? DemoUI.Muted : row.Bad[i] ? DemoUI.Warning : DemoUI.Accent;
                    // The mark repeats what the colour says
                    string value = row.Values[i] == null ? "-" : row.Values[i] + (row.Bad[i] ? "  (!)" : "");
                    GUILayout.Label(value, style, GUILayout.Width(100f));
                }
                GUILayout.EndHorizontal();
            }
        }

        private void DrawChart(Chart chart)
        {
            GUILayout.Space(14f);
            GUILayout.Label(chart.Name.ToUpperInvariant(), DemoUI.Caption);
            GUILayout.Space(4f);
            Rect area = GUILayoutUtility.GetRect(DiagramWidth, ChartHeight, GUILayout.Width(DiagramWidth));
            if (Event.current.type != EventType.Repaint) return;
            DemoUI.DrawRect(area, DemoUI.Card);
            GUI.Label(new Rect(area.x + 4f, area.y + 2f, 80f, 14f), chart.Max.ToString("0.##"), DemoUI.Small);
            for (int mode = 0; mode < 2; mode++)
            {
                List<Vector2> points = chart.Points[mode];
                if (points.Count < 2) continue;
                // Both curves start at the left: they are two runs of the same situation, not one after the other
                float start = points[0].x;
                Color color = mode == (int)DemoMode.Without ? DemoUI.Warning : DemoUI.Accent;
                float X(Vector2 point) => area.x + (point.x - start) / ChartSeconds * area.width;
                float Y(Vector2 point) => area.yMax - 2f - Mathf.Clamp01(point.y / chart.Max) * (area.height - 4f);
                for (int i = 1; i < points.Count; i++)
                {
                    float x = X(points[i - 1]), next = Mathf.Min(X(points[i]), area.xMax);
                    float y = Y(points[i - 1]), to = Y(points[i]);
                    DemoUI.DrawRect(new Rect(x, Mathf.Min(y, to), Mathf.Max(2f, next - x), Mathf.Max(2f, Mathf.Abs(to - y))), color);
                }
            }
        }

        private void DrawLog()
        {
            GUILayout.Space(18f);
            GUILayout.Label("LOG", DemoUI.Caption);
            GUILayout.Space(4f);
            foreach (KeyValuePair<string, LogKind> line in log)
            {
                var style = new GUIStyle(DemoUI.Body) { richText = false };
                if (line.Value == LogKind.Good) style.normal.textColor = DemoUI.Accent;
                if (line.Value == LogKind.Bad) style.normal.textColor = DemoUI.Warning;
                string mark = line.Value == LogKind.Good ? "+  " : line.Value == LogKind.Bad ? "!  " : "-  ";
                GUILayout.Label(mark + line.Key, style, GUILayout.Width(DiagramWidth));
            }
        }

        private void PlayFlashes()
        {
            if (waiting.Count == 0 || Time.time < nextFlash) return;
            string id = waiting[0];
            waiting.RemoveAt(0);
            litAt[id] = Time.time;
            acted.TryGetValue(id, out int times);
            acted[id] = times + 1;
            nextFlash = Time.time + FlashGap;
        }

        private void DrawDiagram(Diagram diagram)
        {
            int rows = 0;
            foreach (Diagram.Node node in diagram.Nodes) rows = Mathf.Max(rows, node.Row + 1);
            Rect area = GUILayoutUtility.GetRect(DiagramWidth, rows * (BoxHeight + RowGap) - RowGap + 6f,
                GUILayout.Width(DiagramWidth));

            foreach (Diagram.Edge edge in diagram.Edges) DrawLink(area, diagram, edge);
            foreach (Diagram.Node node in diagram.Nodes) DrawBox(BoxRect(area, node.Column, node.Row), node);

            // Legend of the link kinds this diagram uses
            string legend = "";
            foreach (LinkKind kind in (LinkKind[])Enum.GetValues(typeof(LinkKind)))
                if (diagram.Edges.Exists(e => e.Kind == kind))
                    legend += "<color=#" + ColorUtility.ToHtmlStringRGB(LinkColor(kind)) + ">\u25BA " + kind.ToString().ToLowerInvariant() + "</color>     ";
            GUILayout.Space(6f);
            GUILayout.Label(legend, DemoUI.Small);
        }

        private void DrawBox(Rect r, Diagram.Node node)
        {
            bool isInterface = node.Role == "interface";
            float glow = litAt.TryGetValue(node.Id, out float at) ? Mathf.Clamp01(1f - (Time.time - at) / FlashTime) : 0f;

            DemoUI.DrawRect(r, Color.Lerp(isInterface ? DemoUI.Line : DemoUI.Muted, DemoUI.Accent, glow));
            float border = glow > 0f ? 2f : 1f;
            var inside = new Rect(r.x + border, r.y + border, r.width - border * 2f, r.height - border * 2f);
            DemoUI.DrawRect(inside, Color.Lerp(isInterface ? DemoUI.Background : DemoUI.Card, DemoUI.Accent, glow * 0.45f));

            var name = new GUIStyle(DemoUI.CardTitle) { fontSize = 12, alignment = TextAnchor.MiddleCenter, richText = false };
            if (isInterface) name.normal.textColor = DemoUI.Muted;
            var label = new GUIContent(node.Id);
            while (name.fontSize > 8 && name.CalcSize(label).x > r.width - 6f) name.fontSize--;
            GUI.Label(new Rect(r.x, r.y + 5f, r.width, 18f), label, name);
            var role = new GUIStyle(DemoUI.Small) { fontSize = 11, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            role.normal.textColor = DemoUI.Accent;
            GUI.Label(new Rect(r.x, r.y + 23f, r.width, 14f), node.Role, role);

            if (!acted.TryGetValue(node.Id, out int times)) return;
            var badge = new Rect(r.xMax - 24f, r.y - 8f, 26f, 15f);
            DemoUI.DrawRect(badge, DemoUI.Accent);
            var count = new GUIStyle(DemoUI.Caption) { alignment = TextAnchor.MiddleCenter };
            count.normal.textColor = DemoUI.Background;
            GUI.Label(badge, "x" + times, count);
        }

        private static Rect BoxRect(Rect area, int column, int row)
        {
            return new Rect(area.x + column * (BoxWidth + ColumnGap), area.y + row * (BoxHeight + RowGap), BoxWidth, BoxHeight);
        }

        private static Color LinkColor(LinkKind kind)
        {
            switch (kind)
            {
                case LinkKind.Implements: return DemoUI.Accent;
                case LinkKind.Holds: return DemoUI.Text;
                case LinkKind.Creates: return DemoUI.Warning;
                default: return DemoUI.Muted;
            }
        }

        /// <summary>
        /// Two links between the same boxes would share one route and hide each other. A decorator or a
        /// composite both implements and holds the same type, so each link moves to its own side.
        /// </summary>
        private static void Separate(Vector2[] path, Diagram diagram, Diagram.Edge edge)
        {
            List<Diagram.Edge> twins = diagram.Edges.FindAll(e =>
                e.From == edge.From && e.To == edge.To || e.From == edge.To && e.To == edge.From);
            if (twins.Count < 2) return;
            float shift = (twins.FindIndex(e => e.From == edge.From && e.Kind == edge.Kind) - (twins.Count - 1) * 0.5f) * 20f;

            int last = path.Length - 1;
            bool startsFlat = path[0].y == path[1].y, endsFlat = path[last - 1].y == path[last].y;
            for (int i = 0; i <= last; i++)
            {
                bool inner = i > 0 && i < last;
                if (endsFlat) path[i] += new Vector2(inner ? shift * 0.3f : 0f, shift * 0.6f);
                else if (startsFlat) path[i] += new Vector2(i > 0 ? shift : 0f, i < last ? shift * 0.6f : 0f);
                else path[i] += new Vector2(shift, inner ? shift * 0.4f : 0f);
            }
        }

        /// <summary>Orthogonal route between two boxes, keeping clear of the other boxes where the grid allows.</summary>
        private static void DrawLink(Rect area, Diagram diagram, Diagram.Edge edge)
        {
            Diagram.Node a = diagram.Nodes.Find(n => n.Id == edge.From);
            Diagram.Node b = diagram.Nodes.Find(n => n.Id == edge.To);
            Rect from = BoxRect(area, a.Column, a.Row);
            Rect to = BoxRect(area, b.Column, b.Row);
            bool Occupied(int column, int row1, int row2) => diagram.Nodes.Exists(n =>
                n.Column == column && n.Row > Mathf.Min(row1, row2) && n.Row < Mathf.Max(row1, row2));

            Vector2[] path;
            if (edge.From == edge.To)
            {
                path = new[]
                {
                    new Vector2(from.xMax, from.y + 10f), new Vector2(from.xMax + 12f, from.y + 10f),
                    new Vector2(from.xMax + 12f, from.yMax - 10f), new Vector2(from.xMax, from.yMax - 10f)
                };
            }
            else if (a.Row == b.Row)
            {
                bool between = diagram.Nodes.Exists(n => n.Row == a.Row &&
                    n.Column > Mathf.Min(a.Column, b.Column) && n.Column < Mathf.Max(a.Column, b.Column));
                if (between)
                {
                    float under = from.yMax + RowGap * 0.4f;
                    path = new[]
                    {
                        new Vector2(from.center.x, from.yMax), new Vector2(from.center.x, under),
                        new Vector2(to.center.x, under), new Vector2(to.center.x, to.yMax)
                    };
                }
                else
                {
                    bool right = b.Column > a.Column;
                    path = new[] { new Vector2(right ? from.xMax : from.x, from.center.y), new Vector2(right ? to.x : to.xMax, to.center.y) };
                }
            }
            else if (a.Column == b.Column && Occupied(a.Column, a.Row, b.Row))
            {
                bool right = a.Column == 2;
                float side = right ? from.xMax + 9f : from.x - 9f;
                path = new[]
                {
                    new Vector2(right ? from.xMax : from.x, from.center.y), new Vector2(side, from.center.y),
                    new Vector2(side, to.center.y), new Vector2(right ? to.xMax : to.x, to.center.y)
                };
            }
            else
            {
                bool down = b.Row > a.Row;
                float start = down ? from.yMax : from.y;
                float end = down ? to.y : to.yMax;
                float middle = down ? end - RowGap * 0.5f : end + RowGap * 0.5f;
                if (Occupied(a.Column, a.Row, b.Row + (down ? 1 : -1)))
                {
                    // Something sits under or over the source: leave from its side instead
                    float side = b.Column > a.Column ? from.xMax : from.x;
                    path = new[] { new Vector2(side, from.center.y), new Vector2(to.center.x, from.center.y), new Vector2(to.center.x, end) };
                }
                else
                {
                    path = new[]
                    {
                        new Vector2(from.center.x, start), new Vector2(from.center.x, middle),
                        new Vector2(to.center.x, middle), new Vector2(to.center.x, end)
                    };
                }
            }

            Separate(path, diagram, edge);

            Color color = LinkColor(edge.Kind);
            for (int i = 1; i < path.Length; i++)
            {
                Vector2 p = path[i - 1], q = path[i];
                DemoUI.DrawRect(new Rect(Mathf.Min(p.x, q.x), Mathf.Min(p.y, q.y),
                    Mathf.Max(2f, Mathf.Abs(q.x - p.x)), Mathf.Max(2f, Mathf.Abs(q.y - p.y))), color);
            }

            // Arrow head on the last segment, just outside the target
            Vector2 tip = path[path.Length - 1];
            Vector2 direction = (tip - path[path.Length - 2]).normalized;
            int glyph = Mathf.Abs(direction.x) > Mathf.Abs(direction.y) ? (direction.x > 0 ? 1 : 3) : (direction.y > 0 ? 2 : 0);
            var arrow = new GUIStyle(DemoUI.Small) { fontSize = 9, alignment = TextAnchor.MiddleCenter };
            arrow.normal.textColor = color;
            Vector2 centre = tip - direction * 4f;
            GUI.Label(new Rect(centre.x - 7f, centre.y - 7f, 15f, 14f), arrows[glyph], arrow);

            if (string.IsNullOrEmpty(edge.Label)) return;
            int segment = path.Length / 2;
            Vector2 mid = (path[segment - 1] + path[segment]) * 0.5f;
            var text = new GUIStyle(DemoUI.Small) { fontSize = 10, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            var content = new GUIContent(edge.Label);
            float width = text.CalcSize(content).x + 6f;
            var rect = new Rect(mid.x - width * 0.5f, mid.y - 7f, width, 13f);
            DemoUI.DrawRect(rect, DemoUI.Background);
            GUI.Label(rect, content, text);
        }
    }
}
