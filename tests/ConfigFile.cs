using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using Oxide.Core;
using Oxide.Core.Configuration;
using Oxide.Core.Extensions;
using Oxide.Core.Logging;
using Oxide.Core.Plugins;
using PluginConfig = Oxide.Plugins.VPNDetection.PluginConfig;

internal static partial class Tests
{
    // The plugin's own LoadConfig on real files, with as much of Oxide around it as that needs.
    static partial void ConfigFile()
    {
        string dir = Path.Combine(Path.GetTempPath(), "umod-config-" + Guid.NewGuid());
        Directory.CreateDirectory(dir);
        var oxide = new OxideMod();
        Set(oxide, "InstanceDirectory", dir);
        Set(oxide, "RootLogger", new CompoundLogger());
        Set(oxide, "extensionManager", new ExtensionManager(new CompoundLogger()));
        Set(oxide, "Config", new OxideConfig(Path.Combine(dir, "oxide.config.json")));
        typeof(Interface).GetProperty("Oxide").SetValue(null, oxide);
        string file = Path.Combine(dir, "VPNDetection.json");

        foreach (string text in new[]
        {
            "{\"ApiKey\":\"mine\",\"Cache minutes\":\"an hour\",\"Allowed addresses\":[\"203.0.113.7\"]}",
            "{\"ApiKey\":\"mine\",\"Allowed addresses\":[\"203.0.113.7\"]}",
            "{\"ApiKey\":\"mine\", oops",
        })
        {
            File.WriteAllText(file, text);
            PluginConfig read = Load(dir);
            Same("a config already there is left as it is", File.ReadAllText(file), text);
            bool whole = !text.Contains("oops");
            Same("its key is read when the file can be", read.ApiKey, whole ? "mine" : "");
            True("and its allowed list", read.Allows("203.0.113.7") == whole);
        }
        Directory.Delete(dir, true);
    }

    private static PluginConfig Load(string dir)
    {
        // Its constructor wants a running game, which reading a config doesn't.
        var plugin = (Oxide.Plugins.VPNDetection)RuntimeHelpers.GetUninitializedObject(typeof(Oxide.Plugins.VPNDetection));
        Set(plugin, "Name", "VPNDetection");
        Set(plugin, "Manager", new PluginManager(new CompoundLogger()) { ConfigPath = dir });
        typeof(Oxide.Plugins.VPNDetection).GetMethod("LoadConfig", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(plugin, null);
        return (PluginConfig)typeof(Oxide.Plugins.VPNDetection)
            .GetField("config", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(plugin);
    }

    private static void Set(object on, string name, object value)
    {
        for (Type type = on.GetType(); type != null; type = type.BaseType)
        {
            const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                | BindingFlags.DeclaredOnly;
            PropertyInfo property = type.GetProperty(name, Own);
            if (property != null && property.GetSetMethod(true) != null)
            {
                property.SetValue(on, value);
                return;
            }
            FieldInfo field = type.GetField(name, Own);
            if (field != null)
            {
                field.SetValue(on, value);
                return;
            }
        }
        throw new MissingMemberException(on.GetType().Name, name);
    }
}
