using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Composite
{
    // [LEAF]
    // "Листок" дерева. Це базовий елемент, який робить реальну роботу.
    // Він не може містити інших елементів.
    public class ChannelUser : IChannelComponent
    {
        private readonly string _username;
        private readonly DateTime _joinTime;
        private bool _isOperator;

        public ChannelUser(string username, bool isOperator = false)
        {
            _username = username;
            _joinTime = DateTime.Now;
            _isOperator = isOperator;
        }

        public string GetName() => _username;

        // Реалізація методу для "листка": просто показати інфо про себе.
        public void DisplayInfo(int depth = 0)
        {
            string indent = new string(' ', depth * 2);
            string prefix = _isOperator ? "@" : "";
            Console.WriteLine($"{indent}{prefix}{_username} (joined: {_joinTime:HH:mm})");
        }

        // [LEAF RESTRICTION]
        // Оскільки "Листок" не може мати дітей, методи додавання/видалення
        // порушують логіку, тому вони або порожні, або викидають виключення.
        public void AddUser(string username)
        {
            throw new InvalidOperationException("Cannot add user to a user");
        }

        public void RemoveUser(string username)
        {
            throw new InvalidOperationException("Cannot remove user from a user");
        }

        public int GetUserCount() => 1; // Один користувач — це 1 одиниця.

        public List<string> GetAllUsers()
        {
            return new List<string> { _username };
        }

        public bool IsOperator => _isOperator;
        public void SetOperator(bool value) => _isOperator = value;
    }
}
