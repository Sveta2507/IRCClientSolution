using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Factories
{
    // [CLIENT]
    // Цей клас використовує Абстрактну Фабрику.
    // Він не знає нічого про Concrete Factory (Standard або Extended),
    // він просто отримує інтерфейс IIRCCommandFactory в конструкторі.
    public class IRCCommandManager
    {
        private readonly IIRCCommandFactory _factory;
        private readonly System.Collections.Generic.Dictionary<string, IIRCCommand> _commands;

        // [DEPENDENCY INJECTION]
        // Фабрика передається ззовні. Це дозволяє легко підміняти реалізації фабрик.
        public IRCCommandManager(IIRCCommandFactory factory)
        {
            _factory = factory;
            _commands = new System.Collections.Generic.Dictionary<string, IIRCCommand>();
            InitializeCommands();
        }

        private void InitializeCommands()
        {
            // Використання фабричного методу для створення об'єктів.
            var join = _factory.CreateJoinCommand();
            var part = _factory.CreatePartCommand();
            var msg = _factory.CreateMessageCommand();
            var nick = _factory.CreateNickCommand();
            var quit = _factory.CreateQuitCommand();

            // Реєстрація команд у словнику (патерн Command часто використовує Invoker/Manager)
            _commands.Add(join.GetCommandName(), join);
            _commands.Add(part.GetCommandName(), part);
            _commands.Add(msg.GetCommandName(), msg);
            _commands.Add(nick.GetCommandName(), nick);
            _commands.Add(quit.GetCommandName(), quit);
        }

        // Цей метод виконує команду за її ім'ям.
        public string ExecuteCommand(string commandName, params string[] parameters)
        {
            if (_commands.ContainsKey(commandName.ToUpper()))
            {
                return _commands[commandName.ToUpper()].Execute(parameters);
            }
            return $"Error: Unknown command '{commandName}'";
        }

        public string GetHelp()
        {
            string help = "Available commands:\n";
            foreach (var cmd in _commands.Values)
            {
                help += cmd.GetHelp() + "\n";
            }
            return help;
        }
    }
}
