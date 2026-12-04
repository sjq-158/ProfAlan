using System.Globalization;
using ProfAlan.Domain.Automata;

namespace ProfAlan.Features.Automata.Components;

public sealed record EdgeLabelLine(string Text, string? RuleId, double X, double Y);

public sealed record EdgeShape(
    string From,
    string To,
    IReadOnlyList<TransitionRule> Rules,
    string Path,
    string Anchor,
    IReadOnlyList<EdgeLabelLine> Lines,
    double Bend = 0);

/// <summary>Font sizes, in diagram units, for the editable canvas and for read-only previews (which are scaled down to fit).</summary>
public sealed record DiagramStyle(double NodeFont, double LabelFont)
{
    public static readonly DiagramStyle Editor = new(18, 15);
    public static readonly DiagramStyle Preview = new(22, 19);

    public double LineHeight => LabelFont * 1.25;
}

/// <summary>
/// Lays out arrows the way state diagrams are drawn by hand: forward arrows straight, a reverse
/// arrow arcing, self-loops on the free side of the state. Every label is placed in the clearest
/// spot beside its arrow, so it never sits on a line, a state or another label. Every machine
/// uses the dot notation from class: a small dot per state, its name underneath, a ring for final states.
/// </summary>
public static class DiagramGeometry
{
    public const double DotRadius = 7;
    public const double Width = 900;
    public const double Height = 520;

    /// <summary>Width of one Fira Code character, as a fraction of the font size.</summary>
    private const double CharWidth = 0.6;

    /// <summary>Superscripts and subscripts are drawn at this fraction of the font size.</summary>
    public const double ScriptScale = 0.65;

    public static string F(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);

    /// <summary>How far from a state's centre arrows start and end.</summary>
    public const double NodeRadius = DotRadius + 4;

    public const double SchemaHalfHeight = 16;

    /// <summary>Half the width of a machine-schema node, whose body is its machine text, e.g. "R# E Ⓨ R".</summary>
    public static double SchemaHalfWidth(StateNode s, DiagramStyle? style = null) =>
        Math.Max(16, SchemaTextEm(s.Machine) * (style ?? DiagramStyle.Editor).NodeFont / 2 + 10);

    /// <summary>The width of a node's machine text in em, counting powers and subscripts at their smaller size.</summary>
    public static double SchemaTextEm(string machine)
    {
        var groups = MachineSchema.Groups(machine);
        var em = Math.Max(0, groups.Count - 1) * CharWidth;
        foreach (var g in groups)
        {
            var scripts = Math.Max(g.Count > 1 ? MachineSchema.Superscript(g.Count).Length : 0, g.UntilBlank ? 1 : 0);
            em += g.Letter.Length * CharWidth + scripts * CharWidth * ScriptScale;
        }
        return em;
    }

    /// <summary>How the node's machine is printed as plain text: tokens separated by spaces, powers as R²#, Y and N circled.</summary>
    public static string SchemaText(StateNode s) =>
        MachineSchema.Normalize(s.Machine).Replace("Y", "Ⓨ").Replace("N", "Ⓝ");

    /// <summary>
    /// Distance from a node's centre to its outline in the direction (dx, dy): a circle for dot
    /// states, an ellipse around the text for machine-schema nodes.
    /// </summary>
    public static double Reach(Automaton machine, StateNode s, double dx, double dy, DiagramStyle? style = null)
    {
        if (!machine.IsMachineSchema) return NodeRadius;
        var length = Math.Max(1e-6, Math.Sqrt(dx * dx + dy * dy));
        var (cos, sin) = (dx / length, dy / length);
        var rx = SchemaHalfWidth(s, style) + 4;
        const double ry = SchemaHalfHeight + 4;
        return 1 / Math.Sqrt(cos * cos / (rx * rx) + sin * sin / (ry * ry));
    }

    /// <summary>Where arrows attach: the centre of a dot state, or the first (incoming) or last (outgoing) machine of a node.</summary>
    public static (double X, double Y) Anchor(Automaton machine, StateNode s, bool incoming, DiagramStyle? style = null)
    {
        if (!machine.IsMachineSchema) return (s.X, s.Y);
        var (offset, _) = TokenSpan(s, incoming, style ?? DiagramStyle.Editor);
        return (s.X + offset, s.Y);
    }

