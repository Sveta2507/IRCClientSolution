using IRCClient.Factories;
using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Factories
{
    public class ExtendedIRCCommandFactory : IIRCCommandFactory
    {
        // [CONCRETE FACTORY]
        // Приклад розширення системи. 
        // Якщо ви захочете змінити поведінку команд, ви можете створити іншу фабрику,
        // яка повертатиме, наприклад, 'SecureJoinCommand' або 'ExtendedPartCommand',
        // не ламаючи основний код менеджера.
        // В даному прикладі вона повертає ті самі команди, але логічно
        // тут могли б бути інші реалізації.
        public IIRCCommand CreateJoinCommand() => new JoinCommand();
        public IIRCCommand CreatePartCommand() => new PartCommand();
        public IIRCCommand CreateMessageCommand() => new PrivMsgCommand();
        public IIRCCommand CreateNickCommand() => new NickCommand();
        public IIRCCommand CreateQuitCommand() => new QuitCommand();
    }
}
