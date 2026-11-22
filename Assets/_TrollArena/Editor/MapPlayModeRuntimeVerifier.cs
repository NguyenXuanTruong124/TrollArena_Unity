using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TrollArena.Client.Map;
using TrollArena.Shared.Gift;
using TrollArena.Shared.Map;
using TrollArena.Shared.Player;
using TrollArena.Shared.Result;
using TrollArena.Shared.Room;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TrollArena.Editor.MapIntegration
{
    /// <summary>
    /// Runs real Unity Play Mode runtime Host verification for BOTH Winter and Fire maps
    /// across FFA and TEAM_2V2 modes, validating Netcode Host startup, player spawning,
    /// region-based Gift spawning, pickup/carry/6-slot/stamina, combat-hit safe dropping,
    /// deposit scoring, Special Gift visual binding, hazard recovery, and match completion.
    /// </summary>
    [InitializeOnLoad]
    public static class MapPlayModeRuntimeVerifier
    {
        private const string GameplayScenePath = "Assets/_TrollArena/Scenes/GamePlay/GamePlay.unity";
        private const string SessionKey = "TrollArena_RunPlayModeRuntimeVerifier";
        private static readonly string ReportPath =
            @"C:\Users\cphuc\.gemini\antigravity\brain\d09d9b63-3997-4fb3-bea3-b9272feb447d\scratch\Validation\playmode_runtime_report.txt";

        static MapPlayModeRuntimeVerifier()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem("TrollArena/Map Integration/Run Live PlayMode Host Runtime Tests")]
        public static void RunLivePlayModeHostTests()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            SessionState.SetBool(SessionKey, true);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            if (!SessionState.GetBool(SessionKey, false)) return;

            SessionState.SetBool(SessionKey, false);
            var runnerObj = new GameObject("MapPlayModeRuntimeVerifierRunner");
            UnityEngine.Object.DontDestroyOnLoad(runnerObj);
            runnerObj.AddComponent<RuntimeTestDriver>();
        }

        private class RuntimeTestDriver : MonoBehaviour
        {
            private readonly List<string> lines = new List<string>();
            private int passed;
            private int failed;
            private int exceptions;
            private float startTime;
            private bool finished;

            private void OnEnable()
            {
                startTime = Time.realtimeSinceStartup;
                Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
                Application.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
                Application.logMessageReceived += OnLog;
            }

            private void OnDisable()
            {
                Application.logMessageReceived -= OnLog;
            }

            private void Update()
            {
                if (!finished && Time.realtimeSinceStartup - startTime > 45f)
                {
                    finished = true;
                    Record("Watchdog Timeout", false, "Runtime test exceeded 45 seconds and was aborted.");
                    FinishAndExit(2);
                }
            }

            private void OnLog(string condition, string stackTrace, LogType type)
            {
                if (type == LogType.Exception)
                {
                    if (!string.IsNullOrEmpty(stackTrace) && stackTrace.Contains("UnityEditor.Search.SearchDatabase"))
                        return;
                    exceptions++;
                    if (exceptions <= 20)
                        lines.Add($"[EXCEPTION] {condition}");
                }
            }

            private void Start()
            {
                StartCoroutine(RunAllTests());
            }

            private IEnumerator RunAllTests()
            {
                lines.Add("=== TROLL ARENA LIVE PLAYMODE HOST RUNTIME TEST REPORT ===");
                yield return null;
                yield return null;

                yield return RunScenario(MapId.Winter, GameMode.FFA);
                yield return RunScenario(MapId.Winter, GameMode.TEAM_2V2);
                yield return RunScenario(MapId.Arena, GameMode.FFA);
                yield return RunScenario(MapId.Arena, GameMode.TEAM_2V2);

                Record("Check #20 - Zero unhandled runtime exceptions", exceptions == 0, $"Exceptions={exceptions}");
                FinishAndExit(failed == 0 ? 0 : 1);
            }

            private void FinishAndExit(int exitCode)
            {
                if (finished && exitCode != 2) return;
                finished = true;
                lines.Insert(1, $"Summary: {passed}/{passed + failed} PASSED (Failed={failed})");
                lines.Insert(2, "");
                File.WriteAllText(ReportPath, string.Join(Environment.NewLine, lines));
                Debug.Log(string.Join(Environment.NewLine, lines));

                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(exitCode);
                }
                else
                {
                    EditorApplication.ExitPlaymode();
                }
            }

            private IEnumerator RunScenario(MapId mapId, GameMode mode)
            {
                string tag = $"[{mapId}/{mode}]";
                GameplayMapLoader loader = GameplayMapLoader.Instance ?? FindFirstObjectByType<GameplayMapLoader>();
                LocalMapMatchHarness harness = FindFirstObjectByType<LocalMapMatchHarness>();
                ServerMapGiftSpawner spawner = FindFirstObjectByType<ServerMapGiftSpawner>();

                if (loader == null || harness == null || spawner == null)
                {
                    Record($"{tag} Scene systems present", false, "Missing loader/harness/spawner");
                    yield break;
                }

                // 1. Load ONLY the target map
                MapGameplayMetadata meta = loader.LoadMap(mapId);
                yield return null;

                Record($"{tag} Check #16 - Single map loaded",
                    loader.transform.childCount == 1 && meta != null && meta.MapId == mapId,
                    $"Children={loader.transform.childCount}, MapId={loader.ActiveMapId}");

                // 2. Start local Host match
                bool started = harness.StartLocalHostMatch(mode);
                yield return null;
                yield return null;

                ulong hostId = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : 0UL;
                bool hostPlayerSpawned = NetworkManager.Singleton != null &&
                                         NetworkManager.Singleton.ConnectedClients.TryGetValue(hostId, out NetworkClient hostClient) &&
                                         hostClient.PlayerObject != null;

                Record($"{tag} Check #17 - Host match init & player spawned",
                    started && harness.IsMatchActive && hostPlayerSpawned,
                    $"Started={started}, Active={harness.IsMatchActive}, HostPlayer={hostPlayerSpawned}");

                // 3. Verify Gift spawning (Common + Valuable + Special)
                int initialGiftCount = spawner.ActiveGiftCount;
                Record($"{tag} Check #11 - Server Gift spawn execution",
                    initialGiftCount >= 8,
                    $"ActiveNetworkGifts={initialGiftCount}");

                // 4. Verify Fire Special Visual hidden when Special Gift is spawned
                if (mapId == MapId.Arena)
                {
                    bool chestHidden = meta.SpecialBoundVisual != null && !meta.SpecialBoundVisual.activeSelf;
                    Record($"{tag} Check #15 - Fire Special visual ChestBig_001 hidden (no overlap)",
                        chestHidden,
                        $"ChestBig_001 activeSelf={(meta.SpecialBoundVisual != null ? meta.SpecialBoundVisual.activeSelf.ToString() : "null")}");
                }

                // 5. Verify Pickup + Despawn + Carry Slot + Stamina Weight Penalty + 6-Slot Cap
                int[] ids = spawner.GetActiveGiftIds().Take(7).ToArray();
                int pickedUp = 0;
                for (int i = 0; i < ids.Length; i++)
                {
                    if (spawner.ServerTryPickupGift(hostId, ids[i]))
                        pickedUp++;
                }
                yield return null;

                int carriedCount = spawner.GetCarriedCount(hostId);
                int carriedWeight = spawner.GetCarriedWeight(hostId);
                NetworkPlayerStamina stamina = hostPlayerSpawned
                    ? NetworkManager.Singleton.ConnectedClients[hostId].PlayerObject.GetComponent<NetworkPlayerStamina>()
                    : null;
                bool staminaPenalized = stamina != null && stamina.availableStamina.Value < stamina.MaxStamina;

                Record($"{tag} Check #12 - Gift pickup, despawn, 6-slot cap & stamina weight",
                    pickedUp == ServerMapGiftSpawner.MaxCarrySlots &&
                    carriedCount == ServerMapGiftSpawner.MaxCarrySlots &&
                    staminaPenalized,
                    $"Picked={pickedUp}/6 (tried {ids.Length}), Carried={carriedCount}, Weight={carriedWeight}, AvailStamina={(stamina != null ? stamina.availableStamina.Value.ToString("F1") : "null")}");

                // 6. Verify Combat-hit Gift Drop placement safety
                int worldBeforeDrop = spawner.ActiveGiftCount;
                Vector3 dropOrigin = hostPlayerSpawned
                    ? NetworkManager.Singleton.ConnectedClients[hostId].PlayerObject.transform.position
                    : meta.PlayerSpawns[0].position;
                int dropped = spawner.ServerHandleCombatHitDrop(hostId, dropOrigin, forceDropForTest: true);
                yield return null;

                bool allDroppedSafe = true;
                foreach (int gid in spawner.GetActiveGiftIds())
                {
                    if (spawner.TryGetActiveGiftTransform(gid, out Transform gt) && meta.IsPointInHazard(gt.position))
                    {
                        allDroppedSafe = false;
                        break;
                    }
                }

                Record($"{tag} Check #13 - Combat drop & safe non-hazard placement",
                    dropped > 0 && spawner.ActiveGiftCount == worldBeforeDrop + dropped && allDroppedSafe,
                    $"Dropped={dropped}, WorldBefore={worldBeforeDrop}, WorldAfter={spawner.ActiveGiftCount}, AllNonHazard={allDroppedSafe}");

                // 7. Re-pickup 1 dropped gift and verify Deposit Scoring + Stamina Restore
                int firstRemainingId = spawner.GetActiveGiftIds().FirstOrDefault();
                bool repicked = firstRemainingId > 0 && spawner.ServerTryPickupGift(hostId, firstRemainingId);
                int gained = spawner.ServerDepositCarriedGifts(hostId);
                yield return null;

                bool staminaRestored = stamina != null && Math.Abs(stamina.availableStamina.Value - stamina.MaxStamina) < 0.1;
                Record($"{tag} Check #19 - Deposit scoring & stamina restore",
                    repicked && gained > 0 && spawner.GetCarriedCount(hostId) == 0 && staminaRestored,
                    $"Repicked={repicked}, GainedScore={gained}, PlayerScore={spawner.GetPlayerScore(hostId)}, TeamA={spawner.GetTeamScore(PlayerTeam.TEAM_A)}, StaminaRestored={staminaRestored}");

                // 7b. Verify Hazard Fall Recovery (teleport player into hazard, verify recovery to non-hazard)
                if (hostPlayerSpawned)
                {
                    GameObject playerGo = NetworkManager.Singleton.ConnectedClients[hostId].PlayerObject.gameObject;
                    Vector3 hazardPos = mapId == MapId.Winter ? new Vector3(14f, -2.0f, 64f) : new Vector3(125f, 9.5f, 5f);
                    CharacterController cc = playerGo.GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = false;
                    playerGo.transform.position = hazardPos;
                    if (cc != null) cc.enabled = true;
                    yield return null;
                    yield return null;
                    bool recovered = !meta.IsPointInHazard(playerGo.transform.position);
                    Record($"{tag} Check #19b - Hazard fall recovery",
                        recovered,
                        $"HazardPos={hazardPos:F1} -> RecoveredPos={playerGo.transform.position:F1}, InHazard={meta.IsPointInHazard(playerGo.transform.position)}");
                }

                // 8. Verify Match Completion Snapshot
                MatchResultSnapshot result = harness.EndLocalHostMatch();
                yield return null;

                bool resultOk = harness.IsMatchEnded &&
                                result.CurrentGameMode == mode &&
                                result.PlayerMatchResultSnapshots != null &&
                                result.PlayerMatchResultSnapshots.Length >= 1 &&
                                result.PlayerMatchResultSnapshots[0].Score == gained;

                Record($"{tag} Check #18 - Match completion & result snapshot",
                    resultOk,
                    $"Mode={result.CurrentGameMode}, RankedPlayers={result.PlayerMatchResultSnapshots?.Length ?? 0}, TopScore={result.PlayerMatchResultSnapshots?[0].Score ?? -1}, TeamA={result.TeamAScore}, TeamB={result.TeamBScore}");

                // Clean shutdown before next scenario
                harness.StopLocalHostMatch();
                yield return null;
                yield return null;
            }

            private void Record(string name, bool ok, string details)
            {
                if (ok) passed++; else failed++;
                lines.Add($"[{(ok ? "PASS" : "FAIL")}] {name}: {details}");
            }
        }
    }
}
