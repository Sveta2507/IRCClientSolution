using IRCClient.Client;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace IRCClient.UI
{
    public partial class SettingsForm : Form
    {
        private readonly IRCService _service;

        private readonly string _originalUsername;

        private TextBox _txtUsername;
        private TextBox _txtNick;
        private TextBox _txtPassword;
        private Button _btnSave;
        private Button _btnCancel;

        public string UpdatedUsername { get; private set; }
        public string UpdatedNickname { get; private set; }

        public SettingsForm(IRCService service, string username, string nickname)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _originalUsername = (username ?? "").Trim();
            BuildUi(_originalUsername, nickname);
        }

        private void BuildUi(string username, string nickname)
        {
            Text = "Settings";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 260);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14),
                RowCount = 5,
                ColumnCount = 2
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(root);

            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));

            Label MakeLabel(string t) => new Label
            {
                Text = t,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            TextBox MakeBox(bool password = false) => new TextBox
            {
                Dock = DockStyle.Fill,
                UseSystemPasswordChar = password
            };

            root.Controls.Add(MakeLabel("Username"), 0, 0);
            _txtUsername = MakeBox();
            _txtUsername.Text = username ?? "";
            root.Controls.Add(_txtUsername, 1, 0);

            root.Controls.Add(MakeLabel("Nickname"), 0, 1);
            _txtNick = MakeBox();
            _txtNick.Text = nickname ?? "";
            root.Controls.Add(_txtNick, 1, 1);

            root.Controls.Add(MakeLabel("Password"), 0, 2);
            _txtPassword = MakeBox(password: true);
            _txtPassword.PlaceholderText = "Type pwd to apply changes";
            root.Controls.Add(_txtPassword, 1, 2);

            var btnRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false
            };
            root.Controls.Add(btnRow, 0, 4);
            root.SetColumnSpan(btnRow, 2);

            _btnSave = new Button { Text = "Save", Width = 110, Height = 34 };
            _btnCancel = new Button { Text = "Cancel", Width = 110, Height = 34 };

            _btnSave.Click += BtnSave_Click;
            _btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            btnRow.Controls.Add(_btnCancel);
            btnRow.Controls.Add(_btnSave);
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var newUsername = (_txtUsername.Text ?? "").Trim();
            var newNick = (_txtNick.Text ?? "").Trim();
            var newPass = _txtPassword.Text;

            if (string.IsNullOrWhiteSpace(newUsername) || string.IsNullOrWhiteSpace(newNick))
            {
                MessageBox.Show("Username and nickname are required.", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                // 1) update DB first
                _service.UpdateUserProfile(_originalUsername, newUsername, newNick, newPass);

                // 2) update the dialog outputs
                UpdatedUsername = newUsername;
                UpdatedNickname = newNick;

                // 3) live apply without reconnect
                var client = _service.GetClient();
                if (client != null && client.IsConnected && client.IsAuthenticated)
                {
                    // apply nick immediately
                    if (!string.Equals(client.CurrentNickname, newNick, StringComparison.Ordinal))
                        _service.ChangeNickname(newNick);

                    // apply username immediately via re-auth 
                    if (!string.Equals(client.CurrentUsername, newUsername, StringComparison.OrdinalIgnoreCase))
                    {
                        if (string.IsNullOrWhiteSpace(newPass))
                            throw new InvalidOperationException("To change username while connected, enter your password (for re-auth).");

                        client.ReAuth(newUsername, newPass);
                    }
                }

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Save failed:\n\n" + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
