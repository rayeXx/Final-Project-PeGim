using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuarantineBreach
{
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        SafehouseUI,
        DocumentUI,
        Dead
    }

    /// <summary>
    /// Coordinates game state, active save slot, checkpoint snapshots, and scene transitions (PRD 19.2).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState CurrentState { get; private set; } = GameState.Playing;
        public SaveData ActiveCheckpointData { get; private set; }
        public int ActiveSlotIndex { get; private set; } = 1;

        private readonly HashSet<string> _sessionCollectedItems = new HashSet<string>();
        private readonly HashSet<string> _sessionUnlockedDoors = new HashSet<string>();
        private readonly HashSet<string> _sessionCompletedPuzzles = new HashSet<string>();
        private readonly HashSet<string> _sessionActivatedGenerators = new HashSet<string>();
        private readonly HashSet<string> _sessionDefeatedEnemies = new HashSet<string>();

        private string _sessionObjective = "";
        private float _sessionPlayTime = 0f;
        private bool _pendingRestoreFromCheckpoint = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;

            if (GetComponent<AudioManager>() == null)
            {
                gameObject.AddComponent<AudioManager>();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
            }
        }

        private void Update()
        {
            if (CurrentState == GameState.Playing)
            {
                _sessionPlayTime += Time.deltaTime;
            }
        }

        public void StartNewGame(int slotIndex)
        {
            ActiveSlotIndex = Mathf.Clamp(slotIndex, 1, SaveSystem.MaxSlots);
            ActiveCheckpointData = SaveData.CreateNewGameData(ActiveSlotIndex);
            SaveSystem.SaveSlot(ActiveSlotIndex, ActiveCheckpointData);

            ResetSessionTrackingFromCheckpoint();
            _pendingRestoreFromCheckpoint = true;
            Time.timeScale = 1f;
            CurrentState = GameState.Playing;
            SceneManager.LoadScene(ActiveCheckpointData.chapter);
        }

        public bool LoadGameFromSlot(int slotIndex)
        {
            SaveData loaded = SaveSystem.LoadSlot(slotIndex);
            if (loaded == null || !loaded.isValid) return false;

            ActiveSlotIndex = slotIndex;
            ActiveCheckpointData = loaded.Clone();
            ResetSessionTrackingFromCheckpoint();
            _pendingRestoreFromCheckpoint = true;
            Time.timeScale = 1f;
            CurrentState = GameState.Playing;
            SceneManager.LoadScene(ActiveCheckpointData.chapter);
            return true;
        }

        public bool ContinueLastGame()
        {
            int lastSlot = SaveSystem.GetLastValidSlot();
            if (lastSlot == -1) return false;
            return LoadGameFromSlot(lastSlot);
        }

        public void SetState(GameState newState)
        {
            CurrentState = newState;
            Time.timeScale = (newState == GameState.Paused || newState == GameState.SafehouseUI || newState == GameState.DocumentUI) ? 0f : 1f;
        }

        public void SetObjective(string objectiveText)
        {
            _sessionObjective = objectiveText;
            HUDController.Instance?.SetObjective(objectiveText);
        }

        public void RegisterCollectedItem(string itemId)
        {
            if (!string.IsNullOrEmpty(itemId)) _sessionCollectedItems.Add(itemId);
        }

        public void RegisterUnlockedDoor(string doorId)
        {
            if (!string.IsNullOrEmpty(doorId)) _sessionUnlockedDoors.Add(doorId);
        }

        public void RegisterCompletedPuzzle(string puzzleId)
        {
            if (!string.IsNullOrEmpty(puzzleId)) _sessionCompletedPuzzles.Add(puzzleId);
        }

        public void RegisterActivatedGenerator(string generatorId)
        {
            if (!string.IsNullOrEmpty(generatorId)) _sessionActivatedGenerators.Add(generatorId);
        }

        public void RegisterDefeatedEnemy(string enemyId)
        {
            if (!string.IsNullOrEmpty(enemyId)) _sessionDefeatedEnemies.Add(enemyId);
        }

        public bool IsItemCollected(string itemId) => _sessionCollectedItems.Contains(itemId);
        public bool IsDoorUnlocked(string doorId) => _sessionUnlockedDoors.Contains(doorId);
        public bool IsGeneratorActivated(string genId) => _sessionActivatedGenerators.Contains(genId);
        public bool IsEnemyDefeated(string enemyId) => _sessionDefeatedEnemies.Contains(enemyId);

        /// <summary>
        /// Captures a full Checkpoint Snapshot and persists it to the active save slot (PRD 15.2 & 19.6).
        /// </summary>
        public void SaveCheckpoint(string checkpointId, Vector3 respawnPosition)
        {
            if (ActiveCheckpointData == null)
            {
                ActiveCheckpointData = SaveData.CreateNewGameData(ActiveSlotIndex);
            }

            PlayerHealth health = FindFirstObjectByType<PlayerHealth>();
            PlayerInventory inv = FindFirstObjectByType<PlayerInventory>();
            PlayerCombat combat = FindFirstObjectByType<PlayerCombat>();

            SaveData snapshot = ActiveCheckpointData.Clone();
            snapshot.slotIndex = ActiveSlotIndex;
            snapshot.chapter = SceneManager.GetActiveScene().name;
            snapshot.checkpointID = checkpointId;
            snapshot.checkpointPosition = respawnPosition;
            snapshot.playTimeSeconds = _sessionPlayTime;
            snapshot.currentObjective = string.IsNullOrEmpty(_sessionObjective) ? snapshot.currentObjective : _sessionObjective;

            if (health != null)
            {
                snapshot.playerHealth = health.CurrentHealth;
                snapshot.maxPlayerHealth = health.BaseMaxHealth;
            }

            if (inv != null)
            {
                inv.WriteToSaveData(snapshot);
            }

            if (combat != null)
            {
                combat.WriteToSaveData(snapshot);
            }

            snapshot.collectedItems = new List<string>(_sessionCollectedItems);
            snapshot.unlockedDoors = new List<string>(_sessionUnlockedDoors);
            snapshot.completedPuzzles = new List<string>(_sessionCompletedPuzzles);
            snapshot.activatedGenerators = new List<string>(_sessionActivatedGenerators);
            snapshot.defeatedEnemies = new List<string>(_sessionDefeatedEnemies);

            ActiveCheckpointData = snapshot;
            SaveSystem.SaveSlot(ActiveSlotIndex, ActiveCheckpointData);
            HUDController.Instance?.ShowToast($"Checkpoint Saved: {checkpointId}");
        }

        public void HandlePlayerDeath()
        {
            if (CurrentState == GameState.Dead) return;
            CurrentState = GameState.Dead;
            StartCoroutine(RespawnRoutine());
        }

        public void RestartFromCheckpoint()
        {
            if (ActiveCheckpointData == null)
            {
                ActiveCheckpointData = SaveData.CreateNewGameData(ActiveSlotIndex);
            }

            ResetSessionTrackingFromCheckpoint();
            _pendingRestoreFromCheckpoint = true;
            Time.timeScale = 1f;
            CurrentState = GameState.Playing;
            SceneManager.LoadScene(ActiveCheckpointData.chapter);
        }

        public void TransitionToChapter(string nextSceneName, Vector3 spawnPosition, string newObjective)
        {
            SaveCheckpoint("ChapterEnd", spawnPosition);
            ActiveCheckpointData.chapter = nextSceneName;
            ActiveCheckpointData.checkpointID = "Start";
            ActiveCheckpointData.checkpointPosition = spawnPosition;
            ActiveCheckpointData.currentObjective = newObjective;
            SaveSystem.SaveSlot(ActiveSlotIndex, ActiveCheckpointData);

            ResetSessionTrackingFromCheckpoint();
            _pendingRestoreFromCheckpoint = true;
            Time.timeScale = 1f;
            CurrentState = GameState.Playing;
            SceneManager.LoadScene(nextSceneName);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            CurrentState = GameState.MainMenu;
            SceneManager.LoadScene("MainMenu");
        }

        private IEnumerator RespawnRoutine()
        {
            HUDController.Instance?.ShowDeathScreen(true);
            yield return new WaitForSecondsRealtime(1.8f);
            RestartFromCheckpoint();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "MainMenu")
            {
                CurrentState = GameState.MainMenu;
                Time.timeScale = 1f;
                return;
            }

            // If scene launched directly from Editor without MainMenu, bootstrap default data.
            if (ActiveCheckpointData == null)
            {
                ActiveCheckpointData = SaveData.CreateNewGameData(ActiveSlotIndex);
                ActiveCheckpointData.chapter = scene.name;
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null)
                {
                    ActiveCheckpointData.checkpointPosition = playerObj.transform.position;
                }
                ResetSessionTrackingFromCheckpoint();
                _pendingRestoreFromCheckpoint = true;
            }

            if (_pendingRestoreFromCheckpoint)
            {
                _pendingRestoreFromCheckpoint = false;
                ApplyCheckpointToScene();
            }

            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
        }

        private void ResetSessionTrackingFromCheckpoint()
        {
            _sessionCollectedItems.Clear();
            _sessionUnlockedDoors.Clear();
            _sessionCompletedPuzzles.Clear();
            _sessionActivatedGenerators.Clear();
            _sessionDefeatedEnemies.Clear();

            if (ActiveCheckpointData == null) return;

            foreach (string id in ActiveCheckpointData.collectedItems) _sessionCollectedItems.Add(id);
            foreach (string id in ActiveCheckpointData.unlockedDoors) _sessionUnlockedDoors.Add(id);
            foreach (string id in ActiveCheckpointData.completedPuzzles) _sessionCompletedPuzzles.Add(id);
            foreach (string id in ActiveCheckpointData.activatedGenerators) _sessionActivatedGenerators.Add(id);
            foreach (string id in ActiveCheckpointData.defeatedEnemies) _sessionDefeatedEnemies.Add(id);
            _sessionObjective = ActiveCheckpointData.currentObjective;
            _sessionPlayTime = ActiveCheckpointData.playTimeSeconds;
        }

        private void ApplyCheckpointToScene()
        {
            if (ActiveCheckpointData == null) return;

            PlayerInventory inv = FindFirstObjectByType<PlayerInventory>();
            PlayerHealth health = FindFirstObjectByType<PlayerHealth>();
            PlayerCombat combat = FindFirstObjectByType<PlayerCombat>();
            PlayerController controller = FindFirstObjectByType<PlayerController>();

            if (inv != null) inv.LoadFromSaveData(ActiveCheckpointData);
            if (health != null) health.LoadFromSaveData(ActiveCheckpointData);
            if (combat != null) combat.LoadFromSaveData(ActiveCheckpointData);

            if (controller != null && ActiveCheckpointData.checkpointPosition != Vector3.zero)
            {
                controller.TeleportTo(ActiveCheckpointData.checkpointPosition);
            }

            foreach (var pickup in FindObjectsByType<LootPickup>(FindObjectsSortMode.None))
            {
                pickup.SyncWithCheckpoint();
            }

            foreach (var container in FindObjectsByType<LootContainer>(FindObjectsSortMode.None))
            {
                container.SyncWithCheckpoint();
            }

            foreach (var door in FindObjectsByType<DoorInteractable>(FindObjectsSortMode.None))
            {
                door.SyncWithCheckpoint();
            }

            foreach (var gen in FindObjectsByType<GeneratorCheckpoint>(FindObjectsSortMode.None))
            {
                gen.SyncWithCheckpoint();
            }

            foreach (var enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                enemy.SyncWithCheckpoint();
            }

            HUDController.Instance?.ShowDeathScreen(false);
            HUDController.Instance?.SetObjective(_sessionObjective);
            HUDController.Instance?.RefreshAll();
        }
    }
}
