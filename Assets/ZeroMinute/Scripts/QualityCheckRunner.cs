using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ZeroMinute
{
    public sealed class QualityCheckRunner : MonoBehaviour
    {
        public static bool Enabled
        {
            get
            {
                foreach (string arg in Environment.GetCommandLineArgs())
                {
                    if (arg.Equals("-qualityCheck", StringComparison.OrdinalIgnoreCase)) return true;
                }
                return false;
            }
        }

        private string outputDirectory;

        private IEnumerator Start()
        {
            outputDirectory = GetOutputDirectory();
            Directory.CreateDirectory(outputDirectory);

            if (SceneManager.GetActiveScene().name == "MainMenu")
            {
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Capture("01_MainMenu.png");
                SaveSystem.ResetProgress();
                SceneManager.LoadScene("GameScene");
                yield break;
            }

            yield return new WaitForSecondsRealtime(2f);
            ZeroMinuteGame game = ZeroMinuteGame.Instance;
            PlayerController player = game.Player.GetComponent<PlayerController>();

            UIController.Instance.ShowBriefing();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("02_Briefing.png");
            UIController.Instance.HideBriefing();

            Camera camera = player.ViewCamera;
            Vector3 expectedCameraPosition = camera.transform.localPosition;
            PlayerHealth health = game.Player.GetComponent<PlayerHealth>();
            health.TakeDamage(1, game.Player.transform.position + Vector3.forward);
            yield return new WaitForSecondsRealtime(0.5f);
            Vector3 actualCameraPosition = camera.transform.localPosition;
            bool cameraTestPassed = Vector3.Distance(expectedCameraPosition, actualCameraPosition) < 0.001f;
            Debug.Log(
                $"CHECK_CAMERA_RECOVERY: {(cameraTestPassed ? "OK" : "ERROR")} " +
                $"expected={expectedCameraPosition} actual={actualCameraPosition}");
            health.Restore(health.MaxHealth);

            PhaseShiftSystem phase = game.Player.GetComponent<PhaseShiftSystem>();
            phase?.Unlock();

            PhaseObject[] phaseObjects = FindObjectsByType<PhaseObject>(FindObjectsSortMode.None);
            PhaseObject echoBarrier = Array.Find(phaseObjects, item => item.ExistsInEcho);
            PhaseObject presentBarrier = Array.Find(phaseObjects, item => !item.ExistsInEcho);
            bool presentStatePassed = echoBarrier != null && presentBarrier != null &&
                                      !echoBarrier.IsMaterial && presentBarrier.IsMaterial;
            phase?.ForcePhaseForTesting(true);
            yield return new WaitForSecondsRealtime(0.1f);
            bool echoStatePassed = echoBarrier != null && presentBarrier != null &&
                                   echoBarrier.IsMaterial && !presentBarrier.IsMaterial;
            phase?.ForcePhaseForTesting(false);
            yield return new WaitForSecondsRealtime(0.1f);
            Debug.Log(
                $"CHECK_PHASE_COLLIDERS: " +
                $"{(presentStatePassed && echoStatePassed ? "OK" : "ERROR")} " +
                $"present={presentStatePassed} echo={echoStatePassed}");

            GameObject clockMarker = GameObject.Find("Метка циферблата");
            bool visibleColliderPassed = clockMarker != null &&
                                         clockMarker.TryGetComponent(out Collider markerCollider) &&
                                         markerCollider.enabled;
            Debug.Log(
                $"CHECK_VISIBLE_OBJECT_COLLIDER: {(visibleColliderPassed ? "OK" : "ERROR")}");

            EnemyAI[] enemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
            bool enemyBalancePassed = enemies.Length == 9 &&
                                      Array.Exists(enemies, enemy => Mathf.Approximately(enemy.PatrolSpeed, 2.15f)) &&
                                      Array.Exists(enemies, enemy => Mathf.Approximately(enemy.PatrolSpeed, 3f)) &&
                                      Array.Exists(enemies, enemy => enemy.Damage == 16) &&
                                      Array.Exists(enemies, enemy => enemy.Damage == 22);
            Debug.Log(
                $"CHECK_ENEMY_BALANCE: {(enemyBalancePassed ? "OK" : "ERROR")} count={enemies.Length}");

            WorldArtLibrary art = FindFirstObjectByType<WorldArtLibrary>();
            bool materialsPassed = art != null &&
                                   art.cobblestoneMaterial != null &&
                                   art.roadMaterial != null &&
                                   art.terminalBodyMaterial != null &&
                                   art.terminalScreenMaterial != null &&
                                   art.presentBarrierMaterial != null &&
                                   art.echoBarrierMaterial != null &&
                                   art.districtGateMaterial != null &&
                                   art.towerGateMaterial != null &&
                                   art.checkpointMaterial != null &&
                                   art.enemyBodyMaterial != null &&
                                   art.playerBodyMaterial != null &&
                                   art.medkitMaterial != null &&
                                   art.clockMarkerMaterial != null;
            Debug.Log($"CHECK_ART_MATERIALS: {(materialsPassed ? "OK" : "ERROR")}");

            yield return Capture("03_HUD_Hub.png");
            UIController.Instance.ClearMessage();

            UIController.Instance.PreviewTask(true);
            yield return Capture("04_CurrentTask.png");
            UIController.Instance.PreviewTask(false);

            UIController.Instance.ClearMessage();
            player.Teleport(new Vector3(52f, 0.2f, -2f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capture("05_Market.png");

            player.Teleport(new Vector3(57f, 0.2f, -5f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSecondsRealtime(0.8f);
            UIController.Instance.ClearMessage();
            yield return Capture("06_Checkpoint.png");

            UIController.Instance.ClearMessage();
            player.Teleport(new Vector3(-52f, 0.2f, 2f), Quaternion.Euler(0f, -90f, 0f));
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capture("07_Archive.png");

            UIController.Instance.ClearMessage();
            player.Teleport(new Vector3(0f, 0.2f, -60f), Quaternion.Euler(0f, 180f, 0f));
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capture("08_Foundry.png");

            UIController.Instance.ClearMessage();
            player.Teleport(new Vector3(0f, 0.2f, 46f), Quaternion.identity);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capture("09_TowerClosed.png");

            PauseMenu pause = GetComponent<PauseMenu>();
            pause.Pause();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("10_Pause.png");
            pause.Resume();

            UIController.Instance.PreviewGameOver(true);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("11_GameOver.png");
            UIController.Instance.PreviewGameOver(false);

            PlayerStats stats = game.Player.GetComponent<PlayerStats>();
            ResourceManager.Instance.AddShards(100);
            UIController.Instance.ShowShop(stats);
            int healthBefore = stats.MaxHealth;
            float speedBefore = stats.WalkSpeed;
            float phaseBefore = stats.PhaseCapacity;
            bool healthBought = Shop.Instance.BuyHealth();
            bool speedBought = Shop.Instance.BuySpeed();
            bool phaseBought = Shop.Instance.BuyPhase();
            bool shopTestPassed = healthBought && speedBought && phaseBought &&
                                  stats.MaxHealth > healthBefore &&
                                  stats.WalkSpeed > speedBefore &&
                                  stats.PhaseCapacity > phaseBefore;
            Debug.Log(
                $"CHECK_SHOP_UPGRADES: {(shopTestPassed ? "OK" : "ERROR")} " +
                $"HP={healthBefore}->{stats.MaxHealth} " +
                $"SPEED={speedBefore:0.0}->{stats.WalkSpeed:0.0} " +
                $"ECHO={phaseBefore:0}->{stats.PhaseCapacity:0}");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("12_Shop.png");
            UIController.Instance.HideShop();

            QuestMarker[] questMarkers = FindObjectsByType<QuestMarker>(FindObjectsSortMode.None);
            QuestMarker[] anchorMarkers = Array.FindAll(questMarkers,
                marker => marker.Kind == QuestMarker.TargetKind.Anchor);
            QuestMarker[] coreMarkers = Array.FindAll(questMarkers,
                marker => marker.Kind == QuestMarker.TargetKind.Core);
            int phaseMarkerCount = Array.FindAll(questMarkers,
                marker => marker.Kind == QuestMarker.TargetKind.PhaseTerminal).Length;
            int towerMarkerCount = Array.FindAll(questMarkers,
                marker => marker.Kind == QuestMarker.TargetKind.Tower).Length;
            bool anchorPlacementPassed = Array.TrueForAll(anchorMarkers, IsAnchorPlacementClear);
            bool targetCountPassed = anchorMarkers.Length == 6 && coreMarkers.Length == 3 &&
                                     phaseMarkerCount == 1 && towerMarkerCount == 1;
            Debug.Log(
                $"CHECK_OBJECTIVE_LAYOUT: {(targetCountPassed && anchorPlacementPassed ? "OK" : "ERROR")} " +
                $"anchors={anchorMarkers.Length} cores={coreMarkers.Length} phase={phaseMarkerCount} " +
                $"tower={towerMarkerCount} clear={anchorPlacementPassed}");

            foreach (QuestMarker marker in anchorMarkers)
                game.ActivateAnchor(marker.District, marker.TargetId);
            yield return new WaitForSecondsRealtime(0.5f);

            DistrictGate[] gates = FindObjectsByType<DistrictGate>(FindObjectsSortMode.None);
            bool districtGatesPassed = Array.TrueForAll(
                Array.FindAll(gates, gate => !gate.RequiresCores),
                gate => gate.IsOpen);

            foreach (QuestMarker marker in coreMarkers)
            {
                SaveSystem.Instance.MarkCollected(marker.TargetId);
                game.CollectCore(marker.TargetId);
            }
            yield return new WaitForSecondsRealtime(0.5f);

            DistrictGate towerGate = Array.Find(gates, gate => gate.RequiresCores);
            QuestMarker towerTarget = Array.Find(questMarkers,
                marker => marker.Kind == QuestMarker.TargetKind.Tower);
            bool progressionPassed = districtGatesPassed && game.CoreCount == 3 &&
                                     towerGate != null && towerGate.IsOpen &&
                                     towerTarget != null && towerTarget.IsNavigationTarget();
            Debug.Log(
                $"CHECK_FULL_PROGRESSION: {(progressionPassed ? "OK" : "ERROR")} " +
                $"districtGates={districtGatesPassed} cores={game.CoreCount} " +
                $"towerGate={(towerGate != null && towerGate.IsOpen)}");

            Trap[] traps = FindObjectsByType<Trap>(FindObjectsSortMode.None);
            Trap[] foundryTraps = Array.FindAll(traps, trap => trap.transform.position.z < 0f);
            bool fullWidthLasers = foundryTraps.Length == 6 &&
                                   Array.TrueForAll(foundryTraps, trap =>
                                       trap.TryGetComponent(out BoxCollider beam) &&
                                       beam.size.x * Mathf.Abs(beam.transform.lossyScale.x) >= 31f);
            GameObject leftLaserWall = GameObject.Find("Левая стена лазерного коридора");
            GameObject rightLaserWall = GameObject.Find("Правая стена лазерного коридора");
            bool laserCorridorPassed = fullWidthLasers &&
                                       HasEnabledCollider(leftLaserWall) &&
                                       HasEnabledCollider(rightLaserWall);
            Debug.Log(
                $"CHECK_FOUNDRY_LASERS: {(laserCorridorPassed ? "OK" : "ERROR")} " +
                $"lasers={foundryTraps.Length} fullWidth={fullWidthLasers} walls=" +
                $"{HasEnabledCollider(leftLaserWall)}/{HasEnabledCollider(rightLaserWall)}");

            player.Teleport(new Vector3(0f, 0.2f, 26f), Quaternion.identity);
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Capture("13_TowerOpen.png");

            UIController.Instance.PreviewWin();
            PlayerController.LockCursor(false);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("14_Win.png");

            yield return new WaitForSecondsRealtime(0.8f);
            SaveSystem.ResetProgress();
            Application.Quit();
        }

        private static bool IsAnchorPlacementClear(QuestMarker marker)
        {
            if (marker == null || !marker.TryGetComponent(out Collider ownCollider)) return false;

            Bounds bounds = ownCollider.bounds;
            Collider[] overlaps = Physics.OverlapBox(bounds.center, bounds.extents * 0.88f,
                marker.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            foreach (Collider overlap in overlaps)
            {
                if (overlap == null || overlap == ownCollider || overlap.isTrigger) continue;
                if (overlap.transform == marker.transform || overlap.transform.IsChildOf(marker.transform)) continue;
                if (overlap.bounds.max.y < 0.45f) continue;
                return false;
            }
            return true;
        }

        private static bool HasEnabledCollider(GameObject target)
        {
            return target != null &&
                   target.TryGetComponent(out Collider collider) &&
                   collider.enabled;
        }

        private IEnumerator Capture(string fileName)
        {
            string path = Path.Combine(outputDirectory, fileName);
            ScreenCapture.CaptureScreenshot(path, 1);
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.65f);
        }

        private static string GetOutputDirectory()
        {
            foreach (string arg in Environment.GetCommandLineArgs())
            {
                const string prefix = "-qualityOutput=";
                if (arg.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return arg.Substring(prefix.Length).Trim('"');
                }
            }
            return Path.Combine(Application.persistentDataPath, "QualityChecks");
        }
    }
}
