using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;

namespace IRCClient.Core
{
    public sealed class IRCConnectionManager
    {
        // [SINGLETON PATTERN]
        // Ключове слово 'sealed' запобігає успадкуванню, що є гарною практикою для Singleton,
        // щоб гарантувати, що не буде створено підкласів-двійників.
        // 1. Статичне поле для зберігання єдиного екземпляра класу.
        private static IRCConnectionManager _instance;
        // Об'єкт для блокування потоків (Thread Safety). 
        // Потрібен, щоб два потоки не створили два з'єднання одночасно.
        private static readonly object _lock = new object();

        private TcpClient _client;
        private StreamReader _reader;
        private StreamWriter _writer;
        private Thread _listenerThread;
        private bool _isConnected;

        // [OBSERVER PATTERN]
        // Події дозволяють іншим частинам системи (UI) реагувати на зміни
        // без прямого зв'язку з логікою сокетів.
        public event EventHandler<string> MessageReceived;
        public event EventHandler<bool> ConnectionStatusChanged;

        // 2. [PRIVATE CONSTRUCTOR]
        // Приватний конструктор — це ОБОВ'ЯЗКОВА умова Singleton.
        // Він забороняє створення екземплярів через оператор 'new' ззовні класу.
        private IRCConnectionManager() { }

        // 3. [GLOBAL ACCESS POINT]
        // Публічна статична властивість для отримання єдиного екземпляра.
        public static IRCConnectionManager Instance
        {
            get
            {
                // Double-Check Locking:
                // Перша перевірка (без блокування) для швидкодії.
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        // Друга перевірка (всередині блокування) для надійності.
                        if (_instance == null)
                        {
                            _instance = new IRCConnectionManager();
                        }
                    }
                }
                return _instance;
            }
        }

        public bool IsConnected => _isConnected;

        public bool Connect(string server, int port)
        {
            try
            {
                // Ініціалізація TCP клієнта (Socket)
                _client = new TcpClient(server, port);
                var stream = _client.GetStream();
                _reader = new StreamReader(stream);
                _writer = new StreamWriter(stream) { AutoFlush = true };

                _isConnected = true;
                ConnectionStatusChanged?.Invoke(this, true);

                // Запуск окремого потоку для прослуховування вхідних повідомлень,
                // щоб не блокувати UI.
                _listenerThread = new Thread(ListenForMessages);
                _listenerThread.IsBackground = true;
                _listenerThread.Start();

                return true;
            }
            catch (Exception ex)
            {
                _isConnected = false;
                ConnectionStatusChanged?.Invoke(this, false);
                return false;
            }
        }

        public void Disconnect()
        {
            _isConnected = false;
            _writer?.Close();
            _reader?.Close();
            _client?.Close();
            ConnectionStatusChanged?.Invoke(this, false);
        }

        public void SendMessage(string message)
        {
            if (_isConnected && _writer != null)
            {
                _writer.WriteLine(message);
            }
        }

        private void ListenForMessages()
        {
            try
            {
                while (_isConnected && _reader != null)
                {
                    string message = _reader.ReadLine();
                    if (message != null)
                    {
                        // Сповіщаємо підписників про нове повідомлення
                        MessageReceived?.Invoke(this, message);
                    }
                }
            }
            catch (Exception)
            {
                _isConnected = false;
                ConnectionStatusChanged?.Invoke(this, false);
            }
        }
    }
}