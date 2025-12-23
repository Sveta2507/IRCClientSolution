using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Builders
{
    // [BUILDER INTERFACE]
    // Абстрактний інтерфейс будівельника. Він визначає кроки, 
    // необхідні для створення частин продукту.
    // Це дозволяє мати різні реалізації будівельників для одного й того ж процесу (поліморфізм)
    public interface IIRCMessageBuilder
    {
        IIRCMessageBuilder SetPrefix(string prefix);
        IIRCMessageBuilder SetCommand(string command);
        IIRCMessageBuilder AddParameter(string parameter);
        IIRCMessageBuilder SetTrailingParameter(string trailing);
        IRCMessage Build();
    }
}
