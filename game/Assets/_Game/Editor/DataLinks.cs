using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using GD.App.Sim;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.UnityLinker;

namespace GD.EditorTools
{
    /// <summary>Keeps the data records whole under IL2CPP's managed stripping (High): Newtonsoft builds them by reflection, so their
    /// constructors have no caller the linker can see and were stripped (the DataProbe failed in a web build: "Unable to find a
    /// constructor"). At every build it writes a link file with the record type of each topic in App/Sim/FeatureList.Topics()
    /// and of the DataProbe, and every one of our types those records hold (in fields, arrays, lists): no feature needs a link.xml.</summary>
    public sealed class DataLinks : IUnityLinkerProcessor
    {
        public int callbackOrder => 0;

        public string GenerateAdditionalLinkXmlFile(BuildReport report, UnityLinkerBuildPipelineData data)
        {
            var path = Path.GetFullPath("Library/GD/data-links.xml");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, Xml());
            return path;
        }

        /// <summary>The records to keep: the topics' entry types and, through their constructors and properties, the types they hold.</summary>
        public static List<Type> Records()
        {
            var found = new List<Type>();
            var roots = FeatureList.Topics().Select(t => t.EntryType).Append(DataProbe.Topic().EntryType);
            foreach (var t in roots) Walk(t, found);
            return found;
        }

        static void Walk(Type t, List<Type> found)
        {
            if (t.IsArray) { Walk(t.GetElementType(), found); return; }
            if (t.IsGenericType) foreach (var arg in t.GetGenericArguments()) Walk(arg, found);
            if (t.IsGenericType || t.Namespace == null || !t.Namespace.StartsWith("GD.") || found.Contains(t)) return; // only our own types
            found.Add(t);
            foreach (var c in t.GetConstructors()) foreach (var p in c.GetParameters()) Walk(p.ParameterType, found);
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance)) Walk(p.PropertyType, found);
        }

        /// <summary>The link.xml text: one preserved type per record, grouped by assembly.</summary>
        public static string Xml()
        {
            var xml = new StringBuilder("<linker>\n");
            foreach (var assembly in Records().GroupBy(t => t.Assembly.GetName().Name).OrderBy(g => g.Key))
            {
                xml.Append($"  <assembly fullname=\"{assembly.Key}\">\n");
                foreach (var t in assembly.OrderBy(t => t.FullName)) xml.Append($"    <type fullname=\"{t.FullName.Replace('+', '/')}\" preserve=\"all\" />\n");
                xml.Append("  </assembly>\n");
            }
            return xml.Append("</linker>\n").ToString();
        }
    }
}
