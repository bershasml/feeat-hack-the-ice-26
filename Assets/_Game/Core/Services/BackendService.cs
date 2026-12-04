using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Ulybograd.Core.Data;

namespace Ulybograd.Core.Services
{
    public sealed class BackendService : MonoBehaviour
    {
        private const string AddressKey = "delo_ulybki.backend.address";
        private const string DeviceKey = "delo_ulybki.backend.device";
        private const int TimeoutSeconds = 5;
        private const float RetrySeconds = 6f;
        private const float PollSeconds = 0.5f;
        private const float HealthSeconds = 12f;

        private PlayerData player;
        private string token;
        private int configuration;
        private float nextAttempt;
        private float nextHealth;
        private long syncedRevision;
        private UnityWebRequest activeRequest;

        public string Address { get; private set; } = "";
        public string Status { get; private set; } = "Отключён · игра локально";

        public void Initialize(PlayerData data)
        {
            player = data;
            if (TryNormalizeAddress(PlayerPrefs.GetString(AddressKey, ""), out string address))
            {
                ApplyAddress(address);
            }
            StartCoroutine(Run());
        }

        public bool Configure(string value)
        {
            if (!TryNormalizeAddress(value, out string address))
            {
                return false;
            }

            PlayerPrefs.SetString(AddressKey, address);
            PlayerPrefs.Save();
            ApplyAddress(address);
            return true;
        }

        internal static void ForgetProfile()
        {
            PlayerPrefs.DeleteKey(DeviceKey);
            PlayerPrefs.Save();
        }

        private void ApplyAddress(string address)
        {
            configuration++;
            activeRequest?.Abort();
            Address = address;
            token = "";
            syncedRevision = -1;
            nextAttempt = 0f;
            nextHealth = 0f;
            Status = address.Length == 0 ? "Отключён · игра локально" : "Подключение…";
        }

