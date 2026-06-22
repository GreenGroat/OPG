using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ZeroMinute
{
    public sealed class WorldBuilder
    {
        private readonly Transform root;
        private readonly WorldArtLibrary art;
        private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private readonly List<(Vector3 position, Vector3[] patrol, float speed, int damage)> enemySpawns =
            new List<(Vector3, Vector3[], float, int)>();
        private int shardIndex;

        private readonly Color asphalt = new Color(0.055f, 0.075f, 0.1f);
        private readonly Color stone = new Color(0.13f, 0.17f, 0.22f);
        private readonly Color building = new Color(0.07f, 0.09f, 0.14f);
        private readonly Color cyan = new Color(0.08f, 0.75f, 0.92f);
        private readonly Color amber = new Color(1f, 0.55f, 0.12f);
        private readonly Color magenta = new Color(0.8f, 0.12f, 0.48f);
        private readonly Color red = new Color(0.9f, 0.08f, 0.16f);

        public WorldBuilder(Transform parent, WorldArtLibrary artLibrary)
        {
            art = artLibrary;
            GameObject world = new GameObject("Квартал Нулевой Минуты");
            world.transform.SetParent(parent, false);
            root = world.transform;
        }

        public Transform Root => root;

        public GameObject CreatePlayer(Vector3 position)
        {
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = position;

            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.34f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.34f;
            controller.slopeLimit = 52f;

            PlayerStats stats = player.AddComponent<PlayerStats>();
            PlayerHealth health = player.AddComponent<PlayerHealth>();
            PhaseShiftSystem phase = player.AddComponent<PhaseShiftSystem>();
            PlayerController movement = player.AddComponent<PlayerController>();

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Player Body";
            body.transform.SetParent(player.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.62f, 0.88f, 0.62f);
            Collider bodyCollider = body.GetComponent<Collider>();
            bodyCollider.enabled = false;
            body.GetComponent<Renderer>().material = art != null && art.playerBodyMaterial != null
                ? art.playerBodyMaterial
                : GetMaterial("Player", new Color(0.12f, 0.9f, 0.64f), true);

            GameObject cameraObject = new GameObject("Player Camera", typeof(Camera), typeof(AudioListener), typeof(CameraShake));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = 76f;
            camera.nearClipPlane = 0.06f;
            camera.farClipPlane = 310f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.012f, 0.025f, 0.055f);
            movement.Configure(camera);
            cameraObject.GetComponent<CameraShake>().ConfigureBasePosition();

            Light light = cameraObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.range = 20f;
            light.spotAngle = 74f;
            light.intensity = 1.1f;
            light.color = new Color(0.66f, 0.88f, 1f);
            light.shadows = LightShadows.Soft;

            return player;
        }

        public void BuildEnvironment()
        {
            ConfigureWorldLighting();
            BuildFoundation();
            BuildHub();
            BuildMarket();
            BuildArchive();
            BuildFoundry();
            BuildTowerRoute();
            BuildSkyline();
            AddArtPass();
        }

        private void ConfigureWorldLighting()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0085f;
            RenderSettings.fogColor = new Color(0.08f, 0.055f, 0.075f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.11f, 0.15f, 0.23f);
            RenderSettings.ambientEquatorColor = new Color(0.07f, 0.09f, 0.13f);
            RenderSettings.ambientGroundColor = new Color(0.025f, 0.03f, 0.045f);

            GameObject sun = new GameObject("Лунный свет", typeof(Light));
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(42f, -28f, 0f);
            Light sunlight = sun.GetComponent<Light>();
            sunlight.type = LightType.Directional;
            sunlight.intensity = 0.75f;
            sunlight.color = new Color(0.48f, 0.63f, 0.92f);
            sunlight.shadows = LightShadows.Soft;
        }

        private void BuildFoundation()
        {
            CreateBlock("Основание квартала", new Vector3(0f, -0.65f, 0f), new Vector3(280f, 1f, 300f),
                asphalt, root, true, true);
            CreateBlock("Северная граница", new Vector3(0f, 4f, 149f), new Vector3(280f, 9f, 2f),
                building, root, true, true);
            CreateBlock("Южная граница", new Vector3(0f, 4f, -149f), new Vector3(280f, 9f, 2f),
                building, root, true, true);
            CreateBlock("Западная граница", new Vector3(-139f, 4f, 0f), new Vector3(2f, 9f, 300f),
                building, root, true, true);
            CreateBlock("Восточная граница", new Vector3(139f, 4f, 0f), new Vector3(2f, 9f, 300f),
                building, root, true, true);
        }

        private void BuildHub()
        {
            Transform hub = CreateGroup("00 — Площадь забытых часов");
            CreateBlock("Площадь", new Vector3(0f, -0.05f, 0f), new Vector3(56f, 0.2f, 56f), stone, hub, true, true);
            CreateRing(new Vector3(0f, 0.2f, 0f), 10f, 18, hub, cyan);
            CreateWorldLabel("КВАРТАЛ 00:00", new Vector3(-10f, 3.4f, 14f), Quaternion.identity, 0.8f, cyan, hub);
            CreateWorldLabel("← АРХИВ", new Vector3(-12f, 2.2f, -4f), Quaternion.identity, 0.42f, cyan, hub);
            CreateWorldLabel("РЫНОК →", new Vector3(12f, 2.2f, -4f), Quaternion.identity, 0.42f, amber, hub);
            CreateWorldLabel("ЛИТЕЙНАЯ ↓", new Vector3(-5f, 2.2f, -11f), Quaternion.identity, 0.38f, red, hub);
            CreateWorldLabel("БАШНЯ ↑  3 ЯДРА", new Vector3(4f, 2.2f, 11f), Quaternion.identity, 0.34f, cyan, hub);

            GameObject phaseTerminal = CreateConsole("Контур ЭХО", new Vector3(0f, 1.1f, 8.5f), Quaternion.Euler(0f, 180f, 0f),
                Interactable.InteractionType.UnlockPhase, "восстановить контур ЭХО", string.Empty,
                ZeroMinuteGame.District.Hub,
                "Монета в первом прототипе была просто счётом. Здесь каждая — обломок секунды.", hub);
            QuestMarker phaseMarker = phaseTerminal.AddComponent<QuestMarker>();
            phaseMarker.Configure(QuestMarker.TargetKind.PhaseTerminal, ZeroMinuteGame.District.Hub,
                "phase_terminal", "НАЧАТЬ: ТЕРМИНАЛ ЭХО", cyan);
            CreateConsole("Мнемо-касса", new Vector3(8f, 1.1f, 7f), Quaternion.Euler(0f, -135f, 0f),
                Interactable.InteractionType.Shop, "открыть мнемо-кассу", string.Empty,
                ZeroMinuteGame.District.Hub, string.Empty, hub);
            CreateConsole("Запись диспетчера", new Vector3(-8f, 1.1f, 7f), Quaternion.Euler(0f, 135f, 0f),
                Interactable.InteractionType.Lore, "прослушать запись", "lore_hub",
                ZeroMinuteGame.District.Hub,
                "Диспетчер: «В 00:00 город списал с себя следующую минуту. Башня остановилась, а её три ядра разнесло по районам».", hub);

            CreateCheckpoint("Площадь", new Vector3(-6f, 0.55f, -10f), Vector3.forward, hub);
            CreateStoryTrigger(new Vector3(0f, 1f, -4f), new Vector3(12f, 3f, 4f),
                "Найдите в трёх районах по два якоря. Они откроют хранилища ядер часов.", 5f, hub);

            for (int i = 0; i < 7; i++)
            {
                float angle = i / 7f * Mathf.PI * 2f;
                CreateShard(new Vector3(Mathf.Cos(angle) * 13f, 1f, Mathf.Sin(angle) * 13f), 1, hub);
            }

            BuildRoadLights(new Vector3(0f, 0f, 0f), Vector3.right, 4, 11f, hub, amber);
        }

        private void BuildMarket()
        {
            Transform district = CreateGroup("01 — Рынок возвращённых вещей");
            CreateBlock("Восточный проспект", new Vector3(52f, 0f, 0f), new Vector3(50f, 0.25f, 14f),
                stone, district, true, true);
            CreateBlock("Рыночная площадь", new Vector3(88f, 0f, 0f), new Vector3(52f, 0.25f, 58f),
                new Color(0.11f, 0.105f, 0.13f), district, true, true);
            CreateWorldLabel("РЫНОК ВОЗВРАЩЁННЫХ ВЕЩЕЙ", new Vector3(57f, 4f, 0f),
                Quaternion.Euler(0f, 90f, 0f), 0.32f, amber, district);

            for (int row = -2; row <= 2; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    if ((row + col) % 3 == 0) continue;
                    Vector3 pos = new Vector3(72f + col * 10f, 1.4f, row * 9f);
                    CreateBlock($"Прилавок {row}:{col}", pos, new Vector3(6.4f, 2.8f, 4.4f),
                        row % 2 == 0 ? new Color(0.22f, 0.12f, 0.1f) : new Color(0.12f, 0.16f, 0.2f),
                        district, true, true);
                    CreateBlock("Навес", pos + Vector3.up * 2f, new Vector3(7.2f, 0.2f, 5.2f),
                        row % 2 == 0 ? amber : magenta, district, false, true);
                }
            }

            CreatePhaseBarrier("Пошлина настоящего", new Vector3(45f, 1.8f, 0f), new Vector3(1.2f, 3.6f, 13f),
                false, district);
            CreateAnchor("Рынок A", new Vector3(92f, 1.1f, -18f), Quaternion.Euler(0f, 180f, 0f),
                ZeroMinuteGame.District.Market, "A", district);
            CreateAnchor("Рынок B", new Vector3(82f, 1.1f, 18f), Quaternion.identity,
                ZeroMinuteGame.District.Market, "B", district);
            CreateDistrictVault(ZeroMinuteGame.District.Market, new Vector3(113f, 2f, 0f),
                new Vector3(2f, 4f, 16f), new Vector3(120f, 1.4f, 0f), "core_market", district, amber);

            Vector3[] shardPositions =
            {
                new Vector3(43f,1f,-4f), new Vector3(51f,1f,4f), new Vector3(65f,1f,-17f),
                new Vector3(73f,1f,17f), new Vector3(82f,1f,-8f), new Vector3(91f,1f,8f),
                new Vector3(101f,1f,-16f), new Vector3(107f,1f,15f), new Vector3(116f,1f,6f),
                new Vector3(88f,3.4f,-18f), new Vector3(103f,3.4f,0f)
            };
            foreach (Vector3 position in shardPositions) CreateShard(position, 1, district);
            CreateMedkit(new Vector3(91f, 1f, -23f), 25, district);

            enemySpawns.Add((new Vector3(67f, 0f, 10f),
                new[] { new Vector3(66f, 0f, 10f), new Vector3(90f, 0f, 10f), new Vector3(90f, 0f, -10f), new Vector3(68f, 0f, -10f) },
                2.25f, 16));
            enemySpawns.Add((new Vector3(104f, 0f, -17f),
                new[] { new Vector3(102f, 0f, -18f), new Vector3(108f, 0f, 18f) },
                2.5f, 17));

            CreateCheckpoint("Рынок", new Vector3(61f, 0.55f, -5f), Vector3.right, district);
            CreateStoryTrigger(new Vector3(56f, 1f, 0f), new Vector3(4f, 3f, 13f),
                "Рынок обучает обходу: Смотрителя можно переждать, обойти или остановить импульсом F.", 4.5f, district);
            BuildRoadLights(new Vector3(48f, 0f, -7f), Vector3.right, 6, 13f, district, amber);
        }

        private void BuildArchive()
        {
            Transform district = CreateGroup("02 — Архив несбывшихся адресов");
            CreateBlock("Западный проспект", new Vector3(-52f, 0f, 0f), new Vector3(50f, 0.25f, 14f),
                stone, district, true, true);
            CreateBlock("Архивная платформа", new Vector3(-91f, 0f, 0f), new Vector3(62f, 0.25f, 62f),
                new Color(0.07f, 0.11f, 0.14f), district, true, true);
            CreateWorldLabel("АРХИВ НЕСБЫВШИХСЯ АДРЕСОВ", new Vector3(-58f, 4f, 0f),
                Quaternion.Euler(0f, -90f, 0f), 0.32f, cyan, district);

            CreateBlock("Архивная стена 1", new Vector3(-74f, 2.5f, -12f), new Vector3(2f, 5f, 32f),
                building, district, true, true);
            CreateBlock("Архивная стена 2", new Vector3(-90f, 2.5f, 13f), new Vector3(2f, 5f, 34f),
                building, district, true, true);
            CreateBlock("Архивная стена 3", new Vector3(-106f, 2.5f, -12f), new Vector3(2f, 5f, 32f),
                building, district, true, true);
            CreatePhaseBarrier("Стена настоящего 1", new Vector3(-82f, 2f, 5f), new Vector3(14f, 4f, 1.3f),
                false, district);
            CreatePhaseBarrier("Стена эха 1", new Vector3(-98f, 2f, -5f), new Vector3(14f, 4f, 1.3f),
                true, district);
            CreatePhaseBarrier("Стена настоящего 2", new Vector3(-82f, 2f, -21f), new Vector3(14f, 4f, 1.3f),
                false, district);
            CreatePhaseBarrier("Стена эха 2", new Vector3(-99f, 2f, 22f), new Vector3(14f, 4f, 1.3f),
                true, district);

            for (int i = 0; i < 12; i++)
            {
                float x = -67f - (i % 4) * 14f;
                float z = -24f + (i / 4) * 24f;
                CreateBlock($"Шкаф записей {i}", new Vector3(x, 2.2f, z), new Vector3(3f, 4.4f, 8f),
                    new Color(0.08f, 0.17f, 0.2f), district, true, true);
            }

            CreateAnchor("Архив A", new Vector3(-82f, 1.1f, -12f), Quaternion.Euler(0f, 90f, 0f),
                ZeroMinuteGame.District.Archive, "A", district);
            CreateAnchor("Архив B", new Vector3(-100f, 1.1f, 12f), Quaternion.Euler(0f, -90f, 0f),
                ZeroMinuteGame.District.Archive, "B", district);
            CreateDistrictVault(ZeroMinuteGame.District.Archive, new Vector3(-120f, 2f, 0f),
                new Vector3(2f, 4f, 16f), new Vector3(-127f, 1.4f, 0f), "core_archive", district, cyan);

            for (int i = 0; i < 13; i++)
            {
                float x = -48f - i * 5.5f;
                float z = Mathf.Sin(i * 1.7f) * 20f;
                CreateShard(new Vector3(x, 1f, z), 1, district);
            }
            CreateMedkit(new Vector3(-110f, 1f, -24f), 25, district);

            enemySpawns.Add((new Vector3(-68f, 0f, 20f),
                new[] { new Vector3(-66f, 0f, 20f), new Vector3(-84f, 0f, 20f), new Vector3(-84f, 0f, 8f) },
                2.15f, 17));
            enemySpawns.Add((new Vector3(-98f, 0f, -18f),
                new[] { new Vector3(-96f, 0f, -19f), new Vector3(-112f, 0f, -19f), new Vector3(-112f, 0f, 8f) },
                2.4f, 18));

            CreateCheckpoint("Архив", new Vector3(-61f, 0.55f, 5f), Vector3.left, district);
            CreateStoryTrigger(new Vector3(-63f, 1f, 0f), new Vector3(4f, 3f, 13f),
                "Архив комбинирует слои: голубые стены существуют только в ЭХО, белые — только в настоящем.", 5f, district);
            BuildRoadLights(new Vector3(-47f, 0f, 7f), Vector3.left, 6, 13f, district, cyan);
        }

        private void BuildFoundry()
        {
            Transform district = CreateGroup("03 — Литейная украденных секунд");
            CreateBlock("Южная магистраль", new Vector3(0f, 0f, -53f), new Vector3(14f, 0.25f, 52f),
                stone, district, true, true);
            CreateBlock("Литейный цех", new Vector3(0f, 0f, -100f), new Vector3(66f, 0.25f, 72f),
                new Color(0.12f, 0.075f, 0.065f), district, true, true);
            CreateWorldLabel("ЛИТЕЙНАЯ УКРАДЕННЫХ СЕКУНД", new Vector3(0f, 4f, -61f),
                Quaternion.Euler(0f, 180f, 0f), 0.32f, red, district);

            for (int i = 0; i < 8; i++)
            {
                float x = i % 2 == 0 ? -22f : 22f;
                float z = -73f - (i / 2) * 17f;
                CreateBlock($"Печь {i}", new Vector3(x, 3f, z), new Vector3(12f, 6f, 10f),
                    new Color(0.16f, 0.08f, 0.055f), district, true, true);
                CreatePointLight(new Vector3(x, 3f, z + 5f), red, 7f, 3f, district);
            }

            CreateBlock("Левая стена лазерного коридора", new Vector3(-17.25f, 2f, -100.5f),
                new Vector3(1.5f, 4f, 79f), building, district, true, true);
            CreateBlock("Правая стена лазерного коридора", new Vector3(17.25f, 2f, -100.5f),
                new Vector3(1.5f, 4f, 79f), building, district, true, true);
            CreateWorldLabel("ЛАЗЕРНЫЙ КОРИДОР • ЖДИТЕ, ПОКА ЛУЧ ПОГАСНЕТ",
                new Vector3(-15f, 4.8f, -64f), Quaternion.Euler(0f, 180f, 0f), 0.24f, amber, district);

            for (int i = 0; i < 6; i++)
            {
                CreateLaser(new Vector3(0f, 1.2f, -68f - i * 12f), new Vector3(32f, 0.32f, 0.32f),
                    i * 0.42f, district);
            }

            CreatePhaseBarrier("Тепловой заслон", new Vector3(0f, 2f, -99f), new Vector3(24f, 4f, 1.3f),
                false, district);
            CreateAnchor("Литейная A", new Vector3(-12f, 1.1f, -86f), Quaternion.Euler(0f, 90f, 0f),
                ZeroMinuteGame.District.Foundry, "A", district);
            CreateAnchor("Литейная B", new Vector3(12f, 1.1f, -122f), Quaternion.Euler(0f, -90f, 0f),
                ZeroMinuteGame.District.Foundry, "B", district);
            CreateDistrictVault(ZeroMinuteGame.District.Foundry, new Vector3(0f, 2f, -134f),
                new Vector3(16f, 4f, 2f), new Vector3(0f, 1.4f, -141f), "core_foundry", district, red);

            for (int i = 0; i < 14; i++)
            {
                float x = (i % 3 - 1) * 15f;
                float z = -66f - i * 5.1f;
                CreateShard(new Vector3(x, 1f, z), 1, district);
            }
            CreateMedkit(new Vector3(-22f, 1f, -112f), 30, district);
            CreateConsole("Мнемо-касса цеха", new Vector3(19f, 1.1f, -70f), Quaternion.Euler(0f, -90f, 0f),
                Interactable.InteractionType.Shop, "открыть мнемо-кассу", string.Empty,
                ZeroMinuteGame.District.Foundry, string.Empty, district);

            enemySpawns.Add((new Vector3(-12f, 0f, -78f),
                new[] { new Vector3(-12f, 0f, -76f), new Vector3(12f, 0f, -88f) }, 2.55f, 19));
            enemySpawns.Add((new Vector3(13f, 0f, -106f),
                new[] { new Vector3(13f, 0f, -104f), new Vector3(-13f, 0f, -119f) }, 2.65f, 20));
            enemySpawns.Add((new Vector3(0f, 0f, -127f),
                new[] { new Vector3(-18f, 0f, -127f), new Vector3(18f, 0f, -127f) }, 2.8f, 20));

            CreateCheckpoint("Литейная", new Vector3(-5f, 0.55f, -64f), Vector3.back, district);
            CreateStoryTrigger(new Vector3(0f, 1f, -66f), new Vector3(13f, 3f, 4f),
                "Лазеры предупреждают янтарным светом. Между опасными секциями есть безопасные карманы.", 4.5f, district);
        }

        private void BuildTowerRoute()
        {
            Transform tower = CreateGroup("04 — Башня Нулевой Минуты");
            CreateBlock("Северный путь", new Vector3(0f, 0f, 83f), new Vector3(16f, 0.25f, 110f),
                stone, tower, true, true);
            GameObject towerRoute = CreateBlock("Световой маршрут к башне", new Vector3(0f, 0.15f, 84f),
                new Vector3(1.2f, 0.05f, 96f), cyan, tower, false, false);
            towerRoute.GetComponent<Renderer>().material = GetMaterial("TowerRoute", cyan, true);
            for (int i = 0; i < 10; i++)
            {
                GameObject routeMark = CreateBlock($"Метка пути к башне {i + 1}",
                    new Vector3(0f, 0.19f, 44f + i * 9f), new Vector3(4f, 0.04f, 0.65f),
                    cyan, tower, false, false);
                routeMark.GetComponent<Renderer>().material = GetMaterial("TowerRouteMark", cyan, true);
            }
            CreateBlock("Западный сегмент северной печати", new Vector3(-73.5f, 3f, 35f),
                new Vector3(131f, 6f, 2f), building, tower, true, true);
            CreateBlock("Восточный сегмент северной печати", new Vector3(73.5f, 3f, 35f),
                new Vector3(131f, 6f, 2f), building, tower, true, true);
            CreateCoreGate(new Vector3(0f, 2.5f, 35f), new Vector3(16f, 5f, 1.5f), tower);
            CreateStoryTrigger(new Vector3(0f, 1f, 29f), new Vector3(16f, 3f, 4f),
                "Башня — финальная цель. Северная печать требует 3 ядра. После её открытия двигайтесь по центральной дороге к Сердцу башни.",
                7f, tower);
            CreateWorldLabel("БАШНЯ НУЛЕВОЙ МИНУТЫ", new Vector3(0f, 5f, 47f),
                Quaternion.identity, 0.38f, cyan, tower);

            for (int i = 0; i < 9; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                CreateBlock($"Контрфорс {i}", new Vector3(side * 10f, 2.5f, 48f + i * 9f),
                    new Vector3(6f, 5f + (i % 3) * 2f, 5f), building, tower, true, true);
            }

            CreateLaser(new Vector3(0f, 1.1f, 68f), new Vector3(15f, 0.28f, 0.28f), 0.3f, tower);
            CreateLaser(new Vector3(0f, 1.8f, 86f), new Vector3(15f, 0.28f, 0.28f), 1.1f, tower);
            CreateLaser(new Vector3(0f, 1.1f, 104f), new Vector3(15f, 0.28f, 0.28f), 1.8f, tower);

            for (int i = 0; i < 9; i++)
            {
                CreateShard(new Vector3((i % 2 == 0 ? -3f : 3f), 1f, 48f + i * 8f), 1, tower);
            }
            CreateMedkit(new Vector3(0f, 1f, 94f), 35, tower);
            CreateCheckpoint("Подножие башни", new Vector3(-5f, 0.55f, 52f), Vector3.forward, tower);

            enemySpawns.Add((new Vector3(0f, 0f, 76f),
                new[] { new Vector3(-5f, 0f, 70f), new Vector3(5f, 0f, 84f) }, 2.9f, 20));
            enemySpawns.Add((new Vector3(0f, 0f, 111f),
                new[] { new Vector3(-5f, 0f, 105f), new Vector3(5f, 0f, 118f) }, 3f, 22));

            GameObject clock = CreateBlock("Сердце башни", new Vector3(0f, 3f, 132f), new Vector3(7f, 6f, 7f),
                cyan, tower, true, false);
            clock.GetComponent<Renderer>().material = GetMaterial("TowerHeart", cyan, true);
            clock.AddComponent<Goal>();
            Interactable goal = clock.AddComponent<Interactable>();
            goal.Configure(Interactable.InteractionType.Goal, "запустить часы");
            QuestMarker towerMarker = clock.AddComponent<QuestMarker>();
            towerMarker.Configure(QuestMarker.TargetKind.Tower, ZeroMinuteGame.District.Tower,
                "tower_goal", "БАШНЯ НУЛЕВОЙ МИНУТЫ", cyan);
            CreatePointLight(new Vector3(0f, 5f, 130f), cyan, 18f, 6f, tower);
            CreateStoryTrigger(new Vector3(0f, 1f, 122f), new Vector3(14f, 3f, 5f),
                "Последний участок соединяет всё изученное: ловушки, Смотрителей, ЭХО и управление ресурсом.", 4.5f, tower);
        }

        private void BuildSkyline()
        {
            Random.State previous = Random.state;
            Random.InitState(6007);
            for (int i = 0; i < 54; i++)
            {
                float angle = i / 54f * Mathf.PI * 2f;
                float radius = Random.Range(158f, 205f);
                Vector3 position = new Vector3(Mathf.Cos(angle) * radius, 8f, Mathf.Sin(angle) * radius);
                float height = Random.Range(12f, 38f);
                GameObject highRise = CreateBlock($"Дом-эхо {i}", position + Vector3.up * (height * 0.5f - 8f),
                    new Vector3(Random.Range(8f, 15f), height, Random.Range(8f, 15f)),
                    i % 7 == 0 ? new Color(0.04f, 0.2f, 0.25f) : building, root, false, true);
                AddHighRiseDetails(highRise, i);
            }
            Random.state = previous;
        }

        private void AddHighRiseDetails(GameObject highRise, int index)
        {
            Vector3 buildingScale = highRise.transform.localScale;

            GameObject roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "Технический этаж и крыша";
            roof.transform.SetParent(highRise.transform, false);
            roof.transform.localPosition = new Vector3(0f, 0.51f, 0f);
            roof.transform.localScale = new Vector3(1.04f, 0.035f, 1.04f);
            roof.GetComponent<Renderer>().material = art != null && art.roofMaterial != null
                ? art.roofMaterial
                : GetMaterial("HighRiseRoof", new Color(0.18f, 0.2f, 0.23f), false);
            roof.GetComponent<Collider>().enabled = false;

            GameObject serviceRoom = GameObject.CreatePrimitive(PrimitiveType.Cube);
            serviceRoom.name = "Надстройка лифтов";
            serviceRoom.transform.SetParent(highRise.transform, false);
            serviceRoom.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            serviceRoom.transform.localScale = new Vector3(0.3f, 0.09f, 0.25f);
            serviceRoom.GetComponent<Renderer>().material = art != null
                ? art.GetSurfaceMaterial(root, $"Дом-эхо {index + 100}")
                : GetMaterial("HighRiseService", building, false);
            serviceRoom.GetComponent<Collider>().enabled = false;

            GameObject antenna = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            antenna.name = "Антенна";
            antenna.transform.SetParent(highRise.transform, false);
            antenna.transform.localPosition = new Vector3(0f, 0.67f, 0f);
            antenna.transform.localScale = new Vector3(
                0.025f,
                Mathf.Clamp(2.5f / Mathf.Max(1f, buildingScale.y), 0.045f, 0.12f),
                0.025f);
            antenna.GetComponent<Renderer>().material =
                GetMaterial("Antenna", new Color(0.32f, 0.36f, 0.4f), true);
            antenna.GetComponent<Collider>().enabled = false;

            Light beacon = antenna.AddComponent<Light>();
            beacon.type = LightType.Point;
            beacon.range = 5f;
            beacon.intensity = index % 3 == 0 ? 2f : 0.7f;
            beacon.color = index % 3 == 0 ? red : cyan;
        }

        private void AddArtPass()
        {
            if (art == null) return;

            Transform decor = CreateGroup("Декоративный слой из ассетов проекта");

            SpawnPropSet(art.hubProps, decor, new[]
            {
                new PropPlacement(new Vector3(-18f, 0f, 18f), 0f, 5f),
                new PropPlacement(new Vector3(18f, 0f, 18f), 45f, 6f),
                new PropPlacement(new Vector3(-18f, 0f, -18f), 180f, 4f),
                new PropPlacement(new Vector3(18f, 0f, -18f), 225f, 5f)
            });

            SpawnPropSet(art.marketProps, decor, new[]
            {
                new PropPlacement(new Vector3(67f, 0f, 27f), 180f, 8f),
                new PropPlacement(new Vector3(85f, 0f, 27f), 180f, 7f),
                new PropPlacement(new Vector3(105f, 0f, 27f), 180f, 8f),
                new PropPlacement(new Vector3(69f, 0f, -27f), 0f, 6f),
                new PropPlacement(new Vector3(91f, 0f, -27f), 0f, 8f),
                new PropPlacement(new Vector3(110f, 0f, -27f), 0f, 7f)
            });

            SpawnPropSet(art.archiveProps, decor, new[]
            {
                new PropPlacement(new Vector3(-67f, 0f, 29f), 180f, 6f),
                new PropPlacement(new Vector3(-82f, 0f, 29f), 180f, 7f),
                new PropPlacement(new Vector3(-99f, 0f, 29f), 180f, 6f),
                new PropPlacement(new Vector3(-116f, 0f, 29f), 180f, 7f),
                new PropPlacement(new Vector3(-68f, 0f, -29f), 0f, 6f),
                new PropPlacement(new Vector3(-113f, 0f, -29f), 0f, 7f)
            });

            SpawnPropSet(art.foundryProps, decor, new[]
            {
                new PropPlacement(new Vector3(-30f, 0f, -73f), 90f, 6f),
                new PropPlacement(new Vector3(30f, 0f, -82f), -90f, 7f),
                new PropPlacement(new Vector3(-30f, 0f, -101f), 90f, 7f),
                new PropPlacement(new Vector3(30f, 0f, -111f), -90f, 6f),
                new PropPlacement(new Vector3(-30f, 0f, -126f), 90f, 7f),
                new PropPlacement(new Vector3(30f, 0f, -130f), -90f, 6f)
            });

            SpawnPropSet(art.towerProps, decor, new[]
            {
                new PropPlacement(new Vector3(-21f, 0f, 45f), 25f, 7f),
                new PropPlacement(new Vector3(21f, 0f, 58f), -25f, 8f),
                new PropPlacement(new Vector3(-21f, 0f, 76f), 20f, 8f),
                new PropPlacement(new Vector3(21f, 0f, 94f), -20f, 9f),
                new PropPlacement(new Vector3(-21f, 0f, 113f), 15f, 10f),
                new PropPlacement(new Vector3(21f, 0f, 126f), -15f, 9f)
            });
        }

        private void SpawnPropSet(GameObject[] prefabs, Transform parent, PropPlacement[] placements)
        {
            if (prefabs == null || prefabs.Length == 0) return;

            for (int i = 0; i < placements.Length; i++)
            {
                GameObject prefab = prefabs[i % prefabs.Length];
                if (prefab == null) continue;
                SpawnProp(prefab, placements[i], parent);
            }
        }

        private static void SpawnProp(GameObject prefab, PropPlacement placement, Transform parent)
        {
            GameObject instance = Object.Instantiate(prefab, placement.position,
                Quaternion.Euler(0f, placement.yaw, 0f), parent);
            instance.name = $"Декор — {prefab.name}";

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            float height = Mathf.Max(0.01f, bounds.size.y);
            float factor = placement.targetHeight / height;
            instance.transform.localScale *= factor;

            bounds = instance.GetComponentsInChildren<Renderer>()[0].bounds;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                bounds.Encapsulate(renderer.bounds);
            }
            instance.transform.position += Vector3.up * (placement.position.y - bounds.min.y);

            Collider[] colliders = instance.GetComponentsInChildren<Collider>();
            if (colliders.Length == 0)
            {
                BoxCollider collider = instance.AddComponent<BoxCollider>();
                Bounds localBounds = new Bounds(instance.transform.InverseTransformPoint(bounds.center), Vector3.zero);
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    Vector3 localMin = instance.transform.InverseTransformPoint(renderer.bounds.min);
                    Vector3 localMax = instance.transform.InverseTransformPoint(renderer.bounds.max);
                    localBounds.Encapsulate(localMin);
                    localBounds.Encapsulate(localMax);
                }
                collider.center = localBounds.center;
                collider.size = localBounds.size;
            }
        }

        private readonly struct PropPlacement
        {
            public readonly Vector3 position;
            public readonly float yaw;
            public readonly float targetHeight;

            public PropPlacement(Vector3 position, float yaw, float targetHeight)
            {
                this.position = position;
                this.yaw = yaw;
                this.targetHeight = targetHeight;
            }
        }

        public void SpawnEnemies()
        {
            Transform enemies = CreateGroup("Смотрители");
            int index = 0;
            foreach ((Vector3 position, Vector3[] patrol, float speed, int damage) spawn in enemySpawns)
            {
                GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                enemy.name = $"Смотритель {++index:00}";
                enemy.transform.SetParent(enemies, false);
                enemy.transform.position = spawn.position + Vector3.up;
                enemy.transform.localScale = new Vector3(0.75f, 1f, 0.75f);
                enemy.GetComponent<Renderer>().material = art != null && art.enemyBodyMaterial != null
                    ? art.enemyBodyMaterial
                    : GetMaterial("Enemy", new Color(0.72f, 0.06f, 0.17f), true);
                NavMeshAgent agent = enemy.AddComponent<NavMeshAgent>();
                agent.radius = 0.38f;
                agent.height = 1.8f;
                agent.baseOffset = 0f;
                EnemyAI ai = enemy.AddComponent<EnemyAI>();

                Transform[] points = new Transform[spawn.patrol.Length];
                for (int p = 0; p < points.Length; p++)
                {
                    GameObject point = new GameObject($"{enemy.name} — маршрут {p + 1}");
                    point.transform.SetParent(enemies, false);
                    point.transform.position = spawn.patrol[p];
                    points[p] = point.transform;
                }
                ai.Configure(points, spawn.speed, spawn.damage);

                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = "Красный глаз";
                eye.transform.SetParent(enemy.transform, false);
                eye.transform.localPosition = new Vector3(0f, 0.45f, 0.5f);
                eye.transform.localScale = Vector3.one * 0.18f;
                eye.GetComponent<Collider>().enabled = false;
                eye.GetComponent<Renderer>().material = GetMaterial("EnemyEye", red, true);
                Light eyeLight = eye.AddComponent<Light>();
                eyeLight.type = LightType.Point;
                eyeLight.range = 3f;
                eyeLight.intensity = 1.5f;
                eyeLight.color = red;
            }
        }

        private void CreateDistrictVault(ZeroMinuteGame.District districtType, Vector3 gatePosition,
            Vector3 gateScale, Vector3 corePosition, string coreId, Transform parent, Color color)
        {
            GameObject gate = CreateBlock($"{ZeroMinuteGame.DistrictName(districtType)} — печать",
                gatePosition, gateScale, color, parent, true, false);
            gate.GetComponent<Renderer>().material = art != null && art.districtGateMaterial != null
                ? art.districtGateMaterial
                : GetMaterial($"Gate_{districtType}", color, true);
            DistrictGate districtGate = gate.AddComponent<DistrictGate>();
            districtGate.Configure(districtType, 2);
            CreateCore(corePosition, coreId, districtType, color, parent);
        }

        private void CreateCoreGate(Vector3 position, Vector3 scale, Transform parent)
        {
            GameObject gate = CreateBlock("Печать трёх ядер", position, scale, cyan, parent, true, false);
            gate.GetComponent<Renderer>().material = art != null && art.towerGateMaterial != null
                ? art.towerGateMaterial
                : GetMaterial("CoreGate", cyan, true);
            DistrictGate component = gate.AddComponent<DistrictGate>();
            component.ConfigureCoreGate(3);
        }

        private GameObject CreateAnchor(string name, Vector3 position, Quaternion rotation,
            ZeroMinuteGame.District district, string id, Transform parent)
        {
            GameObject anchor = CreateConsole(name, position, rotation, Interactable.InteractionType.Anchor,
                "синхронизировать якорь", id, district, string.Empty, parent);
            Color markerColor = district switch
            {
                ZeroMinuteGame.District.Market => amber,
                ZeroMinuteGame.District.Foundry => red,
                _ => cyan
            };
            QuestMarker marker = anchor.AddComponent<QuestMarker>();
            marker.Configure(QuestMarker.TargetKind.Anchor, district, id,
                $"{ZeroMinuteGame.DistrictName(district).ToUpper()} — ЯКОРЬ {id}", markerColor);
            return anchor;
        }

        private GameObject CreateConsole(string name, Vector3 position, Quaternion rotation,
            Interactable.InteractionType type, string prompt, string id,
            ZeroMinuteGame.District district, string lore, Transform parent)
        {
            GameObject console = CreateBlock(name, position, new Vector3(1.2f, 2.2f, 1.2f),
                new Color(0.12f, 0.22f, 0.26f), parent, true, false);
            console.transform.rotation = rotation;
            console.GetComponent<Renderer>().material = art != null && art.terminalBodyMaterial != null
                ? art.terminalBodyMaterial
                : GetMaterial($"Console_{type}", new Color(0.18f, 0.23f, 0.28f), false);

            GameObject screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "Экран терминала";
            screen.transform.SetParent(console.transform, false);
            screen.transform.localPosition = new Vector3(0f, 0.18f, 0.506f);
            screen.transform.localRotation = Quaternion.identity;
            screen.transform.localScale = new Vector3(0.72f, 0.42f, 1f);
            screen.GetComponent<Collider>().enabled = false;
            screen.GetComponent<Renderer>().material = art != null && art.terminalScreenMaterial != null
                ? art.terminalScreenMaterial
                : GetMaterial($"ConsoleScreen_{type}", cyan, true);

            for (int i = 0; i < 3; i++)
            {
                GameObject button = GameObject.CreatePrimitive(PrimitiveType.Cube);
                button.name = "Кнопка терминала";
                button.transform.SetParent(console.transform, false);
                button.transform.localPosition = new Vector3(-0.28f + i * 0.28f, -0.32f, 0.53f);
                button.transform.localScale = new Vector3(0.12f, 0.08f, 0.05f);
                button.GetComponent<Collider>().enabled = false;
                button.GetComponent<Renderer>().material =
                    GetMaterial($"ConsoleButton_{i}", i == 1 ? amber : cyan, true);
            }
            Interactable interactable = console.AddComponent<Interactable>();
            interactable.Configure(type, prompt, id, district, lore);
            CreatePointLight(position + Vector3.up * 1.2f, cyan, 5f, 1.5f, parent);
            return console;
        }

        private void CreateCheckpoint(string name, Vector3 position, Vector3 forward, Transform parent)
        {
            GameObject checkpoint = CreateBlock($"Чекпоинт — {name}", position, new Vector3(2.2f, 1.1f, 0.45f),
                amber, parent, true, false);
            checkpoint.transform.forward = forward;
            BoxCollider collider = checkpoint.GetComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = new Vector3(3f, 4f, 3f);
            Checkpoint component = checkpoint.AddComponent<Checkpoint>();
            component.Configure(name);
            checkpoint.GetComponent<Renderer>().material = art != null && art.checkpointMaterial != null
                ? art.checkpointMaterial
                : GetMaterial($"Checkpoint_{name}", amber, true);
        }

        private void CreateShard(Vector3 position, int value, Transform parent)
        {
            GameObject prefab = art != null ? art.GetShardPrefab(shardIndex) : null;
            GameObject shard = prefab != null
                ? Object.Instantiate(prefab, parent)
                : GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shard.name = $"Осколок времени {++shardIndex:00}";
            if (shard.transform.parent != parent) shard.transform.SetParent(parent, false);
            shard.transform.position = position;
            shard.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            shard.transform.localScale = prefab != null ? Vector3.one * 0.65f : new Vector3(0.34f, 0.08f, 0.34f);

            foreach (Collider existing in shard.GetComponentsInChildren<Collider>())
            {
                existing.enabled = false;
            }

            if (prefab == null)
            {
                shard.GetComponent<Renderer>().material = GetMaterial("Shard", amber, true);
            }

            SphereCollider collider = shard.AddComponent<SphereCollider>();
            collider.radius = 0.65f;
            collider.isTrigger = true;
            Pickup pickup = shard.AddComponent<Pickup>();
            pickup.Configure(Pickup.PickupType.TimeShard, value, $"shard_{shardIndex:00}");
        }

        private GameObject CreateCore(Vector3 position, string id, ZeroMinuteGame.District district,
            Color color, Transform parent)
        {
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = $"Ядро часов — {id}";
            core.transform.SetParent(parent, false);
            core.transform.position = position;
            core.transform.localScale = Vector3.one * 1.35f;
            core.GetComponent<Renderer>().material = GetMaterial($"Core_{id}", color, true);
            core.GetComponent<Collider>().isTrigger = true;
            Pickup pickup = core.AddComponent<Pickup>();
            pickup.Configure(Pickup.PickupType.ClockCore, 1, id);
            QuestMarker marker = core.AddComponent<QuestMarker>();
            marker.Configure(QuestMarker.TargetKind.Core, district, id,
                $"{ZeroMinuteGame.DistrictName(district).ToUpper()} — ЯДРО ОТКРЫТО", color);
            CreatePointLight(position + Vector3.up, color, 9f, 4f, parent);
            return core;
        }

        private void CreateMedkit(Vector3 position, int amount, Transform parent)
        {
            GameObject medkit = GameObject.CreatePrimitive(PrimitiveType.Cube);
            medkit.name = "Стабилизатор отпечатка";
            medkit.transform.SetParent(parent, false);
            medkit.transform.position = position;
            medkit.transform.localScale = Vector3.one * 0.65f;
            medkit.GetComponent<Renderer>().material = art != null && art.medkitMaterial != null
                ? art.medkitMaterial
                : GetMaterial("Medkit", new Color(0.16f, 1f, 0.48f), true);
            medkit.GetComponent<Collider>().isTrigger = true;
            Pickup pickup = medkit.AddComponent<Pickup>();
            pickup.Configure(Pickup.PickupType.Medkit, amount, $"med_{shardIndex}_{position.x}_{position.z}");
        }

        private void CreateLaser(Vector3 position, Vector3 scale, float offset, Transform parent)
        {
            GameObject laser = new GameObject("Темпоральный лазер");
            laser.transform.SetParent(parent, false);
            laser.transform.position = position;

            BoxCollider collider = laser.AddComponent<BoxCollider>();
            collider.size = new Vector3(scale.x, Mathf.Max(0.5f, scale.y * 2.2f), Mathf.Max(0.5f, scale.z * 2.2f));
            collider.isTrigger = true;

            LineRenderer glow = CreateLaserLine(laser.transform, "Объёмное свечение", scale.x,
                0.48f, new Color(1f, 0.01f, 0.04f, 0.42f), -1);
            LineRenderer core = CreateLaserLine(laser.transform, "Белое ядро луча", scale.x,
                0.11f, new Color(1f, 0.82f, 0.82f, 1f), 0);

            Renderer[] emitters = new Renderer[2];
            Light[] lights = new Light[2];
            ParticleSystem[] sparks = new ParticleSystem[2];
            for (int side = 0; side < 2; side++)
            {
                float direction = side == 0 ? -1f : 1f;
                Vector3 localPosition = Vector3.right * (scale.x * 0.5f + 0.35f) * direction;

                GameObject emitter = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                emitter.name = side == 0 ? "Левый излучатель" : "Правый излучатель";
                emitter.transform.SetParent(laser.transform, false);
                emitter.transform.localPosition = localPosition;
                emitter.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                emitter.transform.localScale = new Vector3(0.48f, 0.42f, 0.48f);
                emitter.GetComponent<Collider>().enabled = false;
                emitters[side] = emitter.GetComponent<Renderer>();
                emitters[side].material = GetMaterial($"LaserEmitter_{side}", red, true);

                GameObject lens = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                lens.name = "Линза излучателя";
                lens.transform.SetParent(emitter.transform, false);
                lens.transform.localPosition = Vector3.up * (direction * -0.55f);
                lens.transform.localScale = new Vector3(0.42f, 0.12f, 0.42f);
                lens.GetComponent<Collider>().enabled = false;
                lens.GetComponent<Renderer>().material = GetMaterial($"LaserLens_{side}",
                    new Color(1f, 0.35f, 0.08f), true);

                Light light = emitter.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 5f;
                light.intensity = 5f;
                light.color = red;
                lights[side] = light;

                ParticleSystem spark = emitter.AddComponent<ParticleSystem>();
                ParticleSystem.MainModule main = spark.main;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.8f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.07f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                ParticleSystem.EmissionModule emission = spark.emission;
                emission.rateOverTime = 20f;
                ParticleSystem.ShapeModule shape = spark.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.18f;
                sparks[side] = spark;
            }

            Trap trap = laser.AddComponent<Trap>();
            trap.Configure(24, 1.65f, 0.75f, 1.75f, offset);
            trap.ConfigureVisuals(core, glow, emitters, lights, sparks);
        }

        private LineRenderer CreateLaserLine(
            Transform parent,
            string name,
            float length,
            float width,
            Color color,
            int sortingOrder)
        {
            GameObject lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = 2;
            line.SetPosition(0, Vector3.left * length * 0.5f);
            line.SetPosition(1, Vector3.right * length * 0.5f);
            line.numCapVertices = 8;
            line.numCornerVertices = 4;
            line.widthMultiplier = width;
            line.startColor = color;
            line.endColor = color;
            line.sortingOrder = sortingOrder;
            Shader shader = Shader.Find("Sprites/Default")
                            ?? Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Universal Render Pipeline/Lit");
            line.material = new Material(shader);
            return line;
        }

        private void CreatePhaseBarrier(string name, Vector3 position, Vector3 scale, bool echo, Transform parent)
        {
            Color color = echo ? cyan : new Color(0.72f, 0.76f, 0.82f);
            GameObject barrier = CreateBlock(name, position, scale, color, parent, true, false);
            Material phaseMaterial = echo
                ? art != null ? art.echoBarrierMaterial : null
                : art != null ? art.presentBarrierMaterial : null;
            barrier.GetComponent<Renderer>().material = phaseMaterial != null
                ? phaseMaterial
                : GetMaterial(echo ? "EchoBarrier" : "PresentBarrier", color, true);
            PhaseObject phaseObject = barrier.AddComponent<PhaseObject>();
            phaseObject.Configure(echo);
        }

        private void CreateStoryTrigger(Vector3 position, Vector3 size, string message, float duration, Transform parent)
        {
            GameObject triggerObject = new GameObject("Нарративный триггер");
            triggerObject.transform.SetParent(parent, false);
            triggerObject.transform.position = position;
            BoxCollider collider = triggerObject.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = size;
            StoryTrigger trigger = triggerObject.AddComponent<StoryTrigger>();
            trigger.Configure(message, duration);
        }

        private void BuildRoadLights(Vector3 start, Vector3 direction, int count, float spacing, Transform parent, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 position = start + direction.normalized * spacing * i;
                Vector3 side = Vector3.Cross(Vector3.up, direction.normalized) * 6f;
                CreateLamp(position + side, color, parent);
                CreateLamp(position - side, color, parent);
            }
        }

        private void CreateLamp(Vector3 position, Color color, Transform parent)
        {
            CreateBlock("Фонарь", position + Vector3.up * 1.9f, new Vector3(0.18f, 3.8f, 0.18f),
                new Color(0.08f, 0.1f, 0.13f), parent, true, true);
            CreatePointLight(position + Vector3.up * 3.7f, color, 8f, 2.2f, parent);
        }

        private void CreatePointLight(Vector3 position, Color color, float range, float intensity, Transform parent)
        {
            GameObject lightObject = new GameObject("Световой ориентир", typeof(Light));
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.position = position;
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = color;
        }

        private void CreateRing(Vector3 center, float radius, int segments, Transform parent, Color color)
        {
            for (int i = 0; i < segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                Vector3 pos = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                GameObject marker = CreateBlock("Метка циферблата", pos, new Vector3(0.45f, 0.12f, 1.8f),
                    color, parent, true, false);
                marker.transform.rotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
                marker.GetComponent<Renderer>().material = art != null && art.clockMarkerMaterial != null
                    ? art.clockMarkerMaterial
                    : GetMaterial("ClockMark", color, true);
            }
        }

        private void CreateWorldLabel(string text, Vector3 position, Quaternion rotation, float scale, Color color, Transform parent)
        {
            GameObject labelObject = new GameObject($"Вывеска — {text}", typeof(TextMesh));
            labelObject.transform.SetParent(parent, false);
            labelObject.transform.position = position;
            labelObject.transform.rotation = rotation;
            labelObject.transform.localScale = Vector3.one * scale;
            TextMesh mesh = labelObject.GetComponent<TextMesh>();
            mesh.text = text;
            mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.fontSize = 58;
            mesh.characterSize = 0.25f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
        }

        private GameObject CreateBlock(string name, Vector3 position, Vector3 scale, Color color, Transform parent,
            bool collider, bool isStatic)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.position = position;
            block.transform.localScale = scale;
            Material textured = art != null ? art.GetSurfaceMaterial(parent, name) : null;
            block.GetComponent<Renderer>().material = textured != null
                ? textured
                : GetMaterial(ColorUtility.ToHtmlStringRGB(color), color, false);
            Collider ownCollider = block.GetComponent<Collider>();
            ownCollider.enabled = collider;
            block.isStatic = isStatic;
            return block;
        }

        private Material GetMaterial(string key, Color color, bool emission)
        {
            if (materials.TryGetValue(key, out Material existing)) return existing;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Sprites/Default");
            Material material = new Material(shader)
            {
                name = $"ZM_{key}",
                color = color
            };
            material.SetFloat("_Smoothness", 0.32f);
            material.SetFloat("_Metallic", emission ? 0.35f : 0.05f);
            if (emission)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 2.8f);
            }
            materials[key] = material;
            return material;
        }

        private Transform CreateGroup(string name)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(root, false);
            return group.transform;
        }
    }
}
