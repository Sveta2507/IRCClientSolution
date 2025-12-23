using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Factories
{
    public interface IIRCCommandFactory
    {
        // [ABSTRACT FACTORY]
        // Абстрактна фабрика оголошує набір методів для створення кожного 
        // з абстрактних продуктів (команд).
        // Якщо ви захочете додати новий набір команд (наприклад, для адміністратора),
        // ви просто створите нову фабрику, що реалізує цей інтерфейс.
        IIRCCommand CreateJoinCommand();
        IIRCCommand CreatePartCommand();
        IIRCCommand CreateMessageCommand();
        IIRCCommand CreateNickCommand();
        IIRCCommand CreateQuitCommand();
    }
}
