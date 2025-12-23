using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Processing
{
    // [ABSTRACT CLASS]
    // Визначає загальну структуру алгоритму, залишаючи реалізацію окремих кроків підкласам.
    public abstract class MessageProcessor
    {
        // [TEMPLATE METHOD]
        // Цей метод задає порядок виконання операцій (алгоритм).
        // Він є public і не може бути змінений підкласами (не віртуальний),
        // що гарантує виконання кроків у суворій послідовності:
        // Валідація -> Парсинг -> Обробка -> Форматування -> Логування.
        public string ProcessMessage(string rawMessage)
        {
            // Крок 1: Перевірка валідності (Hook - може бути перевизначений)
            if (!ValidateMessage(rawMessage))
                return null;

            // Крок 2: Парсинг (Abstract - обов'язковий для реалізації)
            var parsedData = ParseMessage(rawMessage);

            // Крок 3: Обробка бізнес-логіки (Abstract)
            var processed = ApplyProcessing(parsedData);

            // Крок 4: Форматування виводу (Abstract)
            var formatted = FormatOutput(processed);

            // Крок 5: Логування (Hook - має дефолтну реалізацію)
            LogMessage(formatted);

            return formatted;
        }

        // [HOOK METHOD]
        // Метод-"гачок". Має стандартну реалізацію, але підкласи можуть її розширити.
        protected virtual bool ValidateMessage(string message)
        {
            return !string.IsNullOrEmpty(message);
        }

        // [ABSTRACT METHODS]
        // Кожен тип повідомлення (Channel, Private, System) парситься по-своєму.
        protected abstract Dictionary<string, string> ParseMessage(string message);
        protected abstract string ApplyProcessing(Dictionary<string, string> data);
        protected abstract string FormatOutput(string processed);

        // [HOOK METHOD]
        // Ще один гачок для логування.
        protected virtual void LogMessage(string message)
        {
            Console.WriteLine($"[LOG] {DateTime.Now}: {message}");
        }
    }
}
