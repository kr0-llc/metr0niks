using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SailOut
{
    // Reads the boss (SoJuggernaut.Instance) and the Breaker's arms (SoBreakerArms.Instance) for the game HUD without a compile-time link:
    // other agents build those classes in parallel, and a view must never stop the build. Members are found by name (property or field), cached,
    // and a missing class or member reads as "not there". Names used: Hp MaxHp Phase Landed (boss); Heat Atb RingActive RingT LastGrade (Breaker).
    public sealed class SoHudLink
    {
        readonly string typeName; Type type; float retryAt; object inst;
        readonly Dictionary<string, MemberInfo> members = new Dictionary<string, MemberInfo>();
        public SoHudLink(string name) { typeName = name; }

        public object Instance
        {
            get
            {
                if (type == null)
                {
                    if (Time.unscaledTime < retryAt) return null;
                    retryAt = Time.unscaledTime + 2f;
                    foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        if (!a.GetName().Name.StartsWith("SailOut")) continue;
                        type = a.GetType("SailOut." + typeName); if (type != null) break;
                    }
                    if (type == null) return null;
                }
                var m = Member("Instance", true);
                inst = m is PropertyInfo p ? p.GetValue(null) : m is FieldInfo f ? f.GetValue(null) : null;
                if (inst is UnityEngine.Object o && !o) inst = null;
                return inst;
            }
        }

        MemberInfo Member(string n, bool stat = false)
        {
            if (type == null) return null;
            string key = (stat ? "s:" : "i:") + n;
            if (members.TryGetValue(key, out var m)) return m;
            var fl = BindingFlags.Public | BindingFlags.NonPublic | (stat ? BindingFlags.Static : BindingFlags.Instance);
            m = (MemberInfo)type.GetProperty(n, fl) ?? type.GetField(n, fl);
            members[key] = m; return m;
        }

        object Raw(string n)
        {
            var o = Instance; if (o == null) return null;
            var m = Member(n);
            try { return m is PropertyInfo p ? p.GetValue(o) : m is FieldInfo f ? f.GetValue(o) : null; } catch { return null; }
        }

        public bool Has => Instance != null;

        public float Num(string n, float def = 0f)
        {
            var v = Raw(n);
            switch (v)
            {
                case null: return def;
                case float f: return f;
                case int i: return i;
                case bool b: return b ? 1f : 0f;
                case double d: return (float)d;
                case Enum e: return Convert.ToInt32(e);
                default: return def;
            }
        }

        public bool Flag(string n) => Num(n, 0f) > 0.5f;
        public string Text(string n) { var v = Raw(n); return v == null ? null : v.ToString(); }
        public bool Exists(string n) => Instance != null && Member(n) != null;

        public Vector3? Position()
        {
            var o = Instance as Component; return o ? o.transform.position : (Vector3?)null;
        }
    }
}
