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
    IReadOnlyList<EdgeLabelLine> Lines);

/// <summary>
/// Lays out arrows the way state diagrams are drawn by hand: forward arrows straight with
/// the label above, a reverse arrow arcing below, self-loops on the free side of the state,
/// and every rule on an arrow stacked as its own line. Every machine uses the dot
/// notation from class: a small dot per state, its name underneath, a ring for final states.
/// </summary>
public static class DiagramGeometry
{
    public const double DotRadius = 7;
    public const double Width = 900;
    public const double Height = 520;
    private const double LineHeight = 17;

    public static string F(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);

    /// <summary>How far from a state's centre arrows start and end.</summary>
    public const double NodeRadius = DotRadius + 4;

    /// <summary>Half the width of a machine-schema node, whose body is its machine text, e.g. "R# E Ⓨ R".</summary>
    public static double SchemaHalfWidth(StateNode s) => Math.Max(14, SchemaText(s).Length * 5.4 + 9);

    public const double SchemaHalfHeight = 15;

    /// <summary>How the node's machine is printed: tokens separated by spaces, Y and N circled.</summary>
    public static string SchemaText(StateNode s) =>
        MachineSchema.Normalize(s.Machine).Replace("Y", "Ⓨ").Replace("N", "Ⓝ");

    /// <summary>
    /// Distance from a node's centre to its outline in the direction (dx, dy): a circle for dot
    /// states, an ellipse around the text for machine-schema nodes.
    /// </summary>
    public static double Reach(Automaton machine, StateNode s, double dx, double dy)
    {
        if (!machine.IsMachineSchema) return NodeRadius;
        var length = Math.Max(1e-6, Math.Sqrt(dx * dx + dy * dy));
        var (cos, sin) = (dx / length, dy / length);
        var rx = SchemaHalfWidth(s) + 3;
        const double ry = SchemaHalfHeight + 3;
        return 1 / Math.Sqrt(cos * cos / (rx * rx) + sin * sin / (ry * ry));
    }

    /// <summary>World-space box around every state, with room for loops and labels.</summary>
    public static (double X, double Y, double W, double H) Bounds(Automaton machine)
    {
        if (machine.States.Count == 0) return (0, 0, Width, Height);
        var r = NodeRadius;
        var wide = machine.IsMachineSchema ? machine.States.Max(SchemaHalfWidth) : r;
        var minX = machine.States.Min(s => s.X) - wide - 70;
        var maxX = machine.States.Max(s => s.X) + wide + 60;
        var minY = machine.States.Min(s => s.Y) - r - 90;
        var maxY = machine.States.Max(s => s.Y) + r + 90;
        return (minX, minY, maxX - minX, maxY - minY);
    }

    public static IEnumerable<EdgeShape> Edges(Automaton machine)
    {
        var groups = machine.Transitions
            .GroupBy(t => (t.From, t.To))
            .ToList();

        foreach (var group in groups)
        {
            var a = machine.FindState(group.Key.From);
            var b = machine.FindState(group.Key.To);
            if (a is null || b is null) continue;

            var rules = group.ToList();
            var labels = machine.IsMachineSchema ? SchemaLabel(rules) : LabelLines(machine.Kind, rules);

            if (a == b)
            {
                yield return Loop(machine, a, rules, labels);
                continue;
            }

            var hasReverse = groups.Any(g => g.Key.From == b.Name && g.Key.To == a.Name);
            var blocked = machine.States.Any(c => c != a && c != b && DistanceToSegment(c, a, b) < Reach(machine, c, b.Y - a.Y, a.X - b.X) + 12);
            var bend = blocked ? 58 : hasReverse ? 30 : 0;
            yield return Arc(machine, a, b, rules, labels, bend);
        }
    }

