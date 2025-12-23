using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Composite
{
    // [COMPOSITE - ROOT]
    // Кореневий елемент структури. Він містить колекцію каналів.
    // Клієнт може викликати DisplayInfo() у мережі, і вона відобразить ВСЕ дерево:
    // Мережа -> Всі канали -> Всі підканали -> Всі юзери.
    public class ChannelNetwork : IChannelComponent
    {
        private readonly string _networkName;
        private readonly List<Channel> _channels;

        public ChannelNetwork(string networkName)
        {
            _networkName = networkName;
            _channels = new List<Channel>();
        }

        public string GetName() => _networkName;

        public void DisplayInfo(int depth = 0)
        {
            Console.WriteLine($"Network: {_networkName}");
            Console.WriteLine($"Total Channels: {_channels.Count}");
            Console.WriteLine($"Total Users: {GetUserCount()}");
            Console.WriteLine("\nChannels:");
            // Запуск ланцюгової реакції відображення
            foreach (var channel in _channels)
            {
                channel.DisplayInfo(depth + 1);
                Console.WriteLine();
            }
        }

        public void AddChannel(Channel channel)
        {
            _channels.Add(channel);
        }

        public void RemoveChannel(string channelName)
        {
            var channel = _channels.Find(c => c.GetName() == channelName);
            if (channel != null)
                _channels.Remove(channel);
        }

        public void AddUser(string username)
        {
            throw new InvalidOperationException("Add users to specific channels");
        }

        public void RemoveUser(string username)
        {
            foreach (var channel in _channels)
            {
                channel.RemoveUser(username);
            }
        }

        public int GetUserCount()
        {
            int total = 0;
            foreach (var channel in _channels)
            {
                total += channel.GetUserCount();
            }
            return total;
        }

        public List<string> GetAllUsers()
        {
            var allUsers = new List<string>();
            foreach (var channel in _channels)
            {
                allUsers.AddRange(channel.GetAllUsers());
            }
            return allUsers.Distinct().ToList();
        }

        public Channel FindChannel(string channelName)
        {
            return _channels.Find(c => c.GetName() == channelName);
        }

        public List<Channel> GetAllChannels() => _channels;
    }
}
