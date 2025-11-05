using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using backend.Dto;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Dapper;

namespace backend.Service.NewFolder1
{
    public class FriendService : IFriendService
    {
        private readonly IConfiguration _config;

        public FriendService(IConfiguration config)
        {
            _config = config;
        }

        private SqlConnection GetConnection()
        {
            return new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        }

        // ✅ Get user by shortId
        public async Task<List<AuthResponseDto>> GetUsersByShortIdAsync(string shortId)
        {
            using var connection = GetConnection();

            var query = @"
                SELECT 
                    Id AS UserId,
                    ShortId,
                    Username,
                    '' AS AccessToken,
                    '' AS RefreshToken
                FROM [Chat].[dbo].[Users]
                WHERE ShortId = @ShortId";

            var users = await connection.QueryAsync<AuthResponseDto>(query, new { ShortId = shortId });
            return users.AsList();
        }

        // ✅ Send Friend Request
        public async Task<bool> SendFriendRequestAsync(FriendRequestDto dto)
        {
            try
            {
                using var connection = GetConnection();

                // Validate SenderId
                if (dto.SenderId == Guid.Empty)
                {
                    Console.WriteLine("SenderId is empty!");
                    return false;
                }

                // If ReceiverId is not set, use ReceiverShortId
                if (dto.ReceiverId == Guid.Empty && !string.IsNullOrEmpty(dto.ReceiverShortId))
                {
                    var receiver = await connection.QuerySingleOrDefaultAsync<Guid?>(
                        "SELECT Id FROM Users WHERE ShortId = @ShortId",
                        new { ShortId = dto.ReceiverShortId }
                    );

                    if (receiver == null)
                    {
                        Console.WriteLine($"Receiver with ShortId '{dto.ReceiverShortId}' not found!");
                        return false;
                    }

                    dto.ReceiverId = receiver.Value;
                }

                // Validate ReceiverId
                if (dto.ReceiverId == Guid.Empty)
                {
                    Console.WriteLine("ReceiverId is empty!");
                    return false;
                }

                // Debug GUIDs
                Console.WriteLine($"Debug: SenderId = {dto.SenderId}, ReceiverId = {dto.ReceiverId}");

                // Check if friend request already exists
                var existsQuery = @"
                    SELECT COUNT(*) 
                    FROM [Chat].[dbo].[FriendRequests]
                    WHERE (SenderId = @SenderId AND ReceiverId = @ReceiverId)
                       OR (SenderId = @ReceiverId AND ReceiverId = @SenderId)";

                var exists = await connection.ExecuteScalarAsync<int>(existsQuery, dto);
                if (exists > 0)
                {
                    Console.WriteLine("Friend request already exists.");
                    return false;
                }

                // Insert friend request
                var insertQuery = @"
                    INSERT INTO [Chat].[dbo].[FriendRequests] 
                    (SenderId, ReceiverId, Status, CreatedAt)
                    VALUES (@SenderId, @ReceiverId, 'Pending', GETUTCDATE())";

                await connection.ExecuteAsync(insertQuery, dto);

                Console.WriteLine("Friend request sent successfully.");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error while sending friend request:");
                Console.WriteLine($"Message: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");
                if (ex.InnerException != null)
                    Console.WriteLine($"InnerException: {ex.InnerException.Message}");
                return false;
            }
        }


        // ✅ Get Pending Requests for Receiver
        public async Task<List<FriendRequestStatusDto>> GetPendingRequestsAsync(Guid receiverId)
        {
            using var connection = GetConnection();

            try
            {
                var query = @"
            SELECT 
                Id,
                SenderId,
                ReceiverId,
                Status,
                CreatedAt
            FROM [Chat].[dbo].[FriendRequests]
            WHERE ReceiverId = @ReceiverId AND Status = 'Pending'
            ORDER BY CreatedAt DESC";

                var requests = await connection.QueryAsync<FriendRequestStatusDto>(query, new { ReceiverId = receiverId });
                return requests.AsList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error in GetPendingRequestsAsync: {ex.Message}");
                throw;
            }
        }
        // ✅ Respond to Friend Request (Accept / Reject)
        public async Task<bool> RespondToRequestAsync(FriendRequestStatusDto dto)
        {
            using var connection = GetConnection();

            var query = @"
                UPDATE [Chat].[dbo].[FriendRequests]
                SET Status = @Status
                WHERE Id = @Id";

            var rows = await connection.ExecuteAsync(query, dto);
            return rows > 0;
        }

        // ✅ Get Accepted Friends List (for chat)
        public async Task<List<FriendRequestDto>> GetFriendsAsync(Guid userId)
        {
            using var connection = GetConnection();

            var query = @"
        SELECT 
            fr.Id,
            fr.SenderId,
            fr.ReceiverId,
            fr.Status,
            fr.CreatedAt,
            -- Get friend's username
            CASE 
                WHEN fr.SenderId = @UserId THEN u_receiver.Username
                ELSE u_sender.Username
            END as Username,
            CASE 
                WHEN fr.SenderId = @UserId THEN u_receiver.ShortId
                ELSE u_sender.ShortId
            END as ShortId
        FROM [Chat].[dbo].[FriendRequests] fr
        LEFT JOIN [Chat].[dbo].[Users] u_sender ON fr.SenderId = u_sender.Id
        LEFT JOIN [Chat].[dbo].[Users] u_receiver ON fr.ReceiverId = u_receiver.Id
        WHERE fr.Status = 'Accepted' 
        AND (fr.SenderId = @UserId OR fr.ReceiverId = @UserId)";

            var friends = await connection.QueryAsync<FriendRequestDto>(query, new { UserId = userId });
            return friends.AsList();
        }





    }
}
