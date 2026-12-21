namespace StampFinder.App;

partial class HipStampKeyForm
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
        this.keyLabel = new System.Windows.Forms.Label();
        this.keyBox = new System.Windows.Forms.TextBox();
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
        //
        // keyLabel
        //
        this.keyLabel.AutoSize = true;
        this.keyLabel.Location = new System.Drawing.Point(12, 109);
        this.keyLabel.Name = "keyLabel";
        this.keyLabel.Size = new System.Drawing.Size(145, 15);
        this.keyLabel.TabIndex = 3;
        this.keyLabel.Text = "API key:";
        //
        // keyBox
        //
        this.keyBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.keyBox.Location = new System.Drawing.Point(176, 106);
        this.keyBox.MaxLength = 200;
        this.keyBox.Name = "keyBox";
        this.keyBox.Size = new System.Drawing.Size(396, 23);
        this.keyBox.TabIndex = 4;
        this.keyBox.UseSystemPasswordChar = true;
        //
        // statusLabel
        //
        this.statusLabel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.statusLabel.ForeColor = System.Drawing.SystemColors.GrayText;
        this.statusLabel.Location = new System.Drawing.Point(176, 134);
        this.statusLabel.Name = "statusLabel";
        this.statusLabel.Size = new System.Drawing.Size(396, 20);
        this.statusLabel.TabIndex = 5;
        //
        // removeButton
        //
        this.removeButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
        this.removeButton.Location = new System.Drawing.Point(12, 171);
        this.removeButton.Name = "removeButton";
        this.removeButton.Size = new System.Drawing.Size(110, 28);
        this.removeButton.TabIndex = 6;
        this.removeButton.Text = "&Remove Key";
        this.removeButton.UseVisualStyleBackColor = true;
        this.removeButton.Click += new System.EventHandler(this.removeButton_Click);
        //
        // saveButton
        //
        this.saveButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
        this.saveButton.Location = new System.Drawing.Point(386, 171);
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
        this.cancelButton.Location = new System.Drawing.Point(482, 171);
        this.cancelButton.Name = "cancelButton";
        this.cancelButton.Size = new System.Drawing.Size(90, 28);
        this.cancelButton.TabIndex = 8;
        this.cancelButton.Text = "Cancel";
        this.cancelButton.UseVisualStyleBackColor = true;
        //
        // HipStampKeyForm
        //
        this.AcceptButton = this.saveButton;
        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.CancelButton = this.cancelButton;
        this.ClientSize = new System.Drawing.Size(584, 211);
        this.Controls.Add(this.keyLabel);
        this.Controls.Add(this.keyBox);
        this.Controls.Add(this.statusLabel);
        this.Controls.Add(this.removeButton);
        this.Controls.Add(this.saveButton);
        this.Controls.Add(this.cancelButton);
        this.Controls.Add(this.infoLabel);
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.MinimumSize = new System.Drawing.Size(520, 250);
        this.Name = "HipStampKeyForm";
        this.Padding = new System.Windows.Forms.Padding(12);
        this.ShowInTaskbar = false;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "HipStamp API Key";
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    #endregion

    private System.Windows.Forms.Label infoLabel;
    private System.Windows.Forms.Label keyLabel;
    private System.Windows.Forms.TextBox keyBox;
    private System.Windows.Forms.Label statusLabel;
    private System.Windows.Forms.Button removeButton;
    private System.Windows.Forms.Button saveButton;
    private System.Windows.Forms.Button cancelButton;
}
