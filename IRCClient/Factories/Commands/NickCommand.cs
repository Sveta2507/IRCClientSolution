using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Factories
{
    public class NickCommand : IIRCCommand
    {
        // [CONCRETE PRODUCT]
        public string Execute(params string[] parameters)
        {
            if (parameters.Length < 1)
                return "Error: Nickname required";

            return $"NICK {parameters[0]}";
        }

        public string GetCommandName() => "NICK";
        public string GetHelp() => "NICK <nickname> - Changes your nickname";
    }
}
