using GamingLobby.Contracts;
using System;
using System.Collections.Generic;
using System.ServiceModel;

public class ServiceClientHelper
{
    private readonly IGamingLobbyService _proxy;

    public ServiceClientHelper()
    {
        var binding = new NetTcpBinding(SecurityMode.None);
        var endpoint = new EndpointAddress("net.tcp://127.0.0.1:9000/GamingLobbyService");
        var factory = new ChannelFactory<IGamingLobbyService>(binding, endpoint);
        _proxy = factory.CreateChannel();
    }

    public List<RoomInfo> GetRooms() => _proxy.GetRoomList();

    public bool Login(string username) => _proxy.Login(username);
}
