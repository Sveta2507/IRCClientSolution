using System;
using System.Collections.Generic;
using System.Text;

namespace IRCServer.Server
{
    // Middleware - Common Protocol
    public class IRCProtocol
    {
        public const string COMMAND_JOIN = "JOIN";
        public const string COMMAND_PART = "PART";
        public const string COMMAND_PRIVMSG = "PRIVMSG";
        public const string COMMAND_NICK = "NICK";
        public const string COMMAND_USER = "USER";
        public const string COMMAND_QUIT = "QUIT";
        public const string COMMAND_PING = "PING";
        public const string COMMAND_PONG = "PONG";
        public const string COMMAND_LIST = "LIST";
        public const string COMMAND_NAMES = "NAMES";
        public const string COMMAND_TOPIC = "TOPIC";

        public static string CreateMessage(string command, params string[] parameters)
        {
            if (parameters.Length == 0)
                return command;

            string lastParam = parameters[parameters.Length - 1];
            if (lastParam.Contains(" ") || lastParam.StartsWith(":"))
            {
                string[] normalParams = parameters.Take(parameters.Length - 1).ToArray();
                return $"{command} {string.Join(" ", normalParams)} :{lastParam}";
            }

            return $"{command} {string.Join(" ", parameters)}";
        }

        public static ParsedMessage ParseMessage(string raw)
        {
            var msg = new ParsedMessage { Raw = raw };

            if (string.IsNullOrEmpty(raw))
                return msg;

            string[] parts = raw.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return msg;

            int index = 0;

            // Check for prefix
            if (parts[0].StartsWith(":"))
            {
                msg.Prefix = parts[0].Substring(1);
                index++;
            }

            if (index < parts.Length)
            {
                msg.Command = parts[index++];
            }

            // Parse parameters
            var parameters = new List<string>();
            while (index < parts.Length)
            {
                if (parts[index].StartsWith(":"))
                {
                    msg.Trailing = string.Join(" ", parts.Skip(index)).Substring(1);
                    break;
                }
                parameters.Add(parts[index++]);
            }

            msg.Parameters = parameters.ToArray();
            return msg;
        }
    }
}
