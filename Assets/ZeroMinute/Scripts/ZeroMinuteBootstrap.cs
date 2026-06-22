using System.Collections;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace ZeroMinute
{
    public sealed class ZeroMinuteBootstrap : MonoBehaviour
    {
        private IEnumerator Start()
        {
            Time.timeScale = 1f;

            ZeroMinuteGame game = gameObject.AddComponent<ZeroMinuteGame>();
            ResourceManager resources = gameObject.AddComponent<ResourceManager>();
            SaveSystem saveSystem = gameObject.AddComponent<SaveSystem>();
            Shop shop = gameObject.AddComponent<Shop>();
            UIController ui = gameObject.AddComponent<UIController>();
            PauseMenu pause = gameObject.AddComponent<PauseMenu>();
            AudioSynth.CreateAmbient(gameObject);

            WorldArtLibrary artLibrary = GetComponent<WorldArtLibrary>();
            WorldBuilder builder = new WorldBuilder(transform, artLibrary);
            Vector3 startPosition = new Vector3(0f, 0.2f, -14f);
            GameObject player = builder.CreatePlayer(startPosition);
            game.Initialize(player, startPosition);
            builder.BuildEnvironment();

            NavMeshSurface surface = builder.Root.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~0;
            surface.BuildNavMesh();
            builder.SpawnEnemies();

            yield return null;

            bool loadRequested = PlayerPrefs.GetInt("ZM_LoadRequested", 0) == 1;
            PlayerPrefs.SetInt("ZM_LoadRequested", 0);
            if (loadRequested && saveSystem.HasSave)
            {
                saveSystem.LoadGame();
                PlayerController.LockCursor(true);
            }
            else
            {
                player.GetComponent<PlayerHealth>()?.Restore(player.GetComponent<PlayerHealth>().MaxHealth);
                ui.ShowBriefing();
            }

            if (QualityCheckRunner.Enabled)
            {
                ui.HideBriefing();
                gameObject.AddComponent<QualityCheckRunner>();
            }
        }
    }
}
