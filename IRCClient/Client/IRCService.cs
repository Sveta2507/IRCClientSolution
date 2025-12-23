using IRCClient.Builders;
using IRCClient.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Client
{
    // Business Logic Layer
    public class IRCService
    {
        private readonly IRCClientApp _client;
        private readonly string _connectionString;
        private readonly UserRepository _userRepository;
        public bool UserExists(string username) => _userRepository.GetByUsername(username) != null;


        public IRCService(string databaseConnectionString)
        {
            _connectionString = databaseConnectionString;
            _client = new IRCClientApp(databaseConnectionString);

            _client.MessageReceived += OnMessageReceived;
            _client.ConnectionChanged += OnConnectionChanged;

            _userRepository = new UserRepository(databaseConnectionString);
        }

        public bool ConnectToServer(ConnectionConfig config)
        {
            return _client.Connect(
                config.Server,
                config.Port,
                config.Nickname,
                config.Username,
                config.Password
            );
        }

        public void JoinChannel(string channelName)
        {
            _client.JoinChannel(channelName);
        }

        public void SendChannelMessage(string channelName, string message)
        {
            _client.SendMessage(channelName, message);
        }

        public void LeaveChannel(string channelName)
        {
            _client.LeaveChannel(channelName);
        }

        public void ChangeNickname(string newNickname)
        {
            _client.ChangeNickname(newNickname);
        }

        public List<IRCClient.Data.Message> GetChannelHistory(string channelName)
        {
            return _client.GetChannelHistory(channelName);
        }

        public void DisplayNetworkStructure()
        {
            _client.DisplayNetworkInfo();
        }

        public string GetAvailableCommands()
        {
            return _client.GetHelp();
        }

        public void Disconnect()
        {
            _client.Disconnect();
        }

        private void OnMessageReceived(object sender, string message)
        {
            Console.WriteLine($"[RECEIVED] {message}");
        }

        private void OnConnectionChanged(object sender, bool isConnected)
        {
            Console.WriteLine($"[CONNECTION] {(isConnected ? "Connected" : "Disconnected")}");
        }

        public IRCClientApp GetClient() => _client;

        public void RegisterUser(User user)
        {
            _client.RegisterUser(user);
        }

        public List<IRCClient.Data.Channel> GetMyChannels()
        {
            return _client.GetJoinedChannelsForCurrentUser();
        }
        public List<ChannelInfo> GetMyChannelInfo()
        {
            return _client.GetMyChannelInfo();
        }

        public void UpdateUserProfile(string originalUsername, string newUsername, string nickname, string newPassword)
        {
            originalUsername = (originalUsername ?? "").Trim();
            newUsername = (newUsername ?? "").Trim();

            var user = _userRepository.GetByUsername(originalUsername);
            if (user == null) throw new InvalidOperationException("User not found.");

            if (!string.Equals(originalUsername, newUsername, StringComparison.OrdinalIgnoreCase))
            {
                if (_userRepository.GetByUsername(newUsername) != null)
                    throw new InvalidOperationException("That username is already taken.");

                user.Username = newUsername;
            }

            user.Nickname = nickname;

            if (!string.IsNullOrWhiteSpace(newPassword))
            {
                IRCClient.Data.Security.PasswordHasher.CreateHash(newPassword, out var hash, out var salt);
                user.PasswordHash = hash;  
                user.PasswordSalt = salt;   
            }

            _userRepository.Update(user);
        }

        public string GetUsername(int userId)
        {
            var user = _userRepository.GetById(userId);
            return user != null ? user.Username : "Unknown";
        }
    }
}
