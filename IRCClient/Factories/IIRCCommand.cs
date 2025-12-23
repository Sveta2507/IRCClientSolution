using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Factories
{
    public interface IIRCCommand
    {
        // [ABSTRACT PRODUCT / COMMAND INTERFACE]
        // Це спільний інтерфейс для всіх продуктів (команд), які створюватиме фабрика.
        // Патерн Command: дозволяє перетворити запити на об'єкти.
        string Execute(params string[] parameters);
        string GetCommandName();
        string GetHelp();
    }
}
