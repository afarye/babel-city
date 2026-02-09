using System;
using System.Collections.Generic;
using UnityEngine;

namespace BabelCity.API
{
    // ========== Whisper API 数据结构 ==========

    [System.Serializable]
    public class WhisperResponse
    {
        public string text;              // 识别出的文本
        public string task;              // 任务类型
        public string language;          // 识别到的语言代码 (如 "en")
        public float duration;           // 音频时长 (秒)
        public List<WordSegment> words;  // 词级时间戳 (可选)
    }

    [System.Serializable]
    public class WordSegment
    {
        public string word;
        public float start;
        public float end;
    }

    // ========== OpenAI Chat Completion API 数据结构 ==========

    [System.Serializable]
    public class ChatRequest
    {
        public string model = "gpt-4o-mini";
        public List<Message> messages;
        public float temperature = 0.7f;
        public int max_tokens = 200;
        public float top_p = 1.0f;
        public bool stream = false;

        public ChatRequest()
        {
            messages = new List<Message>();
        }
    }

    [System.Serializable]
    public class Message
    {
        public string role;      // "system", "user", "assistant"
        public string content;

        public Message(string role, string content)
        {
            this.role = role;
            this.content = content;
        }
    }

    [System.Serializable]
    public class ChatResponse
    {
        public string id;
        public string @object;           // "chat.completion"
        public long created;
        public string model;
        public List<Choice> choices;
        public Usage usage;
    }

    [System.Serializable]
    public class Choice
    {
        public int index;
        public Message message;
        public string finish_reason;      // "stop", "length", "content_filter"
    }

    [System.Serializable]
    public class Usage
    {
        public int prompt_tokens;
        public int completion_tokens;
        public int total_tokens;
    }

    // ========== ElevenLabs TTS API 数据结构 ==========

    [System.Serializable]
    public class ElevenLabsTTSConfig
    {
        public string text;
        public string model_id = "eleven_multilingual_v2";
        public VoiceSettings voice_settings;

        public ElevenLabsTTSConfig(string text, VoiceSettings settings = null)
        {
            this.text = text;
            this.voice_settings = settings ?? new VoiceSettings();
        }
    }

    [System.Serializable]
    public class VoiceSettings
    {
        public float stability = 0.5f;
        public float similarity_boost = 0.75f;
        public float style = 0.0f;
        public bool use_speaker_boost = false;
    }
}

namespace BabelCity.GameData
{
    // ========== 游戏内部数据结构 ==========

    // 对话历史记录（用于上下文管理）
    [System.Serializable]
    public class ConversationHistory
    {
        public List<DialogueEntry> entries = new List<DialogueEntry>();
        public int maxContextLength = 10; // 保留最近 10 轮对话

        public void AddEntry(DialogueEntry entry)
        {
            entries.Add(entry);
            if (entries.Count > maxContextLength)
            {
                entries.RemoveAt(0);
            }
        }

        public List<API.Message> GetMessageList()
        {
            var messageList = new List<API.Message>();
            foreach (var entry in entries)
            {
                string role = entry.speaker == "Player" ? "user" : "assistant";
                messageList.Add(new API.Message(role, entry.text));
            }
            return messageList;
        }
    }

    [System.Serializable]
    public class DialogueEntry
    {
        public string speaker;    // "Player" 或 "NPC"
        public string text;
        public float timestamp;
        public string audioFilePath; // 可选，用于回放
        public string emotion;     // NPC 的情绪标记

        public DialogueEntry(string speaker, string text)
        {
            this.speaker = speaker;
            this.text = text;
            this.timestamp = Time.time;
        }

        public DialogueEntry(string speaker, string text, string emotion) : this(speaker, text)
        {
            this.emotion = emotion;
        }
    }

    // NPC 状态（用于情绪和动画控制）
    [System.Serializable]
    public class NPCState
    {
        public string currentEmotion;    // "neutral", "angry", "suspicious", "friendly", "thinking"
        public bool isSpeaking;
        public bool isThinking;
        public string lastResponse;      // 最近的回复文本（用于字幕显示）

