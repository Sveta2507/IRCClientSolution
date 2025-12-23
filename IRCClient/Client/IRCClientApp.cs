using IRCClient.Builders;
using IRCClient.Composite;
using IRCClient.Data;
using IRCClient.Data.Repositories;
using IRCClient.Factories;
using IRCClient.Processing;
using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using DbChannel = IRCClient.Data.Channel;
using CompositeChannel = IRCClient.Composite.Channel;


namespace IRCClient.Client
{
    public class IRCClientApp
    {
        private TcpClient _client;
        private NetworkStream _stream;
        private Thread _receiveThread;
        private bool _isConnected;
        private string _currentNickname;
        private readonly IRCCommandManager _commandManager;
        private readonly ChannelNetwork _network;
        private readonly UserRepository _userRepository;
        private readonly ChannelRepository _channelRepository;
        private readonly MessageRepository _messageRepository;

        public event EventHandler<string> MessageReceived;
        public event EventHandler<bool> ConnectionChanged;
        public event EventHandler<bool> AuthChanged;

        public bool IsConnected => _isConnected;
        public string CurrentNickname => _currentNickname ?? "";
        public string CurrentUsername => _currentUsername ?? "";
        private bool _isAuthenticated;
        public bool IsAuthenticated => _isAuthenticated;
        private string _currentUsername;
        public string LastError { get; private set; }

        public IRCClientApp(string connectionString)
        {
            _commandManager = new IRCCommandManager(new StandardIRCCommandFactory());
            _network = new ChannelNetwork("MyIRCNetwork");

            _userRepository = new UserRepository(connectionString);
            _channelRepository = new ChannelRepository(connectionString);
            _messageRepository = new MessageRepository(connectionString);

            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                _userRepository = new UserRepository(connectionString);
                _channelRepository = new ChannelRepository(connectionString);
                _messageRepository = new MessageRepository(connectionString);
            }
        }

        public bool Connect(string server, int port, string nickname, string username, string password)
        {
            try
            {
                _client = new TcpClient(server, port);
                _stream = _client.GetStream();
                _isConnected = true;
                _isAuthenticated = false;
                _currentNickname = nickname;
                _currentUsername = username;

                ConnectionChanged?.Invoke(this, true);

                // Send initial IRC commands
                SendRawMessage($"NICK {nickname}");
                SendRawMessage($"USER {username} 0 * :{username}");
                SendRawMessage($"AUTH {username} {password}");

                // Start receiving messages
                _receiveThread = new Thread(ReceiveMessages);
                _receiveThread.IsBackground = true;
                _receiveThread.Start();

                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.ToString();
                Console.WriteLine($"Connection error: {ex.Message}");
                return false;
            }
        }

        private void ReceiveMessages()
        {
            byte[] buffer = new byte[4096];
            var sb = new StringBuilder();

            try
            {
                while (_isConnected)
                {
                    int bytesRead = _stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead == 0) break;

                    sb.Append(Encoding.UTF8.GetString(buffer, 0, bytesRead));

                    // Process complete IRC lines
                    string all = sb.ToString();
                    int idx;
                    while ((idx = all.IndexOf("\r\n", StringComparison.Ordinal)) >= 0)
                    {
                        string line = all.Substring(0, idx);
                        all = all.Substring(idx + 2);

                        if (!string.IsNullOrWhiteSpace(line))
                            ProcessReceivedMessage(line);
                    }

                    sb.Clear();
                    sb.Append(all);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Receive error: {ex.Message}");
            }
            finally
            {
                Disconnect();
            }
        }

        public void ReAuth(string username, string password)
        {
            if (!_isConnected)
                return;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                return;

            SendRawMessage($"AUTH {username} {password}");
        }

        private void ProcessReceivedMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            var msg = message.Trim();

