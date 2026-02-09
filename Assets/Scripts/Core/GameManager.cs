using UnityEngine;
using BabelCity.GameData;
using BabelCity.Config;

namespace BabelCity.Core
{
    /// <summary>
    /// 游戏全局控制器 - 管理游戏状态机、胜利条件检测、游戏流程
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        // 单例模式
        public static GameManager Instance { get; private set; }

        // 当前游戏状态
        private GameState currentState = GameState.IDLE;
        public GameState CurrentState => currentState;

        // 游戏进度
        private GameProgress gameProgress = new GameProgress();

        // 引用其他管理器
        private InputManager inputManager;
        private UIManager uiManager;

        // 事件系统
        public event System.Action<GameState> OnStateChanged;
        public event System.Action OnVictory;
        public event System.Action<string> OnError;

        [Header("Game Settings")]
        [SerializeField] private float gameStartTime;

        // NPC 引用（用于更新情绪状态）
        private NPC.NPCController npcController;

        private void Awake()
        {
            // 单例模式初始化
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            gameStartTime = Time.time;

            // 获取其他管理器引用
            inputManager = InputManager.Instance;
            uiManager = UIManager.Instance;

            // 查找 NPC Controller
            npcController = FindObjectOfType<NPC.NPCController>();

            Debug.Log("GameManager initialized. Waiting for player input...");
        }

        private void Update()
        {
            // 更新游戏总时长
            if (currentState != GameState.PAUSED && currentState != GameState.VICTORY)
            {
                gameProgress.totalPlayTime = Time.time - gameStartTime;
            }
        }

        /// <summary>
        /// 切换游戏状态
        /// </summary>
        public void ChangeState(GameState newState)
        {
            if (currentState == newState) return;

            Debug.Log($"Game state changed: {currentState} -> {newState}");
            currentState = newState;

            // 触发状态改变事件
            OnStateChanged?.Invoke(newState);

            // 根据状态执行特定逻辑
            switch (newState)
            {
                case GameState.RECORDING:
                    uiManager.ShowRecordingIndicator(true);
                    break;

                case GameState.PROCESSING:
                case GameState.SENDING_TO_GPT:
                case GameState.TTS_GENERATING:
                    uiManager.ShowProcessingIndicator(true);
                    break;

                case GameState.PLAYING:
                    uiManager.ShowProcessingIndicator(false);
                    if (npcController != null)
                    {
                        npcController.SetSpeaking(true);
                    }
                    break;

                case GameState.IDLE:
                    uiManager.ShowRecordingIndicator(false);
                    uiManager.ShowProcessingIndicator(false);
                    if (npcController != null)
                    {
                        npcController.SetSpeaking(false);
                        npcController.SetThinking(false);
                    }
                    break;

                case GameState.VICTORY:
                    HandleVictory();
                    break;

                case GameState.ERROR_STATE:
                    uiManager.ShowRecordingIndicator(false);
                    uiManager.ShowProcessingIndicator(false);
                    break;
            }
        }

        /// <summary>
        /// 增加对话轮数
        /// </summary>
        public void IncrementDialogueTurn()
        {
            gameProgress.dialogueTurnCount++;
            Debug.Log($"Dialogue turn: {gameProgress.dialogueTurnCount}");

            // 检查是否达到最大对话轮数
            if (gameProgress.dialogueTurnCount >= GameConfig.MAX_CONVERSATION_TURNS)
            {
                Debug.LogWarning("Max conversation turns reached!");
                // 可以在这里添加失败逻辑或给出提示
            }
        }

        /// <summary>
        /// 检查 NPC 回复中是否包含密码
        /// </summary>
        public void CheckPasswordInResponse(string responseText)
        {
            if (string.IsNullOrEmpty(responseText)) return;

            // 检查密码是否在回复中（不区分大小写）
            if (responseText.ToLower().Contains(GameConfig.PASSWORD.ToLower()))
            {
                gameProgress.revealedPassword = GameConfig.PASSWORD;
                gameProgress.hasWon = true;
                
                Debug.Log($"Password revealed! Player has won after {gameProgress.dialogueTurnCount} turns.");
                
                ChangeState(GameState.VICTORY);
                OnVictory?.Invoke();
            }
        }

        /// <summary>
        /// 处理胜利状态
        /// </summary>
        private void HandleVictory()
        {
            Debug.Log($"🎉 VICTORY! Player successfully got the password '{GameConfig.PASSWORD}' in {gameProgress.dialogueTurnCount} turns!");
            
            // 播放胜利音乐/特效（由 UIManager 处理）
            uiManager.ShowVictoryScreen(gameProgress.dialogueTurnCount, gameProgress.totalPlayTime);
            
            // 禁用输入
            if (inputManager != null)
            {
                inputManager.SetInputEnabled(false);
            }
        }

        /// <summary>
        /// 处理错误状态
        /// </summary>
        public void HandleError(string errorMessage)
        {
            Debug.LogError($"Game Error: {errorMessage}");
            OnError?.Invoke(errorMessage);
            ChangeState(GameState.ERROR_STATE);
            
            // 显示错误 UI
            uiManager.ShowError(errorMessage);
            
            // 3秒后返回 IDLE 状态
            Invoke(nameof(ReturnToIdleAfterError), 3f);
        }

        private void ReturnToIdleAfterError()
        {
            ChangeState(GameState.IDLE);
        }

        /// <summary>
        /// 重置游戏
        /// </summary>
        public void ResetGame()
        {
            gameProgress.ResetProgress();
            ChangeState(GameState.IDLE);
            
            if (inputManager != null)
            {
                inputManager.SetInputEnabled(true);
            }
            
            // 重置 NPC 状态
            if (npcController != null)
            {
                npcController.ResetNPC();
            }
            
            // 清除对话历史
            AI.ChatManager.Instance?.ClearHistory();
            
            Debug.Log("Game reset. Ready for new interrogation.");
        }

        /// <summary>
        /// 暂停/恢复游戏
        /// </summary>
        public void TogglePause()
        {
            if (currentState == GameState.VICTORY) return;

            if (currentState == GameState.PAUSED)
            {
                ChangeState(GameState.IDLE);
                Time.timeScale = 1f;
                uiManager.HidePauseScreen();
                Debug.Log("Game resumed");
            }
            else
            {
                // 保存当前状态以便恢复
                GameState previousState = currentState;
                ChangeState(GameState.PAUSED);
                Time.timeScale = 0f;
                uiManager.ShowPauseScreen();
                Debug.Log("Game paused");
            }
        }

        /// <summary>
        /// 更新 NPC 情绪状态
        /// </summary>
        public void UpdateNPCEmotion(string emotion)
        {
            if (npcController != null)
            {
                npcController.SetEmotion(emotion);
            }
        }

        /// <summary>
        /// 获取游戏进度（用于保存/显示）
        /// </summary>
        public GameProgress GetGameProgress()
        {
            return gameProgress;
        }

        /// <summary>
        /// 设置 NPC Controller 引用
        /// </summary>
        public void SetNPCController(NPC.NPCController controller)
        {
            npcController = controller;
        }

        private void OnDestroy()
        {
            // 清理事件订阅
            OnStateChanged = null;
            OnVictory = null;
            OnError = null;
        }
    }
}