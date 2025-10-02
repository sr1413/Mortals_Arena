using GamingLobby.Contracts;
using GamingLobby.Server.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;

namespace GamingLobby.Server
{
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Multiple)]
    public class GamingLobbyService : IGamingLobbyService, IGamingLobbyServiceDuplex
    {
        private readonly ConcurrentDictionary<string, IGamingLobbyCallback> _callbacks =
            new ConcurrentDictionary<string, IGamingLobbyCallback>();

        private readonly ConcurrentDictionary<string, Player> players =
            new ConcurrentDictionary<string, Player>();

        private readonly ConcurrentDictionary<string, Room> rooms =
            new ConcurrentDictionary<string, Room>();

        // --- User management ---
        public bool Login(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return false;

            // reject duplicates
            if (players.ContainsKey(username))
                return false;

            // add player
            players[username] = new Player { Username = username };

            // always register duplex callback if available
            try
            {
                var cb = OperationContext.Current?.GetCallbackChannel<IGamingLobbyCallback>();
                if (cb != null)
                {
                    _callbacks[username] = cb;
                }
            }
            catch
            {
                // polling client or no callback
            }

            return true;
        }

        public bool Logout(string username)
        {
            if (!players.TryRemove(username, out var player)) return false;

            if (!string.IsNullOrEmpty(player.CurrentRoom) && rooms.TryGetValue(player.CurrentRoom, out var room))
            {
                lock (room.Players) room.Players.Remove(username);
                PushRoomMembers(player.CurrentRoom);
            }

            _callbacks.TryRemove(username, out _);
            return true;
        }

        // --- Room management ---
        public List<RoomInfo> GetRoomList()
        {
            return rooms.Values.Select(r => new RoomInfo
            {
                Name = r.Name,
                PlayerCount = r.Players.Count,
                Players = new List<string>(r.Players)
            }).ToList();
        }

        public bool CreateRoom(string roomName)
        {
            if (string.IsNullOrWhiteSpace(roomName) || rooms.ContainsKey(roomName)) return false;
            if (!rooms.TryAdd(roomName, new Room { Name = roomName }))
                return false;

            // Notify duplex clients
            PushRoomList();
            return true;
        }

        public bool JoinRoom(string username, string roomName)
        {
            // (Re)bind the callback to this channel too (extra safety)
            try
            {
                var cb = OperationContext.Current?.GetCallbackChannel<IGamingLobbyCallback>();
                if (cb != null) _callbacks[username] = cb;
            }
            catch { }

            if (!players.TryGetValue(username, out var player) || !rooms.TryGetValue(roomName, out var room))
                return false;

            lock (room.Players)
            {
                if (!room.Players.Contains(username)) room.Players.Add(username);
            }

            if (!string.IsNullOrEmpty(player.CurrentRoom) && rooms.TryGetValue(player.CurrentRoom, out var oldRoom))
            {
                lock (oldRoom.Players) oldRoom.Players.Remove(username);
                PushRoomMembers(player.CurrentRoom);
            }

            player.CurrentRoom = roomName;
            PushRoomMembers(roomName);
            PushRoomList();
            return true;
        }

        public bool LeaveRoom(string username, string roomName)
        {
            if (!players.TryGetValue(username, out var player) || string.IsNullOrEmpty(player.CurrentRoom) || player.CurrentRoom != roomName) return false;
            if (!rooms.TryGetValue(roomName, out var room)) return false;

            lock (room.Players) room.Players.Remove(username);
            player.CurrentRoom = null;

            PushRoomMembers(roomName);
            PushRoomList();
            return true;
        }

        public List<string> GetRoomPlayers(string roomName)
        {
            if (!rooms.TryGetValue(roomName, out var room))
                throw new FaultException($"Room '{roomName}' not found.");

            lock (room.Players) return new List<string>(room.Players);
        }

        // --- Room messaging ---
        public List<ChatMessage> GetRoomMessages(string roomName, long lastMessageId)
        {
            if (!rooms.TryGetValue(roomName, out var room)) throw new FaultException($"Room '{roomName}' not found.");
            lock (room.ChatMessages) return room.ChatMessages.Where(m => m.Id > lastMessageId).ToList();
        }

        public long SendRoomMessage(string roomName, string fromUser, string text)
        {
            if (!rooms.TryGetValue(roomName, out var room)) throw new FaultException($"Room '{roomName}' not found.");
            ChatMessage msg;
            lock (room.ChatMessages)
            {
                msg = new ChatMessage
                {
                    Id = ++room.LastMessageId,
                    From = fromUser,
                    To = null,
                    Text = text,
                    Timestamp = DateTime.Now,
                    IsPrivate = false
                };
                room.ChatMessages.Add(msg);
            }

            // Push to duplex clients
            foreach (var member in room.Players)
            {
                if (_callbacks.TryGetValue(member, out var cb))
                {
                    try { cb.ReceiveRoomMessage(msg); }
                    catch { _callbacks.TryRemove(member, out _); }
                }
            }

            return msg.Id;
        }

        // --- Private messaging ---
        public List<ChatMessage> GetPrivateMessages(string username, long lastMessageId)
        {
            if (!players.TryGetValue(username, out var player) || string.IsNullOrEmpty(player.CurrentRoom))
                return new List<ChatMessage>();

            if (!rooms.TryGetValue(player.CurrentRoom, out var room))
                return new List<ChatMessage>();

            lock (room.PrivateMessages)
            {
                if (room.PrivateMessages.TryGetValue(username, out var list))
                    return list.Where(m => m.Id > lastMessageId).ToList();
            }
            return new List<ChatMessage>();
        }

        public long SendPrivateMessage(string fromUser, string toUser, string text)
        {
            var room = rooms.Values.FirstOrDefault(r => r.Players.Contains(fromUser) && r.Players.Contains(toUser));
            if (room == null) throw new FaultException("Both users must be in the same room.");

            ChatMessage msg;
            lock (room.PrivateMessages)
            {
                if (!room.PrivateMessages.TryGetValue(toUser, out var list)) room.PrivateMessages[toUser] = list = new List<ChatMessage>();
                var id = list.Count > 0 ? list.Max(m => m.Id) + 1 : 1;
                msg = new ChatMessage
                {
                    Id = id,
                    From = fromUser,
                    To = toUser,
                    Text = text,
                    Timestamp = DateTime.Now,
                    IsPrivate = true
                };
                list.Add(msg);
            }

            // Push to recipient
            if (_callbacks.TryGetValue(toUser, out var cb))
            {
                try { cb.ReceivePrivateMessage(msg); }
                catch { _callbacks.TryRemove(toUser, out _); }
            }

            return msg.Id;
        }

        // --- File sharing ---
        public List<FileShareInfo> GetRoomFiles(string roomName, long lastFileId)
        {
            if (!rooms.TryGetValue(roomName, out var room)) throw new FaultException($"Room '{roomName}' not found.");
            lock (room.SharedFiles) return room.SharedFiles.Where(f => f.Id > lastFileId).ToList();
        }

        public long ShareFile(string roomName, string fromUser, string fileName, byte[] fileData, string contentType)
        {
            if (!rooms.TryGetValue(roomName, out var room)) throw new FaultException($"Room '{roomName}' not found.");

            string ext = System.IO.Path.GetExtension(fileName).ToLower();
            if (!(ext == ".txt" || ext == ".png" || ext == ".jpg" || ext == ".jpeg"))
                throw new FaultException("Only text and image files are allowed.");

            FileShareInfo file;
            lock (room.SharedFiles)
            {
                file = new FileShareInfo
                {
                    Id = ++room.LastFileId,
                    FileName = fileName,
                    Data = fileData,
                    ContentType = contentType,
                    UploadedBy = fromUser,
                    Timestamp = DateTime.Now
                };
                room.SharedFiles.Add(file);
            }

            // Push to duplex clients
            foreach (var member in room.Players)
            {
                if (_callbacks.TryGetValue(member, out var cb))
                {
                    try { cb.FileShared(file); }
                    catch { _callbacks.TryRemove(member, out _); }
                }
            }

            return file.Id;
        }

        public byte[] DownloadFile(string roomName, string fileName)
        {
            if (!rooms.TryGetValue(roomName, out var room)) throw new FaultException($"Room '{roomName}' not found.");
            lock (room.SharedFiles)
            {
                var file = room.SharedFiles.FirstOrDefault(f => f.FileName == fileName);
                if (file == null) throw new FaultException($"File '{fileName}' not found in room '{roomName}'.");
                return file.Data;
            }
        }

        // --- Helpers for pushing to duplex clients ---
        private void PushRoomList()
        {
            var list = GetRoomList();
            Console.WriteLine($"[Server] Broadcasting room list to {_callbacks.Count} callbacks...");
            foreach (var kv in _callbacks)
            {
                try
                {
                    Console.WriteLine($"[Server] -> Sending UpdateRoomList to {kv.Key}");
                    kv.Value.UpdateRoomList(list);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Server] Failed to push UpdateRoomList to {kv.Key}: {ex.Message}");
                    _callbacks.TryRemove(kv.Key, out _);
                }
            }
        }

        private void PushRoomMembers(string roomName)
        {
            if (!rooms.TryGetValue(roomName, out var room)) return;
            string[] members;
            lock (room.Players) members = room.Players.ToArray();

            Console.WriteLine($"[Server] Broadcasting room members for '{roomName}' -> {string.Join(", ", members)}");

            foreach (var m in members)
            {
                if (_callbacks.TryGetValue(m, out var cb))
                {
                    try
                    {
                        Console.WriteLine($"[Server] -> Sending UpdateRoomMembers to {m}");
                        cb.UpdateRoomMembers(members);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[Server] Failed to push UpdateRoomMembers to {m}: {ex.Message}");
                        _callbacks.TryRemove(m, out _);
                    }
                }
                else
                {
                    Console.WriteLine($"[Server] No callback registered for {m}");
                }
            }
        }
    }
}
