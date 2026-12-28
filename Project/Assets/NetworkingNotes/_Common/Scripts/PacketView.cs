using System.Collections.Generic;
using UnityEngine;

namespace NetworkingNotes
{
    /// <summary>
    /// Shows things that change in number every frame, such as packets on their way, without creating
    /// objects each time. Each frame: Begin, one Show per packet, End.
    /// </summary>
    public sealed class PacketView
    {
        private readonly Stage stage;
        private readonly PrimitiveType type;
        private readonly Vector3 size;
        private readonly List<Transform> items = new List<Transform>();
        private int used;

        /// <summary>Create it in Build: Stage.Clear destroys its objects.</summary>
        public PacketView(Stage stage, PrimitiveType type, Vector3 size)
        {
            this.stage = stage;
            this.type = type;
            this.size = size;
        }

        public void Begin() => used = 0;

        public Transform Show(Vector3 position, Color color, string label = "")
        {
            if (used == items.Count) items.Add(stage.Add(type, position, size, color));
            Transform item = items[used++];
            item.gameObject.SetActive(true);
            item.position = position;
            stage.Tint(item, color);
            stage.SetLabel(item, label);
            return item;
        }

        public void End()
        {
            for (int i = used; i < items.Count; i++)
            {
                items[i].gameObject.SetActive(false);
                stage.SetLabel(items[i], "");
            }
        }
    }
}
