using UnityEngine;
using System.Collections;
using System.IO;
using BabelCity.API;
using BabelCity.Config;

namespace BabelCity.Network
{
    /// <summary>
    /// Whisper 客户端 - 调用 OpenAI Whisper API 进行语音转文字
    /// </summary>
    public class WhisperClient : MonoBehaviour
    {
        // 单例模式
        public static WhisperClient Instance { get; private set; }

        // 事件系统
        public event System.Action<string> OnTranscriptionSuccess;
        public event System.Action<string> OnTranscriptionError;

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
            Debug.Log("WhisperClient initialized");
        }

        /// <summary>
        /// 转录音频文件为文本
        /// </summary>
        public void TranscribeAudio(string audioFilePath)
        {
            if (string.IsNullOrEmpty(APIConfig.OPENAI_API_KEY))
            {
                Debug.LogError("OpenAI API Key is not set!");
                OnTranscriptionError?.Invoke("OpenAI API Key is not configured");
                return;
            }

            if (string.IsNullOrEmpty(audioFilePath) || !File.Exists(audioFilePath))
            {
                Debug.LogError($"Audio file not found: {audioFilePath}");
                OnTranscriptionError?.Invoke("Audio file not found");
                return;
            }

            Debug.Log($"Starting transcription: {audioFilePath}");
            StartCoroutine(TranscribeAudioCoroutine(audioFilePath));
        }

        /// <summary>
        /// 转录音频协程
        /// </summary>
        private IEnumerator TranscribeAudioCoroutine(string audioFilePath)
        {
            // 读取音频文件
            byte[] audioData;
            try
            {
                audioData = File.ReadAllBytes(audioFilePath);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to read audio file: {e.Message}");
                OnTranscriptionError?.Invoke($"Failed to read audio file: {e.Message}");
                yield break;
            }

            // 构建 API URL
            string url = NetworkManager.Instance.BuildUrl(
                APIEndpoints.OPENAI_BASE_URL,
                APIEndpoints.WHISPER_ENDPOINT
            );

            // 发送请求
            yield return NetworkManager.Instance.SendFormDataRequest(
                url,
                audioData,
                "audio.wav",
                OnSuccess,
                OnError,
                APIConfig.OPENAI_API_KEY
            );
        }

        /// <summary>
        /// 转录成功回调
        /// </summary>
        private void OnSuccess(string responseJson)
        {
            try
            {
                // 解析 JSON 响应
                WhisperResponse response = NetworkManager.Instance.DeserializeFromJson<WhisperResponse>(responseJson);

                if (response == null || string.IsNullOrEmpty(response.text))
                {
                    Debug.LogError("Failed to parse Whisper response or empty text");
                    OnTranscriptionError?.Invoke("Empty transcription result");
                    return;
                }

                Debug.Log($"Transcription successful: {response.text}");
                OnTranscriptionSuccess?.Invoke(response.text);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to parse Whisper response: {e.Message}");
                OnTranscriptionError?.Invoke($"Failed to parse response: {e.Message}");
            }
        }

        /// <summary>
        /// 转录失败回调
        /// </summary>
        private void OnError(string errorMessage)
        {
            Debug.LogError($"Transcription failed: {errorMessage}");
            OnTranscriptionError?.Invoke(errorMessage);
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
            OnTranscriptionSuccess = null;
            OnTranscriptionError = null;
        }
    }
}