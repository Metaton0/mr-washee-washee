using System;
using System.Collections.Generic;
using Steamworks;

namespace MrWashee.Networking
{
    /// <summary>
    /// Steam lobisi: kur, davet et, katıl, ara. Yalnızca Steam tarafını bilir; oyun oturumu
    /// <see cref="SessionCoordinator"/> ve FishNet'te yürür. Lobi verisi <see cref="LobbyKeys"/> ile işaretlenir.
    /// </summary>
    public sealed class SteamLobbyService : IDisposable
    {
        private readonly LobbyFilter _filter;
        private readonly SessionRules _rules;
        private readonly Callback<LobbyEnter_t> _lobbyEnter;
        private readonly Callback<GameLobbyJoinRequested_t> _joinRequested;
        private readonly Callback<LobbyChatUpdate_t> _chatUpdate;
        private readonly CallResult<LobbyCreated_t> _lobbyCreated;
        private readonly CallResult<LobbyMatchList_t> _lobbyMatchList;

        public ulong CurrentLobbyId { get; private set; }

        /// <summary>Bu kullanıcı lobiyi kurdu mu.</summary>
        public bool IsOwner { get; private set; }

        public static ulong LocalSteamId => SteamUser.GetSteamID().m_SteamID;

        /// <summary>Lobi hazır: (lobi kimliği, host Steam kimliği).</summary>
        public event Action<ulong, ulong> Entered;

        /// <summary>Davet kabul edildi ya da arkadaş lobisine katıl istendi.</summary>
        public event Action<ulong> JoinRequested;

        /// <summary>Lobiye girilemedi; <see cref="LobbyError"/> ile neden.</summary>
        public event Action<LobbyError> Failed;

        public event Action<IReadOnlyList<LobbyInfo>> ListReceived;

        /// <summary>Lobi üye sayısı değişti.</summary>
        public event Action MembersChanged;

        public SteamLobbyService(SessionRules rules, LobbyFilter filter)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _filter = filter ?? throw new ArgumentNullException(nameof(filter));
            _lobbyEnter = Callback<LobbyEnter_t>.Create(OnLobbyEnter);
            _joinRequested = Callback<GameLobbyJoinRequested_t>.Create(OnJoinRequested);
            _chatUpdate = Callback<LobbyChatUpdate_t>.Create(_ => MembersChanged?.Invoke());
            _lobbyCreated = CallResult<LobbyCreated_t>.Create(OnLobbyCreated);
            _lobbyMatchList = CallResult<LobbyMatchList_t>.Create(OnLobbyMatchList);
        }

