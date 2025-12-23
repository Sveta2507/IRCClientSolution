using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Factories
{
    // [CONCRETE PRODUCT]
    public class QuitCommand : IIRCCommand
    {
        public string Execute(params string[] parameters)
        {
            string reason = parameters.Length > 0 ? parameters[0] : "Quit";
            return $"QUIT :{reason}";
        }

        public string GetCommandName() => "QUIT";
        public string GetHelp() => "QUIT [reason] - Disconnects from server";
    }
}
