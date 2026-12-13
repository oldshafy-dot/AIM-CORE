using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SimpleJSON
{
    public enum JSONNodeType { Array=1, Object=2, String=3, Number=4, NullValue=5, Boolean=6, None=7, Custom=255 }

    public class JSONNode
    {
        private JSONNodeType _tag;
        private string _value;
        private Dictionary<string,JSONNode> _obj;
        private List<JSONNode> _arr;

        public JSONNode() { _tag = JSONNodeType.None; }
        private JSONNode(JSONNodeType tag) { _tag = tag; if(tag==JSONNodeType.Object)_obj=new Dictionary<string,JSONNode>(); if(tag==JSONNodeType.Array)_arr=new List<JSONNode>(); }
        private JSONNode(string value) { _tag=JSONNodeType.String; _value=value; }
        private JSONNode(double value) { _tag=JSONNodeType.Number; _value=value.ToString("R",CultureInfo.InvariantCulture); }
        private JSONNode(bool value) { _tag=JSONNodeType.Boolean; _value=value?"true":"false"; }

        public JSONNode this[string key]
        {
            get { JSONNode n; return _obj!=null && key!=null && _obj.TryGetValue(key,out n) ? n : null; }
        }
        public JSONNode this[int index]
        {
            get { return _arr!=null && index>=0 && index<_arr.Count ? _arr[index] : null; }
        }
        public JSONNodeType Tag { get { return _tag; } }
        public bool IsObject { get { return _tag==JSONNodeType.Object; } }
        public bool IsArray { get { return _tag==JSONNodeType.Array; } }
        public bool IsNull { get { return _tag==JSONNodeType.NullValue || _tag==JSONNodeType.None; } }
        public bool IsBoolean { get { return _tag==JSONNodeType.Boolean; } }
        public bool IsNumber { get { return _tag==JSONNodeType.Number; } }
        public bool IsString { get { return _tag==JSONNodeType.String; } }
        public int Count { get { return _arr!=null ? _arr.Count : (_obj!=null ? _obj.Count : 0); } }
        public bool AsBool { get { bool b; return Boolean.TryParse(_value,out b) && b; } set { _tag=JSONNodeType.Boolean; _value=value?"true":"false"; } }
        public double AsDouble { get { double d; return Double.TryParse(_value,NumberStyles.Float,CultureInfo.InvariantCulture,out d)?d:0d; } }
        public int AsInt { get { int i; return Int32.TryParse(_value,NumberStyles.Integer,CultureInfo.InvariantCulture,out i)?i:(int)AsDouble; } }
        public string Value { get { return _value ?? ""; } }
        public override string ToString() { return Write(this); }

        public static JSONNode Parse(string json)
        {
            try { int p=0; Skip(json,ref p); JSONNode n=Read(json,ref p); return n ?? new JSONNode(); }
            catch { return new JSONNode(); }
        }

        private static void Skip(string s,ref int p){ while(p<s.Length && Char.IsWhiteSpace(s[p])) p++; }
        private static JSONNode Read(string s,ref int p)
        {
            Skip(s,ref p); if(p>=s.Length)return null;
            char c=s[p];
            if(c=='{') return ReadObject(s,ref p);
            if(c=='[') return ReadArray(s,ref p);
            if(c=='"') return new JSONNode(ReadString(s,ref p));
            if(s.Substring(p).StartsWith("true",StringComparison.Ordinal)){p+=4;return new JSONNode(true);}
            if(s.Substring(p).StartsWith("false",StringComparison.Ordinal)){p+=5;return new JSONNode(false);}
            if(s.Substring(p).StartsWith("null",StringComparison.Ordinal)){p+=4;return new JSONNode(JSONNodeType.NullValue);}
            int start=p; while(p<s.Length && "-+0123456789.eE".IndexOf(s[p])>=0)p++;
            double d; if(Double.TryParse(s.Substring(start,p-start),NumberStyles.Float,CultureInfo.InvariantCulture,out d))return new JSONNode(d);
            return new JSONNode();
        }
        private static JSONNode ReadObject(string s,ref int p)
        {
            JSONNode n=new JSONNode(JSONNodeType.Object); p++; Skip(s,ref p);
            while(p<s.Length && s[p]!='}')
            {
                string k=ReadString(s,ref p); Skip(s,ref p); if(p>=s.Length||s[p]!=':')break; p++; n._obj[k]=Read(s,ref p); Skip(s,ref p);
                if(p<s.Length&&s[p]==','){p++;Skip(s,ref p);}else break;
            }
            if(p<s.Length&&s[p]=='}')p++; return n;
        }
        private static JSONNode ReadArray(string s,ref int p)
        {
            JSONNode n=new JSONNode(JSONNodeType.Array); p++; Skip(s,ref p);
            while(p<s.Length&&s[p]!=']'){n._arr.Add(Read(s,ref p));Skip(s,ref p);if(p<s.Length&&s[p]==','){p++;Skip(s,ref p);}else break;}
            if(p<s.Length&&s[p]==']')p++; return n;
        }
        private static string ReadString(string s,ref int p)
        {
            if(p>=s.Length||s[p]!='"')return ""; p++; var b=new StringBuilder();
            while(p<s.Length){char c=s[p++];if(c=='"')break;if(c!='\\'){b.Append(c);continue;}if(p>=s.Length)break;char e=s[p++];switch(e){case '"':b.Append('"');break;case '\\':b.Append('\\');break;case '/':b.Append('/');break;case 'b':b.Append('\b');break;case 'f':b.Append('\f');break;case 'n':b.Append('\n');break;case 'r':b.Append('\r');break;case 't':b.Append('\t');break;case 'u':if(p+4<=s.Length){int x; if(Int32.TryParse(s.Substring(p,4),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out x)){b.Append((char)x);p+=4;}}break;default:b.Append(e);break;}}return b.ToString();
        }
        private static string Write(JSONNode n)
        {
            if(n==null||n.IsNull)return "null"; if(n.IsString)return "\""+n.Value.Replace("\\","\\\\").Replace("\"","\\\"")+"\""; if(n.IsBoolean||n.IsNumber)return n._value;
            if(n.IsArray){var b=new StringBuilder("[");for(int i=0;i<n._arr.Count;i++){if(i>0)b.Append(',');b.Append(Write(n._arr[i]));}return b.Append(']').ToString();}
            if(n.IsObject){var b=new StringBuilder("{");bool first=true;foreach(var kv in n._obj){if(!first)b.Append(',');first=false;b.Append("\"").Append(kv.Key.Replace("\"","\\\"")).Append("\":").Append(Write(kv.Value));}return b.Append('}').ToString();}
            return "{}";
        }
    }
}
