using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Security.Cryptography;


namespace IRCServer.Server
{
    public class IrcServerHost
    {
        private TcpListener _listener;
        private readonly List<ClientHandler> _clients;
        private readonly Dictionary<string, List<ClientHandler>> _channels;
        private readonly Dictionary<string, string> _channelTopics;
        private bool _isRunning;
        private readonly string _serverName;
        private readonly string _dbConnectionString;

        public string ServerName => _serverName;

        public IrcServerHost(string serverName = "localhost", int port = 6667,
                         string dbConnectionString = "Server=192.168.0.104;Database=IRCClientDB;User Id=ircuser;Password=verystrongPass123?;TrustServerCertificate=True;")
        {
            _serverName = serverName;
            _listener = new TcpListener(IPAddress.Any, port);
            _clients = new List<ClientHandler>();
            _channels = new Dictionary<string, List<ClientHandler>>();
            _channelTopics = new Dictionary<string, string>();
            _dbConnectionString = dbConnectionString;
        }

        public void Start()
        {
            _isRunning = true;
            _listener.Start();
            Console.WriteLine($"IRC Server started on {_serverName}");

            Thread acceptThread = new Thread(AcceptClients);
            acceptThread.IsBackground = true;
            acceptThread.Start();
        }

        public bool Authenticate(string username, string password)
        {
            try
            {
                using var conn = new SqlConnection(_dbConnectionString);
                conn.Open();

                using var cmd = new SqlCommand(
                    "SELECT PasswordHash, PasswordSalt FROM Users WHERE Username=@u",
                    conn);
                cmd.Parameters.AddWithValue("@u", username);

                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                    return false;

                var hash = (byte[])reader["PasswordHash"];
                var salt = (byte[])reader["PasswordSalt"];

                return VerifyPassword(password, hash, salt);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Auth error: " + ex.Message);
                return false;
            }
        }

        private static bool VerifyPassword(string password, byte[] storedHash, byte[] storedSalt)
        {
            using var pbkdf2 = new Rfc2898DeriveBytes(
                password,
                storedSalt,
                100_000,
                HashAlgorithmName.SHA256);

            var computed = pbkdf2.GetBytes(32);
            return CryptographicOperations.FixedTimeEquals(computed, storedHash);
        }

        private void AcceptClients()
        {
            while (_isRunning)
            {
                try
                {
                    TcpClient client = _listener.AcceptTcpClient();
                    ClientHandler handler = new ClientHandler(client, this);

                    lock (_clients)
                    {
                        _clients.Add(handler);
                    }

                    Thread clientThread = new Thread(handler.Handle);
                    clientThread.IsBackground = true;
                    clientThread.Start();

                    Console.WriteLine("New client connected");
                }
                catch (Exception ex)
                {
                    if (_isRunning)
                        Console.WriteLine($"Accept error: {ex.Message}");
                }
            }
        }

        private int GetUserIdByUsername(string username)
        {
            using var conn = new SqlConnection(_dbConnectionString);
            conn.Open();

            using var cmd = new SqlCommand("SELECT Id FROM Users WHERE Username=@u", conn);
            cmd.Parameters.AddWithValue("@u", username);

            var obj = cmd.ExecuteScalar();
            if (obj == null || obj == DBNull.Value)
                return -1;

            return Convert.ToInt32(obj);
        }

