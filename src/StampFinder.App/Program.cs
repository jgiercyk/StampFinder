using StampFinder.Core;

namespace StampFinder.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        DataStore store;
        AppConfig config;
        ResultsFile results;
        try
        {
            store = new DataStore();
            config = store.LoadConfig();
            results = store.LoadResults();
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(
                "StampFinder could not load its data and did not start, so nothing was changed.\n\n" + ex.Message +
                "\n\nFix or remove the file named above (a .bak copy of the previous version sits next to it).",
                "StampFinder", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(new MainForm(store, config, results));
    }
}
