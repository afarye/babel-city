# Babel City - MVP Technical Design Document
## 项目代号：The Interrogation Room (审讯室)

---

## 一、游戏流程图描述

### 核心数据流向
```
[玩家] 
    │ (按住空格键)
    ▼
[AudioRecorder] 录制麦克风音频
    │ (松开按键，保存为 .wav)
    ▼
[WhisperAPI] STT 语音转文字
    │ (返回 transcription 文本)
    ▼
[ChatManager] 构建对话上下文 + Prompt
    │ (发送完整 prompt)
    ▼
[GPT-4o-mini API] LLM 生成回复
    │ (返回 assistant_message)
    ▼
[TTSManager] 发送文本到 ElevenLabs
    │ (接收音频文件)
    ▼
[AudioController] 播放 NPC 语音
    │ (同步显示字幕)
    ▼
[玩家] 听到 NPC 回复
```

### 状态机流程
```
IDLE (空闲状态)
    │
    ├─> [按下空格] → RECORDING (录音中)
    │                   │
    │                   ├─> [松开空格] → PROCESSING (处理中)
    │                                         │
    │                                         ├─> [Whisper 完成] → SENDING_TO_GPT (发送请求)
    │                                         │                               │
    │                                         │                               └─> [GPT 完成] → TTS_GENERATING (语音生成)
    │                                         │                                                   │
    │                                         │                                                   └─> [TTS 完成] → PLAYING (播放中)
    │                                         │                                                                         │
    │                                         │                                                                         └─> [播放完成] → IDLE
    │                                         │
    │                                         └─> [任一环节失败] → ERROR_STATE (错误状态)
    │
    └─> [ESC键] → PAUSE (暂停游戏)
```

---

## 二、关键脚本架构

### 1. **GameManager.cs**
游戏全局控制器，管理游戏状态机（录音中、处理中、播放中、胜利/失败）和胜利条件检测。

### 2. **InputManager.cs**
监听键盘输入（空格键录音、ESC暂停），将输入事件分发给相应系统。

### 3. **AudioRecorder.cs**
使用 Unity 的 Microphone 类录制玩家语音，按住时开始录音，松开时保存为 WAV 文件并触发上传。

### 4. **NetworkManager.cs**
封装所有 HTTP API 请求（Whisper、GPT、ElevenLabs），使用 UnityWebRequest 处理异步网络调用。

### 5. **WhisperClient.cs**
构造 Whisper API 请求体，发送音频文件并解析返回的 JSON 文本。

### 6. **ChatManager.cs**
维护对话历史和系统 Prompt，将玩家文本组合成完整的 GPT 请求，管理上下文长度。

### 7. **GPTClient.cs**
调用 OpenAI Chat Completion API，设置模型参数（temperature=0.7, max_tokens=200），处理流式/非流式响应。

### 8. **TTSManager.cs**
调用 ElevenLabs Text-to-Speech API，配置音色 ID 和语音参数（stability, similarity）。

### 9. **AudioController.cs**
播放 NPC 音频文件，控制音量和音效，同步触发字幕显示。

### 10. **SubtitleController.cs**
在屏幕下方显示当前 NPC 对话文本，支持打字机效果和文本渐变动画。

### 11. **NPCController.cs**
控制 NPC 3D 模型的动画（说话时嘴部动画、思考时点头、生气时拍桌子），根据对话情绪触发不同状态。

### 12. **UIManager.cs**
管理所有 UI 元素（录音按钮、历史记录面板、胜利提示、错误信息），处理界面交互逻辑。

### 13. **DataLogger.cs**
记录完整的对话历史用于调试和后续的"教练"功能分析，保存为本地 JSON 文件。

---

## 三、数据结构设计

### OpenAI Whisper API 数据结构

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BabelCity.API
{
    // Whisper API 请求不需要复杂的 JSON，使用表单数据上传
    // 但我们需要 Response 的结构

    [System.Serializable]
    public class WhisperResponse
    {
        public string text;              // 识别出的文本
        public string task;              // 任务类型 (transcribe/translate)
        public string language;          // 识别到的语言代码 (如 "en")
        public float duration;           // 音频时长 (秒)
        public List<WordSegment> words;  // 词级时间戳 (可选，需要额外参数)
    }

    [System.Serializable]
    public class WordSegment
    {
        public string word;
        public float start;
        public float end;
    }
}
```

### OpenAI Chat Completion (GPT-4o-mini) 数据结构

```csharp
namespace BabelCity.API
{
    // ========== Request 数据结构 ==========

    [System.Serializable]
    public class ChatRequest
    {
        public string model = "gpt-4o-mini";
        public List<Message> messages;
        public float temperature = 0.7f;
        public int max_tokens = 200;
        public float top_p = 1.0f;
        public bool stream = false;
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

