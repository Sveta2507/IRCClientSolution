using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Core
{
    // [FACADE PATTERN (Helper)]
    // Цей клас надає простий інтерфейс для виконання бізнес-дій (Join, Quit).
    // Клієнту не потрібно знати, що для входу в канал треба надіслати рядок "JOIN #name".
    // Він просто викликає метод JoinChannel().
    public class IRCCommandExecutor
    {
        private readonly IRCConnectionManager _connection;

        public IRCCommandExecutor()
        {
            // [USING SINGLETON]
            // Отримуємо доступ до глобального екземпляра підключення.
            _connection = IRCConnectionManager.Instance;
        }

        public void JoinChannel(string channel)
        {
            // Інкапсуляція формату протоколу
            _connection.SendMessage($"JOIN {channel}");
        }

        public void SetNickname(string nickname)
        {
            _connection.SendMessage($"NICK {nickname}");
        }

        public void SendChannelMessage(string channel, string message)
        {
            _connection.SendMessage($"PRIVMSG {channel} :{message}");
        }

        public void Quit(string reason = "Leaving")
        {
            _connection.SendMessage($"QUIT :{reason}");
        }
    }
}
