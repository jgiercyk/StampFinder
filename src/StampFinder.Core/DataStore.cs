using System.Text.Json;

namespace StampFinder.Core;

/// <summary>Owns the data folder and the JSON files in it.</summary>
public sealed class DataStore
{
    public const string HomeEnvironmentVariable = "STAMPFINDER_HOME";
    private const string AppFolderName = "StampFinder";
    private const string ConfigFileName = "config.json";
    private const string ResultsFileName = "results.json";
    private const string LogFileName = "stampfinder.log";
    private const string CredentialsFileName = "credentials.json";
    private const string BrowserFolderName = "browser";
    private const string ViewFileName = "view.json";
    private const string TopicsFileName = "topics.json";
    private const int SchemaWithSheetsAsAType = 2;
    private const int SchemaWithEventCovers = 3;
    private const string EventCoverWord = "event cover";
    private static readonly string[] SheetWordsOnceUnwanted = { "sheet", "sheetlet" };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    public DataStore(string? home = null)
    {
        Home = home
            ?? Environment.GetEnvironmentVariable(HomeEnvironmentVariable)
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppFolderName);
        Directory.CreateDirectory(Home);
    }

    public string Home { get; }
    public string ConfigPath => Path.Combine(Home, ConfigFileName);
    public string ResultsPath => Path.Combine(Home, ResultsFileName);
    public string LogPath => Path.Combine(Home, LogFileName);
    public string CredentialsPath => Path.Combine(Home, CredentialsFileName);
    public string BrowserDataPath => Path.Combine(Home, BrowserFolderName);
    public string ViewPath => Path.Combine(Home, ViewFileName);
    public string TopicsPath => Path.Combine(Home, TopicsFileName);

    /// <summary>Returns defaults when the file does not exist; throws when it exists but is unusable.</summary>
    public AppConfig LoadConfig()
    {
        var config = Load<AppConfig>(ConfigPath) ?? new AppConfig();
        if (config.SchemaVersion > AppConfig.CurrentSchemaVersion)
            throw new InvalidDataException(
                $"{ConfigPath} was written by a newer StampFinder (schema {config.SchemaVersion}).");
        Upgrade(config);
        var errors = ConfigValidator.Validate(config);
        if (errors.Count > 0)
            throw new InvalidDataException($"{ConfigPath} is not valid:\n- " + string.Join("\n- ", errors));
        return config;
    }

    /// <summary>
    /// Sheets used to be hidden through the unwanted-word list (and, before that, counted as a
    /// multiple). They are now a type with its own tick box, so the words leave those lists once.
    /// </summary>
    private static void Upgrade(AppConfig config)
    {
        if (config.SchemaVersion < SchemaWithSheetsAsAType)
        {
            bool IsSheetWord(string word) => SheetWordsOnceUnwanted.Contains((word ?? "").Trim(), StringComparer.OrdinalIgnoreCase);
            config.Settings.ExcludedListingWords?.RemoveAll(IsSheetWord);
            config.Settings.MultipleListingWords?.RemoveAll(IsSheetWord);
            config.SchemaVersion = SchemaWithSheetsAsAType;
        }
        // Event covers joined the first day cover type; a saved word list gains the word once.
        if (config.SchemaVersion < SchemaWithEventCovers)
        {
            var words = config.Settings.FirstDayCoverWords ??= new List<string>();
            if (!words.Contains(EventCoverWord, StringComparer.OrdinalIgnoreCase)) words.Add(EventCoverWord);
            config.SchemaVersion = SchemaWithEventCovers;
        }
    }

    /// <summary>The ticked condition/type boxes; defaults when never saved or unreadable (it is only a view preference).</summary>
    public ViewState LoadView()
    {
        try
        {
            var view = Load<ViewState>(ViewPath) ?? new ViewState();
            view.Types ??= new();
            view.KnownTypes ??= new();
            view.AdmitNewTypes();
            return view;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            var view = new ViewState();
            view.AdmitNewTypes();
            return view;
        }
    }

    public void SaveView(ViewState view) => Save(ViewPath, view);

    /// <summary>The topic names last read from the topic index; empty when never read or unreadable (they can be read again).</summary>
    public List<string> LoadTopics()
    {
        try
        {
            return Load<List<string>>(TopicsPath) ?? new List<string>();
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            return new List<string>();
        }
    }

    public void SaveTopics(List<string> topics) => Save(TopicsPath, topics);

    public void SaveConfig(AppConfig config)
    {
        var errors = ConfigValidator.Validate(config);
        if (errors.Count > 0)
            throw new InvalidDataException("Configuration not saved:\n- " + string.Join("\n- ", errors));
        Save(ConfigPath, config);
    }

    public ResultsFile LoadResults()
    {
        var results = Load<ResultsFile>(ResultsPath) ?? new ResultsFile();
        if (results.SchemaVersion > ResultsFile.CurrentSchemaVersion)
            throw new InvalidDataException(
                $"{ResultsPath} was written by a newer StampFinder (schema {results.SchemaVersion}).");
        results.SiteStatus = new Dictionary<string, SiteStatus>(results.SiteStatus, StringComparer.OrdinalIgnoreCase);
        results.Searched = new Dictionary<string, DateTime>(results.Searched ?? new(), StringComparer.OrdinalIgnoreCase);
        ResultMerger.AssignIds(results);   // results saved before listings had Ids
        results.SchemaVersion = ResultsFile.CurrentSchemaVersion;
        return results;
    }

    public void SaveResults(ResultsFile results) => Save(ResultsPath, results);

    public T? LoadFile<T>(string path) where T : class => Load<T>(path);

    public void SaveFile<T>(string path, T value) where T : class => Save(path, value);

    private static T? Load<T>(string path) where T : class
    {
        if (!File.Exists(path)) return null;
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), JsonOptions)
                ?? throw new InvalidDataException($"{path} is empty.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{path} is not valid JSON: {ex.Message}", ex);
        }
    }

    /// <summary>Temp file, read-back check, then swap; the previous version is kept as .bak.</summary>
    private static void Save<T>(string path, T value) where T : class
    {
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(value, JsonOptions));
        if (JsonSerializer.Deserialize<T>(File.ReadAllText(temp), JsonOptions) is null)
            throw new InvalidDataException($"Could not verify {temp}; {path} was left unchanged.");

        if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
        else File.Move(temp, path);
    }
}
