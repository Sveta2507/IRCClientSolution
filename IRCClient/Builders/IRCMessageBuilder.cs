using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Builders
{
    // [CONCRETE BUILDER]
    // Конкретна реалізація інтерфейсу будівельника.
    // Вона знає, як саме збирати та зберігати частини IRCMessage.
    public class IRCMessageBuilder : IIRCMessageBuilder
    {
        private readonly IRCMessage _message;
        private readonly System.Collections.Generic.List<string> _parameters;

        public IRCMessageBuilder()
        {
            // Ініціалізація порожнього продукту
            _message = new IRCMessage();
            _parameters = new System.Collections.Generic.List<string>();
        }

        public IIRCMessageBuilder SetPrefix(string prefix)
        {
            _message.Prefix = prefix;
            return this;
        }

        public IIRCMessageBuilder SetCommand(string command)
        {
            _message.Command = command;
            return this;
        }

        public IIRCMessageBuilder AddParameter(string parameter)
        {
            _parameters.Add(parameter);
            return this;
        }

        public IIRCMessageBuilder SetTrailingParameter(string trailing)
        {
            _message.TrailingParameter = trailing;
            return this;
        }

        // Завершення побудови та повернення готового продукту.
        public IRCMessage Build()
        {
            _message.Parameters = _parameters.ToArray();
            return _message;
        }
    }
}
