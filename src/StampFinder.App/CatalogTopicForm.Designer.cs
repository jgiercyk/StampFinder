namespace StampFinder.App;

partial class CatalogTopicForm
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
        this.hintLabel = new System.Windows.Forms.Label();
        this.tree = new System.Windows.Forms.TreeView();
        this.bottomPanel = new System.Windows.Forms.Panel();
        this.statusLabel = new System.Windows.Forms.Label();
        this.makeButton = new System.Windows.Forms.Button();
        this.closeButton = new System.Windows.Forms.Button();
        this.bottomPanel.SuspendLayout();
        this.SuspendLayout();
        //
        // hintLabel
        //
        this.hintLabel.Dock = System.Windows.Forms.DockStyle.Top;
        this.hintLabel.Location = new System.Drawing.Point(8, 8);
        this.hintLabel.Name = "hintLabel";
        this.hintLabel.Size = new System.Drawing.Size(468, 40);
        this.hintLabel.TabIndex = 0;
        this.hintLabel.Text = "Open a category to see its topics, pick one and click Make List. The list holds every stamp the catalogue files under that topic; nothing is ticked until you tick it.";
        //
        // tree
        //
        this.tree.Dock = System.Windows.Forms.DockStyle.Fill;
        this.tree.HideSelection = false;
        this.tree.Location = new System.Drawing.Point(8, 48);
        this.tree.Name = "tree";
        this.tree.Size = new System.Drawing.Size(468, 361);
        this.tree.TabIndex = 1;
        this.tree.BeforeExpand += new System.Windows.Forms.TreeViewCancelEventHandler(this.tree_BeforeExpand);
        this.tree.AfterSelect += new System.Windows.Forms.TreeViewEventHandler(this.tree_AfterSelect);
        this.tree.NodeMouseDoubleClick += new System.Windows.Forms.TreeNodeMouseClickEventHandler(this.tree_NodeMouseDoubleClick);
        //
        // bottomPanel
        //
        this.bottomPanel.Controls.Add(this.statusLabel);
        this.bottomPanel.Controls.Add(this.makeButton);
        this.bottomPanel.Controls.Add(this.closeButton);
        this.bottomPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        this.bottomPanel.Location = new System.Drawing.Point(8, 409);
        this.bottomPanel.Name = "bottomPanel";
        this.bottomPanel.Size = new System.Drawing.Size(468, 94);
        this.bottomPanel.TabIndex = 2;
        //
        // statusLabel
        //
        this.statusLabel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.statusLabel.Location = new System.Drawing.Point(0, 6);
        this.statusLabel.Name = "statusLabel";
        this.statusLabel.Size = new System.Drawing.Size(468, 48);
        this.statusLabel.TabIndex = 0;
        this.statusLabel.UseMnemonic = false;
        //
        // makeButton
        //
        this.makeButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
        this.makeButton.Location = new System.Drawing.Point(232, 58);
        this.makeButton.Name = "makeButton";
        this.makeButton.Size = new System.Drawing.Size(130, 32);
        this.makeButton.TabIndex = 1;
        this.makeButton.Text = "&Make List";
        this.makeButton.Click += new System.EventHandler(this.makeButton_Click);
        //
        // closeButton
        //
        this.closeButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
        this.closeButton.Location = new System.Drawing.Point(368, 58);
        this.closeButton.Name = "closeButton";
        this.closeButton.Size = new System.Drawing.Size(100, 32);
        this.closeButton.TabIndex = 2;
        this.closeButton.Text = "Close";
        this.closeButton.Click += new System.EventHandler(this.closeButton_Click);
        //
        // CatalogTopicForm
        //
        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.CancelButton = this.closeButton;
        this.ClientSize = new System.Drawing.Size(484, 511);
        this.Controls.Add(this.tree);
        this.Controls.Add(this.bottomPanel);
        this.Controls.Add(this.hintLabel);
        this.MinimizeBox = false;
        this.MinimumSize = new System.Drawing.Size(420, 300);
        this.Name = "CatalogTopicForm";
        this.Padding = new System.Windows.Forms.Padding(8);
        this.ShowInTaskbar = false;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Mystic catalogue topics";
        this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.CatalogTopicForm_FormClosed);
        this.Shown += new System.EventHandler(this.CatalogTopicForm_Shown);
        this.bottomPanel.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    #endregion

    private System.Windows.Forms.Label hintLabel;
    private System.Windows.Forms.TreeView tree;
    private System.Windows.Forms.Panel bottomPanel;
    private System.Windows.Forms.Label statusLabel;
    private System.Windows.Forms.Button makeButton;
    private System.Windows.Forms.Button closeButton;
}
