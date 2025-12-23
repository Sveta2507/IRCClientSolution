using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Core
{
    // [DTO / STATE OBJECT]
    // Простий клас для зберігання стану поточної сесії користувача.
    // Часто використовується разом із Singleton, щоб зберігати дані про те,
    // хто саме зараз залогінений.
    public class IRCSession
    {
        public string CurrentNickname { get; set; }
        public string CurrentChannel { get; set; }
        public DateTime SessionStartTime { get; set; }
        public bool IsAuthenticated { get; set; }
    }
}
