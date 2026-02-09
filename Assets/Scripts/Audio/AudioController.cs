using UnityEngine;
using System.Collections;
using BabelCity.GameData;
using BabelCity.Config;

namespace BabelCity.Audio
{
    /// <summary>
    /// 音频控制器 - 播放 NPC 音频文件，控制音量和音效，同步触发字幕显示
    /// </summary>
    public class AudioController : MonoBehaviour
    {
        // 单例模式
        public static AudioController Instance { get; private set; }

        // AudioSource 组件
        private AudioSource npcAudioSource;
        
        // 播放状态
        private bool isPlaying = false;
        private float currentAudioDuration = 0f;

        // 事件系统
        public event System.Action OnAudioPlayStart;
        public event System.Action OnAudioPlayEnd;

        [Header("Audio Settings")]
        [SerializeField] private float npcVolume = 1.0f;
        [SerializeField] private float spatialBlend = 0.0f; // 0 = 2D, 1 = 3D
        
        [Header("NPC Audio Source")]
        [SerializeField] private AudioSource audioSourceComponent;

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

            // 获取或创建 AudioSource
            npcAudioSource = audioSourceComponent;
            if (npcAudioSource == null)
            {
                npcAudioSource = gameObject.AddComponent<AudioSource>();
            }

            // 配置 AudioSource
            npcAudioSource.playOnAwake = false;
            npcAudioSource.loop = false;
            npcAudioSource.volume = npcVolume;
            npcAudioSource.spatialBlend = spatialBlend;
        }

        private void Start()
        {
            Debug.Log("AudioController initialized");
        }

        private void Update()
        {
            // 检测音频播放完成
            if (isPlaying && !npcAudioSource.isPlaying)
            {
                OnAudioPlayComplete();
            }
        }

        /// <summary>
        /// 播放 NPC 音频
        /// </summary>
        public void PlayNPCAudio(string audioFilePath, string subtitleText = null)
        {
            if (string.IsNullOrEmpty(audioFilePath))
            {
                Debug.LogError("Audio file path is empty!");
                return;
            }

            // 检查文件是否存在
            if (!System.IO.File.Exists(audioFilePath))
            {
                Debug.LogError($"Audio file not found: {audioFilePath}");
                return;
            }

            // 开始协程加载和播放音频
            StartCoroutine(LoadAndPlayAudio(audioFilePath, subtitleText));
        }

        /// <summary>
        /// 加载并播放音频协程
        /// </summary>
        private IEnumerator LoadAndPlayAudio(string filePath, string subtitleText)
        {
            // 使用 UnityWebRequest 加载音频
            using (UnityEngine.Networking.UnityWebRequest www = 
                   UnityEngine.Networking.UnityWebRequestMultimedia.GetAudioClip(
                       "file://" + filePath,
                       AudioType.WAV))
            {
                yield return www.SendWebRequest();

                if (www.result == UnityEngine.Networking.UnityWebRequest.Result.ConnectionError || 
                    www.result == UnityEngine.Networking.UnityWebRequest.Result.ProtocolError)
                {
                    Debug.LogError($"Failed to load audio: {www.error}");
                    yield break;
                }

                // 获取 AudioClip
                AudioClip clip = UnityEngine.Networking.DownloadHandlerAudioClip.GetContent(www);
                
                if (clip == null)
                {
                    Debug.LogError("Failed to get AudioClip from downloaded data");
                    yield break;
                }

                // 播放音频
                PlayAudioClip(clip, subtitleText);
            }
        }

        /// <summary>
        /// 播放 AudioClip
        /// </summary>
        private void PlayAudioClip(AudioClip clip, string subtitleText = null)
        {
            // 停止当前播放
            if (npcAudioSource.isPlaying)
            {
                npcAudioSource.Stop();
            }

            // 设置并播放
            npcAudioSource.clip = clip;
            npcAudioSource.Play();
            isPlaying = true;
            currentAudioDuration = clip.length;

            Debug.Log($"Playing NPC audio: {clip.name} (Duration: {clip.length:F2}s)");

            // 触发播放开始事件
            OnAudioPlayStart?.Invoke();

            // 显示字幕
            if (!string.IsNullOrEmpty(subtitleText))
            {
                Core.UIManager.Instance?.ShowSubtitle(subtitleText, clip.length + 1f);
            }
        }

        /// <summary>
        /// 音频播放完成
        /// </summary>
        private void OnAudioPlayComplete()
        {
            isPlaying = false;
            currentAudioDuration = 0f;
            
            Debug.Log("NPC audio playback completed");

            // 触发播放结束事件
            OnAudioPlayEnd?.Invoke();

            // 通知游戏管理器返回 IDLE 状态
            if (Core.GameManager.Instance != null)
            {
                Core.GameManager.Instance.ChangeState(GameState.IDLE);
            }
        }

        /// <summary>
        /// 停止播放
        /// </summary>
        public void StopPlayback()
        {
            if (npcAudioSource.isPlaying)
            {
                npcAudioSource.Stop();
                isPlaying = false;
                Debug.Log("NPC audio playback stopped");
            }
        }

        /// <summary>
        /// 设置音量
        /// </summary>
        public void SetVolume(float volume)
        {
            npcVolume = Mathf.Clamp01(volume);
            npcAudioSource.volume = npcVolume;
            Debug.Log($"NPC audio volume set to: {npcVolume}");
        }

        /// <summary>
        /// 获取当前音量
        /// </summary>
        public float GetVolume()
        {
            return npcVolume;
        }

        /// <summary>
        /// 设置空间混合（2D/3D 音频）
        /// </summary>
        public void SetSpatialBlend(float blend)
        {
            spatialBlend = Mathf.Clamp01(blend);
            npcAudioSource.spatialBlend = spatialBlend;
        }

        /// <summary>
        /// 获取当前播放状态
        /// </summary>
        public bool IsPlaying()
        {
            return isPlaying;
        }

        /// <summary>
        /// 获取当前播放时长
        /// </summary>
        public float GetCurrentAudioDuration()
        {
            return currentAudioDuration;
        }

        /// <summary>
        /// 获取当前播放进度（0-1）
        /// </summary>
        public float GetPlaybackProgress()
        {
            if (!isPlaying || npcAudioSource.clip == null) return 0f;
            return npcAudioSource.time / npcAudioSource.clip.length;
        }

        private void OnDestroy()
        {
            // 清理事件订阅
            OnAudioPlayStart = null;
            OnAudioPlayEnd = null;
        }
    }
}