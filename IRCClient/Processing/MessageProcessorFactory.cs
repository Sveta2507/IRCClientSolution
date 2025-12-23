using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Processing
{
    public class MessageProcessorFactory
    {
        // [FACTORY]
        // Цей клас інкапсулює логіку вибору правильного процесора.
        // Клієнтський код не повинен писати "new ChannelMessageProcessor()",
        // він просто просить фабрику дати йому щось, що вміє обробляти тип "CHANNEL".
        public static MessageProcessor GetProcessor(string messageType)
        {
            switch (messageType.ToUpper())
            {
                case "CHANNEL":
                    return new ChannelMessageProcessor();
                case "PRIVATE":
                    return new PrivateMessageProcessor();
                case "SYSTEM":
                    return new SystemMessageProcessor();
                default:
                    return new SystemMessageProcessor();
            }
        }
    }
}
