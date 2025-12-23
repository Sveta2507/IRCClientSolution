using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace IRCClient.Processing
{
    // [CONCRETE CLASS]
    // Реалізація для приватних повідомлень.
    public class PrivateMessageProcessor : MessageProcessor
    {
        protected override Dictionary<string, string> ParseMessage(string message)
        {
            var data = new Dictionary<string, string>();

            var match = Regex.Match(message, @":(.+?)!(.+?)@(.+?) PRIVMSG (.+?) :(.+)");
            if (match.Success)
            {
                data["nickname"] = match.Groups[1].Value;
                data["target"] = match.Groups[4].Value;
                data["message"] = match.Groups[5].Value;
            }

            return data;
        }

        protected override string ApplyProcessing(Dictionary<string, string> data)
        {
            if (!data.ContainsKey("message"))
                return "";
            // [SPECIFIC LOGIC]
            // Симуляція "розшифровки" або позначення приватності.
            return $"[ENCRYPTED] {data["message"]}";
        }

        protected override string FormatOutput(string processed)
        {
            return $"[PRIVATE] {processed}";
        }
    }
}
