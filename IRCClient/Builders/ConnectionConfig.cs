using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Builders
{
    public class ConnectionConfig
    {
        // [PRODUCT]
        // Продукт — складний об'єкт, який ми хочемо створити.
        // Він має багато полів, і конструктор з купою параметрів був би незручним.
        public string Server { get; set; }
        public int Port { get; set; }
        public string Nickname { get; set; }
        public string Username { get; set; }
        public string Realname { get; set; }
        public bool UseSsl { get; set; }
        public string Password { get; set; }
    }
}
