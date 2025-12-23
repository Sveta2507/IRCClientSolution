using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Data
{
    // [REPOSITORY INTERFACE]
    // Це абстракція, яка визначає стандартний набір операцій для роботи з даними.
    // Завдяки Generic (<T>), ми пишемо цей інтерфейс один раз для всіх сутностей (Users, Channels, Messages).
    // Перевага: Бізнес-логіка залежить від цього інтерфейсу, а не від конкретної бази даних.
    public interface IRepository<T> where T : class
    {
        T GetById(int id);
        IEnumerable<T> GetAll();
        void Add(T entity);
        void Update(T entity);
        void Delete(int id);
    }
}
