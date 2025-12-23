using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Composite
{
    // [COMPONENT]
    // Спільний інтерфейс для всіх компонентів дерева (і для "листків", і для "гілок").
    // Завдяки цьому клієнтський код може взаємодіяти з користувачем (ChannelUser) 
    // і каналом (Channel) однаково, не перевіряючи їхній тип.
    public interface IChannelComponent
    {
        string GetName();
        // Операція, яка виконується по-різному:
        // User -> просто виводить ім'я.
        // Channel -> виводить своє ім'я та викликає DisplayInfo для всіх своїх дітей.
        void DisplayInfo(int depth = 0);
        // Методи управління дітьми (зазвичай потрібні тільки для контейнерів,
        // але оголошуються тут для прозорості)
        void AddUser(string username);
        void RemoveUser(string username);
        int GetUserCount();
        List<string> GetAllUsers();
    }
}