            // AUTH OK (supports re-auth)
            if (msg.Contains(" 900 ") && msg.IndexOf("AUTH OK", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _isAuthenticated = true;

                // extract username from ":server 900 nick :AUTH OK username"
                int idx = msg.IndexOf("AUTH OK", StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    string tail = msg.Substring(idx + "AUTH OK".Length).Trim();
                    if (!string.IsNullOrWhiteSpace(tail))
                        _currentUsername = tail.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
                }

                MessageReceived?.Invoke(this, "[SYSTEM] AUTH OK");
                AuthChanged?.Invoke(this, true);
                return;
            }

            // AUTH fail (accept multiple formats)
            if (msg.IndexOf("AUTH FAIL", StringComparison.OrdinalIgnoreCase) >= 0 ||
                msg.IndexOf("AUTHFAIL", StringComparison.OrdinalIgnoreCase) >= 0 ||
                msg.Contains(" 901 ") ||
                msg.Contains(" 464 "))
            {
                _isAuthenticated = false;
                MessageReceived?.Invoke(this, "[SYSTEM] AUTH FAIL");
                AuthChanged?.Invoke(this, false);
                Disconnect();
                return;
            }

            if (msg.StartsWith("PING", StringComparison.OrdinalIgnoreCase))
            {
                string pongResponse = msg.Replace("PING", "PONG");
                SendRawMessage(pongResponse);
                return;
            }

            if (msg.Contains(" PRIVMSG "))
            {
                MessageReceived?.Invoke(this, msg);
                return;
            }

            if (msg.Contains(" JOIN #"))
            {
                return;
            }

            // Numeric replies that are typically informational/noise
            if (msg.Contains(" 353 ") ||  // NAMES reply
                msg.Contains(" 366 ") ||  // End of NAMES
                msg.Contains(" 332 ") ||  // TOPIC
                msg.Contains(" 331 "))    // No topic set
            {
                return;
            }

            // Filter out server welcome messages and other noise
            if (msg.Contains(" 001 ") ||  // Welcome
                msg.Contains(" 002 ") ||  // Your host
                msg.Contains(" 003 ") ||  // Server created
                msg.Contains(" 004 ") ||  // Server info
                msg.Contains(" 005 ") ||  // Server support
                msg.Contains(" 251 ") ||  // Lusers
                msg.Contains(" 252 ") ||  // Operators
                msg.Contains(" 253 ") ||  // Unknown connections
                msg.Contains(" 254 ") ||  // Channels
                msg.Contains(" 255 ") ||  // Clients
                msg.Contains(" 265 ") ||  // Local users
                msg.Contains(" 266 ") ||  // Global users
                msg.Contains(" 375 ") ||  // MOTD start
                msg.Contains(" 372 ") ||  // MOTD line
                msg.Contains(" 376 "))    // End of MOTD
            {
                // Skip these to reduce noise
                return;
            }

            MessageProcessor processor = MessageProcessorFactory.GetProcessor("SYSTEM");
            string processed = processor.ProcessMessage(msg);

            if (!string.IsNullOrWhiteSpace(processed))
            {
                MessageReceived?.Invoke(this, processed);
            }
        }


        public void JoinChannel(string channelName)
        {
            if (!_isAuthenticated)
            {
                MessageReceived?.Invoke(this, "[SYSTEM] [451] You have not registered (AUTH required)");
                return;
            }

            if (!channelName.StartsWith("#"))
                channelName = "#" + channelName;

            // Use command manager with Abstract Factory
            string command = _commandManager.ExecuteCommand("JOIN", channelName);
            SendRawMessage(command);

            // Add to composite structure
            var channel = _network.FindChannel(channelName);
            if (channel == null)
            {
                channel = new CompositeChannel(channelName, "");
                _network.AddChannel(channel);
            }
            channel.AddUser(_currentNickname);

            // Save to database
            var dbChannel = _channelRepository.GetByName(channelName);
            if (dbChannel == null)
            {
                dbChannel = new IRCClient.Data.Channel
                {
                    Name = channelName,
                    Topic = "",
                    CreatedAt = DateTime.Now,
                    CreatorId = 1,
                    UserCount = 1
                };
                _channelRepository.Add(dbChannel);
            }
        }

