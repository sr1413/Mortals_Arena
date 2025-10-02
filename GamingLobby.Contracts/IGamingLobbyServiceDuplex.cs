using System.ServiceModel;
using System.Collections.Generic;

namespace GamingLobby.Contracts
{
    [ServiceContract(CallbackContract = typeof(IGamingLobbyCallback))]
    public interface IGamingLobbyServiceDuplex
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

        // Messaging
        [OperationContract]
        long SendRoomMessage(string roomName, string fromUser, string text);

        [OperationContract]
        long SendPrivateMessage(string fromUser, string toUser, string text);

        // File sharing
        [OperationContract]
        long ShareFile(string roomName, string fromUser, string fileName, byte[] fileData, string contentType);

        [OperationContract]
        byte[] DownloadFile(string roomName, string fileName);
    }
}
