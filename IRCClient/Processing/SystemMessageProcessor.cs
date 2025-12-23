using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace IRCClient.Processing
{
    // [CONCRETE CLASS]
    // Реалізація для системних повідомлень від сервера (наприклад, помилки або вітання).
    public class SystemMessageProcessor : MessageProcessor
    {
        protected override Dictionary<string, string> ParseMessage(string message)
        {
            // Логіка парсингу числових кодів відповідей (001, 404 тощо)
            var data = new Dictionary<string, string>();
            // Parse server messages
            var match = Regex.Match(message, @":(.+?) (\d{3}) (.+?) :(.+)");
            if (match.Success)
            {
                data["server"] = match.Groups[1].Value;
                data["code"] = match.Groups[2].Value;
                data["target"] = match.Groups[3].Value;
                data["message"] = match.Groups[4].Value;
            }

            return data;
        }

        protected override string ApplyProcessing(Dictionary<string, string> data)
        {
            if (!data.ContainsKey("message"))
                return "";
            // Просто повертає код + текст
            string code = data.ContainsKey("code") ? data["code"] : "000";
            return $"[{code}] {data["message"]}";
        }

        protected override string FormatOutput(string processed)
        {
            return $"[SYSTEM] {processed}";
        }
    }
}
