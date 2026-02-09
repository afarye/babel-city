using UnityEngine;
using System;
using System.IO;
using BabelCity.GameData;
using BabelCity.Config;

namespace BabelCity.Audio
{
    /// <summary>
    /// 音频录制器 - 使用 Unity 的 Microphone 类录制玩家语音
    /// </summary>
    public class AudioRecorder : MonoBehaviour
    {
        // 单例模式
        public static AudioRecorder Instance { get; private set; }

        // 录音状态
        private bool isRecording = false;
        private string currentDeviceName = "";
        private AudioClip recordedClip;
        private int sampleRate = APIConfig.SAMPLE_RATE;

        // 录音时间
        private float recordingStartTime;
        private float maxRecordingDuration = GameConfig.MAX_RECORDING_DURATION;

        // 事件系统
        public event System.Action<string> OnRecordingComplete;  // 录音完成，返回音频文件路径
        public event System.Action<float> OnRecordingProgress;   // 录音进度（0-1）

        [Header("Recording Settings")]
        [SerializeField] private int recordingFrequency = 16000; // 16kHz（Whisper 推荐格式）
        [SerializeField] private bool useDefaultMicrophone = true;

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

            // 设置采样率
            sampleRate = recordingFrequency;
        }

        private void Start()
        {
            // 初始化麦克风设备
            InitializeMicrophone();
            
            Debug.Log($"AudioRecorder initialized. Sample rate: {sampleRate}Hz");
        }

        private void Update()
        {
            // 更新录音进度
            if (isRecording)
            {
                float progress = (Time.time - recordingStartTime) / maxRecordingDuration;
                OnRecordingProgress?.Invoke(progress);

                // 检查是否超过最大录音时长
                if (Time.time - recordingStartTime >= maxRecordingDuration)
                {
                    StopRecording();
                    Debug.LogWarning("Recording stopped due to maximum duration limit");
                }
            }
        }

        /// <summary>
        /// 初始化麦克风设备
        /// </summary>
        private void InitializeMicrophone()
        {
            if (Microphone.devices.Length == 0)
            {
                Debug.LogError("No microphone devices found!");
                return;
            }

            // 使用默认麦克风或第一个可用设备
            if (useDefaultMicrophone)
            {
                currentDeviceName = ""; // 空字符串表示使用默认设备
            }
            else
            {
                currentDeviceName = Microphone.devices[0];
            }

            Debug.Log($"Microphone initialized: {currentDeviceName}");
        }

        /// <summary>
        /// 开始录音
        /// </summary>
        public void StartRecording()
        {
            if (isRecording)
            {
                Debug.LogWarning("Already recording!");
                return;
            }

            if (Microphone.devices.Length == 0)
            {
                Debug.LogError("No microphone available for recording!");
                return;
            }

            // 开始录音
            recordedClip = Microphone.Start(currentDeviceName, false, maxRecordingDuration, sampleRate);
            isRecording = true;
            recordingStartTime = Time.time;

            Debug.Log("Recording started...");
        }

        /// <summary>
        /// 停止录音并保存
        /// </summary>
        public void StopRecording()
        {
            if (!isRecording)
            {
                Debug.LogWarning("No active recording to stop!");
                return;
            }

            // 停止录音
            Microphone.End(currentDeviceName);
            isRecording = false;

            // 获取录音时长
            float recordingLength = Time.time - recordingStartTime;
            int sampleCount = Mathf.FloorToInt(recordingLength * sampleRate);

            // 如果录音太短（小于0.5秒），直接丢弃
            if (sampleCount < 500)
            {
                Debug.LogWarning("Recording too short, discarded");
                return;
            }

            // 创建裁剪后的 AudioClip（只包含实际录音部分）
            AudioClip trimmedClip = AudioClip.Create(
                "Recording",
                sampleCount,
                1,
                sampleRate,
                false
            );
            
            // 复制音频数据
            float[] data = new float[sampleCount];
            recordedClip.GetData(data, 0);
            trimmedClip.SetData(data, 0);

            // 保存为 WAV 文件
            string filePath = SaveToWAV(trimmedClip);

            if (!string.IsNullOrEmpty(filePath))
            {
                Debug.Log($"Recording saved to: {filePath}");
                OnRecordingComplete?.Invoke(filePath);
            }
        }