    /// <summary>The distance from an anchor to the outline of its machine in the direction (dx, dy).</summary>
    private static double AnchorReach(Automaton machine, StateNode s, bool incoming, double dx, double dy, DiagramStyle style)
    {
        if (!machine.IsMachineSchema) return Reach(machine, s, dx, dy, style);
        var (_, width) = TokenSpan(s, incoming, style);
        var length = Math.Max(1e-6, Math.Sqrt(dx * dx + dy * dy));
        var (cos, sin) = (dx / length, dy / length);
        var rx = width / 2 + 5;
        const double ry = SchemaHalfHeight + 2;
        return 1 / Math.Sqrt(cos * cos / (rx * rx) + sin * sin / (ry * ry));
    }

    /// <summary>The first or last machine of a node: its centre's offset from the node centre, and its width.</summary>
    private static (double Offset, double Width) TokenSpan(StateNode s, bool first, DiagramStyle style)
    {
        var groups = MachineSchema.Groups(s.Machine);
        var total = SchemaTextEm(s.Machine) * style.NodeFont;
        if (groups.Count == 0) return (0, total);
        var g = first ? groups[0] : groups[^1];
        var scripts = Math.Max(g.Count > 1 ? MachineSchema.Superscript(g.Count).Length : 0, g.UntilBlank ? 1 : 0);
        var width = (g.Letter.Length * CharWidth + scripts * CharWidth * ScriptScale) * style.NodeFont;
        var offset = first ? -total / 2 + width / 2 : total / 2 - width / 2;
        return (offset, width);
    }

    /// <summary>World-space box around every state and label, with a margin.</summary>
    public static (double X, double Y, double W, double H) Bounds(Automaton machine, DiagramStyle? style = null)
    {
        if (machine.States.Count == 0) return (0, 0, Width, Height);
        style ??= DiagramStyle.Editor;
        var boxes = machine.States.Select(s => NodeBox(machine, s, style)).ToList();
        foreach (var edge in Edges(machine, style))
        {
            boxes.Add(LabelBox(edge, style));
            if (edge.From == edge.To && machine.FindState(edge.From) is { } s) boxes.Add(LoopBox(machine, s, style));
        }
        boxes = boxes.Where(b => b.W > 0).ToList();
        const double margin = 28;
        var minX = boxes.Min(b => b.X) - margin - (machine.InitialState is not null ? 24 : 0);
        var minY = boxes.Min(b => b.Y) - margin;
        var maxX = boxes.Max(b => b.X + b.W) + margin;
        var maxY = boxes.Max(b => b.Y + b.H) + margin;
        return (minX, minY, maxX - minX, maxY - minY);
    }

    public static IReadOnlyList<EdgeShape> Edges(Automaton machine, DiagramStyle? style = null)
    {
        style ??= DiagramStyle.Editor;
        var groups = machine.Transitions.GroupBy(t => (t.From, t.To)).ToList();

        // First every arrow's curve, then each label in the clearest spot beside its arrow.
        var curves = new List<Curve>();
        foreach (var group in groups)
        {
            var a = machine.FindState(group.Key.From);
            var b = machine.FindState(group.Key.To);
            if (a is null || b is null) continue;

            var rules = group.ToList();
            var labels = machine.IsMachineSchema ? SchemaLabel(rules) : LabelLines(machine.Kind, rules);
            if (a == b)
            {
                curves.Add(Loop(machine, a, rules, labels, style));
                continue;
            }

            var hasReverse = groups.Any(g => g.Key.From == b.Name && g.Key.To == a.Name);
            var blocked = machine.States.Any(c => c != a && c != b &&
                                                  DistanceToSegment(c, a, b) < Reach(machine, c, b.Y - a.Y, a.X - b.X, style) + 12);
            double bend = blocked ? 58 : hasReverse ? 30 : 0;
            if (!machine.IsMachineSchema && blocked && a.X > b.X)
            {
                // State names sit under the dots, so an arrow that has to go around states goes over the top.
                bend = -70;
            }
            else if (machine.IsMachineSchema && Math.Abs(b.Y - a.Y) < 40)
            {
                // As in the notes: arrows along a row run straight, and arrows going back arc over the top.
                var span = Math.Abs(b.X - a.X);
                bend = b.X < a.X && (blocked || hasReverse) ? -Math.Max(40, span * 0.22) : hasReverse ? 0 : bend;
            }

            // A bend the user dragged into the arrow wins over the automatic one.
            if (rules.Select(r => r.Bend).FirstOrDefault(v => v is not null) is { } custom) bend = custom;
            curves.Add(Arc(machine, a, b, rules, labels, bend, style));
        }

        var obstacles = machine.States.Select(s => NodeBox(machine, s, style)).ToList();
        if (machine.InitialState is { } start)
        {
            var left = start.X - (machine.IsMachineSchema ? SchemaHalfWidth(start, style) : NodeRadius);
            obstacles.Add((left - 22, start.Y - 10, 20, 20));
        }

        var shapes = new List<EdgeShape>();
        foreach (var curve in curves)
        {
            var lines = Place(curve, curves, obstacles, style);
            shapes.Add(new EdgeShape(curve.From, curve.To, curve.Rules, curve.Path, "middle", lines, curve.Bend));
            if (lines.Count > 0) obstacles.Add(TextBox(curve.Labels, lines[0].X, lines[0].Y, style));
        }
        return shapes;
    }

