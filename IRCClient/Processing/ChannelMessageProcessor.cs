using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace IRCClient.Processing
{
    // [CONCRETE CLASS]
    // Реалізація для повідомлень каналу (#channel).
    public class ChannelMessageProcessor : MessageProcessor
    {
        protected override Dictionary<string, string> ParseMessage(string message)
        {
            var data = new Dictionary<string, string>();

            // Використання Regex для витягування ніку, хоста та тексту повідомлення
            var match = Regex.Match(message, @":(.+?)!(.+?)@(.+?) PRIVMSG (#.+?) :(.+)");
            if (match.Success)
            {
                data["nickname"] = match.Groups[1].Value;
                data["username"] = match.Groups[2].Value;
                data["host"] = match.Groups[3].Value;
                data["channel"] = match.Groups[4].Value;
                data["message"] = match.Groups[5].Value;
            }

            return data;
        }

        protected override string ApplyProcessing(Dictionary<string, string> data)
        {
            if (!data.ContainsKey("message"))
                return "";
            string message = data["message"];

            // [SPECIFIC LOGIC]
            // Унікальна логіка саме для каналів: фільтрація матів та посилань.
            message = Regex.Replace(message, @"https?://\S+", "[LINK]");
            message = message.Replace("badword", "***");

            return message;
        }

        protected override string FormatOutput(string processed)
        {
            // Додає префікс [CHANNEL]
            return $"[CHANNEL] {processed}";
        }
    }
}
