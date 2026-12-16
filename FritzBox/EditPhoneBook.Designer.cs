namespace FritzBox
{
    partial class EditPhoneBook
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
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
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle5 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle6 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle3 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle4 = new System.Windows.Forms.DataGridViewCellStyle();
            this.dataGridView = new System.Windows.Forms.DataGridView();
            this.columnContactID = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.columnName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.columnShowCallNotification = new System.Windows.Forms.DataGridViewCheckBoxColumn();
            this.columnRingTonePath = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.ColumnContactImage = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.label1 = new System.Windows.Forms.Label();
            this.pictureBoxCaller = new System.Windows.Forms.PictureBox();
            this.textBoxPhoneNumber1 = new System.Windows.Forms.TextBox();
            this.comboBoxPhoneNumber1 = new System.Windows.Forms.ComboBox();
            this.comboBoxPhoneNumber2 = new System.Windows.Forms.ComboBox();
            this.textBoxPhoneNumber2 = new System.Windows.Forms.TextBox();
            this.comboBoxPhoneNumber3 = new System.Windows.Forms.ComboBox();
            this.textBoxPhoneNumber3 = new System.Windows.Forms.TextBox();
            this.label2 = new System.Windows.Forms.Label();
            this.buttonDeleteSelectedContact = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxCaller)).BeginInit();
            this.SuspendLayout();
            // 
            // dataGridView
            // 
            this.dataGridView.AllowUserToAddRows = false;
            this.dataGridView.AllowUserToDeleteRows = false;
            this.dataGridView.AllowUserToOrderColumns = true;
            this.dataGridView.AllowUserToResizeRows = false;
            this.dataGridView.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            dataGridViewCellStyle1.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle1.BackColor = System.Drawing.SystemColors.Control;
            dataGridViewCellStyle1.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle1.ForeColor = System.Drawing.SystemColors.WindowText;
            dataGridViewCellStyle1.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle1.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle1.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.dataGridView.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
            this.dataGridView.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridView.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.columnContactID,
            this.columnName,
            this.columnShowCallNotification,
            this.columnRingTonePath,
            this.ColumnContactImage});
            dataGridViewCellStyle5.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle5.BackColor = System.Drawing.SystemColors.Window;
            dataGridViewCellStyle5.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle5.ForeColor = System.Drawing.SystemColors.ControlText;
            dataGridViewCellStyle5.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle5.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle5.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
            this.dataGridView.DefaultCellStyle = dataGridViewCellStyle5;
            this.dataGridView.EditMode = System.Windows.Forms.DataGridViewEditMode.EditOnEnter;
            this.dataGridView.Location = new System.Drawing.Point(28, 29);
            this.dataGridView.MultiSelect = false;
            this.dataGridView.Name = "dataGridView";
            dataGridViewCellStyle6.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle6.BackColor = System.Drawing.SystemColors.Control;
            dataGridViewCellStyle6.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle6.ForeColor = System.Drawing.SystemColors.WindowText;
            dataGridViewCellStyle6.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle6.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle6.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.dataGridView.RowHeadersDefaultCellStyle = dataGridViewCellStyle6;
            this.dataGridView.RowHeadersVisible = false;
            this.dataGridView.RowTemplate.Height = 23;
            this.dataGridView.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.CellSelect;
            this.dataGridView.Size = new System.Drawing.Size(580, 582);
            this.dataGridView.TabIndex = 19;
            this.dataGridView.RowsAdded += new System.Windows.Forms.DataGridViewRowsAddedEventHandler(this.dataGridView_RowsAdded);
            this.dataGridView.RowsRemoved += new System.Windows.Forms.DataGridViewRowsRemovedEventHandler(this.dataGridView_RowsRemoved);
            // 
            // columnContactID
            // 
            dataGridViewCellStyle2.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle2.NullValue = "null";
            this.columnContactID.DefaultCellStyle = dataGridViewCellStyle2;
            this.columnContactID.HeaderText = "Contact ID";
            this.columnContactID.Name = "columnContactID";
            this.columnContactID.ReadOnly = true;
            this.columnContactID.Visible = false;
            // 
            // columnName
            // 
            dataGridViewCellStyle3.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.columnName.DefaultCellStyle = dataGridViewCellStyle3;
            this.columnName.FillWeight = 3.825149F;
            this.columnName.HeaderText = "Name";
            this.columnName.MinimumWidth = 150;
            this.columnName.Name = "columnName";
            this.columnName.ReadOnly = true;
            this.columnName.Width = 220;
            // 
            // columnShowCallNotification
            // 
            dataGridViewCellStyle4.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleCenter;
            dataGridViewCellStyle4.NullValue = true;
            this.columnShowCallNotification.DefaultCellStyle = dataGridViewCellStyle4;
            this.columnShowCallNotification.HeaderText = "Show call notification";
            this.columnShowCallNotification.MinimumWidth = 73;
            this.columnShowCallNotification.Name = "columnShowCallNotification";
            this.columnShowCallNotification.Width = 73;
            // 
            // columnRingTonePath
            // 
            this.columnRingTonePath.FillWeight = 264.2857F;
            this.columnRingTonePath.HeaderText = "Ring tone path";
            this.columnRingTonePath.MinimumWidth = 150;
            this.columnRingTonePath.Name = "columnRingTonePath";
            this.columnRingTonePath.Width = 225;
            // 
            // ColumnContactImage
            // 
            this.ColumnContactImage.HeaderText = "Contact image path";
            this.ColumnContactImage.MinimumWidth = 150;
            this.ColumnContactImage.Name = "ColumnContactImage";
            this.ColumnContactImage.Visible = false;
            this.ColumnContactImage.Width = 225;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(826, 598);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(57, 13);
            this.label1.TabIndex = 24;
            this.label1.Text = "0 contacts";
            // 
            // pictureBoxCaller
            // 
            this.pictureBoxCaller.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.pictureBoxCaller.Location = new System.Drawing.Point(715, 29);
            this.pictureBoxCaller.Name = "pictureBoxCaller";
            this.pictureBoxCaller.Size = new System.Drawing.Size(122, 122);
            this.pictureBoxCaller.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.pictureBoxCaller.TabIndex = 23;
            this.pictureBoxCaller.TabStop = false;
            // 
            // textBoxPhoneNumber1
            // 
            this.textBoxPhoneNumber1.Location = new System.Drawing.Point(759, 208);
            this.textBoxPhoneNumber1.Name = "textBoxPhoneNumber1";
            this.textBoxPhoneNumber1.ReadOnly = true;
            this.textBoxPhoneNumber1.Size = new System.Drawing.Size(150, 20);
            this.textBoxPhoneNumber1.TabIndex = 25;
            // 
            // comboBoxPhoneNumber1
            // 
            this.comboBoxPhoneNumber1.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxPhoneNumber1.FormattingEnabled = true;
            this.comboBoxPhoneNumber1.Items.AddRange(new object[] {
            "Private",
            "Mobile",
            "Business"});
            this.comboBoxPhoneNumber1.Location = new System.Drawing.Point(632, 208);
            this.comboBoxPhoneNumber1.MaxDropDownItems = 3;
            this.comboBoxPhoneNumber1.Name = "comboBoxPhoneNumber1";
            this.comboBoxPhoneNumber1.Size = new System.Drawing.Size(112, 21);
            this.comboBoxPhoneNumber1.TabIndex = 26;
            // 
            // comboBoxPhoneNumber2
            // 
            this.comboBoxPhoneNumber2.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxPhoneNumber2.FormattingEnabled = true;
            this.comboBoxPhoneNumber2.Items.AddRange(new object[] {
            "Private",
            "Mobile",
            "Business"});
            this.comboBoxPhoneNumber2.Location = new System.Drawing.Point(632, 246);
            this.comboBoxPhoneNumber2.MaxDropDownItems = 3;
            this.comboBoxPhoneNumber2.Name = "comboBoxPhoneNumber2";
            this.comboBoxPhoneNumber2.Size = new System.Drawing.Size(112, 21);
            this.comboBoxPhoneNumber2.TabIndex = 28;
            // 
            // textBoxPhoneNumber2
            // 
            this.textBoxPhoneNumber2.Location = new System.Drawing.Point(759, 246);
            this.textBoxPhoneNumber2.Name = "textBoxPhoneNumber2";
            this.textBoxPhoneNumber2.ReadOnly = true;
            this.textBoxPhoneNumber2.Size = new System.Drawing.Size(150, 20);
            this.textBoxPhoneNumber2.TabIndex = 27;
            // 
            // comboBoxPhoneNumber3
            // 
            this.comboBoxPhoneNumber3.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxPhoneNumber3.FormattingEnabled = true;
            this.comboBoxPhoneNumber3.Items.AddRange(new object[] {
            "Private",
            "Mobile",
            "Business"});
            this.comboBoxPhoneNumber3.Location = new System.Drawing.Point(632, 285);
            this.comboBoxPhoneNumber3.MaxDropDownItems = 3;
            this.comboBoxPhoneNumber3.Name = "comboBoxPhoneNumber3";
            this.comboBoxPhoneNumber3.Size = new System.Drawing.Size(112, 21);
            this.comboBoxPhoneNumber3.TabIndex = 30;
            // 
            // textBoxPhoneNumber3
            // 
            this.textBoxPhoneNumber3.Location = new System.Drawing.Point(759, 285);
            this.textBoxPhoneNumber3.Name = "textBoxPhoneNumber3";
            this.textBoxPhoneNumber3.ReadOnly = true;
            this.textBoxPhoneNumber3.Size = new System.Drawing.Size(150, 20);
            this.textBoxPhoneNumber3.TabIndex = 29;
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label2.Location = new System.Drawing.Point(629, 188);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(94, 13);
            this.label2.TabIndex = 31;
            this.label2.Text = "Phone numbers";
            // 
            // buttonDeleteSelectedContact
            // 
            this.buttonDeleteSelectedContact.Location = new System.Drawing.Point(717, 348);
            this.buttonDeleteSelectedContact.Name = "buttonDeleteSelectedContact";
            this.buttonDeleteSelectedContact.Size = new System.Drawing.Size(109, 51);
            this.buttonDeleteSelectedContact.TabIndex = 32;
            this.buttonDeleteSelectedContact.Text = "Delete selected contact";
            this.buttonDeleteSelectedContact.UseVisualStyleBackColor = true;
            this.buttonDeleteSelectedContact.Click += new System.EventHandler(this.buttonDeleteContact_Click);
            // 
            // EditPhoneBook
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(933, 639);
            this.Controls.Add(this.buttonDeleteSelectedContact);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.comboBoxPhoneNumber3);
            this.Controls.Add(this.textBoxPhoneNumber3);
            this.Controls.Add(this.comboBoxPhoneNumber2);
            this.Controls.Add(this.textBoxPhoneNumber2);
            this.Controls.Add(this.comboBoxPhoneNumber1);
            this.Controls.Add(this.textBoxPhoneNumber1);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.pictureBoxCaller);
            this.Controls.Add(this.dataGridView);
            this.Name = "EditPhoneBook";
            this.Text = "Edit phone book";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.EditPhoneBook_FormClosing);
            this.Load += new System.EventHandler(this.EditPhoneBook_Load);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxCaller)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.PictureBox pictureBoxCaller;
        private System.Windows.Forms.DataGridView dataGridView;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.TextBox textBoxPhoneNumber1;
        private System.Windows.Forms.ComboBox comboBoxPhoneNumber1;
        private System.Windows.Forms.ComboBox comboBoxPhoneNumber2;
        private System.Windows.Forms.TextBox textBoxPhoneNumber2;
        private System.Windows.Forms.ComboBox comboBoxPhoneNumber3;
        private System.Windows.Forms.TextBox textBoxPhoneNumber3;
        private System.Windows.Forms.DataGridViewTextBoxColumn columnContactID;
        private System.Windows.Forms.DataGridViewTextBoxColumn columnName;
        private System.Windows.Forms.DataGridViewCheckBoxColumn columnShowCallNotification;
        private System.Windows.Forms.DataGridViewTextBoxColumn columnRingTonePath;
        private System.Windows.Forms.DataGridViewTextBoxColumn ColumnContactImage;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Button buttonDeleteSelectedContact;
    }
}