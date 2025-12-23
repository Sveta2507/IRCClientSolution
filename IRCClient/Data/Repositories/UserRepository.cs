using IRCClient.Data.Security;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace IRCClient.Data
{
    public class UserRepository : IRepository<User>
    {
        private readonly string _connectionString;

        public UserRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public User GetById(int id)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT * FROM Users WHERE Id = @Id", conn);
                cmd.Parameters.AddWithValue("@Id", id);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new User
                        {
                            Id = (int)reader["Id"],
                            Username = reader["Username"].ToString(),
                            Nickname = reader["Nickname"].ToString(),
                            RegisteredAt = (DateTime)reader["RegisteredAt"],
                            IsOnline = (bool)reader["IsOnline"],
                            PasswordHash = reader["PasswordHash"] == DBNull.Value ? null : (byte[])reader["PasswordHash"],
                            PasswordSalt = reader["PasswordSalt"] == DBNull.Value ? null : (byte[])reader["PasswordSalt"],
                        };
                    }
                }
            }
            return null;
        }

        public IEnumerable<User> GetAll()
        {
            var users = new List<User>();
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT * FROM Users", conn);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        users.Add(new User
                        {
                            Id = (int)reader["Id"],
                            Username = reader["Username"].ToString(),
                            Nickname = reader["Nickname"].ToString(),
                            RegisteredAt = (DateTime)reader["RegisteredAt"],
                            IsOnline = (bool)reader["IsOnline"]
                        });
                    }
                }
            }
            return users;
        }

        public void Add(User entity)
        {
            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();

                using var cmd = new SqlCommand(
                    @"INSERT INTO Users 
              (Username, Nickname, PasswordHash, PasswordSalt, RegisteredAt, IsOnline)
              VALUES
              (@Username, @Nickname, @PasswordHash, @PasswordSalt, @RegisteredAt, @IsOnline)",
                    conn);

                cmd.Parameters.AddWithValue("@Username", entity.Username);
                cmd.Parameters.AddWithValue("@Nickname", entity.Nickname);
                cmd.Parameters.AddWithValue("@PasswordHash", entity.PasswordHash);
                cmd.Parameters.AddWithValue("@PasswordSalt", entity.PasswordSalt);
                cmd.Parameters.AddWithValue("@RegisteredAt", entity.RegisteredAt);
                cmd.Parameters.AddWithValue("@IsOnline", entity.IsOnline);

                cmd.ExecuteNonQuery();
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                // UNIQUE constraint violation
                throw new InvalidOperationException("User already registered.");
            }
        }


        public void Update(User user)
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();

            using var cmd = new SqlCommand(@"
                UPDATE Users
                SET Username = @Username,
                    Nickname = @Nickname,
                    PasswordHash = @PasswordHash,
                    PasswordSalt = @PasswordSalt,
                    IsOnline = @IsOnline
                WHERE Id = @Id;
            ", conn);

            cmd.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = user.Id });

            cmd.Parameters.Add(new SqlParameter("@Username", SqlDbType.NVarChar, 64)
            {
                Value = (object)(user.Username ?? "")
            });

            cmd.Parameters.Add(new SqlParameter("@Nickname", SqlDbType.NVarChar, 64)
            {
                Value = (object)(user.Nickname ?? "")
            });

            // IMPORTANT: varbinary params must be byte[]
            cmd.Parameters.Add(new SqlParameter("@PasswordHash", SqlDbType.VarBinary, 32)
            {
                Value = (object)user.PasswordHash ?? DBNull.Value
            });

            cmd.Parameters.Add(new SqlParameter("@PasswordSalt", SqlDbType.VarBinary, 32)
            {
                Value = (object)user.PasswordSalt ?? DBNull.Value
            });

            cmd.Parameters.Add(new SqlParameter("@IsOnline", SqlDbType.Bit)
            {
                Value = user.IsOnline
            });

            cmd.ExecuteNonQuery();
        }

        public void SetOnlineStatus(int userId, bool isOnline)
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();

            using var cmd = new SqlCommand(
                "UPDATE Users SET IsOnline=@o WHERE Id=@id", conn);

            cmd.Parameters.Add(new SqlParameter("@o", System.Data.SqlDbType.Bit) { Value = isOnline });
            cmd.Parameters.Add(new SqlParameter("@id", System.Data.SqlDbType.Int) { Value = userId });

            cmd.ExecuteNonQuery();
        }


        public void Delete(int id)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("DELETE FROM Users WHERE Id=@Id", conn);
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public User GetByUsername(string username)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT * FROM Users WHERE Username = @Username", conn);
                cmd.Parameters.AddWithValue("@Username", username);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new User
                        {
                            Id = (int)reader["Id"],
                            Username = reader["Username"].ToString(),
                            Nickname = reader["Nickname"].ToString(),
                            RegisteredAt = (DateTime)reader["RegisteredAt"],
                            IsOnline = (bool)reader["IsOnline"]
                        };
                    }
                }
            }
            return null;
        }

        public bool UsernameExists(string username)
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();

            using var cmd = new SqlCommand("SELECT COUNT(1) FROM Users WHERE Username=@Username", conn);
            cmd.Parameters.AddWithValue("@Username", username);

            return (int)cmd.ExecuteScalar() > 0;
        }

        public User ValidateLogin(string username, string password)
        {
            var user = GetByUsername(username);
            if (user == null) return null;

            if (user.PasswordHash == null || user.PasswordSalt == null) return null;

            return IRCClient.Data.Security.PasswordHasher.Verify(password, user.PasswordHash, user.PasswordSalt)
                ? user
                : null;
        }
    }
}
