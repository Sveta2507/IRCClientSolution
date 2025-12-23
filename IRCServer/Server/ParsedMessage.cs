using System;
using System.Collections.Generic;
using System.Text;

namespace IRCServer.Server
{
    public class ParsedMessage
    {
        public string Raw { get; set; }
        public string Prefix { get; set; }
        public string Command { get; set; }
        public string[] Parameters { get; set; }
        public string Trailing { get; set; }
    }
}