    /// <summary>An arrow's path, sample points along it, and where its label may go.</summary>
    private sealed record Curve(
        string From,
        string To,
        IReadOnlyList<TransitionRule> Rules,
        string Path,
        IReadOnlyList<(double X, double Y)> Points,
        IReadOnlyList<(string Text, string? RuleId)> Labels,
        IReadOnlyList<(double X, double Y, double Nx, double Ny, double Cost)> Spots,
        double Bend = 0);

    private static List<(string Text, string? RuleId)> SchemaLabel(List<TransitionRule> rules)
    {
        if (rules.Any(r => r.Read.Contains("σ≠#"))) return [(string.Join(", ", rules.Select(r => MachineSchema.ShowArrow(r.Read))), rules.Count == 1 ? rules[0].Id : null)];
        var symbols = rules.SelectMany(r => MachineSchema.ArrowSymbols(r.Read)).Distinct().ToList();
        return symbols.Count == 0 ? [] : [(string.Join(", ", symbols), rules.Count == 1 ? rules[0].Id : null)];
    }

    private static List<(string Text, string? RuleId)> LabelLines(MachineKind kind, List<TransitionRule> rules)
    {
        if (kind is MachineKind.Dfa or MachineKind.Nfa)
        {
            return [(string.Join(", ", rules.Select(r => r.Label(kind))), rules.Count == 1 ? rules[0].Id : null)];
        }
        return rules.Select(r => (r.Label(kind), (string?)r.Id)).ToList();
    }

    private static Curve Loop(Automaton machine, StateNode s, List<TransitionRule> rules, List<(string Text, string? RuleId)> labels, DiagramStyle style)
    {
        var angle = FreeDirection(machine, s);
        var (ux, uy) = (Math.Cos(angle), Math.Sin(angle));
        var r = Reach(machine, s, ux, uy, style);
        const double reach = 48;

        (double X, double Y) At(double offset, double distance) =>
            (s.X + Math.Cos(angle + offset) * distance, s.Y + Math.Sin(angle + offset) * distance);

        var start = At(-0.52, r);
        var end = At(0.52, r);
        var c1 = At(-0.62, r + reach);
        var c2 = At(0.62, r + reach);
        var path = $"M {F(start.X)} {F(start.Y)} C {F(c1.X)} {F(c1.Y)}, {F(c2.X)} {F(c2.Y)}, {F(end.X)} {F(end.Y)}";
        var points = Enumerable.Range(0, 17).Select(i => Cubic(start, c1, c2, end, i / 16.0)).ToList();

        // The apex of the loop, then a little to either side of it.
        var apex = Cubic(start, c1, c2, end, 0.5);
        var spots = new List<(double, double, double, double, double)> { (apex.X, apex.Y, ux, uy, 0) };
        foreach (var turn in new[] { -0.5, 0.5 })
        {
            var (vx, vy) = (Math.Cos(angle + turn), Math.Sin(angle + turn));
            spots.Add((s.X + vx * (r + reach * 0.75), s.Y + vy * (r + reach * 0.75), vx, vy, 4));
        }
        return new Curve(s.Name, s.Name, rules, path, points, labels, spots);
    }

