using IRCClient.Client;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace IRCClient.UI
{
    public partial class NetworkInfoForm : Form
    {
        private readonly IRCService _service;
        private TreeView _treeView;

        public NetworkInfoForm(IRCService service)
        {
            _service = service;
            InitializeComponents();
            LoadNetworkInfo();
        }

        private void InitializeComponents()
        {
            this.Text = "Network Structure";
            this.Size = new Size(600, 500);
            this.StartPosition = FormStartPosition.CenterParent;

            _treeView = new TreeView
            {
                Dock = DockStyle.Fill,
                Font = new Font("Consolas", 10)
            };

            Button btnRefresh = new Button
            {
                Text = "Refresh",
                Dock = DockStyle.Bottom,
                Height = 40
            };
            btnRefresh.Click += (s, e) => LoadNetworkInfo();

            this.Controls.Add(_treeView);
            this.Controls.Add(btnRefresh);
        }

        private void LoadNetworkInfo()
        {
            _treeView.Nodes.Clear();

            var client = _service.GetClient();
            var rootNode = new TreeNode($"IRC Network - {client.CurrentNickname}");

            rootNode.Nodes.Add(new TreeNode($"Status: {(client.IsConnected ? "Connected" : "Disconnected")}"));
            rootNode.Nodes.Add(new TreeNode($"Nickname: {client.CurrentNickname}"));
            rootNode.Nodes.Add(new TreeNode($"Username: {client.CurrentUsername}"));

            var channelsNode = new TreeNode("Joined Channels");
            rootNode.Nodes.Add(channelsNode);

            if (string.IsNullOrWhiteSpace(client.CurrentUsername))
            {
                channelsNode.Text = "Joined Channels (0)";
                channelsNode.Nodes.Add(new TreeNode("Client.CurrentUsername is empty → cannot load from DB."));
                channelsNode.Nodes.Add(new TreeNode("Fix: set _currentUsername after AUTH OK or reconnect."));
                _treeView.Nodes.Add(rootNode);
                _treeView.ExpandAll();
                return;
            }

            var infos = _service.GetMyChannelInfo(); 
            channelsNode.Text = $"Joined Channels ({infos.Count})";

            foreach (var ch in infos)
            {
                var chNode = new TreeNode(ch.Name);

                chNode.Nodes.Add($"Topic: {ch.Topic}");
                chNode.Nodes.Add($"CreatedAt: {ch.CreatedAt:yyyy-MM-dd HH:mm}");
                chNode.Nodes.Add($"Creator: {ch.CreatorUsername}");
                chNode.Nodes.Add($"Users: {ch.UserCount}");
                chNode.Nodes.Add($"JoinedAt: {(ch.JoinedAt.HasValue ? ch.JoinedAt.Value.ToString("yyyy-MM-dd HH:mm") : "-")}");
                chNode.Nodes.Add($"Messages: {ch.MessageCount}");
                chNode.Nodes.Add($"LastMessageAt: {(ch.LastMessageAt.HasValue ? ch.LastMessageAt.Value.ToString("yyyy-MM-dd HH:mm") : "-")}");

                var membersNode = new TreeNode($"Members ({ch.Members.Count})");
                foreach (var m in ch.Members)
                    membersNode.Nodes.Add(m);

                chNode.Nodes.Add(membersNode);
                channelsNode.Nodes.Add(chNode);
            }

            _treeView.Nodes.Add(rootNode);
            _treeView.ExpandAll();
        }

    }
}
