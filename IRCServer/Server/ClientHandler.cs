using System.Net.Sockets;
using System.Text;

namespace IRCServer.Server
{
    public class ClientHandler
    {
        private readonly TcpClient _client;
        private readonly IrcServerHost _server;
        private NetworkStream _stream;
        private string _nickname;
        private string _username;
        private bool _isConnected;
        private bool _isAuthenticated;
        public bool IsAuthenticated => _isAuthenticated;

        public string Nickname => _nickname;
        public string Username => _username;
        public bool IsConnected => _isConnected;
        private string NicknameOrStar() => string.IsNullOrWhiteSpace(_nickname) ? "*" : _nickname;

        public ClientHandler(TcpClient client, IrcServerHost server)
        {
            _client = client;
            _server = server;
            _isConnected = true;
            _stream = client.GetStream();
        }

        public void Handle()
        {
            try
            {
                byte[] buffer = new byte[4096];

                while (_isConnected)
                {
                    int bytesRead = _stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead == 0)
                        break;

                    string chunk = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    foreach (var line in chunk.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        ProcessMessage(line.Trim());
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Client error: {ex.Message}");
            }
            finally
            {
                Disconnect();
            }
        }

        private void ProcessMessage(string raw)
        {
            Console.WriteLine($"[RX] {Nickname ?? "(no-nick)"} -> {raw}");
            var msg = IRCProtocol.ParseMessage(raw);
            var cmdUpper = msg.Command?.ToUpper();

            if (!_isAuthenticated &&
                cmdUpper != "NICK" &&
                cmdUpper != "USER" &&
                cmdUpper != "AUTH" &&
                cmdUpper != IRCProtocol.COMMAND_PING &&
                cmdUpper != IRCProtocol.COMMAND_QUIT)
            {
                SendNumeric(451, "You have not registered (AUTH required)");
                return;
            }

            switch (msg.Command?.ToUpper())
            {
                case IRCProtocol.COMMAND_NICK:
                    HandleNick(msg);
                    break;
                case IRCProtocol.COMMAND_USER:
                    HandleUser(msg);
                    break;
                case IRCProtocol.COMMAND_JOIN:
                    HandleJoin(msg);
                    break;
                case IRCProtocol.COMMAND_PART:
                    HandlePart(msg);
                    break;
                case IRCProtocol.COMMAND_PRIVMSG:
                    HandlePrivMsg(msg);
                    break;
                case IRCProtocol.COMMAND_QUIT:
                    HandleQuit(msg);
                    break;
                case IRCProtocol.COMMAND_PING:
                    HandlePing(msg);
                    break;
                case IRCProtocol.COMMAND_LIST:
                    HandleList();
                    break;
                case IRCProtocol.COMMAND_NAMES:
                    HandleNames(msg);
                    break;
                case IRCProtocol.COMMAND_TOPIC:
                    HandleTopic(msg);
                    break;
                case "AUTH":
                    HandleAuth(msg);
                    break;
            }
        }

        private void HandleAuth(ParsedMessage msg)
        {
            if (msg.Parameters == null || msg.Parameters.Length < 1)
            {
                SendNumeric(461, "AUTH :Not enough parameters");
                return;
            }

            string targetUsername = msg.Parameters[0].Trim();
            string password = msg.Trailing;

            if (string.IsNullOrWhiteSpace(password) && msg.Parameters.Length >= 2)
                password = msg.Parameters[1];

            if (string.IsNullOrWhiteSpace(targetUsername) || string.IsNullOrWhiteSpace(password))
            {
                SendNumeric(461, "AUTH :Not enough parameters");
                return;
            }

            bool ok = _server.Authenticate(targetUsername, password);
            Console.WriteLine($"[AUTH] switch user={targetUsername} nick={_nickname} ok={ok}");

            if (!ok)
            {
                SendMessage($":{_server.ServerName} 901 {_nickname ?? "*"} :AUTH FAIL");
                return;
            }

            // SUCCESS → switch identity
            _isAuthenticated = true;
            _username = targetUsername;

            SendMessage($":{_server.ServerName} 900 {_nickname ?? "*"} :AUTH OK {_username}");
        }


        private void HandleNick(ParsedMessage msg)
        {
            if (msg.Parameters.Length > 0)
            {
                _nickname = msg.Parameters[0];
            }
        }

        private void HandleUser(ParsedMessage msg)
        {
            if (msg.Parameters.Length > 0)
            {
                _username = msg.Parameters[0];
            }
        }

        private void HandleJoin(ParsedMessage msg)
        {
            if (msg.Parameters.Length > 0)
            {
                string channel = msg.Parameters[0];
                _server.JoinChannel(this, channel);
                SendMessage($":{_nickname} JOIN {channel}");
                Console.WriteLine($"[JOIN] user={_username} nick={_nickname} channel={channel} auth={_isAuthenticated}");
            }
        }

        private void HandlePart(ParsedMessage msg)
        {
            if (msg.Parameters.Length > 0)
            {
                string channel = msg.Parameters[0];
                _server.PartChannel(this, channel);
                SendMessage($":{_nickname} PART {channel}");
                Console.WriteLine($"[PART] user={_username} nick={_nickname} channel={channel} auth={_isAuthenticated}");
            }
        }

        private void HandlePrivMsg(ParsedMessage msg)
        {
            if (msg.Parameters.Length > 0)
            {
                string target = msg.Parameters[0];
                string message = msg.Trailing ?? "";
                Console.WriteLine($"[MSG] from user={_username} nick={_nickname} target={target} text={message}");

                if (target.StartsWith("#"))
                {
                    _server.SendChannelMessage(this, target, message);
                }
                else
                {
                    _server.SendPrivateMessage(this, target, message);
                }
            }
        }

        private void HandleQuit(ParsedMessage msg)
        {
            _isConnected = false;
            _server.RemoveClient(this);
        }

        private void HandlePing(ParsedMessage msg)
        {
            if (msg.Parameters.Length > 0)
            {
                SendMessage($"PONG {msg.Parameters[0]}");
            }
        }

        private void HandleList()
        {
            var channels = _server.GetChannelList();
            foreach (var channel in channels)
            {
                SendMessage($":{_server.ServerName} 322 {_nickname} {channel.Name} {channel.UserCount} :{channel.Topic}");
            }
            SendMessage($":{_server.ServerName} 323 {_nickname} :End of LIST");
        }

        private void HandleNames(ParsedMessage msg)
        {
            if (msg.Parameters.Length > 0)
            {
                string channelName = msg.Parameters[0];
                var users = _server.GetChannelUsers(channelName);
                string userList = string.Join(" ", users);
                SendMessage($":{_server.ServerName} 353 {_nickname} = {channelName} :{userList}");
                SendMessage($":{_server.ServerName} 366 {_nickname} {channelName} :End of NAMES");
            }
        }

        private void HandleTopic(ParsedMessage msg)
        {
            if (msg.Parameters.Length > 0)
            {
                string channelName = msg.Parameters[0];
                var topic = _server.GetChannelTopic(channelName);
                SendMessage($":{_server.ServerName} 332 {_nickname} {channelName} :{topic}");
            }
        }

        private void SendNumeric(int code, string text)
        {
            string nick = string.IsNullOrWhiteSpace(_nickname) ? "*" : _nickname;
            SendMessage($":{_server.ServerName} {code} {nick} :{text}");
        }

        public void SendMessage(string message)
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
                _isConnected = false;
            }
        }

        private void Disconnect()
        {
            _isConnected = false;
            _stream?.Close();
            _client?.Close();
            _server.RemoveClient(this);
        }
    }
}
