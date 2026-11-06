// $filter OData : and, or, not, parenthèses ; comparaisons (eq, ne, lt, le, gt, ge) d'une propriété à un littéral ;
// startswith, endswith, contains. Littéraux : 'texte' (apostrophe doublée), nombre, true / false, null, GUID, date, date et heure.
using System.Globalization;
using System.Text.RegularExpressions;
using DataWorld.Api;

namespace DataWorld.OData;

enum LiteralKind { String, Number, Boolean, Guid, Date, DateTime, Null }

sealed record Literal(LiteralKind Kind, object? Value);

abstract record FilterNode;

sealed record Comparison(string Property, string Op, Literal Value) : FilterNode;

sealed record Call(string Function, string Property, Literal Value) : FilterNode;

sealed record And(FilterNode Left, FilterNode Right) : FilterNode;

sealed record Or(FilterNode Left, FilterNode Right) : FilterNode;

sealed record Not(FilterNode Operand) : FilterNode;

static partial class Filter
{
    [GeneratedRegex(@"\G\s*(?:(?<guid>[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})(?![\w-])"
        + @"|(?<datetime>\d{4}-\d{2}-\d{2}T\d{2}:\d{2}(?::\d{2}(?:\.\d+)?)?(?:Z|[+-]\d{2}:\d{2})?)"
        + @"|(?<date>\d{4}-\d{2}-\d{2})(?![\w:])"
        + @"|(?<number>-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?[mMdDfFlL]?)"
        + @"|'(?<string>(?:[^']|'')*)'"
        + @"|(?<name>[A-Za-z_][\w.]*)"
        + @"|(?<symbol>[(),]))")]
    private static partial Regex Token();

    sealed record Tok(string Type, string Text);

    public static FilterNode Parse(string filter)
    {
        var tokens = new List<Tok>();
        var position = 0;
        while (position < filter.Length && !string.IsNullOrWhiteSpace(filter[position..]))
        {
            var match = Token().Match(filter, position);
            if (!match.Success) throw Syntax(filter, position);
            var group = match.Groups.Cast<Group>().Skip(1).First(g => g.Success && !int.TryParse(g.Name, out _));
            tokens.Add(new Tok(group.Name, group.Value));
            position = match.Index + match.Length;
        }
        var parser = new Parser(filter, tokens);
        var node = parser.Or();
        if (!parser.End) throw ODataException.BadRequest($"Syntax error in $filter: unexpected '{parser.Peek!.Text}'.");
        return node;
    }

    static ODataException Syntax(string filter, int position) =>
        ODataException.BadRequest($"Syntax error at position {position} in '{filter}'.");

    sealed class Parser(string filter, List<Tok> tokens)
    {
        int _i;

        public bool End => _i >= tokens.Count;
        public Tok? Peek => End ? null : tokens[_i];

        bool IsName(string word) => Peek is { Type: "name" } t && t.Text == word;

        Tok Next() => End ? throw ODataException.BadRequest($"Syntax error: unexpected end of '{filter}'.") : tokens[_i++];

        void Expect(string symbol)
        {
            var t = Next();
            if (t.Type != "symbol" || t.Text != symbol) throw ODataException.BadRequest($"Syntax error in $filter: '{symbol}' expected, '{t.Text}' found.");
        }

        public FilterNode Or()
        {
            var left = And();
            while (IsName("or")) { _i++; left = new Or(left, And()); }
            return left;
        }

        FilterNode And()
        {
            var left = Unary();
            while (IsName("and")) { _i++; left = new And(left, Unary()); }
            return left;
        }

        FilterNode Unary()
        {
            if (IsName("not")) { _i++; return new Not(Unary()); }
            if (Peek is { Type: "symbol", Text: "(" })
            {
                _i++;
                var inner = Or();
                Expect(")");
                return inner;
            }
            var name = Next();
            if (name.Type != "name") throw ODataException.BadRequest($"Syntax error in $filter: property expected, '{name.Text}' found.");
            if (name.Text is "startswith" or "endswith" or "contains")
            {
                Expect("(");
                var property = Next();
                if (property.Type != "name") throw ODataException.BadRequest($"{name.Text}: property expected.");
                Expect(",");
                var value = Value(Next());
                Expect(")");
                return new Call(name.Text, property.Text, value);
            }
            var op = Next();
            if (op.Type != "name" || op.Text is not ("eq" or "ne" or "lt" or "le" or "gt" or "ge"))
                throw ODataException.BadRequest($"Syntax error in $filter: operator expected after '{name.Text}', '{op.Text}' found.");
            return new Comparison(name.Text, op.Text, Value(Next()));
        }

        static Literal Value(Tok t) => t.Type switch
        {
            "string" => new Literal(LiteralKind.String, t.Text.Replace("''", "'")),
            "number" => new Literal(LiteralKind.Number, double.Parse(t.Text.TrimEnd('m', 'M', 'd', 'D', 'f', 'F', 'l', 'L'), CultureInfo.InvariantCulture)),
            "guid" => new Literal(LiteralKind.Guid, Guid.Parse(t.Text)),
            "date" => new Literal(LiteralKind.Date, t.Text),
            "datetime" => new Literal(LiteralKind.DateTime,
                DateTime.Parse(t.Text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal)),
            "name" when t.Text is "true" or "false" => new Literal(LiteralKind.Boolean, t.Text == "true"),
            "name" when t.Text == "null" => new Literal(LiteralKind.Null, null),
            _ => throw ODataException.BadRequest($"Syntax error in $filter: value expected, '{t.Text}' found."),
        };
    }
}
