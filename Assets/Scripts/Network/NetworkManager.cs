using UnityEngine;
using System.Collections;
using System.Text;
using BabelCity.API;

namespace BabelCity.Network
{
    /// <summary>
    /// 网络管理器 - 封装所有 HTTP API 请求，使用 UnityWebRequest 处理异步网络调用
    /// </summary>
    public class NetworkManager : MonoBehaviour
    {
        // 单例模式
        public static NetworkManager Instance { get; private set; }

        // 请求超时时间（秒）
        private const float REQUEST_TIMEOUT = 30f;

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
            Debug.Log("NetworkManager initialized");
        }

        /// <summary>
        /// 发送 GET 请求
        /// </summary>
        public IEnumerator SendGetRequest(string url, System.Action<string> onSuccess, System.Action<string> onError, string authToken = null)
        {
            using (UnityEngine.Networking.UnityWebRequest webRequest = UnityEngine.Networking.UnityWebRequest.Get(url))
            {
                // 设置超时
                webRequest.timeout = (int)REQUEST_TIMEOUT;

                // 添加认证头
                if (!string.IsNullOrEmpty(authToken))
                {
                    webRequest.SetRequestHeader("Authorization", $"Bearer {authToken}");
                }

                // 发送请求
                yield return webRequest.SendWebRequest();

                // 处理响应
                HandleWebRequestResponse(webRequest, onSuccess, onError);
            }
        }

        /// <summary>
        /// 发送 POST 请求（JSON 格式）
        /// </summary>
        public IEnumerator SendPostRequest(string url, string jsonData, System.Action<string> onSuccess, System.Action<string> onError, string authToken = null)
        {
            using (UnityEngine.Networking.UnityWebRequest webRequest = new UnityEngine.Networking.UnityWebRequest(url, "POST"))
            {
                // 设置超时
                webRequest.timeout = (int)REQUEST_TIMEOUT;

                // 添加请求头
                webRequest.SetRequestHeader("Content-Type", "application/json");
                if (!string.IsNullOrEmpty(authToken))
                {
                    webRequest.SetRequestHeader("Authorization", $"Bearer {authToken}");
                }

                // 设置请求体
                byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
                webRequest.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(bodyRaw);
                webRequest.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();

                // 发送请求
                yield return webRequest.SendWebRequest();

                // 处理响应
                HandleWebRequestResponse(webRequest, onSuccess, onError);
            }
        }

        /// <summary>
        /// 发送 POST 请求（表单数据格式，用于文件上传）
        /// </summary>
        public IEnumerator SendFormDataRequest(string url, byte[] fileData, string fileName, System.Action<string> onSuccess, System.Action<string> onError, string authToken = null)
        {
            using (UnityEngine.Networking.UnityWebRequest webRequest = new UnityEngine.Networking.UnityWebRequest(url, "POST"))
            {
                // 设置超时
                webRequest.timeout = (int)REQUEST_TIMEOUT;

                // 添加请求头
                if (!string.IsNullOrEmpty(authToken))
                {
                    webRequest.SetRequestHeader("Authorization", $"Bearer {authToken}");
                }

                // 创建表单数据
                UnityEngine.Networking.IMultipartFormSection fileSection = new UnityEngine.Networking.MultipartFormDataSection(fileData, fileName, "audio/wav");
                UnityEngine.Networking.IMultipartFormSection[] sections = { fileSection };

                // 设置请求体
                webRequest.uploadHandler = new UnityEngine.Networking.MultipartFormDataSection(sections);
                webRequest.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();

                // 发送请求
                yield return webRequest.SendWebRequest();

                // 处理响应
                HandleWebRequestResponse(webRequest, onSuccess, onError);
            }
        }

        /// <summary>
        /// 发送 POST 请求（文本格式，用于 TTS）
        /// </summary>
        public IEnumerator SendTextRequest(string url, string textData, System.Action<byte[]> onSuccess, System.Action<string> onError, string authToken = null, string contentType = "application/json")
        {
            using (UnityEngine.Networking.UnityWebRequest webRequest = new UnityEngine.Networking.UnityWebRequest(url, "POST"))
            {
                // 设置超时
                webRequest.timeout = (int)REQUEST_TIMEOUT;

                // 添加请求头
                webRequest.SetRequestHeader("Content-Type", contentType);
                if (!string.IsNullOrEmpty(authToken))
                {
                    webRequest.SetRequestHeader("Authorization", $"Bearer {authToken}");
                }

                // 设置请求体
                byte[] bodyRaw = Encoding.UTF8.GetBytes(textData);
                webRequest.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(bodyRaw);
                webRequest.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();

                // 发送请求
                yield return webRequest.SendWebRequest();

                // 处理响应（返回二进制数据）
                HandleTextRequestResponse(webRequest, onSuccess, onError);
            }
        }

        /// <summary>
        /// 处理 WebRequest 响应（文本格式）
        /// </summary>
        private void HandleWebRequestResponse(UnityEngine.Networking.UnityWebRequest webRequest, System.Action<string> onSuccess, System.Action<string> onError)
        {
            if (webRequest.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                string responseText = webRequest.downloadHandler.text;
                Debug.Log($"Request successful: {responseText}");
                onSuccess?.Invoke(responseText);
            }
            else
            {
                string errorMessage = $"Request failed: {webRequest.error} (Status: {webRequest.responseCode})";
                Debug.LogError(errorMessage);
                onError?.Invoke(errorMessage);
            }
        }

        /// <summary>
        /// 处理 WebRequest 响应（二进制格式）
        /// </summary>
        private void HandleTextRequestResponse(UnityEngine.Networking.UnityWebRequest webRequest, System.Action<byte[]> onSuccess, System.Action<string> onError)
        {
            if (webRequest.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                byte[] responseData = webRequest.downloadHandler.data;
                Debug.Log($"Request successful: Received {responseData.Length} bytes");
                onSuccess?.Invoke(responseData);
            }
            else
            {
                string errorMessage = $"Request failed: {webRequest.error} (Status: {webRequest.responseCode})";
                Debug.LogError(errorMessage);
                onError?.Invoke(errorMessage);
            }
        }

        /// <summary>
        /// 将对象序列化为 JSON 字符串
        /// </summary>
        public string SerializeToJson(object obj)
        {
            return JsonUtility.ToJson(obj);
        }

        /// <summary>
        /// 将 JSON 字符串反序列化为对象
        /// </summary>
        public T DeserializeFromJson<T>(string json)
        {
            return JsonUtility.FromJson<T>(json);
        }

        /// <summary>
        /// 检查网络连接
        /// </summary>
        public bool CheckInternetConnection()
        {
            return Application.internetReachability != NetworkReachability.NotReachable;
        }

        /// <summary>
        /// 获取 API 端点的完整 URL
        /// </summary>
        public string BuildUrl(string baseUrl, string endpoint, params string[] pathParams)
        {
            StringBuilder urlBuilder = new StringBuilder(baseUrl);
            
            if (!baseUrl.EndsWith("/") && !endpoint.StartsWith("/"))
            {
                urlBuilder.Append("/");
            }
            
            urlBuilder.Append(endpoint);
            
            // 替换路径参数（如 {voice_id}）
            if (pathParams != null && pathParams.Length > 0)
            {
                for (int i = 0; i < pathParams.Length; i++)
                {
                    urlBuilder.Replace($"{{{i}}}", pathParams[i]);
                }
            }
            
            return urlBuilder.ToString();
        }
    }
}