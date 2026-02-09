using UnityEngine;
using BabelCity.API;
using BabelCity.GameData;

namespace BabelCity.AI
{
    /// <summary>
    /// 对话管理器 - 维护对话历史和系统 Prompt，将玩家文本组合成完整的 GPT 请求
    /// </summary>
    public class ChatManager : MonoBehaviour
    {
        // 单例模式
        public static ChatManager Instance { get; private set; }

        // 对话历史
        private ConversationHistory conversationHistory = new ConversationHistory();

        // 当前状态
        private string currentPlayerMessage = "";
        private string currentNPCResponse = "";

        // 事件系统
        public event System.Action<string> OnPlayerMessageAdded;
        public event System.Action<string> OnNPCResponseAdded;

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
            Debug.Log("ChatManager initialized");
        }

        /// <summary>
        /// 添加玩家消息到对话历史
        /// </summary>
        public void AddPlayerMessage(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                Debug.LogWarning("Cannot add empty player message");
                return;
            }

            // 创建对话条目
            DialogueEntry entry = new DialogueEntry("Player", message);
            conversationHistory.AddEntry(entry);

            // 保存当前消息
            currentPlayerMessage = message;

            Debug.Log($"Player message added: {message}");
            OnPlayerMessageAdded?.Invoke(message);
        }

        /// <summary>
        /// 添加 NPC 回复到对话历史
        /// </summary>
        public void AddNPCResponse(string response, string emotion = "neutral")
        {
            if (string.IsNullOrEmpty(response))
            {
                Debug.LogWarning("Cannot add empty NPC response");
                return;
            }

            // 创建对话条目
            DialogueEntry entry = new DialogueEntry("NPC", response, emotion);
            conversationHistory.AddEntry(entry);

            // 保存当前回复
            currentNPCResponse = response;

            Debug.Log($"NPC response added: {response}");
            OnNPCResponseAdded?.Invoke(response);

            // 添加到 UI 历史记录
            Core.UIManager.Instance?.AddHistoryEntry("NPC", response);

            // 检查是否包含密码
            Core.GameManager.Instance?.CheckPasswordInResponse(response);
        }

        /// <summary>
        /// 获取对话历史（用于发送给 GPT）
        /// </summary>
        public System.Collections.Generic.List<Message> GetMessageHistory()
        {
            return conversationHistory.GetMessageList();
        }

        /// <summary>
        /// 清除对话历史
        /// </summary>
        public void ClearHistory()
        {
            conversationHistory.entries.Clear();
            currentPlayerMessage = "";
            currentNPCResponse = "";
            Debug.Log("Conversation history cleared");
        }

        /// <summary>
        /// 获取对话轮数
        /// </summary>
        public int GetDialogueTurnCount()
        {
            return conversationHistory.entries.Count;
        }

        /// <summary>
        /// 获取最后一条消息
        /// </summary>
        public string GetLastMessage()
        {
            if (conversationHistory.entries.Count == 0)
            {
                return "";
            }

            return conversationHistory.entries[conversationHistory.entries.Count - 1].text;
        }

        /// <summary>
        /// 获取当前玩家消息
        /// </summary>
        public string GetCurrentPlayerMessage()
        {
            return currentPlayerMessage;
        }

        /// <summary>
        /// 获取当前 NPC 回复
        /// </summary>
        public string GetCurrentNPCResponse()
        {
            return currentNPCResponse;
        }

        /// <summary>
        /// 导出对话历史（用于保存/调试）
        /// </summary>
        public string ExportConversationLog()
        {
            System.Text.StringBuilder log = new System.Text.StringBuilder();
            log.AppendLine("=== Babel City Conversation Log ===");
            log.AppendLine($"Timestamp: {System.DateTime.Now}");
            log.AppendLine();

            foreach (var entry in conversationHistory.entries)
            {
                log.AppendLine($"[{entry.timestamp}] {entry.speaker}: {entry.text}");
                if (!string.IsNullOrEmpty(entry.emotion))
                {
                    log.AppendLine($"   Emotion: {entry.emotion}");
                }
            }

            return log.ToString();
        }

        /// <summary>
        /// 保存对话历史到文件
        /// </summary>
        public void SaveConversationLog(string filePath = null)
        {
            try
            {
                if (string.IsNullOrEmpty(filePath))
                {
                    string fileName = $"Conversation_{System.DateTime.Now:yyyyMMdd_HHmmss}.txt";
                    filePath = System.IO.Path.Combine(Application.persistentDataPath, fileName);
                }

                System.IO.File.WriteAllText(filePath, ExportConversationLog());
                Debug.Log($"Conversation log saved to: {filePath}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to save conversation log: {e.Message}");
            }
        }

        private void OnDestroy()
        {
            // 清理事件订阅
            OnPlayerMessageAdded = null;
            OnNPCResponseAdded = null;
        }
    }
}