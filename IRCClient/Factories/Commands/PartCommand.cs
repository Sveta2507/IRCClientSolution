using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Factories
{
    public class PartCommand : IIRCCommand
    {
        // [CONCRETE PRODUCT]
        public string Execute(params string[] parameters)
        {
            if (parameters.Length < 1)
                return "Error: Channel name required";

            string reason = parameters.Length > 1 ? parameters[1] : "Leaving";
            return $"PART {parameters[0]} :{reason}";
        }

        public string GetCommandName() => "PART";
        public string GetHelp() => "PART <channel> [reason] - Leaves a channel";
    }
}