        /// <summary>Yalnızca arkadaşların girebildiği bir lobi kurar.</summary>
        public void Create()
        {
            IsOwner = true;
            var call = SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, _rules.MaxPlayers);
            _lobbyCreated.Set(call);
        }

        public void Join(ulong lobbyId)
        {
            IsOwner = false;
            SteamMatchmaking.JoinLobby(new CSteamID(lobbyId));
        }

        /// <summary>Steam arkadaş davet penceresini açar.</summary>
        public void InviteFriends()
        {
            if (CurrentLobbyId != 0)
            {
                SteamFriends.ActivateGameOverlayInviteDialog(new CSteamID(CurrentLobbyId));
            }
        }

        public void Leave()
        {
            if (CurrentLobbyId != 0)
            {
                SteamMatchmaking.LeaveLobby(new CSteamID(CurrentLobbyId));
                CurrentLobbyId = 0;
            }

            IsOwner = false;
        }

        public int MemberCount =>
            CurrentLobbyId == 0 ? 0 : SteamMatchmaking.GetNumLobbyMembers(new CSteamID(CurrentLobbyId));

        /// <summary>Bu Steam kimliği şu anki lobinin üyesi mi? Lobi dışından gelen bağlantıları elemek için.</summary>
        public bool IsMember(ulong steamId)
        {
            if (CurrentLobbyId == 0)
            {
                return false;
            }

            var lobby = new CSteamID(CurrentLobbyId);
            var count = SteamMatchmaking.GetNumLobbyMembers(lobby);
            for (var i = 0; i < count; i++)
            {
                if (SteamMatchmaking.GetLobbyMemberByIndex(lobby, i).m_SteamID == steamId)
                {
                    return true;
                }
            }

            return false;
        }

        public void RequestList()
        {
            SteamMatchmaking.AddRequestLobbyListStringFilter(LobbyKeys.Game, _filter.Game, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListStringFilter(LobbyKeys.BuildId, _filter.BuildId, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
            _lobbyMatchList.Set(SteamMatchmaking.RequestLobbyList());
        }

        public void Dispose()
        {
            _lobbyEnter?.Dispose();
            _joinRequested?.Dispose();
            _chatUpdate?.Dispose();
            _lobbyCreated?.Dispose();
            _lobbyMatchList?.Dispose();
            Leave();
        }

        private void OnLobbyCreated(LobbyCreated_t result, bool ioFailure)
        {
            if (ioFailure || result.m_eResult != EResult.k_EResultOK)
            {
                IsOwner = false;
                Failed?.Invoke(LobbyError.Failed);
                return;
            }

            var id = new CSteamID(result.m_ulSteamIDLobby);
            SteamMatchmaking.SetLobbyData(id, LobbyKeys.Game, _filter.Game);
            SteamMatchmaking.SetLobbyData(id, LobbyKeys.BuildId, _filter.BuildId);
            SteamMatchmaking.SetLobbyJoinable(id, true);
            // LobbyEnter_t kurucuya da gelir; akış orada devam eder.
        }

        private void OnLobbyEnter(LobbyEnter_t result)
        {
            var response = (EChatRoomEnterResponse)result.m_EChatRoomEnterResponse;
            if (response != EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
            {
                IsOwner = false;
                Failed?.Invoke(response == EChatRoomEnterResponse.k_EChatRoomEnterResponseFull
                    ? LobbyError.Full
                    : LobbyError.Failed);
                return;
            }

            var id = new CSteamID(result.m_ulSteamIDLobby);
            var game = SteamMatchmaking.GetLobbyData(id, LobbyKeys.Game);
            var build = SteamMatchmaking.GetLobbyData(id, LobbyKeys.BuildId);
            if (!_filter.Matches(game, build))
            {
                SteamMatchmaking.LeaveLobby(id);
                IsOwner = false;
                Failed?.Invoke(LobbyError.VersionMismatch);
                return;
            }

            CurrentLobbyId = id.m_SteamID;
            Entered?.Invoke(CurrentLobbyId, SteamMatchmaking.GetLobbyOwner(id).m_SteamID);
        }

        private void OnJoinRequested(GameLobbyJoinRequested_t request) =>
            JoinRequested?.Invoke(request.m_steamIDLobby.m_SteamID);

        private void OnLobbyMatchList(LobbyMatchList_t result, bool ioFailure)
        {
            var list = new List<LobbyInfo>();
            if (!ioFailure)
            {
                for (var i = 0; i < result.m_nLobbiesMatching; i++)
                {
                    var id = SteamMatchmaking.GetLobbyByIndex(i);
                    var owner = SteamMatchmaking.GetLobbyOwner(id);
                    list.Add(new LobbyInfo(
                        id.m_SteamID,
                        SteamFriends.GetFriendPersonaName(owner),
                        SteamMatchmaking.GetLobbyData(id, LobbyKeys.Game),
                        SteamMatchmaking.GetLobbyData(id, LobbyKeys.BuildId),
                        SteamMatchmaking.GetNumLobbyMembers(id),
                        SteamMatchmaking.GetLobbyMemberLimit(id)));
                }
            }

            ListReceived?.Invoke(LobbyBrowser.Select(list, _filter));
        }
    }

    /// <summary>Lobi hataları; arayüzde yerelleştirilmiş metne çevrilir.</summary>
    public enum LobbyError
    {
        Failed,
        Full,
        VersionMismatch,
        SteamUnavailable
    }
}
