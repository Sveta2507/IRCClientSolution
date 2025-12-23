using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Factories
{
    public class JoinCommand : IIRCCommand
    {
        // [CONCRETE PRODUCT]
        // Конкретна реалізація продукту, створена фабрикою.
        public string Execute(params string[] parameters)
        {
            if (parameters.Length < 1)
                return "Error: Channel name required";

            return $"JOIN {parameters[0]}";
        }

        public string GetCommandName() => "JOIN";
        public string GetHelp() => "JOIN <channel> - Joins a channel";
    }
}