        private int EnsureChannelExists(string channelName, int creatorUserId)
        {
            using var conn = new SqlConnection(_dbConnectionString);
            conn.Open();

            using (var cmd = new SqlCommand("SELECT Id FROM Channels WHERE Name=@n", conn))
            {
                cmd.Parameters.AddWithValue("@n", channelName);
                var obj = cmd.ExecuteScalar();
                if (obj != null && obj != DBNull.Value)
                    return Convert.ToInt32(obj);
            }

            using (var cmd = new SqlCommand(@"
                INSERT INTO Channels (Name, Topic, CreatedAt, CreatorId, UserCount)
                OUTPUT INSERTED.Id
                VALUES (@n, @t, @c, @creator, 0)", conn))
            {
                cmd.Parameters.AddWithValue("@n", channelName);
                cmd.Parameters.AddWithValue("@t", "No topic set");
                cmd.Parameters.AddWithValue("@c", DateTime.UtcNow);
                cmd.Parameters.AddWithValue("@creator", creatorUserId);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private void AddUserToChannelDb(int channelId, int userId)
        {
            using var conn = new SqlConnection(_dbConnectionString);
            conn.Open();

            using (var check = new SqlCommand(
                "SELECT COUNT(1) FROM ChannelUsers WHERE ChannelId=@c AND UserId=@u", conn))
            {
                check.Parameters.AddWithValue("@c", channelId);
                check.Parameters.AddWithValue("@u", userId);

                int exists = Convert.ToInt32(check.ExecuteScalar());
                if (exists > 0) return;
            }

            using (var ins = new SqlCommand(
                "INSERT INTO ChannelUsers (ChannelId, UserId, JoinedAt) VALUES (@c, @u, @j)", conn))
            {
                ins.Parameters.AddWithValue("@c", channelId);
                ins.Parameters.AddWithValue("@u", userId);
                ins.Parameters.AddWithValue("@j", DateTime.UtcNow);
                ins.ExecuteNonQuery();
            }

            using (var upd = new SqlCommand(
                "UPDATE Channels SET UserCount = (SELECT COUNT(*) FROM ChannelUsers WHERE ChannelId=@c) WHERE Id=@c", conn))
            {
                upd.Parameters.AddWithValue("@c", channelId);
                upd.ExecuteNonQuery();
            }
        }

        private void RemoveUserFromChannelDb(int channelId, int userId)
        {
            using var conn = new SqlConnection(_dbConnectionString);
            conn.Open();

            using (var del = new SqlCommand(
                "DELETE FROM ChannelUsers WHERE ChannelId=@c AND UserId=@u", conn))
            {
                del.Parameters.AddWithValue("@c", channelId);
                del.Parameters.AddWithValue("@u", userId);
                del.ExecuteNonQuery();
            }

            using (var upd = new SqlCommand(
                "UPDATE Channels SET UserCount = (SELECT COUNT(*) FROM ChannelUsers WHERE ChannelId=@c) WHERE Id=@c", conn))
            {
                upd.Parameters.AddWithValue("@c", channelId);
                upd.ExecuteNonQuery();
            }
        }


        public void JoinChannel(ClientHandler client, string channelName)
        {
            lock (_channels)
            {
                if (!_channels.ContainsKey(channelName))
                {
                    _channels[channelName] = new List<ClientHandler>();
                    _channelTopics[channelName] = "No topic set";
                }

                if (!_channels[channelName].Contains(client))
                {
                    _channels[channelName].Add(client);
                    BroadcastToChannel(channelName, $":{client.Nickname} JOIN {channelName}", client);
                }
            }

            // ---- DB sync ----
            // Only after AUTH we expect Username to be valid
            if (string.IsNullOrWhiteSpace(client.Username))
                return;

            int userId = GetUserIdByUsername(client.Username);
            if (userId <= 0)
                return;

            int channelId = EnsureChannelExists(channelName, userId);
            AddUserToChannelDb(channelId, userId);
        }

        public void PartChannel(ClientHandler client, string channelName)
        {
            lock (_channels)
            {
                if (_channels.ContainsKey(channelName))
                {
                    _channels[channelName].Remove(client);
                    BroadcastToChannel(channelName, $":{client.Nickname} PART {channelName}", null);

                    if (_channels[channelName].Count == 0)
                    {
                        _channels.Remove(channelName);
                        _channelTopics.Remove(channelName);
                    }
                }
            }

            // ---- DB sync ----
            if (string.IsNullOrWhiteSpace(client.Username))
                return;

            int userId = GetUserIdByUsername(client.Username);
            if (userId <= 0)
                return;

            // get channelId
            using var conn = new SqlConnection(_dbConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("SELECT Id FROM Channels WHERE Name=@n", conn);
            cmd.Parameters.AddWithValue("@n", channelName);
            var obj = cmd.ExecuteScalar();
            if (obj == null || obj == DBNull.Value)
                return;

            int channelId = Convert.ToInt32(obj);
            RemoveUserFromChannelDb(channelId, userId);
        }

        public void SendChannelMessage(ClientHandler sender, string channelName, string message)
        {
            lock (_channels)
            {
                if (_channels.ContainsKey(channelName))
                {
                    string formattedMsg = $":{sender.Nickname} PRIVMSG {channelName} :{message}";
                    BroadcastToChannel(channelName, formattedMsg, sender);
                }
            }
        }

        public void SendPrivateMessage(ClientHandler sender, string targetNick, string message)
        {
            lock (_clients)
            {
                var target = _clients.FirstOrDefault(c => c.Nickname == targetNick);
                if (target != null)
                {
                    target.SendMessage($":{sender.Nickname} PRIVMSG {targetNick} :{message}");
                }
            }
        }

        private void BroadcastToChannel(string channelName, string message, ClientHandler exclude)
        {
            if (_channels.ContainsKey(channelName))
            {
                foreach (var client in _channels[channelName])
                {
                    if (client != exclude)
                    {
                        client.SendMessage(message);
                    }
                }
            }
        }

        public void RemoveClient(ClientHandler client)
        {
            lock (_clients)
            {
                _clients.Remove(client);
            }

            lock (_channels)
            {
                foreach (var channel in _channels.Values)
                {
                    channel.Remove(client);
                }
            }
        }

        public List<(string Name, string Topic, int UserCount)> GetChannelList()
        {
            lock (_channels)
            {
                return _channels.Select(kvp => (
                    kvp.Key,
                    _channelTopics.ContainsKey(kvp.Key) ? _channelTopics[kvp.Key] : "",
                    kvp.Value.Count
                )).ToList();
            }
        }

        public List<string> GetChannelUsers(string channelName)
        {
            lock (_channels)
            {
                if (_channels.ContainsKey(channelName))
                {
                    return _channels[channelName].Select(c => c.Nickname).ToList();
                }
            }
            return new List<string>();
        }

        public string GetChannelTopic(string channelName)
        {
            lock (_channelTopics)
            {
                return _channelTopics.ContainsKey(channelName) ? _channelTopics[channelName] : "No topic";
            }
        }

        public void SaveChannelMessageToDb(string username, string channelName, string content)
        {
            try
            {
                int userId = GetUserIdByUsername(username);
                if (userId <= 0) return;

                int channelId = EnsureChannelExists(channelName, userId);

                using var conn = new SqlConnection(_dbConnectionString);
                conn.Open();

                using var cmd = new SqlCommand(@"
                    INSERT INTO Messages (UserId, ChannelId, Content, Timestamp)
                    VALUES (@u, @c, @m, @t)", conn);

                cmd.Parameters.AddWithValue("@u", userId);
                cmd.Parameters.AddWithValue("@c", channelId);
                cmd.Parameters.AddWithValue("@m", content);
                cmd.Parameters.AddWithValue("@t", DateTime.UtcNow);
                cmd.ExecuteNonQuery();

                Console.WriteLine($"[DB] Saved message: userId={userId} channelId={channelId} channel={channelName}");
            }
            catch (Exception ex)
            {
                Console.WriteLine("[DB] Save message failed: " + ex.Message);
            }
        }

        public void Stop()
        {
            _isRunning = false;
            _listener.Stop();

            lock (_clients)
            {
                foreach (var client in _clients)
                {
                    client.SendMessage("ERROR :Server shutting down");
                }
            }
        }
    }
}
