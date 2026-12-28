using System.Collections.Generic;

namespace NetworkingNotes
{
    public enum LinkKind { Implements, Holds, Creates, Uses }

    /// <summary>Class diagram as data. Grid of 3 columns and up to 5 rows.</summary>
    public sealed class Diagram
    {
        internal readonly struct Node
        {
            public readonly string Id, Role;
            public readonly int Column, Row;

            public Node(string id, string role, int column, int row)
            {
                Id = id;
                Role = role;
                Column = column;
                Row = row;
            }
        }

        internal readonly struct Edge
        {
            public readonly string From, To, Label;
            public readonly LinkKind Kind;

            public Edge(string from, string to, LinkKind kind, string label)
            {
                From = from;
                To = to;
                Kind = kind;
                Label = label;
            }
        }

        internal readonly List<Node> Nodes = new List<Node>();
        internal readonly List<Edge> Edges = new List<Edge>();

        public Diagram Box(string id, string role, int column, int row)
        {
            Nodes.Add(new Node(id, role, column, row));
            return this;
        }

        public Diagram Link(string from, string to, LinkKind kind, string label = "")
        {
            Edges.Add(new Edge(from, to, kind, label));
            return this;
        }
    }
}
