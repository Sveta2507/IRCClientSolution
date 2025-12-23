using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Composite
{
    // [COMPOSITE]
    // Складений компонент (Гілка). Він зберігає колекцію дітей 
    // і реалізує методи інтерфейсу, перебираючи своїх дітей.
    public class Channel : IChannelComponent
    {
        private readonly string _name;
        private readonly string _topic;

        // Тут ми використовуємо поліморфізм: список містить IChannelComponent.
        // Це дозволяє теоретично вкладати канали в канали (Subchannels).
        private readonly List<IChannelComponent> _users;
        private readonly List<Channel> _subchannels;

        public Channel(string name, string topic = "")
        {
            _name = name;
            _topic = topic;
            _users = new List<IChannelComponent>();
            _subchannels = new List<Channel>();
        }

        public string GetName() => _name;
        public string Topic => _topic;

        // [RECURSIVE EXECUTION]
        // Головна фішка Composite: метод викликає сам себе для всіх дітей.
        // Якщо дитина — User, вона просто виведе ім'я.
        // Якщо дитина — Subchannel, вона знову запустить цей цикл.
        public void DisplayInfo(int depth = 0)
        {
            string indent = new string(' ', depth * 2);
            Console.WriteLine($"{indent}Channel: {_name}");
            if (!string.IsNullOrEmpty(_topic))
                Console.WriteLine($"{indent}  Topic: {_topic}");

            Console.WriteLine($"{indent}  Users ({GetUserCount()}):");
            foreach (var user in _users)
            {
                user.DisplayInfo(depth + 2); // Делегування
            }

            if (_subchannels.Count > 0)
            {
                Console.WriteLine($"{indent}  Subchannels:");
                foreach (var subchannel in _subchannels)
                {
                    subchannel.DisplayInfo(depth + 2); // Рекурсія
                }
            }
        }

        public void AddUser(string username)
        {
            var user = new ChannelUser(username);
            _users.Add(user);
        }

        public void RemoveUser(string username)
        {
            var user = _users.Find(u => u.GetName() == username);
            if (user != null)
                _users.Remove(user);
        }

        // Рекурсивний підрахунок: свої юзери + юзери підканалів.
        public int GetUserCount()
        {
            int count = _users.Count;
            foreach (var subchannel in _subchannels)
            {
                count += subchannel.GetUserCount();
            }
            return count;
        }

        public List<string> GetAllUsers()
        {
            var allUsers = new List<string>();
            foreach (var user in _users)
            {
                allUsers.AddRange(user.GetAllUsers());
            }
            foreach (var subchannel in _subchannels)
            {
                allUsers.AddRange(subchannel.GetAllUsers());
            }
            return allUsers;
        }

        // Методи, специфічні для Composite (робота з підканалами)
        public void AddSubchannel(Channel channel)
        {
            _subchannels.Add(channel);
        }

        public void RemoveSubchannel(string channelName)
        {
            var channel = _subchannels.Find(c => c.GetName() == channelName);
            if (channel != null)
                _subchannels.Remove(channel);
        }

        public List<Channel> GetSubchannels() => _subchannels;
    }
}