        private static bool TryNormalizeAddress(string value, out string address)
        {
            address = "";
            string raw = (value ?? "").Trim();
            if (raw.Length == 0)
            {
                return true;
            }

            if (!Uri.TryCreate(raw, UriKind.Absolute, out Uri uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
                uri.UserInfo.Length > 0 || uri.AbsolutePath != "/" ||
                uri.Query.Length > 0 || uri.Fragment.Length > 0 || uri.Port < 1)
            {
                return false;
            }

            string host = uri.Host == "localhost" ? "127.0.0.1" : uri.Host;
            if (!IPAddress.TryParse(host, out IPAddress ip) || ip.AddressFamily != AddressFamily.InterNetwork)
            {
                return false;
            }

            byte[] octets = ip.GetAddressBytes();
            bool local = octets[0] == 127 || octets[0] == 10 ||
                (octets[0] == 172 && octets[1] >= 16 && octets[1] <= 31) ||
                (octets[0] == 192 && octets[1] == 168);
            if (!local)
            {
                return false;
            }

            address = new UriBuilder(uri) { Host = ip.ToString() }.Uri.GetLeftPart(UriPartial.Authority);
            return true;
        }

        private IEnumerator Run()
        {
            var pause = new WaitForSecondsRealtime(PollSeconds);
            while (true)
            {
                long revision = SaveService.Revision;
                float now = Time.realtimeSinceStartup;
                if (Address.Length > 0 && now >= nextAttempt)
                {
                    if (string.IsNullOrEmpty(token))
                    {
                        yield return Send("/auth/demo", JsonUtility.ToJson(new AuthRequest
                        {
                            device_key = GetDeviceKey()
                        }), revision);
                    }
                    else if (revision != syncedRevision)
                    {
                        yield return Send("/player/sync", JsonUtility.ToJson(new Snapshot(player)), revision);
                    }
                    else if (now >= nextHealth)
                    {
                        yield return Send("/player", null, revision);
                    }
                }

                yield return pause;
            }
        }

        private IEnumerator Send(string route, string json, long revision)
        {
            int sentConfiguration = configuration;
            using (var request = new UnityWebRequest(Address + route, json == null ? "GET" : "POST"))
            {
                activeRequest = request;
                request.timeout = TimeoutSeconds;
                request.redirectLimit = 0;
                request.downloadHandler = new DownloadHandlerBuffer();
                if (json != null)
                {
                    request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                    request.SetRequestHeader("Content-Type", "application/json");
                }
                if (!string.IsNullOrEmpty(token))
                {
                    request.SetRequestHeader("Authorization", "Bearer " + token);
                }

                UnityWebRequestAsyncOperation operation = null;
                try
                {
                    operation = request.SendWebRequest();
                }
                catch (InvalidOperationException)
                {
                    SetFailure(0);
                }

                if (operation != null)
                {
                    yield return operation;
                    if (sentConfiguration == configuration)
                    {
                        if (request.result == UnityWebRequest.Result.Success)
                        {
                            HandleSuccess(route, request.downloadHandler.text, revision);
                        }
                        else
                        {
                            SetFailure(request.responseCode);
                        }
                    }
                }

                activeRequest = null;
            }
        }

        private void HandleSuccess(string route, string body, long revision)
        {
            if (route == "/auth/demo")
            {
                try
                {
                    token = JsonUtility.FromJson<AuthReply>(body)?.token ?? "";
                }
                catch (ArgumentException)
                {
                    token = "";
                }

                if (token.Length < 32 || token.Length > 128)
                {
                    token = "";
                    SetFailure(0);
                }
                return;
            }

            if (route == "/player/sync")
            {
                syncedRevision = revision;
            }
            nextHealth = Time.realtimeSinceStartup + HealthSeconds;
            Status = "Прогресс синхронизирован";
        }

        private void SetFailure(long responseCode)
        {
            if (responseCode == 401)
            {
                token = "";
                syncedRevision = -1;
            }
            Status = responseCode == 409 || responseCode == 422
                ? "Сервер отклонил синхронизацию"
                : "Сервер недоступен · игра локально";
            nextAttempt = Time.realtimeSinceStartup + RetrySeconds;
        }

        private static string GetDeviceKey()
        {
            string key = PlayerPrefs.GetString(DeviceKey, "");
            if (key.Length == 0)
            {
                key = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(DeviceKey, key);
                PlayerPrefs.Save();
            }
            return key;
        }

        private void OnDestroy()
        {
            activeRequest?.Abort();
            activeRequest?.Dispose();
            activeRequest = null;
        }

        [Serializable]
        private sealed class AuthRequest
        {
            public string device_key;
        }

        [Serializable]
        private sealed class AuthReply
        {
            public string token = "";
        }

        [Serializable]
        private sealed class Snapshot
        {
            public int coins;
            public int xp;
            public int energy;
            public int level;
            public int completed_quests;
            public bool onboarding_seen;
            public string emulator_day;
            public string[] unlocked_decorations;
            public string[] installed_decorations;
            public bool smile_connected;
            public string[] payment_days;
            public string case_started_on;
            public string[] case_payment_days;
            public string[] clues;
            public bool case_completed;
            public bool case_reward_claimed;
            public bool demo_reward_claimed;
            public int demo_reward_claim_rule;

            public Snapshot(PlayerData data)
            {
                InvestigationData progress = data.investigations?.Find(item => item.id == RewardService.DemoInvestigationId);
                coins = data.coins;
                xp = data.xp;
                energy = data.energy;
                level = data.cityProgress?.level ?? 1;
                completed_quests = data.cityProgress?.completedQuests ?? 0;
                onboarding_seen = data.onboardingSeen;
                emulator_day = data.emulatorDay ?? "";
                unlocked_decorations = Items(data.unlockedDecorations);
                installed_decorations = Items(data.installedDecorations);
                smile_connected = data.smilePayConnected;
                payment_days = Items(data.paymentDays);
                case_started_on = progress?.startedOn ?? "";
                case_payment_days = Items(progress?.paymentDays);
                clues = Items(progress?.collectedClues);
                case_completed = progress?.isCompleted ?? false;
                case_reward_claimed = progress?.rewardClaimed ?? false;
                demo_reward_claimed = data.demoRewardClaimed;
                demo_reward_claim_rule = demo_reward_claimed && data.demoRewardClaimRule == 0
                    ? 1 : RewardService.DemoStreakRuleVersion;
            }

            private static string[] Items(List<string> values) => values?.ToArray() ?? Array.Empty<string>();
        }
    }
}
