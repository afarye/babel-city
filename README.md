# Babel City: The Interrogation Room

一个基于 Unity 的英语学习游戏 MVP 版本，核心机制是"任务驱动 + 沉浸式口语交流"。

## 项目概述

玩家在审讯室中与 NPC 对话，通过语音输入（按住空格键录音）与 AI 驱动的嫌疑人交流，目标是让 NPC 说出保险箱密码 "Bluebird"。

### 核心技术栈

- **游戏引擎**: Unity 2022 LTS
- **编程语言**: C#
- **AI 模型**: 
  - OpenAI GPT-4o-mini (对话生成)
  - OpenAI Whisper (语音转文字)
  - ElevenLabs (文字转语音)

## 项目结构

```
Babel_City/
├── BabelCity_Docs/           # 文档目录
│   └── MVP_Technical_Design_Document.md
├── Assets/
│   └── Scripts/
│       ├── Core/              # 核心管理器
│       │   ├── GameManager.cs          # 游戏全局控制器
│       │   ├── InputManager.cs         # 输入管理器
│       │   ├── UIManager.cs           # UI 管理器
│       │   └── GameFlowController.cs  # 游戏流程控制器
│       ├── Audio/             # 音频系统
│       │   ├── AudioRecorder.cs       # 音频录制器
│       │   └── AudioController.cs    # 音频控制器
│       ├── Network/           # 网络通信
│       │   ├── NetworkManager.cs      # 网络管理器
│       │   ├── WhisperClient.cs       # Whisper API 客户端
│       │   ├── GPTClient.cs          # GPT API 客户端
│       │   └── TTSManager.cs        # TTS 管理器
│       ├── AI/                # AI 逻辑
│       │   └── ChatManager.cs        # 对话管理器
│       ├── NPC/               # NPC 控制
│       │   ├── NPCController.cs       # NPC 控制器
│       │   └── SubtitleController.cs  # 字幕控制器
│       └── Data/              # 数据结构
│           └── DataTypes.cs          # 所有数据类型定义
└── README.md
```

## 核心功能模块

### 1. 游戏流程

完整的游戏循环实现了以下数据流向：

```
玩家按住空格键 
    ↓
录音 → 保存为 WAV 文件
    ↓
Whisper API 转文字
    ↓
添加到对话历史
    ↓
GPT-4o-mini 生成回复（带上下文）
    ↓
提取情绪标记 → 更新 NPC 动画
    ↓
ElevenLabs TTS 生成语音
    ↓
播放音频 + 显示字幕
    ↓
检测密码 → 判断胜负
```

### 2. 游戏状态机

```
IDLE (空闲) → RECORDING (录音中) → PROCESSING (处理中) 
→ SENDING_TO_GPT → TTS_GENERATING → PLAYING (播放中) → IDLE
```

### 3. NPC 情绪系统

NPC 会根据对话内容改变情绪，支持以下情绪状态：

- `neutral` - 中性
- `nervous` - 紧张
- `suspicious` - 怀疑
- `friendly` - 友好
- `angry` - 愤怒
- `thinking` - 思考

情绪会触发不同的动画和表情。

## 快速开始

### 1. Unity 项目设置

1. 创建新的 Unity 2022 LTS 项目
2. 将 `Assets/Scripts` 文件夹复制到项目的 Assets 目录
3. 安装必要的 Unity 包：
   - TextMeshPro（用于 UI 文本显示）

### 2. 场景搭建

创建一个简单的审讯室场景，包含：

1. **GameObject 设置**：
   - 创建空 GameObject，命名为 `GameManager`
   - 添加以下脚本组件：
     - `GameManager`
     - `InputManager`
     - `UIManager`
     - `AudioRecorder`
     - `AudioController`
     - `NetworkManager`
     - `WhisperClient`
     - `GPTClient`
   - `TTSManager`
     - `ChatManager`
     - `GameFlowController`

2. **NPC 设置**：
   - 创建 NPC 3D 模型（可从 Mixamo 下载免费模型）
   - 添加 `Animator` 组件和 `NPCController` 脚本
   - 配置动画参数和混合形状

3. **UI 设置**：
   - 创建 Canvas（Screen Space - Overlay）
   - 添加以下 UI 元素：
     - 录音指示器（显示录音中状态）
     - 处理中指示器（显示 API 请求状态）
     - 字幕面板（显示 NPC 对话）
     - 对话历史面板（显示完整对话记录）
     - HUD（显示对话轮数和游戏时间）
     - 暂停画面
     - 胜利画面
     - 错误提示面板

### 3. API 配置

在 `GameFlowController` 的 Inspector 中配置 API 密钥：

