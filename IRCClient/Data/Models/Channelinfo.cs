using System;
using System.Collections.Generic;

namespace IRCClient.Data
{
    public class ChannelInfo
    {
        public string Name { get; set; } = "";
        public string Topic { get; set; } = "";
        public DateTime CreatedAt { get; set; }

        // What your form tries to read:
        public string CreatorUsername { get; set; } = "";

        // Your form uses HasValue => make it nullable:
        public DateTime? JoinedAt { get; set; }

        public int UserCount { get; set; }
        public int MessageCount { get; set; }

        public DateTime? LastMessageAt { get; set; }

        public List<string> Members { get; set; } = new List<string>();
    }
}
