using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Data
{
    public class Message
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int ChannelId { get; set; }
        public string Content { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
