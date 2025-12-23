using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Builders
{
    public class IRCMessage
    {
        // [PRODUCT]
        // Складений об'єкт повідомлення, який ми будуємо.
        public string Prefix { get; set; }
        public string Command { get; set; }
        public string[] Parameters { get; set; }
        public string TrailingParameter { get; set; }

        public override string ToString()
        {
            string msg = "";
            if (!string.IsNullOrEmpty(Prefix))
                msg += $":{Prefix} ";

            msg += Command;

            if (Parameters != null && Parameters.Length > 0)
                msg += " " + string.Join(" ", Parameters);

            if (!string.IsNullOrEmpty(TrailingParameter))
                msg += $" :{TrailingParameter}";

            return msg;
        }
    }
}
