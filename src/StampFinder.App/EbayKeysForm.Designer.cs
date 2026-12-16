namespace StampFinder.App;

partial class EbayKeysForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        this.infoLabel = new System.Windows.Forms.Label();
        this.clientIdLabel = new System.Windows.Forms.Label();
        this.clientIdBox = new System.Windows.Forms.TextBox();
        this.secretLabel = new System.Windows.Forms.Label();
        this.secretBox = new System.Windows.Forms.TextBox();
        this.statusLabel = new System.Windows.Forms.Label();
        this.removeButton = new System.Windows.Forms.Button();
        this.saveButton = new System.Windows.Forms.Button();
        this.cancelButton = new System.Windows.Forms.Button();
        this.SuspendLayout();
        //
        // infoLabel
        //
        this.infoLabel.Dock = System.Windows.Forms.DockStyle.Top;
        this.infoLabel.Location = new System.Drawing.Point(12, 12);
        this.infoLabel.Name = "infoLabel";
        this.infoLabel.Size = new System.Drawing.Size(560, 84);
        this.infoLabel.TabIndex = 0;
        this.infoLabel.Text = "StampFinder searches eBay through eBay\'s official Browse API, which needs your own developer keys.\r\n\r\nGet them at https://developer.ebay.com/my/keys (Production keyset): the App ID is the Client ID, the Cert ID is the Client Secret. The secret is stored encrypted for your Windows account and is never shown again.";
        //
        // clientIdLabel
        //
        this.clientIdLabel.AutoSize = true;
        this.clientIdLabel.Location = new System.Drawing.Point(12, 109);
        this.clientIdLabel.Name = "clientIdLabel";
        this.clientIdLabel.Size = new System.Drawing.Size(122, 15);
        this.clientIdLabel.TabIndex = 1;
        this.clientIdLabel.Text = "App ID (Client ID):";
        //
        // clientIdBox
        //
        this.clientIdBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.clientIdBox.Location = new System.Drawing.Point(176, 106);
        this.clientIdBox.MaxLength = 200;
        this.clientIdBox.Name = "clientIdBox";
        this.clientIdBox.Size = new System.Drawing.Size(396, 23);
        this.clientIdBox.TabIndex = 2;
        //
        // secretLabel
        //
        this.secretLabel.AutoSize = true;
        this.secretLabel.Location = new System.Drawing.Point(12, 139);
        this.secretLabel.Name = "secretLabel";
        this.secretLabel.Size = new System.Drawing.Size(145, 15);
        this.secretLabel.TabIndex = 3;
        this.secretLabel.Text = "Cert ID (Client Secret):";
        //
        // secretBox
        //
        this.secretBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.secretBox.Location = new System.Drawing.Point(176, 136);
        this.secretBox.MaxLength = 200;
        this.secretBox.Name = "secretBox";
        this.secretBox.Size = new System.Drawing.Size(396, 23);
        this.secretBox.TabIndex = 4;
        this.secretBox.UseSystemPasswordChar = true;
        //
        // statusLabel
        //
        this.statusLabel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.statusLabel.ForeColor = System.Drawing.SystemColors.GrayText;
        this.statusLabel.Location = new System.Drawing.Point(176, 164);
        this.statusLabel.Name = "statusLabel";
        this.statusLabel.Size = new System.Drawing.Size(396, 20);
        this.statusLabel.TabIndex = 5;
        //
        // removeButton
        //
        this.removeButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
        this.removeButton.Location = new System.Drawing.Point(12, 201);
        this.removeButton.Name = "removeButton";
        this.removeButton.Size = new System.Drawing.Size(110, 28);
        this.removeButton.TabIndex = 6;
        this.removeButton.Text = "&Remove Keys";
        this.removeButton.UseVisualStyleBackColor = true;
        this.removeButton.Click += new System.EventHandler(this.removeButton_Click);
        //
        // saveButton
        //
        this.saveButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
        this.saveButton.Location = new System.Drawing.Point(386, 201);
        this.saveButton.Name = "saveButton";
        this.saveButton.Size = new System.Drawing.Size(90, 28);
        this.saveButton.TabIndex = 7;
        this.saveButton.Text = "&Save";
        this.saveButton.UseVisualStyleBackColor = true;
        this.saveButton.Click += new System.EventHandler(this.saveButton_Click);
        //
        // cancelButton
        //
        this.cancelButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
        this.cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
        this.cancelButton.Location = new System.Drawing.Point(482, 201);
        this.cancelButton.Name = "cancelButton";
        this.cancelButton.Size = new System.Drawing.Size(90, 28);
        this.cancelButton.TabIndex = 8;
        this.cancelButton.Text = "Cancel";
        this.cancelButton.UseVisualStyleBackColor = true;
        //
        // EbayKeysForm
        //
        this.AcceptButton = this.saveButton;
        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.CancelButton = this.cancelButton;
        this.ClientSize = new System.Drawing.Size(584, 241);
        this.Controls.Add(this.clientIdLabel);
        this.Controls.Add(this.clientIdBox);
        this.Controls.Add(this.secretLabel);
        this.Controls.Add(this.secretBox);
        this.Controls.Add(this.statusLabel);
        this.Controls.Add(this.removeButton);
        this.Controls.Add(this.saveButton);
        this.Controls.Add(this.cancelButton);
        this.Controls.Add(this.infoLabel);
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.MinimumSize = new System.Drawing.Size(520, 280);
        this.Name = "EbayKeysForm";
        this.Padding = new System.Windows.Forms.Padding(12);
        this.ShowInTaskbar = false;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "eBay API Keys";
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    #endregion

    private System.Windows.Forms.Label infoLabel;
    private System.Windows.Forms.Label clientIdLabel;
    private System.Windows.Forms.TextBox clientIdBox;
    private System.Windows.Forms.Label secretLabel;
    private System.Windows.Forms.TextBox secretBox;
    private System.Windows.Forms.Label statusLabel;
    private System.Windows.Forms.Button removeButton;
    private System.Windows.Forms.Button saveButton;
    private System.Windows.Forms.Button cancelButton;
}
