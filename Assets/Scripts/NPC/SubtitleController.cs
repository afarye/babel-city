using UnityEngine;
using TMPro;
using System.Collections;
using BabelCity.GameData;

namespace BabelCity.NPC
{
    /// <summary>
    /// 字幕控制器 - 在屏幕下方显示当前 NPC 对话文本，支持打字机效果和文本渐变动画
    /// </summary>
    public class SubtitleController : MonoBehaviour
    {
        // 单例模式
        public static SubtitleController Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject subtitlePanel;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private CanvasGroup subtitleCanvasGroup;

        [Header("Subtitle Settings")]
        [SerializeField] private float displayDuration = GameConfig.SUBTITLE_DISPLAY_DURATION;
        [SerializeField] private float typingSpeed = GameConfig.TYPING_SPEED;
        [SerializeField] private float fadeInDuration = 0.3f;
        [SerializeField] private float fadeOutDuration = 0.5f;

        [Header("Animation")]
        [SerializeField] private bool enableTypewriterEffect = true;
        [SerializeField] private bool enableFadeEffect = true;

        // 内部状态
        private Coroutine subtitleCoroutine;
        private Coroutine fadeCoroutine;
        private string currentText = "";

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
            // 初始化 UI
            if (subtitlePanel != null)
            {
                subtitlePanel.SetActive(false);
            }

            if (subtitleCanvasGroup != null)
            {
                subtitleCanvasGroup.alpha = 0f;
            }

            Debug.Log("SubtitleController initialized");
        }

        /// <summary>
        /// 显示字幕（使用默认时长）
        /// </summary>
        public void ShowSubtitle(string text)
        {
            ShowSubtitle(text, displayDuration);
        }

        /// <summary>
        /// 显示字幕（指定时长）
        /// </summary>
        public void ShowSubtitle(string text, float duration)
        {
            if (string.IsNullOrEmpty(text))
            {
                Debug.LogWarning("Cannot show empty subtitle");
                return;
            }

            currentText = text;

            // 取消之前的字幕协程
            if (subtitleCoroutine != null)
            {
                StopCoroutine(subtitleCoroutine);
            }

            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
            }

            // 显示面板
            if (subtitlePanel != null)
            {
                subtitlePanel.SetActive(true);
            }

            // 启动字幕显示协程
            subtitleCoroutine = StartCoroutine(DisplaySubtitleCoroutine(text, duration));
        }

        /// <summary>
        /// 显示字幕协程
        /// </summary>
        private IEnumerator DisplaySubtitleCoroutine(string text, float duration)
        {
            // 淡入效果
            if (enableFadeEffect && subtitleCanvasGroup != null)
            {
                yield return StartCoroutine(FadeInCoroutine(fadeInDuration));
            }

            // 打字机效果
            if (enableTypewriterEffect && subtitleText != null)
            {
                yield return StartCoroutine(TypewriterCoroutine(text));
            }
            else
            {
                // 直接显示文本
                if (subtitleText != null)
                {
                    subtitleText.text = text;
                }
                yield return null;
            }

            // 等待显示时间
            yield return new WaitForSeconds(duration);

            // 淡出并隐藏
            if (enableFadeEffect && subtitleCanvasGroup != null)
            {
                yield return StartCoroutine(FadeOutCoroutine(fadeOutDuration));
            }

            // 隐藏面板
            if (subtitlePanel != null)
            {
                subtitlePanel.SetActive(false);
            }

            subtitleCoroutine = null;
        }

        /// <summary>
        /// 打字机效果协程
        /// </summary>
        private IEnumerator TypewriterCoroutine(string text)
        {
            if (subtitleText == null) yield break;

            subtitleText.text = "";

            for (int i = 0; i < text.Length; i++)
            {
                subtitleText.text += text[i];
                yield return new WaitForSeconds(typingSpeed);
            }
        }

        /// <summary>
        /// 淡入协程
        /// </summary>
        private IEnumerator FadeInCoroutine(float duration)
        {
            if (subtitleCanvasGroup == null) yield break;

            float timer = 0f;
            while (timer < duration)
            {
                timer += Time.deltaTime;
                subtitleCanvasGroup.alpha = Mathf.Clamp01(timer / duration);
                yield return null;
            }
            subtitleCanvasGroup.alpha = 1f;
        }

        /// <summary>
        /// 淡出协程
        /// </summary>
        private IEnumerator FadeOutCoroutine(float duration)
        {
            if (subtitleCanvasGroup == null) yield break;

            float timer = 0f;
            while (timer < duration)
            {
                timer += Time.deltaTime;
                subtitleCanvasGroup.alpha = Mathf.Clamp01(1f - timer / duration);
                yield return null;
            }
            subtitleCanvasGroup.alpha = 0f;
        }

        /// <summary>
        /// 隐藏字幕（立即）
        /// </summary>
        public void HideSubtitle()
        {
            // 取消所有协程
            if (subtitleCoroutine != null)
            {
                StopCoroutine(subtitleCoroutine);
                subtitleCoroutine = null;
            }

            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
                fadeCoroutine = null;
            }

            // 立即隐藏
            if (subtitleCanvasGroup != null)
            {
                subtitleCanvasGroup.alpha = 0f;
            }

            if (subtitlePanel != null)
            {
                subtitlePanel.SetActive(false);
            }

            currentText = "";
        }

        /// <summary>
        /// 设置打字机速度
        /// </summary>
        public void SetTypingSpeed(float speed)
        {
            typingSpeed = Mathf.Max(0.01f, speed);
        }

        /// <summary>
        /// 设置显示时长
        /// </summary>
        public void SetDisplayDuration(float duration)
        {
            displayDuration = Mathf.Max(0.5f, duration);
        }

        /// <summary>
        /// 启用/禁用打字机效果
        /// </summary>
        public void SetTypewriterEffect(bool enabled)
        {
            enableTypewriterEffect = enabled;
        }

        /// <summary>
        /// 启用/禁用淡入淡出效果
        /// </summary>
        public void SetFadeEffect(bool enabled)
        {
            enableFadeEffect = enabled;
        }

        /// <summary>
        /// 获取当前显示的文本
        /// </summary>
        public string GetCurrentText()
        {
            return currentText;
        }

        /// <summary>
        /// 检查是否正在显示字幕
        /// </summary>
        public bool IsShowing()
        {
            return subtitlePanel != null && subtitlePanel.activeSelf;
        }

        private void OnDestroy()
        {
            // 清理
            HideSubtitle();
        }
    }
}