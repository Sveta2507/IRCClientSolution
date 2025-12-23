using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Data.Repositories
{
    // [CONCRETE REPOSITORY]
    // Реалізація доступу до таблиці Messages.
    public class MessageRepository : IRepository<Message>
    {
        private readonly string _connectionString;

        public MessageRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public Message GetById(int id)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT * FROM Messages WHERE Id = @Id", conn);
                cmd.Parameters.AddWithValue("@Id", id);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new Message
                        {
                            Id = (int)reader["Id"],
                            UserId = (int)reader["UserId"],
                            ChannelId = (int)reader["ChannelId"],
                            Content = reader["Content"].ToString(),
                            Timestamp = (DateTime)reader["Timestamp"]
                        };
                    }
                }
            }
            return null;
        }

        public IEnumerable<Message> GetAll()
        {
            var messages = new List<Message>();
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT * FROM Messages", conn);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        messages.Add(new Message
                        {
                            Id = (int)reader["Id"],
                            UserId = (int)reader["UserId"],
                            ChannelId = (int)reader["ChannelId"],
                            Content = reader["Content"].ToString(),
                            Timestamp = (DateTime)reader["Timestamp"]
                        });
                    }
                }
            }
            return messages;
        }

        public void Add(Message entity)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand(
                    "INSERT INTO Messages (UserId, ChannelId, Content, Timestamp) VALUES (@UserId, @ChannelId, @Content, @Timestamp)",
                    conn);
                cmd.Parameters.AddWithValue("@UserId", entity.UserId);
                cmd.Parameters.AddWithValue("@ChannelId", entity.ChannelId);
                cmd.Parameters.AddWithValue("@Content", entity.Content);
                cmd.Parameters.AddWithValue("@Timestamp", entity.Timestamp);
                cmd.ExecuteNonQuery();
            }
        }

        public void Update(Message entity)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand(
                    "UPDATE Messages SET Content=@Content WHERE Id=@Id",
                    conn);
                cmd.Parameters.AddWithValue("@Id", entity.Id);
                cmd.Parameters.AddWithValue("@Content", entity.Content);
                cmd.ExecuteNonQuery();
            }
        }

        public void Delete(int id)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("DELETE FROM Messages WHERE Id=@Id", conn);
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public IEnumerable<Message> GetByChannelId(int channelId)
        {
            var messages = new List<Message>();
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT * FROM Messages WHERE ChannelId = @ChannelId ORDER BY Timestamp", conn);
                cmd.Parameters.AddWithValue("@ChannelId", channelId);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        messages.Add(new Message
                        {
                            Id = (int)reader["Id"],
                            UserId = (int)reader["UserId"],
                            ChannelId = (int)reader["ChannelId"],
                            Content = reader["Content"].ToString(),
                            Timestamp = (DateTime)reader["Timestamp"]
                        });
                    }
                }
            }
            return messages;
        }
    }
}
