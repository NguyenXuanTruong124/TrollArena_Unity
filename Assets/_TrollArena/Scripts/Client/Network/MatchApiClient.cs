using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using TrollArena.Client.Auth;

namespace TrollArena.Client.Network
{
    [Serializable]
    public class MatchMyResultData
    {
        public string team;
        public int score;
        public int rank;
        public int rewardCoins;
    }

    [Serializable]
    public class MatchPlayerRecordData
    {
        public string userId;
        public string username;
        public string displayName;
        public string avatar;
        public string team;
        public int score;
        public int rank;
        public int rewardCoins;
    }

    [Serializable]
    public class MatchMapData
    {
        public int id;
        public string code;
        public string name;

        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(name)) return name.Trim();
                if (!string.IsNullOrWhiteSpace(code)) return code.Trim();
                return id switch { 1 => "Winter", 2 => "Fire", _ => "—" };
            }
        }
    }

    [Serializable]
    public class MatchRecordData
    {
        public string matchId;
        public string gameMode;   // "FFA" hoặc "2V2"
        public string status;     // "completed"
        public string startTime;  // ISO: 2026-10-17T...
        public string endTime;
        public MatchMapData map;
        public string MapDisplayName => map != null ? map.DisplayName : "—";
        public MatchMyResultData myResult;
        public List<MatchPlayerRecordData> players = new List<MatchPlayerRecordData>();

        // Các thuộc tính tiện ích (Helpers)
        public bool IsWin => myResult != null && myResult.rank == 1;
        public int MyRank => myResult != null ? myResult.rank : 1;
        public int MyScore => myResult != null ? myResult.score : 0;

        public string FormattedDate
        {
            get
            {
                if (DateTime.TryParse(startTime, out var dt))
                {
                    return dt.ToString("yyyy-MM-dd");
                }
                return "2026-10-17";
            }
        }

        public string FormattedDuration
        {
            get
            {
                if (DateTime.TryParse(startTime, out var st) && DateTime.TryParse(endTime, out var et))
                {
                    var duration = et - st;
                    if (duration.TotalSeconds > 0)
                    {
                        int totalSecs = (int)System.Math.Round(duration.TotalSeconds);
                        int mins = totalSecs / 60;
                        int secs = totalSecs % 60;
                        return $"{mins:D2}:{secs:D2}";
                    }
                }
                return "04:32";
            }
        }
    }

    [Serializable]
    public class MatchHistoryResponseWrapper
    {
        public int total;
        public int page = 1;
        public int limit = 6;
        public int totalPages = 1;
        public List<MatchRecordData> data = new List<MatchRecordData>();
    }

    [Serializable]
    public class MatchRewardsConfigDto
    {
        public int rank1 = 100;
        public int rank2 = 50;
        public int rank3 = 30;
        public int rankDefault = 10;
        public int twoVsTwoWin = 100;
        public int twoVsTwoDraw = 50;
        public int twoVsTwoLose = 50;
    }

    [Serializable]
    public class RecordPlayerResultDto
    {
        public string userId;
        public string team;
        public int score;
        public int rank;
    }

    [Serializable]
    public class RecordCompletedMatchDto
    {
        public string roomId;
        public string gameMode;
        public int mapId;
        public List<RecordPlayerResultDto> playerResults = new();
    }

    /// <summary>
    /// API Client quản lý kết nối Lịch sử đấu (Match History & Match Details) với Backend NestJS.
    /// </summary>
    public class MatchApiClient : MonoBehaviour
    {
        public static MatchApiClient Instance { get; private set; }

        [SerializeField] private string baseUrl = "http://localhost:3000";

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private string GetEffectiveBaseUrl()
        {
            if (AuthManager.Instance != null && AuthManager.Instance.ApiClient != null &&
                !string.IsNullOrEmpty(AuthManager.Instance.ApiClient.BaseUrl))
            {
                return AuthManager.Instance.ApiClient.BaseUrl;
            }
            return !string.IsNullOrEmpty(baseUrl) ? baseUrl : "http://localhost:3000";
        }

        private string GetAccessToken()
        {
            return AuthManager.Instance != null ? AuthManager.Instance.AccessToken : "";
        }

        private static MatchRewardsConfigDto cachedRewardsConfig;
        public MatchRewardsConfigDto CachedRewardsConfig => cachedRewardsConfig ??= new MatchRewardsConfigDto();

        /// <summary>
        /// Lấy cấu hình phần thưởng coin theo thứ hạng từ Backend (đọc trực tiếp từ .env)
        /// </summary>
        public IEnumerator FetchRewardsConfig(Action<MatchRewardsConfigDto> onSuccess = null, Action<string> onError = null)
        {
            string url = $"{GetEffectiveBaseUrl().TrimEnd('/')}/api/matches/rewards-config";

            using var request = UnityWebRequest.Get(url);
            request.timeout = 5;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[MATCH-API] Không thể tải cấu hình thưởng coin, dùng mặc định: {request.error}");
                cachedRewardsConfig ??= new MatchRewardsConfigDto();
                onError?.Invoke("Unable to load reward configuration.");
                yield break;
            }

            try
            {
                string json = request.downloadHandler.text;
                var config = JsonUtility.FromJson<MatchRewardsConfigDto>(json);
                if (config != null)
                {
                    cachedRewardsConfig = config;
                    Debug.Log($"[MATCH-API] ✅ Đã tải cấu hình thưởng coin từ Backend (.env): #1={config.rank1}, #2={config.rank2}, #3={config.rank3}, #Other={config.rankDefault}");
                    onSuccess?.Invoke(config);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MATCH-API] Lỗi parse rewards config: {ex.Message}");
                cachedRewardsConfig ??= new MatchRewardsConfigDto();
                onError?.Invoke("Unable to load reward configuration.");
            }
        }

        /// <summary>
        /// Lấy danh sách lịch sử đấu thực tế của người chơi từ Backend (có phân trang)
        /// </summary>
        public IEnumerator FetchMatchHistory(
            int page,
            int limit,
            Action<MatchHistoryResponseWrapper> onSuccess,
            Action<string> onError)
        {
            string token = GetAccessToken();
            if (string.IsNullOrEmpty(token))
            {
                Debug.LogWarning("[MATCH-API] Người chơi chưa đăng nhập, không thể lấy lịch sử đấu.");
                onError?.Invoke("Please log in to view match history.");
                yield break;
            }

            string url = $"{GetEffectiveBaseUrl().TrimEnd('/')}/api/matches/history?page={page}&limit={limit}";

            using var request = UnityWebRequest.Get(url);
            request.SetRequestHeader("Authorization", $"Bearer {token}");
            request.timeout = 10;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[MATCH-API] Lỗi kết nối máy chủ ({request.responseCode}): {request.error}");
                onError?.Invoke("Unable to load match history. Please try again.");
                yield break;
            }

            try
            {
                string rawJson = request.downloadHandler.text;
                var wrapper = JsonUtility.FromJson<MatchHistoryResponseWrapper>(rawJson);

                if (wrapper == null)
                {
                    wrapper = new MatchHistoryResponseWrapper
                    {
                        total = 0,
                        page = page,
                        limit = limit,
                        totalPages = 1,
                        data = new List<MatchRecordData>()
                    };
                }

                if (wrapper.data == null)
                {
                    wrapper.data = new List<MatchRecordData>();
                }

                onSuccess?.Invoke(wrapper);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MATCH-API] Parse error: {ex.Message}");
                onError?.Invoke("Unable to load match history. Please try again.");
            }
        }

        /// <summary>
        /// Gửi kết quả trận đấu hoàn chỉnh lên Backend để lưu vào cơ sở dữ liệu
        /// </summary>
        public IEnumerator RecordMatch(
            RecordCompletedMatchDto dto,
            Action<MatchRecordData> onSuccess = null,
            Action<string> onError = null)
        {
            if (dto == null || dto.playerResults == null || dto.playerResults.Count == 0)
            {
                yield break;
            }

            string token = GetAccessToken();
            string url = $"{GetEffectiveBaseUrl().TrimEnd('/')}/api/matches/record";
            string json = JsonUtility.ToJson(dto);

            using var request = new UnityWebRequest(url, "POST");
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            if (!string.IsNullOrEmpty(token))
            {
                request.SetRequestHeader("Authorization", $"Bearer {token}");
            }
            request.SetRequestHeader("x-server-token", "trollarena_secure_cleanup_token_2026");
            request.timeout = 10;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[MATCH-RECORD] Lỗi lưu kết quả trận đấu ({request.responseCode}): {request.error} | {request.downloadHandler?.text}");
                onError?.Invoke("Unable to save match result.");
                yield break;
            }

            try
            {
                string rawJson = request.downloadHandler.text;
                var match = JsonUtility.FromJson<MatchRecordData>(rawJson);
                Debug.Log($"[MATCH-RECORD] ✅ Đã lưu trận đấu thành công vào cơ sở dữ liệu! Match ID: {match?.matchId}");
                onSuccess?.Invoke(match);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MATCH-RECORD] Parse error: {ex.Message}");
                onError?.Invoke("Unable to save match result.");
            }
        }

        /// <summary>
        /// Gửi thông báo tới Backend đánh dấu danh sách người chơi đang ở trong trận đấu
        /// </summary>
        public void NotifyStartMatch(List<string> userIds)
        {
            AuthManager.Instance?.NotifyStartMatch();
        }

        /// <summary>
        /// Giải phóng trạng thái đang trong trận đấu khi người chơi thoát trận hoặc hủy phòng
        /// </summary>
        public void NotifyClearMatch(List<string> userIds)
        {
            AuthManager.Instance?.NotifyEndMatch();
        }
    }
}

