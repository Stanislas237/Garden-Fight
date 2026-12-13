using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GardenFight.Data
{
    public sealed class JsonParseException : Exception
    {
        public int Line { get; }
        public JsonParseException(string message, int line) : base(message) { Line = line; }
    }

    /// <summary>
    /// Mini analyseur JSON sans dépendance (Unity n'embarque pas System.Text.Json) utilisable hors Unity.
    /// Types produits : Dictionary&lt;string,object&gt;, List&lt;object&gt;, double, string, bool, null.
    /// </summary>
    public static class MiniJson
    {
        public static object Parse(string text)
        {
            var p = new Parser(text ?? "");
            p.SkipWs();
            var v = p.ReadValue();
            p.SkipWs();
            if (!p.AtEnd) throw new JsonParseException("Texte inattendu après la fin du document JSON.", p.Line);
            return v;
        }

        public static string Serialize(object value, bool indent = true)
        {
            var sb = new StringBuilder();
            Write(sb, value, indent, 0);
            return sb.ToString();
        }

        private static void Write(StringBuilder sb, object v, bool indent, int level)
        {
            switch (v)
            {
                case null: sb.Append("null"); break;
                case string s: WriteString(sb, s); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case int i: sb.Append(i.ToString(CultureInfo.InvariantCulture)); break;
                case long l: sb.Append(l.ToString(CultureInfo.InvariantCulture)); break;
                case float f: sb.Append(f.ToString("R", CultureInfo.InvariantCulture)); break;
                case double d: sb.Append(d.ToString("R", CultureInfo.InvariantCulture)); break;
                case IDictionary<string, object> dict:
                    sb.Append('{');
                    bool first = true;
                    foreach (var kv in dict)
                    {
                        if (!first) sb.Append(',');
                        first = false;
                        NewLine(sb, indent, level + 1);
                        WriteString(sb, kv.Key);
                        sb.Append(indent ? ": " : ":");
                        Write(sb, kv.Value, indent, level + 1);
                    }
                    if (!first) NewLine(sb, indent, level);
                    sb.Append('}');
                    break;
                case System.Collections.IEnumerable list:
                    sb.Append('[');
                    bool firstItem = true;
                    foreach (var item in list)
                    {
                        if (!firstItem) sb.Append(',');
                        firstItem = false;
                        NewLine(sb, indent, level + 1);
                        Write(sb, item, indent, level + 1);
                    }
                    if (!firstItem) NewLine(sb, indent, level);
                    sb.Append(']');
                    break;
                default: throw new InvalidOperationException("Type non sérialisable en JSON : " + v.GetType());
            }
        }

        private static void NewLine(StringBuilder sb, bool indent, int level)
        {
            if (!indent) return;
            sb.Append('\n').Append(' ', level * 2);
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        private sealed class Parser
        {
            private readonly string _s;
            private int _i;
            public int Line { get; private set; } = 1;
            public bool AtEnd => _i >= _s.Length;

            public Parser(string s) { _s = s; if (_s.Length > 0 && _s[0] == '\uFEFF') _i = 1; }

            public void SkipWs()
            {
                while (_i < _s.Length)
                {
                    char c = _s[_i];
                    if (c == '\n') { Line++; _i++; }
                    else if (c == ' ' || c == '\t' || c == '\r') _i++;
                    else break;
                }
            }

            public object ReadValue()
            {
                if (AtEnd) throw new JsonParseException("Fin de fichier inattendue.", Line);
                char c = _s[_i];
                if (c == '{') return ReadObject();
                if (c == '[') return ReadArray();
                if (c == '"') return ReadString();
                if (c == 't') return Literal("true", true);
                if (c == 'f') return Literal("false", false);
                if (c == 'n') return Literal("null", null);
                return ReadNumber();
            }

            private object Literal(string word, object value)
            {
                if (string.CompareOrdinal(_s, _i, word, 0, word.Length) != 0) throw new JsonParseException("Valeur inconnue (attendu : " + word + ").", Line);
                _i += word.Length;
                return value;
            }

            private object ReadNumber()
            {
                int start = _i;
                while (_i < _s.Length && "+-0123456789.eE".IndexOf(_s[_i]) >= 0) _i++;
                string t = _s.Substring(start, _i - start);
                if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
                    throw new JsonParseException("Nombre invalide : '" + (t.Length == 0 ? _s[start].ToString() : t) + "'.", Line);
                return d;
            }

            private string ReadString()
            {
                _i++; // "
                var sb = new StringBuilder();
                while (true)
                {
                    if (AtEnd) throw new JsonParseException("Chaîne de caractères non terminée.", Line);
                    char c = _s[_i++];
                    if (c == '"') break;
                    if (c == '\\')
                    {
                        if (AtEnd) throw new JsonParseException("Séquence d'échappement incomplète.", Line);
                        char e = _s[_i++];
                        switch (e)
                        {
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'u':
                                if (_i + 4 > _s.Length || !int.TryParse(_s.Substring(_i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code))
                                    throw new JsonParseException("Séquence \\u invalide.", Line);
                                sb.Append((char)code); _i += 4; break;
                            default: sb.Append(e); break;
                        }
                    }
                    else { if (c == '\n') Line++; sb.Append(c); }
                }
                return sb.ToString();
            }

            private List<object> ReadArray()
            {
                var list = new List<object>();
                _i++; SkipWs();
                if (!AtEnd && _s[_i] == ']') { _i++; return list; }
                while (true)
                {
                    SkipWs();
                    list.Add(ReadValue());
                    SkipWs();
                    if (AtEnd) throw new JsonParseException("Tableau non terminé (']' manquant).", Line);
                    char c = _s[_i++];
                    if (c == ']') return list;
                    if (c != ',') throw new JsonParseException("Virgule ou ']' attendu dans un tableau.", Line);
                }
            }

            private Dictionary<string, object> ReadObject()
            {
                var dict = new Dictionary<string, object>();
                _i++; SkipWs();
                if (!AtEnd && _s[_i] == '}') { _i++; return dict; }
                while (true)
                {
                    SkipWs();
                    if (AtEnd || _s[_i] != '"') throw new JsonParseException("Nom de champ entre guillemets attendu.", Line);
                    string key = ReadString();
                    SkipWs();
                    if (AtEnd || _s[_i++] != ':') throw new JsonParseException("':' attendu après le nom de champ '" + key + "'.", Line);
                    SkipWs();
                    dict[key] = ReadValue();
                    SkipWs();
                    if (AtEnd) throw new JsonParseException("Objet non terminé ('}' manquant).", Line);
                    char c = _s[_i++];
                    if (c == '}') return dict;
                    if (c != ',') throw new JsonParseException("Virgule ou '}' attendu dans un objet.", Line);
                }
            }
        }
    }
}
