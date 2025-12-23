using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Factories
{
    public class PrivMsgCommand : IIRCCommand
    {
        // [CONCRETE PRODUCT]
        public string Execute(params string[] parameters)
        {
            if (parameters.Length < 2)
                return "Error: Target and message required";

            return $"PRIVMSG {parameters[0]} :{parameters[1]}";
        }

        public string GetCommandName() => "PRIVMSG";
        public string GetHelp() => "PRIVMSG <target> <message> - Sends a private message";
    }
}
