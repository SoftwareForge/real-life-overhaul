using System;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>The filter panel's finding helpers (TableFilterPanel): the game's parts by field, path and script, and what was found for the log.</summary>
    public sealed partial class TableFilterPanel
    {
        // The scripts on a prefab and under it, each with the type it derives from: what a switch not taken is made of.
        private static string Scripts(GameObject prefab)
        {
            var text = new StringBuilder();
            foreach (MonoBehaviour m in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (m != null && text.Length < 400)
                {
                    text.Append(text.Length > 0 ? ", " : string.Empty).Append(m.name).Append(':').Append(m.GetType().Name);
                    text.Append(m.GetType().BaseType != null ? "<" + m.GetType().BaseType.Name : string.Empty);
                }
            }
            return text.Length > 0 ? text.ToString() : "no scripts";
        }

        // The first object from here up that is a button: the funnel the badge sits on.
        private static Transform ButtonAbove(Transform from)
        {
            for (Transform t = from; t != null; t = t.parent)
            {
                if (t.GetComponent<Button>() != null)
                {
                    return t;
                }
            }
            return null;
        }

        private static Transform Copy(Transform root, Component live, GameObject rootCopy) => live != null ? Copy(root, live.gameObject, rootCopy) : null;

        private static Transform Copy(Transform root, GameObject live, GameObject rootCopy) => live != null && root != null ? TableTickBox.Same(root, live.transform, rootCopy) : null;

        private static string PathIn(Transform root, Transform t)
        {
            if (t == root)
            {
                return string.Empty;
            }
            if (t == null || !t.IsChildOf(root))
            {
                return null;
            }
            string path = t.name;
            for (Transform p = t.parent; p != null && p != root; p = p.parent)
            {
                path = p.name + "/" + path;
            }
            return path;
        }

        private static bool Derives(Type type, string name)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                if (t.Name == name)
                {
                    return true;
                }
            }
            return false;
        }

        // A field of the game's, public or not, on the type or a base type.
        private static T Field<T>(object owner, string name) where T : class
        {
            for (Type t = owner != null ? owner.GetType() : null; t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f != null)
                {
                    return f.GetValue(owner) as T;
                }
            }
            return null;
        }

        // Names and scripts two levels down, for the verbose log.
        private static string Describe(Transform t, int depth)
        {
            var sb = new StringBuilder();
            Describe(t, depth, sb);
            return sb.ToString();
        }

        private static void Describe(Transform t, int depth, StringBuilder sb)
        {
            sb.Append(t.name).Append('[');
            foreach (Component c in t.GetComponents<Component>())
            {
                if (c != null && !(c is Transform))
                {
                    sb.Append(c.GetType().Name).Append(',');
                }
            }
            var rect = t as RectTransform;
            if (rect != null)
            {
                sb.Append(' ').Append(rect.anchoredPosition.ToString()).Append(' ').Append(rect.rect.size.ToString());
            }
            sb.Append(']');
            if (depth <= 0 || t.childCount == 0)
            {
                return;
            }
            sb.Append(" {");
            for (int i = 0; i < t.childCount; i++)
            {
                sb.Append(i > 0 ? "; " : string.Empty);
                Describe(t.GetChild(i), depth - 1, sb);
            }
            sb.Append('}');
        }
    }
}
