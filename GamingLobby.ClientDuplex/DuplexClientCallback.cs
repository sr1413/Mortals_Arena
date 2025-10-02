using System;
using System.Collections.Generic;
using System.Windows;
using GamingLobby.Contracts;

namespace GamingLobby.ClientDuplex
{
    public class DuplexClientCallback : IGamingLobbyCallback
    {
        private LobbyWindowDuplex _lobby;
        private ChatWindowDuplex _chat;

        public DuplexClientCallback(LobbyWindowDuplex lobby = null, ChatWindowDuplex chat = null)
        {
            _lobby = lobby;
            _chat = chat;
        }

        // Allow windows to register/unregister themselves dynamically
        public void AttachLobby(LobbyWindowDuplex lobby) => _lobby = lobby;
        public void DetachLobby() => _lobby = null;

        public void AttachChat(ChatWindowDuplex chat) => _chat = chat;
        public void DetachChat() => _chat = null;

        // ------------------- Messages -------------------
        public void ReceiveRoomMessage(ChatMessage message)
        {
            if (_chat == null) return;

            Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                _chat.MessagesList.Items.Add(
                    $"{message.Timestamp:HH:mm} {message.From}: {message.Text}");
            }));
        }

        public void ReceivePrivateMessage(ChatMessage message)
        {
            if (_chat == null) return;

            Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                _chat.OpenPrivateChat(message.From);
                _chat.PrivateChats[message.From].MessagesList.Items.Add(
                    $"{message.Timestamp:HH:mm} {message.From}: {message.Text}");
            }));
        }

        // ------------------- Room Members -------------------
        public void UpdateRoomMembers(string[] members)
        {
            if (_chat == null) return;

            Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                string selectedRecipient = _chat.RecipientComboBox.SelectedItem?.ToString();

                _chat.RoomMembersList.Items.Clear();
                _chat.RecipientComboBox.Items.Clear();
                _chat.RecipientComboBox.Items.Add("To everyone");

                foreach (var member in members)
                {
                    _chat.RoomMembersList.Items.Add(member);
                    if (member != _chat.Username)
                        _chat.RecipientComboBox.Items.Add(member);
                }

                if (!string.IsNullOrEmpty(selectedRecipient) &&
                    _chat.RecipientComboBox.Items.Contains(selectedRecipient))
                {
                    _chat.RecipientComboBox.SelectedItem = selectedRecipient;
                }
                else
                {
                    _chat.RecipientComboBox.SelectedIndex = 0;
                }
            }));
        }

        // ------------------- Room List -------------------
        public void UpdateRoomList(List<RoomInfo> rooms)
        {
            if (_lobby == null) return;

            Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                _lobby.RoomListBox.Items.Clear();
                if (rooms != null && rooms.Count > 0)
                {
                    foreach (var room in rooms)
                        _lobby.RoomListBox.Items.Add(room);
                }
                else
                {
                    _lobby.RoomListBox.Items.Add("No rooms available.");
                }
            }));
        }

        // ------------------- File Sharing -------------------
        public void FileShared(FileShareInfo fileInfo)
        {
            if (_chat == null) return;

            Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                _chat.FilesList.Items.Add(
                    $"{fileInfo.Timestamp:HH:mm} {fileInfo.UploadedBy} shared {fileInfo.FileName}");
            }));
        }
    }
}