        public void LeaveChannel(string channelName)
        {
            if (!channelName.StartsWith("#"))
                channelName = "#" + channelName;

            string command = _commandManager.ExecuteCommand("PART", channelName, "Leaving");
            SendRawMessage(command);

            // Remove from composite structure
            var channel = _network.FindChannel(channelName);
            channel?.RemoveUser(_currentNickname);
        }

        public void SendMessage(string target, string message)
        {
            if (string.IsNullOrWhiteSpace(target)) return;

            // Ensure we're in the channel before sending (server only broadcasts to joined members)
            if (target.StartsWith("#"))
            {
                JoinChannel(target);
            }

            // Use Builder pattern to create message
            var builder = new IRCMessageBuilder();
            var director = new IRCMessageDirector(builder);
            var ircMessage = director.CreatePrivateMessage(target, message);

            SendRawMessage(ircMessage.ToString());

            // Save message to database
            var channel = _channelRepository.GetByName(target);
            var user = _userRepository.GetByUsername(_currentUsername);

            if (channel != null && user != null)
            {
                var dbMessage = new IRCClient.Data.Message
                {
                    UserId = user.Id,
                    ChannelId = channel.Id,
                    Content = message,
                    Timestamp = DateTime.Now
                };
                _messageRepository.Add(dbMessage);
            }
        }

        public void ChangeNickname(string newNickname)
        {
            string command = _commandManager.ExecuteCommand("NICK", newNickname);
            SendRawMessage(command);
            _currentNickname = newNickname;

            // Update in database
            var user = _userRepository.GetByUsername(_currentNickname);
            if (user != null)
            {
                user.Nickname = newNickname;
                _userRepository.Update(user);
            }
        }

        public void RequestChannelList()
        {
            SendRawMessage("LIST");
        }

        public void RequestChannelUsers(string channelName)
        {
            SendRawMessage($"NAMES {channelName}");
        }

        public void RequestChannelTopic(string channelName)
        {
            SendRawMessage($"TOPIC {channelName}");
        }

        public void DisplayNetworkInfo()
        {
            _network.DisplayInfo();
        }

        public List<IRCClient.Data.Message> GetChannelHistory(string channelName)
        {
            var channel = _channelRepository.GetByName(channelName);
            if (channel != null)
            {
                return _messageRepository.GetByChannelId(channel.Id).ToList();
            }
            return new List<IRCClient.Data.Message>();
        }

        public string GetHelp()
        {
            return _commandManager.GetHelp();
        }

        private void SendRawMessage(string message)
        {
            if (_isConnected && _stream != null)
            {
                try
                {
                    byte[] data = Encoding.UTF8.GetBytes(message + "\r\n");
                    _stream.Write(data, 0, data.Length);
                    _stream.Flush();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Send error: {ex.Message}");
                }
            }
        }

        public void RegisterUser(User user)
        {
            _userRepository.Add(user);
        }

        public List<ChannelInfo> GetMyChannelInfo()
        {
            if (string.IsNullOrWhiteSpace(_currentUsername))
                return new List<ChannelInfo>();
            return _channelRepository.GetChannelInfoForUser(_currentUsername);
        }


        public void Disconnect()
        {
            if (_isConnected)
            {
                SendRawMessage("QUIT :Goodbye");

                var user = _userRepository.GetByUsername((_currentUsername ?? "").Trim());
                if (user != null)
                    _userRepository.SetOnlineStatus(user.Id, false);

            }

            _isConnected = false;
            _stream?.Close();
            _client?.Close();
            ConnectionChanged?.Invoke(this, false);
        }

        public List<IRCClient.Data.Channel> GetJoinedChannelsForCurrentUser()
        {
            var uid = CurrentUserId;
            if (uid == null)
                return new List<IRCClient.Data.Channel>();

            return _channelRepository.GetChannelsForUserId(uid.Value);
        }
        public int? CurrentUserId
        {
            get
            {
                var u = _userRepository.GetByUsername(_currentUsername?.Trim() ?? "");
                return u?.Id;
            }
        }
    }
}