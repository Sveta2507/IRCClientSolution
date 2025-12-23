using IRCClient.Builders;
using IRCClient.Client;
using IRCClient.Data;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using DbMessage = IRCClient.Data.Message;

namespace IRCClient.UI
{
    public partial class MainForm : Form
    {
        // --- SERVICES ---
        private IRCService _service;

        // --- UI CONTROLS ---
        private TextBox _txtServer;
        private NumericUpDown _numPort;
        private TextBox _txtNickname;
        private TextBox _txtUsername;
        private Button _btnConnect;
        private Button _btnDisconnect;
        private ListBox _lstChannels;
        private Button _btnJoinChannel;
        private Button _btnLeaveChannel;
        private TextBox _txtChannelName;
        private Panel _messageContainer;
        private TextBox _txtMessageInput;
        private Button _btnSendMessage;
        private Label _lblStatus;
        private Button _btnShowHistory;
        private Button _btnShowNetwork;
        private TextBox _txtPassword;
        private Button _btnRegister;
        private Button _btnSettings;

        private Dictionary<string, RichTextBox> _channelViews = new Dictionary<string, RichTextBox>(StringComparer.OrdinalIgnoreCase);

        private string _activeChannel = null;

        // --- SCROLL HELPERS ---
        private const int WM_VSCROLL = 0x115;
        private const int SB_BOTTOM = 7;
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int wMsg, IntPtr wParam, IntPtr lParam);

        public MainForm()
        {
            InitializeService();
            InitializeComponents();
        }

        private void InitializeService()
        {
            string connectionString = "Server=192.168.0.104;Database=IRCClientDB;User Id=ircuser;Password=verystrongPass123?;TrustServerCertificate=True;";
            _service = new IRCService(connectionString);

            _service.GetClient().MessageReceived += OnMessageReceived;
            _service.GetClient().ConnectionChanged += OnConnectionChanged;
            _service.GetClient().AuthChanged += OnAuthChanged;
        }

        private void InitializeComponents()
        {
            // ---- Form Setup ----
            Text = "IRC Client";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1700, 1000);
            MinimumSize = new Size(1500, 900);
            BackColor = Color.FromArgb(245, 246, 248);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