    /// <summary>A schema arrow shows the scanned symbols ("b, #"); an unlabelled arrow means "on any symbol".</summary>
    private static List<(string Text, string? RuleId)> SchemaLabel(List<TransitionRule> rules)
    {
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

    private static EdgeShape Loop(Automaton machine, StateNode s, List<TransitionRule> rules, List<(string Text, string? RuleId)> labels)
    {
        var angle = FreeDirection(machine, s);
        var (ux, uy) = (Math.Cos(angle), Math.Sin(angle));
        var r = Reach(machine, s, ux, uy);
        const double reach = 48;
        const double labelDistance = 46;

        (double X, double Y) At(double offset, double distance) =>
            (s.X + Math.Cos(angle + offset) * distance, s.Y + Math.Sin(angle + offset) * distance);

        var start = At(-0.52, r);
        var end = At(0.52, r);
        var c1 = At(-0.62, r + reach);
        var c2 = At(0.62, r + reach);
        var path = $"M {F(start.X)} {F(start.Y)} C {F(c1.X)} {F(c1.Y)}, {F(c2.X)} {F(c2.Y)}, {F(end.X)} {F(end.Y)}";

        var lx = s.X + ux * (r + labelDistance);
        var ly = s.Y + uy * (r + labelDistance);
        string anchor;
        List<EdgeLabelLine> lines;
        if (Math.Abs(ux) > 0.7)
        {
            anchor = ux > 0 ? "start" : "end";
            var top = ly - (labels.Count - 1) * LineHeight / 2 + 4;
            lines = labels.Select((l, i) => new EdgeLabelLine(l.Text, l.RuleId, lx + ux * 4, top + i * LineHeight)).ToList();
        }
        else
        {
            anchor = "middle";
            lines = uy < 0
                ? labels.Select((l, i) => new EdgeLabelLine(l.Text, l.RuleId, lx, ly - (labels.Count - 1 - i) * LineHeight)).ToList()
                : labels.Select((l, i) => new EdgeLabelLine(l.Text, l.RuleId, lx, ly + 10 + i * LineHeight)).ToList();
        }
        return new EdgeShape(s.Name, s.Name, rules, path, anchor, lines);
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

    private static EdgeShape Arc(Automaton machine, StateNode a, StateNode b, List<TransitionRule> rules, List<(string Text, string? RuleId)> labels, double bend)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var length = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));

        // The label side: above for left-to-right arrows, below for right-to-left ones.
        var sx = dy / length;
        var sy = -dx / length;

        var cx = (a.X + b.X) / 2 + sx * bend;
        var cy = (a.Y + b.Y) / 2 + sy * bend;

        var (x1, y1) = Toward(a.X, a.Y, cx, cy, Reach(machine, a, cx - a.X, cy - a.Y));
        var (x2, y2) = Toward(b.X, b.Y, cx, cy, Reach(machine, b, cx - b.X, cy - b.Y) + 1);
        var path = bend == 0
            ? $"M {F(x1)} {F(y1)} L {F(x2)} {F(y2)}"
            : $"M {F(x1)} {F(y1)} Q {F(cx)} {F(cy)} {F(x2)} {F(y2)}";

        var mx = 0.25 * x1 + 0.5 * cx + 0.25 * x2;
        var my = 0.25 * y1 + 0.5 * cy + 0.25 * y2;
        var lx = mx + sx * 12;
        var ly = my + sy * 12;

        string anchor;
        List<EdgeLabelLine> lines;
        if (Math.Abs(sx) > 0.75)
        {
            anchor = sx > 0 ? "start" : "end";
            var top = ly - (labels.Count - 1) * LineHeight / 2 + 4;
            lines = labels.Select((l, i) => new EdgeLabelLine(l.Text, l.RuleId, lx, top + i * LineHeight)).ToList();
        }
        else
        {
            anchor = "middle";
            lines = sy < 0
                ? labels.Select((l, i) => new EdgeLabelLine(l.Text, l.RuleId, lx, ly - (labels.Count - 1 - i) * LineHeight)).ToList()
                : labels.Select((l, i) => new EdgeLabelLine(l.Text, l.RuleId, lx, ly + 10 + i * LineHeight)).ToList();
        }

        return new EdgeShape(a.Name, b.Name, rules, path, anchor, lines);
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
