using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GamingLobby.Contracts
{
    [DataContract]
    public class RoomInfo
    {
        [DataMember] public string Name { get; set; }
        [DataMember] public int PlayerCount { get; set; }
        [DataMember] public List<string> Players { get; set; } = new List<string>();
    }

    [DataContract]
    public class ChatMessage
    {
        [DataMember] public long Id { get; set; }           // monotonic message id
        [DataMember] public string From { get; set; }
        [DataMember] public string To { get; set; }         // null or target username for private
        [DataMember] public string Text { get; set; }
        [DataMember] public DateTime Timestamp { get; set; }
        [DataMember] public bool IsPrivate { get; set; }
    }

    [DataContract]
    public class FileShareInfo
    {
        [DataMember] public long Id { get; set; }
        [DataMember] public string FileName { get; set; }
        [DataMember] public string ContentType { get; set; } // e.g. "image/png" or "text/plain"
        [DataMember] public byte[] Data { get; set; }
        [DataMember] public string UploadedBy { get; set; }
        [DataMember] public DateTime Timestamp { get; set; }
    }
}