1. **OpenAI API Key**：
   - 前往 [OpenAI Platform](https://platform.openai.com/)
   - 注册账号并创建 API Key
   - 将 Key 填入 `OpenAI API Key` 字段

2. **ElevenLabs API Key**：
   - 前往 [ElevenLabs](https://elevenlabs.io/)
   - 注册账号并创建 API Key
   - 创建一个语音克隆或选择现有音色
   - 将 Key 和 Voice ID 填入对应字段

### 4. 运行游戏

1. 点击 Unity 编辑器的 Play 按钮
2. 按住 **空格键** 开始录音
3. 松开空格键，系统会自动：
   - 识别语音（Whisper）
   - 生成 AI 回复（GPT-4o-mini）
   - 生成语音（ElevenLabs）
   - 播放并显示字幕
4. 尝试通过对话让 NPC 说出密码 "Bluebird"

## 脚本说明

### 核心管理器

| 脚本 | 作用 |
|------|------|
| `GameManager` | 游戏全局控制器，管理状态机、胜利条件检测 |
| `InputManager` | 监听键盘输入（空格键录音、ESC 暂停） |
| `UIManager` | 管理所有 UI 元素和界面交互 |
| `GameFlowController` | 整合所有系统，实现完整游戏循环 |

### 音频系统

| 脚本 | 作用 |
|------|------|
| `AudioRecorder` | 录制玩家语音，保存为 WAV 文件 |
| `AudioController` | 播放 NPC 音频，同步显示字幕 |

### 网络通信

| 脚本 | 作用 |
|------|------|
| `NetworkManager` | 封装所有 HTTP API 请求 |
| `WhisperClient` | 调用 Whisper API 进行语音转文字 |
| `GPTClient` | 调用 GPT API 生成 NPC 回复 |
| `TTSManager` | 调用 ElevenLabs API 生成语音 |

### AI 逻辑

| 脚本 | 作用 |
|------|------|
| `ChatManager` | 维护对话历史和上下文管理 |

### NPC 控制

| 脚本 | 作用 |
|------|------|
| `NPCController` | 控制 NPC 动画和情绪状态 |
| `SubtitleController` | 显示字幕，支持打字机效果 |

## 配置说明

### 游戏配置（GameConfig）

在 `DataTypes.cs` 中可以修改以下配置：

```csharp
public static class GameConfig
{
    public const string PASSWORD = "Bluebird";           // 密码
    public const int MAX_RECORDING_DURATION = 30;         // 最大录音时长（秒）
    public const float SUBTITLE_DISPLAY_DURATION = 5f;    // 字幕显示时长
    public const float TYPING_SPEED = 0.05f;             // 打字机效果速度
    public const int MAX_CONVERSATION_TURNS = 20;        // 最大对话轮数
}
```

### API 配置

在 `DataTypes.cs` 中可以修改 API 端点和模型：

```csharp
public static class APIConfig
{
    public const string WHISPER_MODEL = "whisper-1";
    public const string CHAT_MODEL = "gpt-4o-mini";
    public const string AUDIO_FORMAT = "wav";
    public const int SAMPLE_RATE = 16000;
}
```

## 注意事项

### 1. API 费用

- **OpenAI API**: 开发测试费用较低（约 $0.001-0.01/对话）
- **ElevenLabs API**: 免费额度约 10,000 字符/月

### 2. 网络连接

游戏需要稳定的网络连接来调用 API。如果网络不稳定，游戏会显示错误提示。

### 3. 麦克风权限

首次运行时，Unity 会请求麦克风权限，请确保允许。

### 4. 性能优化

- 对话历史限制为最近 10 轮，避免 Token 消耗过大
- 临时音频文件会自动清理，避免磁盘空间占用

## 扩展功能建议

### 短期（1-2 个月）

1. **视觉辅助系统**
   - 悬停单词显示中文释义
   - 实时语法错误提示

2. **对话分析**
   - 游戏结束时生成"口语评估报告"
   - 语法错误高亮和改进建议

3. **更多关卡**
   - 咖啡馆（练习点单）
   - 医院（紧急情况）
   - 机场（办理登机）

### 长期（3-6 个月）

1. **流式音频**
   - 一边生成一边播放，减少等待时间

2. **自适应难度**
   - 根据玩家水平调整 NPC 语速和词汇复杂度

3. **影子跟读模式**
   - NPC 说完后，玩家跟读，系统评分

4. **AR 视觉辅助**
   - 物体悬停显示单词
   - 实时翻译和音标

## 常见问题

### Q: API 调用失败怎么办？

**A**: 检查以下几点：
1. API Key 是否正确配置
2. 网络连接是否正常
3. API 账户是否有足够余额
4. 查看 Unity Console 的错误信息

### Q: 如何更换 NPC 模型？

**A**: 
1. 将新的 3D 模型拖入场景
2. 添加 `Animator` 组件
3. 添加 `NPCController` 脚本
4. 配置动画参数和混合形状

### Q: 如何修改 NPC 的人格？

**A**: 编辑 `GPTClient.cs` 中的 `GetDefaultSystemPrompt()` 方法，修改系统提示词。

## 技术支持

- **文档**: 查看 `BabelCity_Docs/MVP_Technical_Design_Document.md` 获取详细技术设计
- **调试**: 查看 Unity Console 的日志输出
- **API 文档**:
  - [OpenAI API](https://platform.openai.com/docs)
  - [ElevenLabs API](https://elevenlabs.io/docs)

## 许可证

本项目仅供学习和研究使用。

---

**开发团队**: Babel City Development Team  
**版本**: MVP v1.0  
**更新日期**: 2026-02-04