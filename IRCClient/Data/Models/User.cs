using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Data
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Nickname { get; set; }
        public byte[] PasswordHash { get; set; }
        public byte[] PasswordSalt { get; set; }
        public DateTime RegisteredAt { get; set; }
        public bool IsOnline { get; set; }
    }
}
