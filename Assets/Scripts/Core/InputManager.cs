using UnityEngine;
using BabelCity.GameData;

namespace BabelCity.Core
{
    /// <summary>
    /// 输入管理器 - 监听键盘输入（空格键录音、ESC暂停），将输入事件分发给相应系统
    /// </summary>
    public class InputManager : MonoBehaviour
    {
        // 单例模式
        public static InputManager Instance { get; private set; }

        // 输入状态
        private bool inputEnabled = true;
        private bool isSpaceHeld = false;

        // 事件系统
        public event System.Action OnSpaceKeyPressed;     // 按下空格键
        public event System.Action OnSpaceKeyReleased;   // 松开空格键
        public event System.Action OnPauseKeyPressed;    // 按下暂停键

        [Header("Input Settings")]
        [SerializeField] private KeyCode recordKey = KeyCode.Space;
        [SerializeField] private KeyCode pauseKey = KeyCode.Escape;
        [SerializeField] private float inputRepeatDelay = 0.1f;

        private float lastInputTime;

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

        private void Update()
        {
            if (!inputEnabled) return;

            HandleSpaceKey();
            HandlePauseKey();
        }

        /// <summary>
        /// 处理空格键输入（录音键）
        /// </summary>
        private void HandleSpaceKey()
        {
            // 按下空格键
            if (Input.GetKeyDown(recordKey))
            {
                if (Time.time - lastInputTime >= inputRepeatDelay)
                {
                    isSpaceHeld = true;
                    OnSpaceKeyPressed?.Invoke();
                    lastInputTime = Time.time;
                    Debug.Log("Space key pressed - Start recording");
                }
            }
            // 松开空格键
            else if (Input.GetKeyUp(recordKey))
            {
                if (isSpaceHeld)
                {
                    isSpaceHeld = false;
                    OnSpaceKeyReleased?.Invoke();
                    lastInputTime = Time.time;
                    Debug.Log("Space key released - Stop recording");
                }
            }
        }

        /// <summary>
        /// 处理暂停键输入
        /// </summary>
        private void HandlePauseKey()
        {
            if (Input.GetKeyDown(pauseKey))
            {
                OnPauseKeyPressed?.Invoke();
                Debug.Log("Pause key pressed - Toggle pause");
            }
        }

        /// <summary>
        /// 检查空格键是否正在被按住
        /// </summary>
        public bool IsSpaceHeld()
        {
            return isSpaceHeld && inputEnabled;
        }

        /// <summary>
        /// 启用/禁用输入
        /// </summary>
        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
            if (!enabled)
            {
                isSpaceHeld = false;
            }
            Debug.Log($"Input {(enabled ? "enabled" : "disabled")}");
        }

        /// <summary>
        /// 获取当前输入状态
        /// </summary>
        public bool IsInputEnabled()
        {
            return inputEnabled;
        }

        /// <summary>
        /// 设置录音键（用于自定义键位）
        /// </summary>
        public void SetRecordKey(KeyCode key)
        {
            recordKey = key;
            Debug.Log($"Record key changed to: {key}");
        }

        /// <summary>
        /// 设置暂停键（用于自定义键位）
        /// </summary>
        public void SetPauseKey(KeyCode key)
        {
            pauseKey = key;
            Debug.Log($"Pause key changed to: {key}");
        }

        private void OnDestroy()
        {
            // 清理事件订阅
            OnSpaceKeyPressed = null;
            OnSpaceKeyReleased = null;
            OnPauseKeyPressed = null;
        }
    }
}