        /// <summary>
        /// 将 AudioClip 保存为 WAV 文件
        /// </summary>
        private string SaveToWAV(AudioClip clip)
        {
            try
            {
                // 创建保存目录
                string savePath = Path.Combine(Application.persistentDataPath, "AudioRecordings");
                if (!Directory.Exists(savePath))
                {
                    Directory.CreateDirectory(savePath);
                }

                // 生成文件名
                string fileName = $"Recording_{DateTime.Now:yyyyMMdd_HHmmss}.wav";
                string filePath = Path.Combine(savePath, fileName);

                // 获取音频数据
                float[] samples = new float[clip.samples * clip.channels];
                clip.GetData(samples, 0);

                // 写入 WAV 文件
                using (FileStream fileStream = File.Create(filePath))
                {
                    using (BinaryWriter writer = new BinaryWriter(fileStream))
                    {
                        // WAV 文件头
                        WriteWAVHeader(writer, clip, samples.Length);
                        
                        // 写入音频数据
                        ConvertAndWriteSamples(writer, samples);
                    }
                }

                return filePath;
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to save WAV file: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// 写入 WAV 文件头
        /// </summary>
        private void WriteWAVHeader(BinaryWriter writer, AudioClip clip, int sampleCount)
        {
            int sampleRate = clip.frequency;
            int channels = clip.channels;
            int bitsPerSample = 16; // 16-bit PCM
            int byteRate = sampleRate * channels * bitsPerSample / 8;
            int blockAlign = channels * bitsPerSample / 8;
            int dataSize = sampleCount * blockAlign;
            int fileSize = 36 + dataSize;

            // RIFF 头
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(fileSize);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

            // fmt 子块
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16); // PCM 格式大小
            writer.Write((short)1); // PCM 格式
            writer.Write((short)channels);
            writer.Write(sampleRate);
            writer.Write(byteRate);
            writer.Write((short)blockAlign);
            writer.Write((short)bitsPerSample);

            // data 子块
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(dataSize);
        }

        /// <summary>
        /// 转换并写入音频样本
        /// </summary>
        private void ConvertAndWriteSamples(BinaryWriter writer, float[] samples)
        {
            Int16[] intData = new Int16[samples.Length];
            
            // 将 float (-1.0 到 1.0) 转换为 Int16 (-32768 到 32767)
            for (int i = 0; i < samples.Length; i++)
            {
                intData[i] = (short)(samples[i] * 32767f);
            }

            // 写入字节数据
            byte[] byteData = new byte[intData.Length * 2];
            Buffer.BlockCopy(intData, 0, byteData, 0, byteData.Length);
            writer.Write(byteData);
        }

        /// <summary>
        /// 获取当前录音状态
        /// </summary>
        public bool IsRecording()
        {
            return isRecording;
        }

        /// <summary>
        /// 获取当前录音时长
        /// </summary>
        public float GetRecordingDuration()
        {
            if (!isRecording) return 0f;
            return Time.time - recordingStartTime;
        }

        /// <summary>
        /// 清理临时录音文件
        /// </summary>
        public void CleanUpOldRecordings(int maxFilesToKeep = 10)
        {
            try
            {
                string savePath = Path.Combine(Application.persistentDataPath, "AudioRecordings");
                
                if (!Directory.Exists(savePath)) return;

                // 获取所有 WAV 文件
                string[] files = Directory.GetFiles(savePath, "*.wav");
                
                // 按创建时间排序
                Array.Sort(files, (a, b) => File.GetCreationTime(a).CompareTo(File.GetCreationTime(b)));

                // 删除旧文件
                for (int i = 0; i < files.Length - maxFilesToKeep; i++)
                {
                    File.Delete(files[i]);
                    Debug.Log($"Deleted old recording: {files[i]}");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to clean up old recordings: {e.Message}");
            }
        }

        private void OnDestroy()
        {
            // 如果正在录音，停止并保存
            if (isRecording)
            {
                StopRecording();
            }

            // 清理事件订阅
            OnRecordingComplete = null;
            OnRecordingProgress = null;
        }
    }
}