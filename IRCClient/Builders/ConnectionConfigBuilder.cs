using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Builders
{
    // [CONCRETE BUILDER]
    // Цей клас відповідає за поетапне конструювання об'єкта ConnectionConfig.
    public class ConnectionConfigBuilder
    {
        // Приватні поля для зберігання проміжного стану конфігурації перед створенням об'єкта.
        private string _server;
        private int _port = 6667;
        private string _nickname;
        private string _username;
        private string _realname;
        private bool _useSsl;
        private string _password;

        // [FLUENT INTERFACE]
        // Методи повертають "this" (сам екземпляр будівельника), 
        // що дозволяє викликати їх ланцюжком: .SetServer(...).SetPort(...)
        public ConnectionConfigBuilder SetServer(string server)
        {
            _server = server;
            return this;
        }

        public ConnectionConfigBuilder SetPort(int port)
        {
            _port = port;
            return this;
        }

        public ConnectionConfigBuilder SetNickname(string nickname)
        {
            _nickname = nickname;
            return this;
        }

        public ConnectionConfigBuilder SetUsername(string username)
        {
            _username = username;
            return this;
        }

        public ConnectionConfigBuilder SetPassword(string password)
        {
            _password = password;
            return this;
        }

        public ConnectionConfigBuilder SetRealname(string realname)
        {
            _realname = realname;
            return this;
        }

        public ConnectionConfigBuilder UseSsl(bool useSsl)
        {
            _useSsl = useSsl;
            return this;
        }

        // [BUILD METHOD]
        // Фінальний метод, який створює готовий екземпляр Продукту (ConnectionConfig)
        // на основі накопиченого стану.
        public ConnectionConfig Build()
        {
            return new ConnectionConfig
            {
                Server = _server,
                Port = _port,
                Nickname = _nickname,
                Username = _username,
                Realname = _realname,
                UseSsl = _useSsl,
                Password = _password
            };
        }
    }
}