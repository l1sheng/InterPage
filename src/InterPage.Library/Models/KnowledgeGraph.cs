using System.Collections.Generic;

namespace InterPage.Library.Models;

public enum GraphNodeKind
{
    Document,
    Chapter,
    Keyword
}

public class GraphNode
{
    public string Id { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public GraphNodeKind Kind { get; set; }

    public int DocumentId { get; set; }

    public int PageNumber { get; set; }

    public int Level { get; set; } = 1;

    public double X { get; set; }

    public double Y { get; set; }

    public double Width { get; set; }

    public double Height { get; set; }

    public string Detail { get; set; } = string.Empty;
}

public class GraphEdge
{
    public GraphNode From { get; set; }

    public GraphNode To { get; set; }

    public bool IsShared { get; set; }

    public string Label { get; set; } = string.Empty;
}

public class KnowledgeGraph
{
    public List<GraphNode> Nodes { get; } = new();

    public List<GraphEdge> Edges { get; } = new();
}
