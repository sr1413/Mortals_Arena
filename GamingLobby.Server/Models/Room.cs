using System.Collections.Generic;
using GamingLobby.Contracts;

namespace GamingLobby.Server.Models
{
    public class Room
    {
        public string Name { get; set; }

        // List of usernames in this room
        public List<string> Players { get; set; } = new List<string>();

        // Chat history for the room
        public List<ChatMessage> ChatMessages { get; set; } = new List<ChatMessage>();
        public long LastMessageId { get; set; } = 0;

        // Shared files in the room
        public List<FileShareInfo> SharedFiles { get; set; } = new List<FileShareInfo>();
        public long LastFileId { get; set; } = 0;

        // Private messages per recipient
        public Dictionary<string, List<ChatMessage>> PrivateMessages { get; set; } =
            new Dictionary<string, List<ChatMessage>>();
    }
}
