using CommunityToolkit.Mvvm.ComponentModel;
using ConfigFactory.Core;
using ConfigFactory.Core.Attributes;
using ConfigFactory.Models;
using NxEditor.PluginBase;
using System.Text.Json.Serialization;

namespace NxEditor.TotkPlugin;

public partial class TotkConfig : ConfigModule<TotkConfig>
{
    private static readonly string _portableFolderPath = Path.Combine(AppContext.BaseDirectory, ".portable");
    
    [JsonIgnore]
    public override string Name { get; } = "totk";

    [JsonIgnore]
    public override string LocalPath {
        get {
            if (Directory.Exists(_portableFolderPath)) {
                return Path.Combine(_portableFolderPath, nameof(TotkPlugin), "Config.json");
            }
            
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Name, "Config.json");
        }
    }

    [ObservableProperty]
    [property: Config(
        Header = "Game Path",
        Description = """
        The absolute path to your TotK RomFS game dump
        (e.g. F:\Games\Totk\RomFS)

        Required Files:
        - 'Pack/ZsDic.pack.zs'
        """,
        Category = "TotK")]
    [property: BrowserConfig(
        BrowserMode = BrowserMode.OpenFolder,
        InstanceBrowserKey = "totk-config-game-path",
        Title = "TotK RomFS Game Path")]
    private string _gamePath = string.Empty;

    [JsonIgnore]
    public string ZsDicPath => Path.Combine(GamePath, "Pack", "ZsDic.pack.zs");

    [ObservableProperty]
    [property: Config(
        Header = "zStd Compression Level",
        Description = "Compression level used when compressing with zStd\n(Restart required)",
        Category = "TotK")]
    [property: DropdownConfig(
        RuntimeItemsSourceMethodName = "GetCompressionLevels")]
    private string _zstdCompressionLevel = "16";

    [ObservableProperty]
    [property: Config(
        Header = "RESTBL Game Version",
        Description = "Game version used to fetch the string table for TotK when editing a RESTBL file",
        Category = "TotK")]
    [property: DropdownConfig("None", "1.0.0", "1.1.0", "1.1.1", "1.2.0", "1.2.1")]
    private string _restblGameVersion = "1.2.1";

    partial void OnGamePathChanged(string value)
    {
        Validate(() => GamePath, value => {
            bool isValid = !string.IsNullOrEmpty(value)
                && File.Exists(Path.Combine(value, "System", "RegionLangMask.txt"));
            TotkZstd.Reload(ZsDicPath);
            TotkZstd.SetLevel(Convert.ToInt32(ZstdCompressionLevel));
            return isValid;
        });
    }

    partial void OnRestblGameVersionChanged(string value)
    {
        SetRestblStrings(value);
    }

    partial void OnZstdCompressionLevelChanged(string value)
    {
        TotkZstd.SetLevel(Convert.ToInt32(value));
    }

    public static string[] GetCompressionLevels()
    {
        string[] result = new string[22];
        for (int i = 0; i < 22; i++) {
            result[i] = (i + 1).ToString();
        }

        return result;
    }

    public static void SetRestblStrings(string version)
    {
        if (string.IsNullOrEmpty(version) || version.Equals("none", StringComparison.CurrentCultureIgnoreCase)) {
            return;
        }

        if (Frontend.TryLocate(out ConfigPageModel? configPageModel) && configPageModel?.ConfigModules.TryGetValue("EpdConfig", out IConfigModule? module) == true) {
            module.Properties["RestblStrings"].Property.SetValue(module,
                Path.Combine(GlobalConfig.Shared.StorageFolder, "plugins", "NxEditor.TotkPlugin", "Resources", "Restbl", $"string-table-{version}.txt"));
        }
    }
}
