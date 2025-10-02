using System;

namespace GamingLobby.Server.Models
{
    public class Player
    {
        public string Username { get; set; }

        // Which room the player is currently in (null if not in any room)
        public string CurrentRoom { get; set; }
    }
}
