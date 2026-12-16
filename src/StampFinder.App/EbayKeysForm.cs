namespace StampFinder.App;

/// <summary>Enter, replace or remove the eBay developer keys. The stored secret is never displayed.</summary>
public partial class EbayKeysForm : Form
{
    private readonly CredentialStore _credentials;

    public EbayKeysForm(CredentialStore credentials)
    {
        InitializeComponent();
        _credentials = credentials;
        clientIdBox.Text = credentials.ClientId;
        var stored = credentials.Get() is not null;
        statusLabel.Text = stored
            ? "Keys are stored. Leave Cert ID blank to keep the stored secret."
            : "No keys are stored yet.";
        removeButton.Enabled = stored;
    }

    private void saveButton_Click(object sender, EventArgs e)
    {
        try
        {
            _credentials.Save(clientIdBox.Text.Trim(), secretBox.Text.Trim());
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
        {
            MessageBox.Show(this, "The keys were NOT saved.\n\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void removeButton_Click(object sender, EventArgs e)
    {
        var answer = MessageBox.Show(this, "Remove the stored eBay API keys? eBay searches will fail until new keys are entered.",
            Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
        if (answer != DialogResult.OK) return;
        try
        {
            _credentials.Clear();
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "The keys were NOT removed.\n\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
