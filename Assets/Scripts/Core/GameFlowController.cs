using UnityEngine;
using BabelCity.GameData;
using BabelCity.Config;

namespace BabelCity.Core
{
    /// <summary>
    /// 游戏流程控制器 - 整合所有系统，实现完整的游戏循环（录音 -> 转文字 -> GPT -> TTS -> 播放）
    /// </summary>
    public class GameFlowController : MonoBehaviour
    {
        // 单例模式
        public static GameFlowController Instance { get; private set; }

        [Header("API Configuration")]
        [SerializeField] private string openAIApiKey = "";
        [SerializeField] private string elevenLabsApiKey = "";
        [SerializeField] private string elevenLabsVoiceId = "";

        // 当前处理的音频文件路径
        private string currentAudioFilePath = "";

        // 处理中的文本
        private string currentTranscribedText = "";
        private string currentGPTResponse = "";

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
            // 设置 API 密钥
            ConfigureAPIKeys();

            // 订阅事件
            SubscribeToEvents();

            Debug.Log("GameFlowController initialized");
        }

        private void OnDestroy()
        {
            // 取消订阅事件
            UnsubscribeFromEvents();
        }

        /// <summary>
        /// 配置 API 密钥
        /// </summary>
        private void ConfigureAPIKeys()
        {
            // 设置 OpenAI API 密钥
            if (!string.IsNullOrEmpty(openAIApiKey))
            {
                APIConfig.OPENAI_API_KEY = openAIApiKey;
                Debug.Log("OpenAI API Key configured");
            }
            else
            {
                Debug.LogWarning("OpenAI API Key not set! Please configure it in the Inspector.");
            }

            // 设置 ElevenLabs API 密钥
            if (!string.IsNullOrEmpty(elevenLabsApiKey))
            {
                APIConfig.ELEVENLABS_API_KEY = elevenLabsApiKey;
                Debug.Log("ElevenLabs API Key configured");
            }
            else
            {
                Debug.LogWarning("ElevenLabs API Key not set! Please configure it in the Inspector.");
            }

            // 设置 ElevenLabs 音色 ID
            if (!string.IsNullOrEmpty(elevenLabsVoiceId))
            {
                // 注意：这里需要更新常量，可能需要修改 DataTypes.cs 中的实现
                Debug.Log($"ElevenLabs Voice ID: {elevenLabsVoiceId}");
            }
        }

        /// <summary>
        /// 订阅事件
        /// </summary>
        private void SubscribeToEvents()
        {
            // 输入管理器事件
            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnSpaceKeyPressed += OnSpaceKeyPressed;
                InputManager.Instance.OnSpaceKeyReleased += OnSpaceKeyReleased;
                InputManager.Instance.OnPauseKeyPressed += OnPauseKeyPressed;
            }

            // 录音器事件
            if (Audio.AudioRecorder.Instance != null)
            {
                Audio.AudioRecorder.Instance.OnRecordingComplete += OnRecordingComplete;
            }

            // Whisper 客户端事件
            if (Network.WhisperClient.Instance != null)
            {
                Network.WhisperClient.Instance.OnTranscriptionSuccess += OnTranscriptionSuccess;
                Network.WhisperClient.Instance.OnTranscriptionError += OnTranscriptionError;
            }

            // GPT 客户端事件
            if (Network.GPTClient.Instance != null)
            {
                Network.GPTClient.Instance.OnResponseReceived += OnGPTResponseReceived;
                Network.GPTClient.Instance.OnError += OnGPTError;
            }

            // TTS 管理器事件
            if (Network.TTSManager.Instance != null)
            {
                Network.TTSManager.Instance.OnAudioGenerated += OnTTSAudioGenerated;
                Network.TTSManager.Instance.OnError += OnTTSError;
            }

            // 音频控制器事件
            if (Audio.AudioController.Instance != null)
            {
                Audio.AudioController.Instance.OnAudioPlayEnd += OnNPCAudioPlayEnd;
            }

