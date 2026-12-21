namespace StampFinder.App;

/// <summary>Enter, replace or remove the HipStamp API key. The stored key is never displayed.</summary>
public partial class HipStampKeyForm : Form
{
    private readonly CredentialStore _credentials;

    public HipStampKeyForm(CredentialStore credentials, string docsUrl)
    {
        InitializeComponent();
        _credentials = credentials;
        infoLabel.Text = "StampFinder can search HipStamp through HipStamp's official API, which needs your own API key." +
            Environment.NewLine + Environment.NewLine +
            $"HipStamp gives keys on request (see {docsUrl}). The key is stored encrypted for your Windows account and is never shown again.";
        var stored = credentials.GetHipStampKey() is not null;
        statusLabel.Text = stored ? "A key is stored. Paste a new one to replace it." : "No key is stored yet.";
        removeButton.Enabled = stored;
    }

    private void saveButton_Click(object sender, EventArgs e)
    {
        try
        {
            _credentials.SaveHipStampKey(keyBox.Text.Trim());
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
        {
            MessageBox.Show(this, "The key was NOT saved.\n\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void removeButton_Click(object sender, EventArgs e)
    {
        var answer = MessageBox.Show(this, "Remove the stored HipStamp API key? A website set to the HipStamp API will fail until a new key is entered.",
            Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
        if (answer != DialogResult.OK) return;
        try
        {
            _credentials.ClearHipStampKey();
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
        {
            MessageBox.Show(this, "The key was NOT removed.\n\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
