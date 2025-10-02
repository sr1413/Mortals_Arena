using System;
using System.Collections.Generic;
using System.ServiceModel;

namespace GamingLobby.Contracts
{
    [ServiceContract]
    public interface IGamingLobbyService
    {
        // User management
        [OperationContract]
        bool Login(string username);

        [OperationContract]
        bool Logout(string username);

        // Rooms
        [OperationContract]
        List<RoomInfo> GetRoomList();

        [OperationContract]
        bool CreateRoom(string roomName);

        [OperationContract]
        bool JoinRoom(string username, string roomName);

        [OperationContract]
        bool LeaveRoom(string username, string roomName);

        [OperationContract]
        List<string> GetRoomPlayers(string roomName);

        // Public room messaging (polling)
        [OperationContract]
        List<ChatMessage> GetRoomMessages(string roomName, long lastMessageId);

        [OperationContract]
        long SendRoomMessage(string roomName, string fromUser, string text);

        // Private messaging (polling)
        [OperationContract]
        List<ChatMessage> GetPrivateMessages(string username, long lastMessageId);

        [OperationContract]
        long SendPrivateMessage(string fromUser, string toUser, string text);

        // File sharing (images/text)
        [OperationContract]
        List<FileShareInfo> GetRoomFiles(string roomName, long lastFileId);

        [OperationContract]
        long ShareFile(string roomName, string fromUser, string fileName, byte[] fileData, string contentType);

        [OperationContract]
        byte[] DownloadFile(string roomName, string fileName);
        // [OperationContract]
        // void SendChatMessage(string roomName, ChatMessage message);

    }
}