    // ========== Response 数据结构 ==========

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
}
```

### ElevenLabs TTS API 数据结构

```csharp
namespace BabelCity.API
{
    // ElevenLabs 返回的是音频二进制流，不需要 JSON 解析
    // 但我们需要配置请求参数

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
```

### 游戏内部数据结构

```csharp
namespace BabelCity.GameData
{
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
    }

    [System.Serializable]
    public class DialogueEntry
    {
        public string speaker;    // "Player" 或 "NPC"
        public string text;
        public float timestamp;
        public string audioFilePath; // 可选，用于回放

        public DialogueEntry(string speaker, string text)
        {
            this.speaker = speaker;
            this.text = text;
            this.timestamp = Time.time;
        }
    }

    // NPC 状态（用于情绪和动画控制）
    [System.Serializable]
    public class NPCState
    {
        public string currentEmotion;    // "neutral", "angry", "suspicious", "friendly"
        public bool isSpeaking;
        public bool isThinking;
        public string lastResponse;      // 最近的回复文本（用于字幕显示）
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
    }
}
```

---

## 四、核心 Prompt 模板（系统提示词）

```csharp
// 在 ChatManager.cs 中硬编码的系统 Prompt
private const string SYSTEM_PROMPT = @"
You are Jack, a suspect in a diamond theft case. You are being interrogated by a detective in a police station.

Background story: 
- You stole a rare diamond and hid it in a bank vault.
- The vault password is 'Bluebird'.
- You are nervous but trying to stay calm.
- You do not want to admit guilt easily.

Your personality:
- You speak in short, defensive sentences when suspicious.
- You become more cooperative if the detective is friendly or shows empathy.
- You may give hints but won't reveal the password directly unless convinced.
- Use natural, conversational English (no robotic language).

Rules:
1. Keep responses under 30 words (for TTS speed).
2. Do not say 'Bluebird' unless the detective successfully:
   - Shows evidence against you, OR
   - Makes you feel guilty/sympathetic, OR
   - Offers you a deal.
3. If the detective is rude or aggressive, become defensive and give useless answers.
4. Occasionally use emotional markers like [nervous], [thinking], [suspicious] at the end of your response for animation purposes.

Response format: 
Your text response[notional emotion]
";
```

---

## 五、API 配置常量

```csharp
namespace BabelCity.Config
{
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
    }
}
```

---

## 六、文件组织结构

```
BabelCity/
├── Assets/
│   ├── Scripts/
│   │   ├── Core/               # 核心管理器
│   │   │   ├── GameManager.cs
│   │   │   ├── InputManager.cs
│   │   │   └── UIManager.cs
│   │   ├── Audio/              # 音频系统
│   │   │   ├── AudioRecorder.cs
│   │   │   └── AudioController.cs
│   │   ├── Network/            # API 通信
│   │   │   ├── NetworkManager.cs
│   │   │   ├── WhisperClient.cs
│   │   │   ├── GPTClient.cs
│   │   │   └── TTSManager.cs
│   │   ├── AI/                 # AI 逻辑
│   │   │   └── ChatManager.cs
│   │   ├── NPC/                # NPC 控制
│   │   │   ├── NPCController.cs
│   │   │   └── SubtitleController.cs
│   │   ├── Data/               # 数据结构
│   │   │   └── DataTypes.cs    # 所有的 [Serializable] 类
│   │   └── Utils/              # 工具类
│   │       └── DataLogger.cs
│   ├── Prefabs/
│   ├── Scenes/
│   │   └── InterrogationRoom.unity
│   └── Resources/
├── BabelCity_Docs/             # 文档目录
│   └── MVP_Technical_Design_Document.md
└── ProjectSettings/
```

---

## 七、下一步行动计划

### 阶段 1: 基础搭建（第 1-2 周）
- [ ] 创建 Unity 项目，安装必要的包
- [ ] 实现 GameManager 和 InputManager
- [ ] 搭建审讯室场景（桌子、椅子、NPC 模型）

### 阶段 2: 音频录制与 API 接入（第 3-4 周）
- [ ] 实现 AudioRecorder
- [ ] 实现 NetworkManager 和 WhisperClient
- [ ] 测试语音转文字功能

### 阶段 3: 对话系统（第 5-6 周）
- [ ] 实现 ChatManager 和 GPTClient
- [ ] 实现 TTSManager 和 AudioController
- [ ] 完整流程测试：说话 → 听回复

### 阶段 4: UI 与完善（第 7-8 周）
- [ ] 实现字幕系统和 UI 面板
- [ ] 添加 NPC 动画和情绪系统
- [ ] 实现胜利条件检测

---

**文档版本:** v1.0  
**创建日期:** 2026-02-04  
**负责人:** Babel City Development Team