    /// <summary>Picks up, down, right or left for a self-loop, whichever is furthest from the state's other arrows.</summary>
    private static double FreeDirection(Automaton machine, StateNode s)
    {
        var neighbourAngles = machine.Transitions
            .Where(t => (t.From == s.Name) != (t.To == s.Name))
            .Select(t => machine.FindState(t.From == s.Name ? t.To : t.From))
            .OfType<StateNode>()
            .Distinct()
            .Select(n => Math.Atan2(n.Y - s.Y, n.X - s.X))
            .ToList();
        if (s.IsInitial) neighbourAngles.Add(Math.PI);
        if (!machine.IsMachineSchema) neighbourAngles.Add(Math.PI / 2); // the state name sits underneath the dot

        double[] candidates = [-Math.PI / 2, Math.PI / 2, 0, Math.PI];
        if (neighbourAngles.Count == 0) return candidates[0];

        static double Gap(double a, double b)
        {
            var d = Math.Abs(a - b) % (2 * Math.PI);
            return d > Math.PI ? 2 * Math.PI - d : d;
        }

        return candidates
            .Select((c, i) => (Angle: c, Clearance: neighbourAngles.Min(n => Gap(c, n)), Order: i))
            .OrderByDescending(x => Math.Round(x.Clearance, 2) >= 1.2 ? 1 : 0)
            .ThenBy(x => Math.Round(x.Clearance, 2) >= 1.2 ? x.Order : 0)
            .ThenByDescending(x => x.Clearance)
            .First().Angle;
    }

