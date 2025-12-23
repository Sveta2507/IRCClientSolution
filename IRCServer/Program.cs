using System;
using IRCServer.Server;

namespace IRCServer
{
    internal static class Program
    {
        static void Main(string[] args)
        {
            var server = new IrcServerHost("localhost", 6667);
            server.Start();
            Console.WriteLine("Server running. Press ENTER to stop...");
            Console.ReadLine();
            server.Stop();
        }
    }
}
