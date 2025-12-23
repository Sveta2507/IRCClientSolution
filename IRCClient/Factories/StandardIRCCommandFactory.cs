using IRCClient.Factories;
using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Factories
{
    public class StandardIRCCommandFactory : IIRCCommandFactory
    {
        // [CONCRETE FACTORY]
        // Стандартна реалізація фабрики. Вона створює звичайні команди.
        // Це місце, де приймається рішення, які саме класи (new JoinCommand())
        // будуть використовуватися в програмі.
        public IIRCCommand CreateJoinCommand() => new JoinCommand();
        public IIRCCommand CreatePartCommand() => new PartCommand();
        public IIRCCommand CreateMessageCommand() => new PrivMsgCommand();
        public IIRCCommand CreateNickCommand() => new NickCommand();
        public IIRCCommand CreateQuitCommand() => new QuitCommand();
    }
}