    private static Curve Arc(Automaton machine, StateNode a, StateNode b, List<TransitionRule> rules, List<(string Text, string? RuleId)> labels, double bend, DiagramStyle style)
    {
        // In machine notation an arrow leaves from the node's last machine and points at its first,
        // so an arrow into "R# E N R" ends at R#, not in the middle of the node.
        var (ax, ay) = Anchor(machine, a, false, style);
        var (bx, by) = Anchor(machine, b, true, style);
        var dx = bx - ax;
        var dy = by - ay;
        var length = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));

        // The preferred label side: above for left-to-right arrows, below for right-to-left ones.
        var sx = dy / length;
        var sy = -dx / length;

        var cx = (ax + bx) / 2 + sx * bend;
        var cy = (ay + by) / 2 + sy * bend;
        if (bend < 0) (sx, sy) = (-sx, -sy);

        var (x1, y1) = Toward(ax, ay, cx, cy, AnchorReach(machine, a, false, cx - ax, cy - ay, style));
        var (x2, y2) = Toward(bx, by, cx, cy, AnchorReach(machine, b, true, cx - bx, cy - by, style) + 1);
        var path = bend == 0
            ? $"M {F(x1)} {F(y1)} L {F(x2)} {F(y2)}"
            : $"M {F(x1)} {F(y1)} Q {F(cx)} {F(cy)} {F(x2)} {F(y2)}";

        (double X, double Y) At(double t) =>
            ((1 - t) * (1 - t) * x1 + 2 * (1 - t) * t * cx + t * t * x2, (1 - t) * (1 - t) * y1 + 2 * (1 - t) * t * cy + t * t * y2);

        var points = Enumerable.Range(0, 25).Select(i => At(i / 24.0)).ToList();

        // Candidate spots along the arrow, on the outside of a bend first, then on the other side.
        var spots = new List<(double, double, double, double, double)>();
        foreach (var (t, cost) in new[] { (0.5, 0.0), (0.4, 2.0), (0.6, 2.0), (0.3, 5.0), (0.7, 5.0) })
        {
            var (px, py) = At(t);
            var tx = 2 * (1 - t) * (cx - x1) + 2 * t * (x2 - cx);
            var ty = 2 * (1 - t) * (cy - y1) + 2 * t * (y2 - cy);
            var tl = Math.Max(1e-6, Math.Sqrt(tx * tx + ty * ty));
            var (nx, ny) = (ty / tl, -tx / tl);
            if (nx * sx + ny * sy < 0) (nx, ny) = (-nx, -ny);
            spots.Add((px, py, nx, ny, cost));
            spots.Add((px, py, -nx, -ny, cost + (bend == 0 ? 1 : 12)));
        }
        return new Curve(a.Name, b.Name, rules, path, points, labels, spots, bend);
    }

    /// <summary>Tries each spot beside the arrow and keeps the one whose label covers the fewest lines, states and labels.</summary>
    private static List<EdgeLabelLine> Place(Curve curve, List<Curve> curves, List<(double X, double Y, double W, double H)> obstacles, DiagramStyle style)
    {
        if (curve.Labels.Count == 0) return [];
        var (w, h) = TextSize(curve.Labels, style);
        const double gap = 5;

        var best = (X: 0.0, Y: 0.0);
        var bestScore = double.MaxValue;
        foreach (var (px, py, nx, ny, cost) in curve.Spots)
        {
            // Push the box out along the normal until its nearest corner clears the arrow.
            var distance = Math.Abs(nx) * w / 2 + Math.Abs(ny) * h / 2 + gap;
            var x = px + nx * distance;
            var y = py + ny * distance;
            var box = (X: x - w / 2 - 2, Y: y - h / 2 - 2, W: w + 4, H: h + 4);

            var score = cost;
            foreach (var other in curves)
            {
                score += other.Points.Count(p => Inside(box, p)) * 30;
            }
            foreach (var o in obstacles)
            {
                score += Overlap(box, o) * 2;
            }
            if (score < bestScore)
            {
                bestScore = score;
                best = (x, y);
            }
        }

        var top = best.Y - h / 2 + style.LabelFont * 0.82;
        return curve.Labels.Select((l, i) => new EdgeLabelLine(l.Text, l.RuleId, best.X, top + i * style.LineHeight)).ToList();
    }

    private static (double W, double H) TextSize(IReadOnlyList<(string Text, string? RuleId)> labels, DiagramStyle style) =>
        (labels.Max(l => l.Text.Length) * CharWidth * style.LabelFont, labels.Count * style.LineHeight);

    private static (double X, double Y, double W, double H) TextBox(IReadOnlyList<(string Text, string? RuleId)> labels, double x, double baseline, DiagramStyle style)
    {
        var (w, h) = TextSize(labels, style);
        var top = baseline - style.LabelFont * 0.82;
        return (x - w / 2 - 2, top - 2, w + 4, h + 4);
    }

    private static (double X, double Y, double W, double H) LabelBox(EdgeShape edge, DiagramStyle style) =>
        edge.Lines.Count == 0
            ? (0, 0, 0, 0)
            : TextBox(edge.Lines.Select(l => (l.Text, l.RuleId)).ToList(), edge.Lines[0].X, edge.Lines[0].Y, style);

    private static (double X, double Y, double W, double H) LoopBox(Automaton machine, StateNode s, DiagramStyle style)
    {
        var extent = Reach(machine, s, 0, 1, style) + 50;
        return (s.X - extent, s.Y - extent, extent * 2, extent * 2);
    }

    /// <summary>The space a state takes: its text box for schema nodes, or the dot with its name underneath.</summary>
    private static (double X, double Y, double W, double H) NodeBox(Automaton machine, StateNode s, DiagramStyle style)
    {
        if (machine.IsMachineSchema)
        {
            var half = SchemaHalfWidth(s, style);
            return (s.X - half, s.Y - SchemaHalfHeight, half * 2, SchemaHalfHeight * 2);
        }
        var nameWidth = Math.Max(s.Name.Length * CharWidth * style.LabelFont, NodeRadius * 2);
        var bottom = s.Y + DotRadius + 20 + style.LabelFont * 0.3;
        return (s.X - Math.Max(nameWidth / 2, NodeRadius), s.Y - NodeRadius, Math.Max(nameWidth, NodeRadius * 2), bottom - (s.Y - NodeRadius));
    }

    private static bool Inside((double X, double Y, double W, double H) box, (double X, double Y) p) =>
        p.X >= box.X && p.X <= box.X + box.W && p.Y >= box.Y && p.Y <= box.Y + box.H;

    private static double Overlap((double X, double Y, double W, double H) a, (double X, double Y, double W, double H) b)
    {
        var w = Math.Min(a.X + a.W, b.X + b.W) - Math.Max(a.X, b.X);
        var h = Math.Min(a.Y + a.H, b.Y + b.H) - Math.Max(a.Y, b.Y);
        return w > 0 && h > 0 ? w * h / 10 : 0;
    }

    private static (double X, double Y) Cubic((double X, double Y) p0, (double X, double Y) p1, (double X, double Y) p2, (double X, double Y) p3, double t)
    {
        var u = 1 - t;
        return (u * u * u * p0.X + 3 * u * u * t * p1.X + 3 * u * t * t * p2.X + t * t * t * p3.X,
                u * u * u * p0.Y + 3 * u * u * t * p1.Y + 3 * u * t * t * p2.Y + t * t * t * p3.Y);
    }

    private static (double X, double Y) Toward(double x, double y, double tx, double ty, double distance)
    {
        var dx = tx - x;
        var dy = ty - y;
        var length = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
        return (x + dx / length * distance, y + dy / length * distance);
    }

    private static double DistanceToSegment(StateNode p, StateNode a, StateNode b)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var lengthSquared = dx * dx + dy * dy;
        if (lengthSquared == 0) return double.MaxValue;
        var t = Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / lengthSquared, 0, 1);
        var px = a.X + t * dx - p.X;
        var py = a.Y + t * dy - p.Y;
        return Math.Sqrt(px * px + py * py);
    }
}