        public NPCState()
        {
            currentEmotion = "neutral";
            isSpeaking = false;
            isThinking = false;
            lastResponse = "";
        }

        public void SetEmotion(string newEmotion)
        {
            currentEmotion = newEmotion;
            Debug.Log($"NPC Emotion changed to: {newEmotion}");
        }
    }

    // 游戏进度数据（用于保存/加载）
    [System.Serializable]
    public class GameProgress
    {
        public bool hasWon;
        public string revealedPassword;
        public int dialogueTurnCount;
        public float totalPlayTime;
        public string currentLevel = "InterrogationRoom";

        public GameProgress()
        {
            hasWon = false;
            revealedPassword = "";
            dialogueTurnCount = 0;
            totalPlayTime = 0f;
        }

        public void ResetProgress()
        {
            hasWon = false;
            revealedPassword = "";
            dialogueTurnCount = 0;
            totalPlayTime = 0f;
        }
    }

    // 游戏状态枚举
    public enum GameState
    {
        IDLE,               // 空闲，等待玩家输入
        RECORDING,          // 正在录音
        PROCESSING,         // 处理中（API 调用）
        SENDING_TO_GPT,     // 正在发送到 GPT
        TTS_GENERATING,     // 正在生成语音
        PLAYING,            // 播放 NPC 回复中
        PAUSED,             // 游戏暂停
        VICTORY,            // 胜利
        ERROR_STATE         // 错误状态
    }

    // API 错误信息
    [System.Serializable]
    public class APIError
    {
        public bool hasError;
        public string errorMessage;
        public string errorCode;
        public Exception exception;

        public APIError()
        {
            hasError = false;
            errorMessage = "";
            errorCode = "";
            exception = null;
        }

        public void SetError(string message, string code = "", Exception ex = null)
        {
            hasError = true;
            errorMessage = message;
            errorCode = code;
            exception = ex;
            Debug.LogError($"API Error [{code}]: {message}");
        }

        public void ClearError()
        {
            hasError = false;
            errorMessage = "";
            errorCode = "";
            exception = null;
        }
    }
}

namespace BabelCity.Config
{
    // ========== API 配置常量 ==========

    public static class APIEndpoints
    {
        // OpenAI
        public const string OPENAI_BASE_URL = "https://api.openai.com/v1";
        public const string CHAT_ENDPOINT = "/chat/completions";
        public const string WHISPER_ENDPOINT = "/audio/transcriptions";

        // ElevenLabs
        public const string ELEVENLABS_BASE_URL = "https://api.elevenlabs.io/v1";
        public const string TTS_ENDPOINT = "/text-to-speech/{voice_id}";

        // 默认音色 ID（需要在 ElevenLabs 控制台创建）
        public const string DEFAULT_VOICE_ID = "your_voice_id_here";
    }

    public static class APIConfig
    {
        // Whisper 模型
        public const string WHISPER_MODEL = "whisper-1";

        // GPT 模型
        public const string CHAT_MODEL = "gpt-4o-mini";

        // 音频格式
        public const string AUDIO_FORMAT = "wav";
        public const int SAMPLE_RATE = 16000;

        // API 密钥配置（实际使用时从外部配置读取）
        public static string OPENAI_API_KEY = "";
        public static string ELEVENLABS_API_KEY = "";
    }

    // ========== 游戏配置 ==========

    public static class GameConfig
    {
        // 密码
        public const string PASSWORD = "Bluebird";

        // 录音配置
        public const int MAX_RECORDING_DURATION = 30; // 最大录音时长（秒）

        // UI 配置
        public const float SUBTITLE_DISPLAY_DURATION = 5f; // 字幕显示时长
        public const float TYPING_SPEED = 0.05f; // 打字机效果速度

        // AI 配置
        public const int MAX_CONVERSATION_TURNS = 20; // 最大对话轮数（防止无限对话）
    }
}