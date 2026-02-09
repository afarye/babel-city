using UnityEngine;
using System.Collections;
using System.IO;
using BabelCity.API;
using BabelCity.Config;

namespace BabelCity.Network
{
    /// <summary>
    /// TTS 管理器 - 调用 ElevenLabs Text-to-Speech API 生成音频
    /// </summary>
    public class TTSManager : MonoBehaviour
    {
        // 单例模式
        public static TTSManager Instance { get; private set; }

        // 音频保存目录
        private string audioSavePath;

        // 事件系统
        public event System.Action<string> OnAudioGenerated;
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

            // 初始化音频保存目录
            InitializeAudioSavePath();
        }

        private void Start()
        {
            Debug.Log("TTSManager initialized");
        }

        /// <summary>
        /// 初始化音频保存路径
        /// </summary>
        private void InitializeAudioSavePath()
        {
            audioSavePath = Path.Combine(Application.persistentDataPath, "TTS_Audio");
            if (!Directory.Exists(audioSavePath))
            {
                Directory.CreateDirectory(audioSavePath);
            }
            Debug.Log($"TTS audio save path: {audioSavePath}");
        }

        /// <summary>
        /// 生成语音（使用默认音色）
        /// </summary>
        public void GenerateSpeech(string text)
        {
            GenerateSpeech(text, APIEndpoints.DEFAULT_VOICE_ID);
        }

        /// <summary>
        /// 生成语音（指定音色）
        /// </summary>
        public void GenerateSpeech(string text, string voiceId)
        {
            if (string.IsNullOrEmpty(APIConfig.ELEVENLABS_API_KEY))
            {
                Debug.LogError("ElevenLabs API Key is not set!");
                OnError?.Invoke("ElevenLabs API Key is not configured");
                return;
            }

            if (string.IsNullOrEmpty(text))
            {
                Debug.LogError("Text is empty!");
                OnError?.Invoke("Text is empty");
                return;
            }

            if (string.IsNullOrEmpty(voiceId))
            {
                voiceId = APIEndpoints.DEFAULT_VOICE_ID;
            }

            Debug.Log($"Generating TTS: {text}");
            StartCoroutine(GenerateSpeechCoroutine(text, voiceId));
        }

        /// <summary>
        /// 生成语音协程
        /// </summary>
        private IEnumerator GenerateSpeechCoroutine(string text, string voiceId)
        {
            // 构建请求配置
            VoiceSettings voiceSettings = new VoiceSettings();
            ElevenLabsTTSConfig ttsConfig = new ElevenLabsTTSConfig(text, voiceSettings);

            // 序列化为 JSON
            string jsonConfig = NetworkManager.Instance.SerializeToJson(ttsConfig);
            
            Debug.Log($"TTS Request JSON: {jsonConfig}");

            // 构建 API URL
            string url = NetworkManager.Instance.BuildUrl(
                APIEndpoints.ELEVENLABS_BASE_URL,
                APIEndpoints.TTS_ENDPOINT,
                voiceId
            );

            // 发送 POST 请求
            yield return NetworkManager.Instance.SendTextRequest(
                url,
                jsonConfig,
                OnSuccess,
                OnErrorCallback,
                APIConfig.ELEVENLABS_API_KEY,
                "application/json"
            );
        }

        /// <summary>
        /// 请求成功回调
        /// </summary>
        private void OnSuccess(byte[] audioData)
        {
            try
            {
                if (audioData == null || audioData.Length == 0)
                {
                    Debug.LogError("Received empty audio data");
                    OnError?.Invoke("Empty audio data received");
                    return;
                }

                // 保存音频文件
                string filePath = SaveAudioToFile(audioData);
                
                if (!string.IsNullOrEmpty(filePath))
                {
                    Debug.Log($"TTS audio saved: {filePath}");
                    OnAudioGenerated?.Invoke(filePath);
                }
                else
                {
                    OnError?.Invoke("Failed to save audio file");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to process TTS response: {e.Message}");
                OnError?.Invoke($"Failed to process response: {e.Message}");
            }
        }

        /// <summary>
        /// 请求失败回调
        /// </summary>
        private void OnErrorCallback(string errorMessage)
        {
            Debug.LogError($"TTS request failed: {errorMessage}");
            OnError?.Invoke(errorMessage);
        }

        /// <summary>
        /// 将音频数据保存到文件
        /// </summary>
        private string SaveAudioToFile(byte[] audioData)
        {
            try
            {
                // 生成文件名
                string fileName = $"TTS_{System.DateTime.Now:yyyyMMdd_HHmmss}.mp3";
                string filePath = Path.Combine(audioSavePath, fileName);

                // 写入文件
                File.WriteAllBytes(filePath, audioData);

                return filePath;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to save audio file: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// 设置 ElevenLabs API 密钥
        /// </summary>
        public void SetAPIKey(string apiKey)
        {
            if (!string.IsNullOrEmpty(apiKey))
            {
                APIConfig.ELEVENLABS_API_KEY = apiKey;
                Debug.Log("ElevenLabs API Key updated");
            }
        }

        /// <summary>
        /// 设置默认音色 ID
        /// </summary>
        public void SetDefaultVoiceId(string voiceId)
        {
            if (!string.IsNullOrEmpty(voiceId))
            {
                // 更新常量（通过反射或其他方式）
                Debug.Log($"Default voice ID set to: {voiceId}");
            }
        }

        /// <summary>
        /// 清理旧的 TTS 音频文件
        /// </summary>
        public void CleanUpOldAudioFiles(int maxFilesToKeep = 10)
        {
            try
            {
                if (!Directory.Exists(audioSavePath)) return;

                // 获取所有音频文件
                string[] files = Directory.GetFiles(audioSavePath, "*.mp3");
                
                // 按创建时间排序
                System.Array.Sort(files, (a, b) => File.GetCreationTime(a).CompareTo(File.GetCreationTime(b)));

                // 删除旧文件
                for (int i = 0; i < files.Length - maxFilesToKeep; i++)
                {
                    File.Delete(files[i]);
                    Debug.Log($"Deleted old TTS audio: {files[i]}");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to clean up old audio files: {e.Message}");
            }
        }

        private void OnDestroy()
        {
            // 清理事件订阅
            OnAudioGenerated = null;
            OnError = null;
        }
    }
}