using UnityEngine;
using System.Collections;
using BabelCity.API;
using BabelCity.Config;

namespace BabelCity.Network
{
    /// <summary>
    /// GPT 客户端 - 调用 OpenAI Chat Completion API 生成 NPC 回复
    /// </summary>
    public class GPTClient : MonoBehaviour
    {
        // 单例模式
        public static GPTClient Instance { get; private set; }

        // 事件系统
        public event System.Action<string> OnResponseReceived;
        public event System.Action<string> OnError;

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
            Debug.Log("GPTClient initialized");
        }

        /// <summary>
        /// 发送聊天请求
        /// </summary>
        public void SendChatRequest(string userMessage, string systemPrompt = null)
        {
            if (string.IsNullOrEmpty(APIConfig.OPENAI_API_KEY))
            {
                Debug.LogError("OpenAI API Key is not set!");
                OnError?.Invoke("OpenAI API Key is not configured");
                return;
            }

            if (string.IsNullOrEmpty(userMessage))
            {
                Debug.LogError("User message is empty!");
                OnError?.Invoke("User message is empty");
                return;
            }

            Debug.Log($"Sending chat request: {userMessage}");
            StartCoroutine(SendChatRequestCoroutine(userMessage, systemPrompt));
        }

        /// <summary>
        /// 发送聊天请求（带对话历史）
        /// </summary>
        public void SendChatRequestWithHistory(System.Collections.Generic.List<Message> messageHistory, string systemPrompt = null)
        {
            if (string.IsNullOrEmpty(APIConfig.OPENAI_API_KEY))
            {
                Debug.LogError("OpenAI API Key is not set!");
                OnError?.Invoke("OpenAI API Key is not configured");
                return;
            }

            if (messageHistory == null || messageHistory.Count == 0)
            {
                Debug.LogError("Message history is empty!");
                OnError?.Invoke("Message history is empty");
                return;
            }

            Debug.Log($"Sending chat request with {messageHistory.Count} messages");
            StartCoroutine(SendChatRequestCoroutine(messageHistory, systemPrompt));
        }

        /// <summary>
        /// 发送聊天请求协程（单条消息）
        /// </summary>
        private IEnumerator SendChatRequestCoroutine(string userMessage, string systemPrompt = null)
        {
            // 构建请求
            ChatRequest request = new ChatRequest();
            
            // 添加系统 Prompt
            if (!string.IsNullOrEmpty(systemPrompt))
            {
                request.messages.Add(new Message("system", systemPrompt));
            }
            else
            {
                // 使用默认系统 Prompt
                request.messages.Add(new Message("system", GetDefaultSystemPrompt()));
            }
            
            // 添加用户消息
            request.messages.Add(new Message("user", userMessage));

            // 发送请求
            yield return SendRequest(request);
        }

        /// <summary>
        /// 发送聊天请求协程（带对话历史）
        /// </summary>
        private IEnumerator SendChatRequestCoroutine(System.Collections.Generic.List<Message> messageHistory, string systemPrompt = null)
        {
            // 构建请求
            ChatRequest request = new ChatRequest();
            
            // 添加系统 Prompt
            if (!string.IsNullOrEmpty(systemPrompt))
            {
                request.messages.Add(new Message("system", systemPrompt));
            }
            else
            {
                // 使用默认系统 Prompt
                request.messages.Add(new Message("system", GetDefaultSystemPrompt()));
            }
            
            // 添加消息历史
            foreach (var message in messageHistory)
            {
                request.messages.Add(message);
            }

            // 发送请求
            yield return SendRequest(request);
        }

        /// <summary>
        /// 发送请求
        /// </summary>
        private IEnumerator SendRequest(ChatRequest request)
        {
            // 序列化请求
            string jsonRequest = NetworkManager.Instance.SerializeToJson(request);
            
            Debug.Log($"Chat Request JSON: {jsonRequest}");

            // 构建 API URL
            string url = NetworkManager.Instance.BuildUrl(
                APIEndpoints.OPENAI_BASE_URL,
                APIEndpoints.CHAT_ENDPOINT
            );

            // 发送 POST 请求
            yield return NetworkManager.Instance.SendPostRequest(
                url,
                jsonRequest,
                OnSuccess,
                OnErrorCallback,
                APIConfig.OPENAI_API_KEY
            );
        }

        /// <summary>
        /// 请求成功回调
        /// </summary>
        private void OnSuccess(string responseJson)
        {
            try
            {
                // 解析 JSON 响应
                ChatResponse response = NetworkManager.Instance.DeserializeFromJson<ChatResponse>(responseJson);

                if (response == null || response.choices == null || response.choices.Count == 0)
                {
                    Debug.LogError("Failed to parse Chat response or empty choices");
                    OnError?.Invoke("Empty response from GPT");
                    return;
                }

                // 获取助手的回复
                string assistantMessage = response.choices[0].message.content;
                
                // 提取情绪标记（如果有）
                string emotion = ExtractEmotion(assistantMessage);
                
                // 移除情绪标记
                string cleanMessage = RemoveEmotionMarkers(assistantMessage);

                Debug.Log($"GPT Response: {cleanMessage}");
                Debug.Log($"NPC Emotion: {emotion}");

                // 通知游戏管理器更新 NPC 情绪
                if (!string.IsNullOrEmpty(emotion))
                {
                    Core.GameManager.Instance?.UpdateNPCEmotion(emotion);
                }

                OnResponseReceived?.Invoke(cleanMessage);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to parse Chat response: {e.Message}");
                OnError?.Invoke($"Failed to parse response: {e.Message}");
            }
        }

        /// <summary>
        /// 请求失败回调
        /// </summary>
        private void OnErrorCallback(string errorMessage)
        {
            Debug.LogError($"Chat request failed: {errorMessage}");
            OnError?.Invoke(errorMessage);
        }

        /// <summary>
        /// 获取默认系统 Prompt
        /// </summary>
        private string GetDefaultSystemPrompt()
        {
            return @"You are Jack, a suspect in a diamond theft case. You are being interrogated by a detective in a police station.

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
Your text response[emotional marker]";
        }

        /// <summary>
        /// 从文本中提取情绪标记
        /// </summary>
        private string ExtractEmotion(string text)
        {
            if (string.IsNullOrEmpty(text)) return "neutral";

            // 查找 [emotion] 格式的标记
            int startIndex = text.LastIndexOf('[');
            int endIndex = text.LastIndexOf(']');

            if (startIndex != -1 && endIndex != -1 && endIndex > startIndex)
            {
                string emotion = text.Substring(startIndex + 1, endIndex - startIndex - 1);
                return emotion.Trim().ToLower();
            }

            return "neutral";
        }

        /// <summary>
        /// 移除文本中的情绪标记
        /// </summary>
        private string RemoveEmotionMarkers(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            // 移除 [emotion] 格式的标记
            int startIndex = text.LastIndexOf('[');
            int endIndex = text.LastIndexOf(']');

            if (startIndex != -1 && endIndex != -1 && endIndex > startIndex)
            {
                return text.Substring(0, startIndex).Trim();
            }

            return text;
        }

        /// <summary>
        /// 设置 OpenAI API 密钥
        /// </summary>
        public void SetAPIKey(string apiKey)
        {
            if (!string.IsNullOrEmpty(apiKey))
            {
                APIConfig.OPENAI_API_KEY = apiKey;
                Debug.Log("OpenAI API Key updated");
            }
        }

        private void OnDestroy()
        {
            // 清理事件订阅
            OnResponseReceived = null;
            OnError = null;
        }
    }
}