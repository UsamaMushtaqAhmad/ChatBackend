using backend.Dto;
using backend.Service.Massege;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace backend.Service.Massege
{
    public class MessageService : IMessageService
    {
        private readonly IConfiguration _config;

        public MessageService(IConfiguration config)
        {
            _config = config;
        }

        private SqlConnection GetConnection()
        {
            return new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        }

        // ✅ Get messages between two users
        public async Task<List<MessageDto>> GetMessagesAsync(Guid userId, Guid friendId)
        {
            using var connection = GetConnection();

            var query = @"
                SELECT 
                    Id,
                    SenderId,
                    ReceiverId,
                    Content,
                    CreatedAt,
                    IsRead
                FROM [Chat].[dbo].[Messages]
                WHERE (SenderId = @UserId AND ReceiverId = @FriendId)
                   OR (SenderId = @FriendId AND ReceiverId = @UserId)
                ORDER BY CreatedAt ASC";

            var messages = await connection.QueryAsync<MessageDto>(query, new
            {
                UserId = userId,
                FriendId = friendId
            });

            return messages.AsList();
        }

        // ✅ Send new message
        public async Task<MessageDto> SendMessageAsync(SendMessageDto messageDto)
        {
            using var connection = GetConnection();

            try
            {
                Console.WriteLine($"🔹 Attempting to send message: Sender={messageDto.SenderId}, Receiver={messageDto.ReceiverId}, Content={messageDto.Content}");

                // Validate input
                if (messageDto.SenderId == Guid.Empty)
                {
                    throw new ArgumentException("SenderId cannot be empty");
                }

                if (messageDto.ReceiverId == Guid.Empty)
                {
                    throw new ArgumentException("ReceiverId cannot be empty");
                }

                if (string.IsNullOrWhiteSpace(messageDto.Content))
                {
                    throw new ArgumentException("Message content cannot be empty");
                }

                var query = @"
            INSERT INTO [Chat].[dbo].[Messages] 
            (SenderId, ReceiverId, Content, CreatedAt, IsRead)
            OUTPUT INSERTED.*
            VALUES (@SenderId, @ReceiverId, @Content, GETUTCDATE(), 0)";

                Console.WriteLine($"🔹 Executing SQL query...");

                var sentMessage = await connection.QuerySingleAsync<MessageDto>(query, messageDto);

                Console.WriteLine($"✅ Message sent successfully! Message ID: {sentMessage.Id}");

                return sentMessage;
            }
            catch (SqlException ex)
            {
                Console.WriteLine($"❌ SQL Error sending message: {ex.Message}");
                Console.WriteLine($"❌ SQL Error Number: {ex.Number}");
                Console.WriteLine($"❌ SQL Procedure: {ex.Procedure}");
                Console.WriteLine($"❌ SQL Server: {ex.Server}");

                // Specific SQL error handling
                if (ex.Number == 547) // Foreign key violation
                {
                    throw new Exception("Invalid SenderId or ReceiverId. User does not exist.");
                }
                else if (ex.Number == 2627) // Primary key violation
                {
                    throw new Exception("Message with same ID already exists.");
                }
                else if (ex.Number == -2) // Timeout
                {
                    throw new Exception("Database timeout occurred while sending message.");
                }
                else
                {
                    throw new Exception($"Database error occurred: {ex.Message}");
                }
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"❌ Invalid Operation: {ex.Message}");
                throw new Exception("Failed to send message. Please check your input data.");
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"❌ Argument Error: {ex.Message}");
                throw; // Re-throw the original argument exception
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Unexpected error sending message: {ex.Message}");
                Console.WriteLine($"❌ Stack Trace: {ex.StackTrace}");

                if (ex.InnerException != null)
                {
                    Console.WriteLine($"❌ Inner Exception: {ex.InnerException.Message}");
                }

                throw new Exception("An unexpected error occurred while sending the message. Please try again.");
            }
        }
        // ✅ Mark message as read
        public async Task<bool> MarkAsReadAsync(Guid messageId)
        {
            using var connection = GetConnection();

            var query = @"
                UPDATE [Chat].[dbo].[Messages]
                SET IsRead = 1
                WHERE Id = @MessageId";

            var rows = await connection.ExecuteAsync(query, new { MessageId = messageId });
            return rows > 0;
        }
    }
}