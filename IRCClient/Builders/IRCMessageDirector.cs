using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Builders
{
    // [DIRECTOR]
    // Директор визначає порядок виклику будівельних кроків для створення
    // специфічних конфігурацій продукту.
    // Клієнтський код використовує Директора, щоб отримати готові популярні шаблони повідомлень
    // (Join, PrivateMessage, Nick), не заглиблюючись у деталі їх складання.
    public class IRCMessageDirector
    {
        private readonly IIRCMessageBuilder _builder;

        public IRCMessageDirector(IIRCMessageBuilder builder)
        {
            _builder = builder;
        }

        public IRCMessage CreateJoinMessage(string channel)
        {
            return _builder
                .SetCommand("JOIN")
                .AddParameter(channel)
                .Build();
        }

        public IRCMessage CreatePrivateMessage(string target, string message)
        {
            return _builder
                .SetCommand("PRIVMSG")
                .AddParameter(target)
                .SetTrailingParameter(message)
                .Build();
        }

        public IRCMessage CreateNickMessage(string nickname)
        {
            return _builder
                .SetCommand("NICK")
                .AddParameter(nickname)
                .Build();
        }
    }
}