            // 游戏管理器事件
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += OnGameStateChanged;
            }

            // 对话管理器事件
            if (AI.ChatManager.Instance != null)
            {
                AI.ChatManager.Instance.OnPlayerMessageAdded += OnPlayerMessageAdded;
            }
        }

        /// <summary>
        /// 取消订阅事件
        /// </summary>
        private void UnsubscribeFromEvents()
        {
            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnSpaceKeyPressed -= OnSpaceKeyPressed;
                InputManager.Instance.OnSpaceKeyReleased -= OnSpaceKeyReleased;
                InputManager.Instance.OnPauseKeyPressed -= OnPauseKeyPressed;
            }

            if (Audio.AudioRecorder.Instance != null)
            {
                Audio.AudioRecorder.Instance.OnRecordingComplete -= OnRecordingComplete;
            }

            if (Network.WhisperClient.Instance != null)
            {
                Network.WhisperClient.Instance.OnTranscriptionSuccess -= OnTranscriptionSuccess;
                Network.WhisperClient.Instance.OnTranscriptionError -= OnTranscriptionError;
            }

            if (Network.GPTClient.Instance != null)
            {
                Network.GPTClient.Instance.OnResponseReceived -= OnGPTResponseReceived;
                Network.GPTClient.Instance.OnError -= OnGPTError;
            }

            if (Network.TTSManager.Instance != null)
            {
                Network.TTSManager.Instance.OnAudioGenerated -= OnTTSAudioGenerated;
                Network.TTSManager.Instance.OnError -= OnTTSError;
            }

            if (Audio.AudioController.Instance != null)
            {
                Audio.AudioController.Instance.OnAudioPlayEnd -= OnNPCAudioPlayEnd;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= OnGameStateChanged;
            }

            if (AI.ChatManager.Instance != null)
            {
                AI.ChatManager.Instance.OnPlayerMessageAdded -= OnPlayerMessageAdded;
            }
        }

        // ========== 事件处理方法 ==========

        /// <summary>
        /// 按下空格键 - 开始录音
        /// </summary>
        private void OnSpaceKeyPressed()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.IDLE)
            {
                return;
            }

            Debug.Log("Space key pressed - Starting recording");
            GameManager.Instance.ChangeState(GameState.RECORDING);
            Audio.AudioRecorder.Instance?.StartRecording();
        }

        /// <summary>
        /// 松开空格键 - 停止录音
        /// </summary>
        private void OnSpaceKeyReleased()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.RECORDING)
            {
                return;
            }

            Debug.Log("Space key released - Stopping recording");
            GameManager.Instance.ChangeState(GameState.PROCESSING);
            Audio.AudioRecorder.Instance?.StopRecording();
        }

        /// <summary>
        /// 按下暂停键
        /// </summary>
        private void OnPauseKeyPressed()
        {
            GameManager.Instance?.TogglePause();
        }

        /// <summary>
        /// 录音完成
        /// </summary>
        private void OnRecordingComplete(string audioFilePath)
        {
            currentAudioFilePath = audioFilePath;
            Debug.Log($"Recording complete: {audioFilePath}");

            // 发送到 Whisper 进行转录
            GameManager.Instance?.ChangeState(GameState.PROCESSING);
            Network.WhisperClient.Instance?.TranscribeAudio(audioFilePath);
        }

        /// <summary>
        /// 语音转录成功
        /// </summary>
        private void OnTranscriptionSuccess(string transcribedText)
        {
            currentTranscribedText = transcribedText;
            Debug.Log($"Transcription successful: {transcribedText}");

            // 添加玩家消息到对话历史
            AI.ChatManager.Instance?.AddPlayerMessage(transcribedText);

            // 添加到 UI 历史记录
            UIManager.Instance?.AddHistoryEntry("Player", transcribedText);

            // 增加对话轮数
            GameManager.Instance?.IncrementDialogueTurn();

            // 发送到 GPT
            GameManager.Instance?.ChangeState(GameState.SENDING_TO_GPT);
            Network.GPTClient.Instance?.SendChatRequestWithHistory(
                AI.ChatManager.Instance.GetMessageHistory()
            );
        }

        /// <summary>
        /// 语音转录失败
        /// </summary>
        private void OnTranscriptionError(string errorMessage)
        {
            Debug.LogError($"Transcription failed: {errorMessage}");
            GameManager.Instance?.HandleError($"Failed to transcribe speech: {errorMessage}");
        }

        /// <summary>
        /// GPT 响应接收
        /// </summary>
        private void OnGPTResponseReceived(string response)
        {
            currentGPTResponse = response;
            Debug.Log($"GPT response received: {response}");

            // 添加 NPC 回复到对话历史
            AI.ChatManager.Instance?.AddNPCResponse(response);

            // 发送到 TTS 生成语音
            GameManager.Instance?.ChangeState(GameState.TTS_GENERATING);
            Network.TTSManager.Instance?.GenerateSpeech(response);
        }

        /// <summary>
        /// GPT 请求失败
        /// </summary>
        private void OnGPTError(string errorMessage)
        {
            Debug.LogError($"GPT request failed: {errorMessage}");
            GameManager.Instance?.HandleError($"Failed to get AI response: {errorMessage}");
        }

        /// <summary>
        /// TTS 音频生成完成
        /// </summary>
        private void OnTTSAudioGenerated(string audioFilePath)
        {
            Debug.Log($"TTS audio generated: {audioFilePath}");

            // 播放 NPC 音频
            GameManager.Instance?.ChangeState(GameState.PLAYING);
            Audio.AudioController.Instance?.PlayNPCAudio(audioFilePath, currentGPTResponse);
        }

        /// <summary>
        /// TTS 生成失败
        /// </summary>
        private void OnTTSError(string errorMessage)
        {
            Debug.LogError($"TTS generation failed: {errorMessage}");
            GameManager.Instance?.HandleError($"Failed to generate speech: {errorMessage}");
        }

        /// <summary>
        /// NPC 音频播放完成
        /// </summary>
        private void OnNPCAudioPlayEnd()
        {
            Debug.Log("NPC audio playback completed");
            // 返回 IDLE 状态（由 AudioController 处理）
        }

        /// <summary>
        /// 游戏状态改变
        /// </summary>
        private void OnGameStateChanged(GameState newState)
        {
            Debug.Log($"Game state changed to: {newState}");

            // 根据状态执行特定逻辑
            switch (newState)
            {
                case GameState.SENDING_TO_GPT:
                    // 显示思考动画
                    if (NPC.NPCController.Instance != null)
                    {
                        NPC.NPCController.Instance.SetThinking(true);
                    }
                    break;

                case GameState.PLAYING:
                    // 停止思考动画
                    if (NPC.NPCController.Instance != null)
                    {
                        NPC.NPCController.Instance.SetThinking(false);
                    }
                    break;

                case GameState.IDLE:
                    // 清理临时音频文件（可选）
                    // Audio.AudioRecorder.Instance?.CleanUpOldRecordings();
                    break;
            }
        }

        /// <summary>
        /// 玩家消息添加
        /// </summary>
        private void OnPlayerMessageAdded(string message)
        {
            Debug.Log($"Player message logged: {message}");
            // 可以在这里添加额外的逻辑，如记录日志、分析语法等
        }

        /// <summary>
        /// 设置 OpenAI API 密钥
        /// </summary>
        public void SetOpenAIApiKey(string apiKey)
        {
            if (!string.IsNullOrEmpty(apiKey))
            {
                openAIApiKey = apiKey;
                APIConfig.OPENAI_API_KEY = apiKey;
                Debug.Log("OpenAI API Key updated");
            }
        }

        /// <summary>
        /// 设置 ElevenLabs API 密钥
        /// </summary>
        public void SetElevenLabsApiKey(string apiKey)
        {
            if (!string.IsNullOrEmpty(apiKey))
            {
                elevenLabsApiKey = apiKey;
                APIConfig.ELEVENLABS_API_KEY = apiKey;
                Debug.Log("ElevenLabs API Key updated");
            }
        }
    }
}