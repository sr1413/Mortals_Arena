using System.Collections.Generic;
using System.ServiceModel;

namespace GamingLobby.Contracts
{
    public interface IGamingLobbyCallback
    {
        [OperationContract(IsOneWay = true)]
        void ReceiveRoomMessage(ChatMessage message);

        [OperationContract(IsOneWay = true)]
        void ReceivePrivateMessage(ChatMessage message);

        [OperationContract(IsOneWay = true)]
        void UpdateRoomMembers(string[] members);

        [OperationContract(IsOneWay = true)]
        void UpdateRoomList(List<RoomInfo> rooms);

        [OperationContract(IsOneWay = true)]
        void FileShared(FileShareInfo fileInfo);  
    }
}