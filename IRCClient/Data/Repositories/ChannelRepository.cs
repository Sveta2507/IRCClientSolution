using IRCClient.Data;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Text;


namespace IRCClient.Data
{
    // [CONCRETE REPOSITORY]
    // Конкретна реалізація для сутності Channel.
    // Цей клас приховує складність ADO.NET (SqlConnection, SqlCommand, Reader) всередині себе.
    // Зовнішній код просто викликає channelRepo.GetById(5), не знаючи про SQL.
    public class ChannelRepository : IRepository<Channel>
    {
        private readonly string _connectionString;

        public ChannelRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        // [DATA MAPPING]
        // Цей метод перетворює "сирі" дані з бази (Reader) в об'єкт C# (Channel).
        public Channel GetById(int id)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT * FROM Channels WHERE Id = @Id", conn);
                cmd.Parameters.AddWithValue("@Id", id);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        // Mapping: DB Column -> Object Property
                        return new Channel
                        {
                            Id = (int)reader["Id"],
                            Name = reader["Name"].ToString(),
                            Topic = reader["Topic"].ToString(),
                            CreatedAt = (DateTime)reader["CreatedAt"],
                            CreatorId = (int)reader["CreatorId"],
                            UserCount = (int)reader["UserCount"]
                        };
                    }
                }
            }
            return null;
        }

        public IEnumerable<Channel> GetAll()
        {
            var channels = new List<Channel>();
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT * FROM Channels", conn);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        channels.Add(new Channel
                        {
                            Id = (int)reader["Id"],
                            Name = reader["Name"].ToString(),
                            Topic = reader["Topic"].ToString(),
                            CreatedAt = (DateTime)reader["CreatedAt"],
                            CreatorId = (int)reader["CreatorId"],
                            UserCount = (int)reader["UserCount"]
                        });
                    }
                }
            }
            return channels;
        }

        // [ENCAPSULATION]
        // Ми інкапсулюємо логіку INSERT. Якщо ми змінимо базу даних (наприклад, на MySQL),
        // нам доведеться змінити код тільки тут, а не у всій програмі.
        public void Add(Channel entity)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand(
                    "INSERT INTO Channels (Name, Topic, CreatedAt, CreatorId, UserCount) VALUES (@Name, @Topic, @CreatedAt, @CreatorId, @UserCount)",
                    conn);
                cmd.Parameters.AddWithValue("@Name", entity.Name);
                cmd.Parameters.AddWithValue("@Topic", entity.Topic);
                cmd.Parameters.AddWithValue("@CreatedAt", entity.CreatedAt);
                cmd.Parameters.AddWithValue("@CreatorId", entity.CreatorId);
                cmd.Parameters.AddWithValue("@UserCount", entity.UserCount);
                cmd.ExecuteNonQuery();
            }
        }

        public void Update(Channel entity)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand(
                    "UPDATE Channels SET Name=@Name, Topic=@Topic, UserCount=@UserCount WHERE Id=@Id",
                    conn);
                cmd.Parameters.AddWithValue("@Id", entity.Id);
                cmd.Parameters.AddWithValue("@Name", entity.Name);
                cmd.Parameters.AddWithValue("@Topic", entity.Topic);
                cmd.Parameters.AddWithValue("@UserCount", entity.UserCount);
                cmd.ExecuteNonQuery();
            }
        }

        public void Delete(int id)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("DELETE FROM Channels WHERE Id=@Id", conn);
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }
        }

        // [CUSTOM QUERY METHOD]
        // Репозиторій може містити методи, специфічні для бізнес-логіки,
        // які виходять за рамки стандартного CRUD.
        // Цей метод робить складний JOIN, але для клієнта це виглядає як простий виклик.
        public List<IRCClient.Data.Channel> GetChannelsForUser(string username)
        {
            var result = new List<IRCClient.Data.Channel>();

            using var conn = new Microsoft.Data.SqlClient.SqlConnection(_connectionString);
            conn.Open();

            using var cmd = new Microsoft.Data.SqlClient.SqlCommand(@"
                SELECT c.Id, c.Name, c.Topic, c.CreatedAt, c.CreatorId, c.UserCount
                FROM ChannelUsers cu
                JOIN Users u ON u.Id = cu.UserId
                JOIN Channels c ON c.Id = cu.ChannelId
                WHERE u.Username = @username
                ORDER BY c.Name;
            ", conn);

            cmd.Parameters.AddWithValue("@username", username);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new IRCClient.Data.Channel
                {
                    Id = (int)reader["Id"],
                    Name = (string)reader["Name"],
                    Topic = reader["Topic"] as string,
                    CreatedAt = (DateTime)reader["CreatedAt"],
                    CreatorId = (int)reader["CreatorId"],
                    UserCount = (int)reader["UserCount"]
                });
            }

            return result;
        }


        public Channel GetByName(string name)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT * FROM Channels WHERE Name = @Name", conn);
                cmd.Parameters.AddWithValue("@Name", name);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new Channel
                        {
                            Id = (int)reader["Id"],
                            Name = reader["Name"].ToString(),
                            Topic = reader["Topic"].ToString(),
                            CreatedAt = (DateTime)reader["CreatedAt"],
                            CreatorId = (int)reader["CreatorId"],
                            UserCount = (int)reader["UserCount"]
                        };
                    }
                }
            }
            return null;
        }

        public List<ChannelInfo> GetChannelInfoForUser(string username)
        {
            var result = new List<ChannelInfo>();

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var sql = @"
                    SELECT
                        c.Name,
                        ISNULL(c.Topic,'') AS Topic,
                        c.CreatedAt,
                        creator.Username AS CreatorUsername,

                        cu.JoinedAt,

                        (SELECT COUNT(*) FROM ChannelUsers cu2 WHERE cu2.ChannelId = c.Id) AS UserCount,
                        (SELECT COUNT(*) FROM Messages m WHERE m.ChannelId = c.Id) AS MessageCount,

                        (SELECT MAX(m.Timestamp) FROM Messages m WHERE m.ChannelId = c.Id) AS LastMessageAt
                    FROM Users u
                    JOIN ChannelUsers cu ON cu.UserId = u.Id
                    JOIN Channels c ON c.Id = cu.ChannelId
                    JOIN Users creator ON creator.Id = c.CreatorId
                    WHERE u.Username = @username
                    ORDER BY c.Name;
                    ";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@username", username);

                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            var info = new ChannelInfo
                            {
                                Name = (string)r["Name"],
                                Topic = (string)r["Topic"],
                                CreatedAt = (DateTime)r["CreatedAt"],
                                CreatorUsername = (string)r["CreatorUsername"],

                                JoinedAt = r["JoinedAt"] == DBNull.Value ? (DateTime?)null : (DateTime)r["JoinedAt"],

                                UserCount = (int)r["UserCount"],
                                MessageCount = (int)r["MessageCount"],

                                LastMessageAt = r["LastMessageAt"] == DBNull.Value ? (DateTime?)null : (DateTime)r["LastMessageAt"],

                                Members = new List<string>()
                            };

                            result.Add(info);
                        }
                    }
                }
                foreach (var ch in result)
                {
                    using (var cmd = new SqlCommand(@"
                        SELECT u.Username
                        FROM Channels c
                        JOIN ChannelUsers cu ON cu.ChannelId = c.Id
                        JOIN Users u ON u.Id = cu.UserId
                        WHERE c.Name = @name
                        ORDER BY u.Username;
                        ", conn))
                    {
                        cmd.Parameters.AddWithValue("@name", ch.Name);

                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                                ch.Members.Add((string)r["Username"]);
                        }
                    }
                }
            }

            return result;
        }

        public List<Channel> GetChannelsForUserId(int userId)
        {
            var result = new List<Channel>();

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new SqlCommand(@"
            SELECT c.Id, c.Name, c.Topic, c.CreatedAt, c.CreatorId, c.UserCount
            FROM ChannelUsers cu
            JOIN Channels c ON c.Id = cu.ChannelId
            WHERE cu.UserId = @uid
            ORDER BY c.Name;
        ", conn))
                {
                    cmd.Parameters.AddWithValue("@uid", userId);

                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            result.Add(new Channel
                            {
                                Id = (int)r["Id"],
                                Name = (string)r["Name"],
                                Topic = r["Topic"] as string,
                                CreatedAt = (DateTime)r["CreatedAt"],
                                CreatorId = (int)r["CreatorId"],
                                UserCount = (int)r["UserCount"]
                            });
                        }
                    }
                }
            }

            return result;
        }


    }
}
