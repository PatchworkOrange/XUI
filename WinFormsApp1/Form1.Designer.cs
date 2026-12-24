namespace WinFormsApp1
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            xTitleBarItem2 = new XUI.Forms.XTitleBarItem(components);
            xMenuStrip1 = new XUI.Controls.XMenuStrip();
            fileToolStripMenuItem = new ToolStripMenuItem();
            editToolStripMenuItem = new ToolStripMenuItem();
            vierToolStripMenuItem = new ToolStripMenuItem();
            xIconProvider1 = new XUI.Icons.XIconProvider(components);
            xTitleBarItem1 = new XUI.Forms.XTitleBarItem(components);
            xMenuStrip1.SuspendLayout();
            SuspendLayout();
            // 
            // xTitleBarItem2
            // 
            xTitleBarItem2.Form = this;
            xTitleBarItem2.Order = 1;
            xTitleBarItem2.Style = XUI.Forms.TitleBarItemStyle.Separator;
            // 
            // xMenuStrip1
            // 
            xMenuStrip1.AllowTearOff = true;
            xMenuStrip1.BackColor = Color.FromArgb(31, 31, 31);
            xMenuStrip1.Dock = DockStyle.None;
            xMenuStrip1.DropDownBorder = XUI.Controls.MenuBorderStyle.Custom;
            xMenuStrip1.DropDownBorderColor = Color.FromArgb(255, 128, 255);
            xMenuStrip1.ForeColor = Color.FromArgb(230, 230, 230);
            xMenuStrip1.ImageScalingSize = new Size(24, 24);
            xMenuStrip1.Items.AddRange(new ToolStripItem[] { fileToolStripMenuItem, editToolStripMenuItem, vierToolStripMenuItem });
            xMenuStrip1.Location = new Point(451, 406);
            xMenuStrip1.Name = "xMenuStrip1";
            xMenuStrip1.Padding = new Padding(4, 2, 0, 2);
            xMenuStrip1.Size = new Size(176, 33);
            xMenuStrip1.TabIndex = 0;
            xMenuStrip1.Text = "xMenuStrip1";
            // 
            // fileToolStripMenuItem
            // 
            fileToolStripMenuItem.Name = "fileToolStripMenuItem";
            fileToolStripMenuItem.Size = new Size(54, 29);
            fileToolStripMenuItem.Text = "&File";
            // 
            // editToolStripMenuItem
            // 
            editToolStripMenuItem.Name = "editToolStripMenuItem";
            editToolStripMenuItem.Size = new Size(58, 29);
            editToolStripMenuItem.Text = "&Edit";
            // 
            // vierToolStripMenuItem
            // 
            vierToolStripMenuItem.Name = "vierToolStripMenuItem";
            vierToolStripMenuItem.Size = new Size(58, 29);
            vierToolStripMenuItem.Text = "&Vier";
            // 
            // xTitleBarItem1
            // 
            xTitleBarItem1.Form = this;
            xTitleBarItem1.Order = 2;
            xTitleBarItem1.Style = XUI.Forms.TitleBarItemStyle.Toggle;
            xTitleBarItem1.Text = "Toggle";
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(xMenuStrip1);
            MainMenuStrip = xMenuStrip1;
            Name = "Form1";
            Text = "Form Text In Preview";
            TitleBar.ButtonWidth = 30;
            TitleBar.Height = 30;
            TitleBar.ShowText = false;
            TitleBarMenu = xMenuStrip1;
            xMenuStrip1.ResumeLayout(false);
            xMenuStrip1.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
        private XUI.Forms.XTitleBarItem xTitleBarItem2;
        private XUI.Controls.XMenuStrip xMenuStrip1;
        private ToolStripMenuItem fileToolStripMenuItem;
        private ToolStripMenuItem editToolStripMenuItem;
        private ToolStripMenuItem vierToolStripMenuItem;
        private XUI.Icons.XIconProvider xIconProvider1;
        private XUI.Forms.XTitleBarItem xTitleBarItem1;
    }
}