            // ---- Root Layout ----
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = BackColor
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 180));  // Header
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // Content
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));   // Status
            Controls.Add(root);

            // ---- Header (Connection Bar) ----
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(20, 16, 20, 16) };
            root.Controls.Add(header, 0, 0);
            header.Paint += (s, e) => { using var pen = new Pen(Color.FromArgb(225, 228, 232)); e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1); };

            var headerGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White };
            headerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            headerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 460));
            header.Controls.Add(headerGrid);

            // Left Header (Inputs)
            var left = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 8,
                RowCount = 3,
                BackColor = Color.White,
                Margin = new Padding(0)
            };

            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

            // --- WIDTH ADJUSTMENTS HERE ---
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));  // Col 0: Server Label
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));   // Col 1: Server Input
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60));  // Col 2: Port Label
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));  // Col 3: Port Input
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 65));  // Col 4: Nick/Pass Label
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));   // Col 5: Nick Input
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 65));  // Col 6: User Label
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));   // Col 7: User Input

            headerGrid.Controls.Add(left, 0, 0);

            // Right Header (Buttons)
            var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = new Padding(0) };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            headerGrid.Controls.Add(right, 1, 0);

            // Title & Status
            var title = new Label { Text = "Connection", Dock = DockStyle.Fill, Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold), ForeColor = Color.FromArgb(17, 24, 39), TextAlign = ContentAlignment.MiddleLeft, AutoSize = false };
            left.SetColumnSpan(title, 8);
            left.Controls.Add(title, 0, 0);

            _lblStatus = new Label { Text = "● Disconnected", Dock = DockStyle.Fill, AutoSize = false, Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold), ForeColor = Color.FromArgb(220, 38, 38), TextAlign = ContentAlignment.MiddleRight };
            right.Controls.Add(_lblStatus, 0, 0);

            // Helpers
            Label MakeLabel(string t) => new Label { Text = t, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(55, 65, 81), Margin = new Padding(0, 1, 8, 0), AutoSize = false };
            TextBox MakeTextBox(string p) => new TextBox { PlaceholderText = p, Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 6, 12, 0), Font = new Font("Segoe UI", 9F) };

            // Inputs
            left.Controls.Add(MakeLabel("Server"), 0, 1);
            _txtServer = MakeTextBox("localhost"); _txtServer.Text = "localhost";
            left.Controls.Add(_txtServer, 1, 1);

            left.Controls.Add(MakeLabel("Port"), 2, 1);
            _numPort = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 1, Maximum = 65535, Value = 6667, Margin = new Padding(0, 6, 12, 0), BorderStyle = BorderStyle.FixedSingle };
            left.Controls.Add(_numPort, 3, 1);

            left.Controls.Add(MakeLabel("Nick"), 4, 1);
            _txtNickname = MakeTextBox("nickname");
            left.SetColumnSpan(_txtNickname, 3);
            left.Controls.Add(_txtNickname, 5, 1);

            // Row 2: Username, Password
            left.Controls.Add(MakeLabel("User"), 0, 2);
            _txtUsername = MakeTextBox("username");
            left.SetColumnSpan(_txtUsername, 3);
            left.Controls.Add(_txtUsername, 1, 2);

            left.Controls.Add(MakeLabel("Pass"), 4, 2);

            _txtPassword = MakeTextBox("password");
            _txtPassword.UseSystemPasswordChar = true;
            left.SetColumnSpan(_txtPassword, 3);
            left.Controls.Add(_txtPassword, 5, 2);

            // Buttons
            var btnRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Right, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.White, Margin = new Padding(0, 8, 0, 0) };

            Button MakeBtn(string t, bool primary, int w)
            {
                var b = new Button { Text = t, Height = 40, Width = w, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9F), Cursor = Cursors.Hand, Margin = new Padding(6, 0, 0, 0) };
                if (primary) { b.BackColor = Color.FromArgb(37, 99, 235); b.ForeColor = Color.White; b.FlatAppearance.BorderSize = 0; }
                else { b.BackColor = Color.White; b.ForeColor = Color.FromArgb(17, 24, 39); b.FlatAppearance.BorderSize = 1; b.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219); }
                return b;
            }

            _btnSettings = MakeBtn("⚙", false, 40); _btnSettings.Click += BtnSettings_Click;
            _btnRegister = MakeBtn("Register", false, 90); _btnRegister.Click += BtnRegister_Click;
            _btnDisconnect = MakeBtn("Disconnect", false, 100); _btnDisconnect.Enabled = false; _btnDisconnect.Click += BtnDisconnect_Click;
            _btnConnect = MakeBtn("Connect", true, 100); _btnConnect.Click += BtnConnect_Click;

            btnRow.Controls.Add(_btnSettings);
            btnRow.Controls.Add(_btnRegister);
            btnRow.Controls.Add(_btnDisconnect);
            btnRow.Controls.Add(_btnConnect);
            right.Controls.Add(btnRow, 0, 1);

            // ---- Content Area ----
            var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 14, 16, 14), BackColor = BackColor };
            root.Controls.Add(content, 0, 1);

            var split = new SplitContainer { Dock = DockStyle.Fill, SplitterWidth = 8, BackColor = BackColor };
            content.Controls.Add(split);
            this.Shown += (s, e) => { split.SplitterDistance = 300; };

            // -- Left: Channels --
            var channelsCard = CreateCard("Channels");
            split.Panel1.Controls.Add(channelsCard.Card);

            _lstChannels = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.None };
            _lstChannels.SelectedIndexChanged += LstChannels_SelectedIndexChanged;

            var channelBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 145,
                Padding = new Padding(0, 12, 0, 0)
            };
            channelsCard.Body.Controls.Add(channelBottom);

            _txtChannelName = MakeTextBox("#channel");
            _txtChannelName.Dock = DockStyle.Top;
            _txtChannelName.Margin = new Padding(0, 0, 0, 12);

            var channelBtnRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                FlowDirection = FlowDirection.LeftToRight
            };

            _btnJoinChannel = MakeBtn("Join", true, 90);
            _btnJoinChannel.Margin = new Padding(0, 12, 0, 0);
            _btnJoinChannel.Click += BtnJoinChannel_Click;

            _btnLeaveChannel = MakeBtn("Leave", false, 90);
            _btnLeaveChannel.Margin = new Padding(12, 12, 0, 0);
            _btnLeaveChannel.Enabled = false;
            _btnLeaveChannel.Click += BtnLeaveChannel_Click;

            channelBtnRow.Controls.Add(_btnJoinChannel);
            channelBtnRow.Controls.Add(_btnLeaveChannel);

            _btnShowNetwork = MakeBtn("Network Info", false, 120);
            _btnShowNetwork.Dock = DockStyle.Bottom;
            _btnShowNetwork.Margin = new Padding(0, 12, 0, 0);
            _btnShowNetwork.Click += BtnShowNetwork_Click;

            channelBottom.Controls.Add(_btnShowNetwork);
            channelBottom.Controls.Add(channelBtnRow);
            channelBottom.Controls.Add(_txtChannelName);
            channelsCard.Body.Controls.Add(channelBottom);
            channelsCard.Body.Controls.Add(_lstChannels);

            // -- Right: Messages --
            var messagesCard = CreateCard("Messages");
            split.Panel2.Controls.Add(messagesCard.Card);

            _messageContainer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            var messagesWrapper = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 8, 4, 8), BackColor = Color.White };
            messagesWrapper.Controls.Add(_messageContainer);
            messagesCard.Body.Controls.Add(messagesWrapper);

            // Bottom Message Bar
            var messageBar = new Panel { Dock = DockStyle.Bottom, Height = 92, Padding = new Padding(0, 12, 0, 0) };
            var messageBarGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2 };
            messageBarGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            messageBarGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            messageBarGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            messageBarGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            messageBarGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            messageBar.Controls.Add(messageBarGrid);

            _txtMessageInput = MakeTextBox("Type a message..."); _txtMessageInput.Dock = DockStyle.Fill; _txtMessageInput.Margin = new Padding(0, 0, 8, 8);
            _txtMessageInput.KeyPress += TxtMessageInput_KeyPress;
            messageBarGrid.SetColumnSpan(_txtMessageInput, 3);
            messageBarGrid.Controls.Add(_txtMessageInput, 0, 0);

            _btnSendMessage = MakeBtn("Send", true, 100); _btnSendMessage.Dock = DockStyle.Fill; _btnSendMessage.Margin = new Padding(0, 0, 8, 0); _btnSendMessage.Click += BtnSendMessage_Click;
            _btnShowHistory = MakeBtn("History", false, 100); _btnShowHistory.Dock = DockStyle.Fill; _btnShowHistory.Margin = new Padding(0); _btnShowHistory.Click += BtnShowHistory_Click;

            messageBarGrid.Controls.Add(_btnSendMessage, 1, 1);
            messageBarGrid.Controls.Add(_btnShowHistory, 2, 1);
            messagesCard.Body.Controls.Add(messageBar);

            // Status Strip
            var statusStrip = new StatusStrip { BackColor = Color.White };
            statusStrip.Items.Add(new ToolStripStatusLabel("Ready"));
            root.Controls.Add(statusStrip, 0, 2);

            // Initialize System Channel View
            GetOrCreateChannelView("[SYSTEM]");
            SwitchToChannelView("[SYSTEM]");
        }

        // Helper to create the styled "Cards"
        private (Panel Card, Panel Body) CreateCard(string text)
        {
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16), Margin = new Padding(0) };
            card.Paint += (s, e) => { using var p = new Pen(Color.FromArgb(225, 228, 232)); e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1); };
            var lbl = new Label { Text = text, Dock = DockStyle.Top, Height = 32, Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold), ForeColor = Color.FromArgb(17, 24, 39), TextAlign = ContentAlignment.MiddleLeft };
            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 12, 0, 0), BackColor = Color.White };
            card.Controls.Add(body); card.Controls.Add(lbl);
            return (card, body);
        }

        // Gets an existing RichTextBox for a channel, or creates a new one if it doesn't exist
        private RichTextBox GetOrCreateChannelView(string channelName)
        {
            if (string.IsNullOrEmpty(channelName)) return null;

            if (!_channelViews.ContainsKey(channelName))
            {
                var rtb = new RichTextBox
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.White,
                    BorderStyle = BorderStyle.None,
                    Font = new Font("Consolas", 10F),
                    ReadOnly = true,
                    ScrollBars = RichTextBoxScrollBars.Vertical,
                    Visible = false,
                    HideSelection = false
                };

                _messageContainer.Controls.Add(rtb);
                _channelViews[channelName] = rtb;
            }

            return _channelViews[channelName];
        }

        // Hides all views and shows only the requested one
        private void SwitchToChannelView(string channelName)
        {
            if (string.IsNullOrEmpty(channelName)) return;
            _messageContainer.SuspendLayout();

            foreach (var kvp in _channelViews)
            {
                if (kvp.Key.Equals(channelName, StringComparison.OrdinalIgnoreCase))
                {
                    kvp.Value.Visible = true;
                    kvp.Value.BringToFront();
                    ScrollRtbToBottom(kvp.Value);
                }
                else
                {
                    kvp.Value.Visible = false;
                }
            }

            _activeChannel = channelName;
            _messageContainer.ResumeLayout();
        }

        // scroll helper
        private void ScrollRtbToBottom(RichTextBox rtb)
        {
            if (rtb.IsDisposed) return;
            SendMessage(rtb.Handle, WM_VSCROLL, (IntPtr)SB_BOTTOM, IntPtr.Zero);
        }

        // Appends text to a specific channel's view
        private void AppendToView(string channelName, string text, Color color)
        {
            if (string.IsNullOrEmpty(channelName)) return;

            // Ensure view exists
            var rtb = GetOrCreateChannelView(channelName);

            if (rtb.InvokeRequired)
            {
                rtb.Invoke(new Action(() => AppendToView(channelName, text, color)));
                return;
            }

            // Append logic
            rtb.SelectionStart = rtb.TextLength;
            rtb.SelectionLength = 0;
            rtb.SelectionColor = color;
            rtb.AppendText($"{DateTime.Now:HH:mm:ss} {text}\r\n");
            rtb.SelectionColor = rtb.ForeColor;

            ScrollRtbToBottom(rtb);
        }

        // --- EVENT HANDLERS ---
        private void OnMessageReceived(object sender, string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            string msg = message.Trim();

            // Handle Channel Messages (PRIVMSG)
            if (msg.Contains(" PRIVMSG #"))
            {
                try
                {
                    // Parse: :Nick!user@host PRIVMSG #channel :Message content
                    int nickEnd = msg.IndexOf(' ');
                    string nick = msg.Substring(1, nickEnd - 1).Split('!')[0]; // Simple nick parse

                    int chanStart = msg.IndexOf('#');
                    int chanEnd = msg.IndexOf(' ', chanStart);
                    string channel = msg.Substring(chanStart, chanEnd - chanStart);

                    int msgStart = msg.IndexOf(" :") + 2;
                    string content = msg.Substring(msgStart);

                    // Append to that channel's specific textbox
                    AppendToView(channel, $"<{nick}> {content}", Color.Black);
                    return;
                }
                catch { /* Fallback to system */ }
            }

            // System/Server Messages
            if (!msg.StartsWith("[SYSTEM]")) msg = "[SYSTEM] " + msg;
            AppendToView("[SYSTEM]", msg, Color.Gray);
        }

        private void OnAuthChanged(object sender, bool ok)
        {
            if (InvokeRequired) { Invoke(new Action(() => OnAuthChanged(sender, ok))); return; }

            if (ok)
            {
                AppendToView("[SYSTEM]", "Authenticated successfully.", Color.Green);
                var channels = _service.GetMyChannels();

                _lstChannels.Items.Clear();
                _lstChannels.Items.Add("[SYSTEM]"); 

                foreach (var ch in channels)
                {
                    _lstChannels.Items.Add(ch.Name);
                    // Create Hidden View
                    GetOrCreateChannelView(ch.Name);
                    // Join Server
                    _service.JoinChannel(ch.Name);
                    AppendToView("[SYSTEM]", $"Auto-joined {ch.Name}", Color.Blue);
                }
            }
            else
            {
                AppendToView("[SYSTEM]", "Authentication failed.", Color.Red);
                SetConnectionUI(false);
            }
        }

        private void OnConnectionChanged(object sender, bool isConnected)
        {
            if (InvokeRequired) { Invoke(new Action(() => OnConnectionChanged(sender, isConnected))); return; }
            SetConnectionUI(isConnected);
            if (isConnected) AppendToView("[SYSTEM]", "Connected to TCP. Waiting for Auth...", Color.Blue);
            else AppendToView("[SYSTEM]", "Disconnected.", Color.Red);
        }

        private void BtnConnect_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtUsername.Text) || string.IsNullOrWhiteSpace(_txtServer.Text))
            {
                MessageBox.Show("Please fill server/user info."); return;
            }

            var config = new ConnectionConfigBuilder()
                .SetServer(_txtServer.Text).SetPort((int)_numPort.Value)
                .SetNickname(_txtNickname.Text).SetUsername(_txtUsername.Text)
                .SetPassword(_txtPassword.Text).SetRealname(_txtUsername.Text)
                .Build();

            // Clear old views on new connection
            _messageContainer.Controls.Clear();
            _channelViews.Clear();
            _lstChannels.Items.Clear();
            _lstChannels.Items.Add("[SYSTEM]");
            SwitchToChannelView("[SYSTEM]");

            if (!_service.ConnectToServer(config)) MessageBox.Show("Connect failed: " + _service.GetClient().LastError);
            else SetConnectionUI(true);
        }

        private void BtnDisconnect_Click(object sender, EventArgs e) { _service.Disconnect(); }

        private void BtnJoinChannel_Click(object sender, EventArgs e)
        {
            string ch = _txtChannelName.Text.Trim();
            if (string.IsNullOrEmpty(ch)) return;
            if (!ch.StartsWith("#")) ch = "#" + ch;

            _service.JoinChannel(ch);

            if (!_lstChannels.Items.Contains(ch)) _lstChannels.Items.Add(ch);

            // Create the view immediately
            GetOrCreateChannelView(ch);
            SwitchToChannelView(ch);
            _lstChannels.SelectedItem = ch;
            _txtChannelName.Clear();
        }

        private void BtnLeaveChannel_Click(object sender, EventArgs e)
        {
            if (_lstChannels.SelectedItem == null) return;
            string ch = _lstChannels.SelectedItem.ToString();
            if (ch == "[SYSTEM]") return;

            _service.LeaveChannel(ch);
            _lstChannels.Items.Remove(ch);

            // Remove view
            if (_channelViews.ContainsKey(ch))
            {
                _messageContainer.Controls.Remove(_channelViews[ch]);
                _channelViews.Remove(ch);
            }

            // Switch to System
            if (_lstChannels.Items.Count > 0) _lstChannels.SelectedIndex = 0;
        }

        private void LstChannels_SelectedIndexChanged(object sender, EventArgs e)
        {
            _btnLeaveChannel.Enabled = _lstChannels.SelectedItem != null && _lstChannels.SelectedItem.ToString() != "[SYSTEM]";
            if (_lstChannels.SelectedItem == null) return;

            SwitchToChannelView(_lstChannels.SelectedItem.ToString());
        }

        private void BtnSendMessage_Click(object sender, EventArgs e) { SendCurrentMessage(); }
        private void TxtMessageInput_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter) { SendCurrentMessage(); e.Handled = true; }
        }

        private void SendCurrentMessage()
        {
            string txt = _txtMessageInput.Text;
            if (string.IsNullOrWhiteSpace(txt)) return;
            if (_activeChannel == null || _activeChannel == "[SYSTEM]") { MessageBox.Show("Select a channel first."); return; }

            _service.SendChannelMessage(_activeChannel, txt);
            AppendToView(_activeChannel, $"You: {txt}", Color.DarkGreen);
            _txtMessageInput.Clear();
        }

        private void BtnShowHistory_Click(object sender, EventArgs e)
        {
            if (_activeChannel == null || _activeChannel == "[SYSTEM]") return;
            string ch = _activeChannel;
            var rtb = GetOrCreateChannelView(ch);

            _btnShowHistory.Enabled = false;

            Task.Run(() =>
            {
                var history = _service.GetChannelHistory(ch) ?? new List<DbMessage>();
                var sorted = history.OrderBy(m => m.Timestamp).ToList();

                var namesCache = new Dictionary<int, string>();
                foreach (var msg in sorted)
                {
                    if (!namesCache.ContainsKey(msg.UserId))
                    {
                        namesCache[msg.UserId] = _service.GetUsername(msg.UserId);
                    }
                }

                Invoke(new Action(() =>
                {
                    _btnShowHistory.Enabled = true;
                    rtb.Clear();

                    AppendToView(ch, $"--- Loading {sorted.Count} historic messages ---", Color.Purple);

                    foreach (var msg in sorted)
                    {
                        // Resolve Name
                        string name = namesCache.ContainsKey(msg.UserId) ? namesCache[msg.UserId] : "Unknown";

                        // Display Format: [HIST] <Name> Message
                        AppendToView(ch, $"[HIST] <{name}> {msg.Content}", Color.Gray);
                    }

                    AppendToView(ch, "--- Live messages start below ---", Color.Purple);
                    ScrollRtbToBottom(rtb);
                }));
            });
        }

        private void BtnRegister_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtUsername.Text) ||
                string.IsNullOrWhiteSpace(_txtNickname.Text) ||
                string.IsNullOrWhiteSpace(_txtPassword.Text))
                {
                MessageBox.Show("Please fill in username, nickname, and password.",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                IRCClient.Data.Security.PasswordHasher.CreateHash(
                    _txtPassword.Text,
                    out byte[] hash,
                    out byte[] salt
                );

                var user = new User
                {
                    Username = _txtUsername.Text.Trim(),
                    Nickname = _txtNickname.Text.Trim(),
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    RegisteredAt = DateTime.UtcNow,
                    IsOnline = false
                };

                _service.RegisterUser(user);
                MessageBox.Show("User registered successfully!",

                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            catch (Exception ex)
            {
                MessageBox.Show("Registration failed:\n\n" + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSettings_Click(object sender, EventArgs e)
        {
            var u = _txtUsername.Text; var n = _txtNickname.Text;
            using (var f = new SettingsForm(_service, u, n))
            {
                if (f.ShowDialog() == DialogResult.OK)
                {
                    _txtUsername.Text = f.UpdatedUsername; _txtNickname.Text = f.UpdatedNickname;
                    _service.GetClient().ChangeNickname(f.UpdatedNickname);
                }
            }
        }
        private void BtnShowNetwork_Click(object sender, EventArgs e) { new NetworkInfoForm(_service).ShowDialog(); }

        private void SetConnectionUI(bool connected)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => SetConnectionUI(connected)));
                return;
            }

            _btnConnect.Enabled = !connected;
            _btnDisconnect.Enabled = connected;

            _lblStatus.Text = connected ? "● Connected" : "● Disconnected";
            _lblStatus.ForeColor = connected ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
        }
    }
}