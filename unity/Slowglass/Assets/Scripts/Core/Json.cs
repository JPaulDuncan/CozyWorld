using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Slowglass.Core
{
    /// <summary>
    /// A minimal, allocation-conscious JSON reader.
    ///
    /// Slowglass.Core is compiled with <c>noEngineReferences</c> so that the whole
    /// balance layer can be unit-tested and simulated outside Unity. That rules out
    /// JsonUtility (engine) and pulling in Newtonsoft (a package dependency), so the
    /// content loader carries its own parser. It only needs to read the shipped
    /// content files, so it supports exactly what those files contain and nothing more.
    /// </summary>
    public static class Json
    {
        public static JsonValue Parse(string text)
        {
            int i = 0;
            JsonValue v = ParseValue(text, ref i);
            SkipWhitespace(text, ref i);
            if (i < text.Length)
                throw new FormatException($"Trailing content at index {i}");
            return v;
        }

        static JsonValue ParseValue(string s, ref int i)
        {
            SkipWhitespace(s, ref i);
            if (i >= s.Length) throw new FormatException("Unexpected end of input");

            switch (s[i])
            {
                case '{': return ParseObject(s, ref i);
                case '[': return ParseArray(s, ref i);
                case '"': return JsonValue.Str(ParseString(s, ref i));
                case 't': Expect(s, ref i, "true"); return JsonValue.Bool(true);
                case 'f': Expect(s, ref i, "false"); return JsonValue.Bool(false);
                case 'n': Expect(s, ref i, "null"); return JsonValue.Null();
                default: return JsonValue.Num(ParseNumber(s, ref i));
            }
        }

        static JsonValue ParseObject(string s, ref int i)
        {
            var map = new Dictionary<string, JsonValue>(StringComparer.Ordinal);
            i++; // '{'
            SkipWhitespace(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return JsonValue.Obj(map); }

            while (true)
            {
                SkipWhitespace(s, ref i);
                string key = ParseString(s, ref i);
                SkipWhitespace(s, ref i);
                if (s[i] != ':') throw new FormatException($"Expected ':' at {i}");
                i++;
                map[key] = ParseValue(s, ref i);
                SkipWhitespace(s, ref i);
                if (i >= s.Length) throw new FormatException("Unterminated object");
                if (s[i] == ',') { i++; continue; }
                if (s[i] == '}') { i++; break; }
                throw new FormatException($"Expected ',' or '}}' at {i}");
            }
            return JsonValue.Obj(map);
        }

        static JsonValue ParseArray(string s, ref int i)
        {
            var list = new List<JsonValue>();
            i++; // '['
            SkipWhitespace(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return JsonValue.Arr(list); }

            while (true)
            {
                list.Add(ParseValue(s, ref i));
                SkipWhitespace(s, ref i);
                if (i >= s.Length) throw new FormatException("Unterminated array");
                if (s[i] == ',') { i++; continue; }
                if (s[i] == ']') { i++; break; }
                throw new FormatException($"Expected ',' or ']' at {i}");
            }
            return JsonValue.Arr(list);
        }

        static string ParseString(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException($"Expected string at {i}");
            i++;
            var sb = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }

                char e = s[i++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16));
                        i += 4;
                        break;
                    default: throw new FormatException($"Bad escape '\\{e}' at {i}");
                }
            }
            throw new FormatException("Unterminated string");
        }

        static double ParseNumber(string s, ref int i)
        {
            int start = i;
            if (i < s.Length && (s[i] == '-' || s[i] == '+')) i++;
            while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.' ||
                                    s[i] == 'e' || s[i] == 'E' ||
                                    s[i] == '-' || s[i] == '+')) i++;
            string slice = s.Substring(start, i - start);
            if (!double.TryParse(slice, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
                throw new FormatException($"Bad number '{slice}' at {start}");
            return d;
        }

        static void Expect(string s, ref int i, string literal)
        {
            if (i + literal.Length > s.Length ||
                string.CompareOrdinal(s, i, literal, 0, literal.Length) != 0)
                throw new FormatException($"Expected '{literal}' at {i}");
            i += literal.Length;
        }

        static void SkipWhitespace(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }
    }

    public enum JsonKind { Null, Bool, Number, String, Array, Object }

    /// <summary>A parsed JSON node. Accessors are forgiving by design: content
    /// files carry optional fields and `_comment` keys, and a missing value should
    /// yield a caller-supplied default rather than throw.</summary>
    public sealed class JsonValue
    {
        public JsonKind Kind { get; private set; }

        double _number;
        bool _bool;
        string _string;
        List<JsonValue> _array;
        Dictionary<string, JsonValue> _object;

        public static JsonValue Null() => new JsonValue { Kind = JsonKind.Null };
        public static JsonValue Bool(bool b) => new JsonValue { Kind = JsonKind.Bool, _bool = b };
        public static JsonValue Num(double d) => new JsonValue { Kind = JsonKind.Number, _number = d };
        public static JsonValue Str(string s) => new JsonValue { Kind = JsonKind.String, _string = s };
        public static JsonValue Arr(List<JsonValue> a) => new JsonValue { Kind = JsonKind.Array, _array = a };
        public static JsonValue Obj(Dictionary<string, JsonValue> o) => new JsonValue { Kind = JsonKind.Object, _object = o };

        public bool IsNull => Kind == JsonKind.Null;
        public int Count => Kind == JsonKind.Array ? _array.Count : 0;

        public IReadOnlyList<JsonValue> Items =>
            Kind == JsonKind.Array ? (IReadOnlyList<JsonValue>)_array : Array.Empty<JsonValue>();

        public IEnumerable<KeyValuePair<string, JsonValue>> Fields =>
            Kind == JsonKind.Object
                ? (IEnumerable<KeyValuePair<string, JsonValue>>)_object
                : Array.Empty<KeyValuePair<string, JsonValue>>();

        public JsonValue this[int index] =>
            Kind == JsonKind.Array && index >= 0 && index < _array.Count ? _array[index] : Null();

        public JsonValue this[string key] =>
            Kind == JsonKind.Object && _object.TryGetValue(key, out var v) ? v : Null();

        public bool Has(string key) => Kind == JsonKind.Object && _object.ContainsKey(key);

        public double AsDouble(double fallback = 0.0) =>
            Kind == JsonKind.Number ? _number : fallback;

        public float AsFloat(float fallback = 0f) =>
            Kind == JsonKind.Number ? (float)_number : fallback;

        public int AsInt(int fallback = 0) =>
            Kind == JsonKind.Number ? (int)Math.Round(_number) : fallback;

        public bool AsBool(bool fallback = false) =>
            Kind == JsonKind.Bool ? _bool : fallback;

        public string AsString(string fallback = null) =>
            Kind == JsonKind.String ? _string : fallback;

        /// <summary>Reads a `[lo, hi]` pair, which the content files use for bands
        /// and ranges throughout.</summary>
        public void AsRange(out float lo, out float hi, float loFallback = 0f, float hiFallback = 0f)
        {
            lo = this[0].AsFloat(loFallback);
            hi = this[1].AsFloat(hiFallback);
        }

        public List<string> AsStringList()
        {
            var result = new List<string>();
            foreach (var item in Items)
            {
                string s = item.AsString();
                if (s != null) result.Add(s);
            }
            return result;
        }
    }
}
