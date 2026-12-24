using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Elsewhere
{
    /// <summary>
    /// A small JSON reader, because JsonUtility can't read lists of mixed values or keys it doesn't know.
    /// Objects become Dictionary&lt;string, object&gt;, arrays List&lt;object&gt;, numbers double.
    /// </summary>
    public static class Json
    {
        public static object Parse(string s) { int i = 0; var v = Value(s, ref i); Skip(s, ref i); if (i != s.Length) throw Bad(i); return v; }

        static FormatException Bad(int i) => new FormatException("Bad JSON at character " + i);
        static void Skip(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Value(string s, ref int i)
        {
            Skip(s, ref i);
            if (i >= s.Length) throw Bad(i);
            switch (s[i])
            {
                case '{':
                {
                    var d = new Dictionary<string, object>(); i++;
                    Skip(s, ref i);
                    if (s[i] == '}') { i++; return d; }
                    while (true)
                    {
                        Skip(s, ref i);
                        string k = Str(s, ref i);
                        Skip(s, ref i);
                        if (s[i++] != ':') throw Bad(i);
                        d[k] = Value(s, ref i);
                        Skip(s, ref i);
                        char c = s[i++];
                        if (c == '}') return d;
                        if (c != ',') throw Bad(i);
                    }
                }
                case '[':
                {
                    var l = new List<object>(); i++;
                    Skip(s, ref i);
                    if (s[i] == ']') { i++; return l; }
                    while (true)
                    {
                        l.Add(Value(s, ref i));
                        Skip(s, ref i);
                        char c = s[i++];
                        if (c == ']') return l;
                        if (c != ',') throw Bad(i);
                    }
                }
                case '"': return Str(s, ref i);
                case 't': i += 4; return true;
                case 'f': i += 5; return false;
                case 'n': i += 4; return null;
                default:
                    int from = i;
                    while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                    if (i == from) throw Bad(i);
                    return double.Parse(s.Substring(from, i - from), CultureInfo.InvariantCulture);
            }
        }

        static string Str(string s, ref int i)
        {
            if (s[i] != '"') throw Bad(i);
            var b = new StringBuilder(); i++;
            while (s[i] != '"')
            {
                char c = s[i++];
                if (c != '\\') { b.Append(c); continue; }
                c = s[i++];
                switch (c)
                {
                    case 'n': b.Append('\n'); break;
                    case 't': b.Append('\t'); break;
                    case 'r': b.Append('\r'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'u': b.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber)); i += 4; break;
                    default: b.Append(c); break;
                }
            }
            i++;
            return b.ToString();
        }

        // Reading what Parse gave back.
        public static Dictionary<string, object> Obj(object o) => (Dictionary<string, object>)o;
        public static List<object> List(object o) => o as List<object> ?? new List<object>();
        public static object Get(object o, string key) => Obj(o).TryGetValue(key, out var v) ? v : null;
        public static string Text(object o, string key) => Get(o, key) as string ?? "";
        public static float Num(object o) => o is double d ? (float)d : 0f;
        public static float Num(object o, string key) => Num(Get(o, key));
        public static string[] Strings(object o) { var l = List(o); var a = new string[l.Count]; for (int k = 0; k < a.Length; k++) a[k] = (string)l[k]; return a; }
    }
}
