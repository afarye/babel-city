using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using BabelCity.GameData;

namespace BabelCity.Core
{
    /// <summary>
    /// UI 管理器 - 管理所有 UI 元素（录音按钮、历史记录面板、胜利提示、错误信息）
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        // 单例模式
        public static UIManager Instance { get; private set; }

        [Header("UI Panels")]
        [SerializeField] private GameObject recordingIndicator;
        [SerializeField] private GameObject processingIndicator;
        [SerializeField] private GameObject pauseScreen;
        [SerializeField] private GameObject victoryScreen;
        [SerializeField] private GameObject errorPanel;

        [Header("Subtitle")]
        [SerializeField] private GameObject subtitlePanel;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private float subtitleDisplayDuration = 5f;

        [Header("Conversation History")]
        [SerializeField] private GameObject historyPanel;
        [SerializeField] private Transform historyContent;
        [SerializeField] private GameObject dialogueEntryPrefab;

        [Header("HUD")]
        [SerializeField] private TextMeshProUGUI turnCountText;
        [SerializeField] private TextMeshProUGUI gameTimeText;
        [SerializeField] private TextMeshProUGUI objectiveText;

        [Header("Victory Screen")]
        [SerializeField] private TextMeshProUGUI victoryTurnCountText;
        [SerializeField] private TextMeshProUGUI victoryTimeText;

        [Header("Error Panel")]
        [SerializeField] private TextMeshProUGUI errorText;
        [SerializeField] private float errorDisplayDuration = 3f;

        // 字幕相关
        private Coroutine subtitleCoroutine;

        // 对话历史
        private bool showHistory = false;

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
            // 初始化 UI 状态
            HideAllIndicators();
            HideAllPanels();
            
            // 显示初始字幕（提示玩家）
            ShowSubtitle("Hold SPACE to speak...", 3f);
            
            // 更新目标提示
            UpdateObjective();
            
            Debug.Log("UIManager initialized");
        }

        private void Update()
        {
            // 更新 HUD 信息
            UpdateHUD();
            
            // 切换历史记录面板（H 键）
            if (Input.GetKeyDown(KeyCode.H))
            {
                ToggleHistoryPanel();
            }
        }

        /// <summary>
        /// 显示/隐藏录音指示器
        /// </summary>
        public void ShowRecordingIndicator(bool show)
        {
            if (recordingIndicator != null)
            {
                recordingIndicator.SetActive(show);
            }
        }

        /// <summary>
        /// 显示/隐藏处理中指示器
        /// </summary>
        public void ShowProcessingIndicator(bool show)
        {
            if (processingIndicator != null)
            {
                processingIndicator.SetActive(show);
            }
        }

        /// <summary>
        /// 显示字幕（支持打字机效果）
        /// </summary>
        public void ShowSubtitle(string text, float duration = -1f)
        {
            if (subtitlePanel == null || subtitleText == null) return;

            // 如果有正在运行的字幕协程，先停止
            if (subtitleCoroutine != null)
            {
                StopCoroutine(subtitleCoroutine);
            }

            // 如果没有指定时长，使用默认时长
            if (duration < 0)
            {
                duration = subtitleDisplayDuration;
            }

            // 显示字幕面板
            subtitlePanel.SetActive(true);

            // 启动打字机效果协程
            subtitleCoroutine = StartCoroutine(TypewriterEffect(text, duration));
        }

        /// <summary>
        /// 隐藏字幕
        /// </summary>
        public void HideSubtitle()
        {
            if (subtitleCoroutine != null)
            {
                StopCoroutine(subtitleCoroutine);
                subtitleCoroutine = null;
            }

            if (subtitlePanel != null)
            {
                subtitlePanel.SetActive(false);
            }
        }

        /// <summary>
        /// 打字机效果协程
        /// </summary>
        private IEnumerator TypewriterEffect(string text, float duration)
        {
            subtitleText.text = "";
            
            // 打字机效果
            for (int i = 0; i < text.Length; i++)
            {
                subtitleText.text += text[i];
                yield return new WaitForSeconds(0.02f); // 打字速度
            }

            // 等待显示时间
            yield return new WaitForSeconds(duration);

            // 隐藏字幕
            HideSubtitle();
        }

        /// <summary>
        /// 添加对话历史条目
        /// </summary>
        public void AddHistoryEntry(string speaker, string text)
        {
            if (historyContent == null || dialogueEntryPrefab == null) return;

            // 创建对话条目
            GameObject entry = Instantiate(dialogueEntryPrefab, historyContent);
            
            // 设置文本（需要在 prefab 上有相应的 Text 组件）
            TextMeshProUGUI[] texts = entry.GetComponentsInChildren<TextMeshProUGUI>();
            if (texts.Length >= 2)
            {
                texts[0].text = speaker + ":";
                texts[1].text = text;
            }
            else if (texts.Length == 1)
            {
                texts[0].text = $"{speaker}: {text}";
            }

            // 滚动到底部
            Canvas.ForceUpdateCanvases();
            ScrollRect scrollRect = historyContent.GetComponentInParent<ScrollRect>();
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 0f;
            }

            Debug.Log($"Added history entry: {speaker} - {text}");
        }

        /// <summary>
        /// 显示/隐藏历史记录面板
        /// </summary>
        public void ToggleHistoryPanel()
        {
            showHistory = !showHistory;
            if (historyPanel != null)
            {
                historyPanel.SetActive(showHistory);
            }
        }

        /// <summary>
        /// 显示暂停画面
        /// </summary>
        public void ShowPauseScreen()
        {
            if (pauseScreen != null)
            {
                pauseScreen.SetActive(true);
            }
        }

        /// <summary>
        /// 隐藏暂停画面
        /// </summary>
        public void HidePauseScreen()
        {
            if (pauseScreen != null)
            {
                pauseScreen.SetActive(false);
            }
        }

        /// <summary>
        /// 显示胜利画面
        /// </summary>
        public void ShowVictoryScreen(int turnCount, float totalTime)
        {
            if (victoryScreen == null) return;

            // 更新胜利画面信息
            if (victoryTurnCountText != null)
            {
                victoryTurnCountText.text = $"Dialogue Turns: {turnCount}";
            }

            if (victoryTimeText != null)
            {
                int minutes = Mathf.FloorToInt(totalTime / 60f);
                int seconds = Mathf.FloorToInt(totalTime % 60f);
                victoryTimeText.text = $"Time: {minutes:00}:{seconds:00}";
            }

            // 显示胜利画面
            victoryScreen.SetActive(true);
            
            // 播放胜利音效（如果有）
            // AudioSource.PlayClipAtPoint(victorySoundClip, Camera.main.transform.position);
        }

        /// <summary>
        /// 显示错误信息
        /// </summary>
        public void ShowError(string errorMessage)
        {
            if (errorPanel == null || errorText == null) return;

            errorText.text = errorMessage;
            errorPanel.SetActive(true);

            // 自动隐藏
            StartCoroutine(HideErrorAfterDelay());
        }

        private IEnumerator HideErrorAfterDelay()
        {
            yield return new WaitForSeconds(errorDisplayDuration);
            
            if (errorPanel != null)
            {
                errorPanel.SetActive(false);
            }
        }

        /// <summary>
        /// 更新 HUD 信息
        /// </summary>
        private void UpdateHUD()
        {
            // 更新对话轮数
            if (turnCountText != null && GameManager.Instance != null)
            {
                GameProgress progress = GameManager.Instance.GetGameProgress();
                turnCountText.text = $"Turns: {progress.dialogueTurnCount}";
            }

            // 更新游戏时间
            if (gameTimeText != null && GameManager.Instance != null)
            {
                GameProgress progress = GameManager.Instance.GetGameProgress();
                int minutes = Mathf.FloorToInt(progress.totalPlayTime / 60f);
                int seconds = Mathf.FloorToInt(progress.totalPlayTime % 60f);
                gameTimeText.text = $"{minutes:00}:{seconds:00}";
            }
        }

        /// <summary>
        /// 更新目标提示
        /// </summary>
        private void UpdateObjective()
        {
            if (objectiveText != null)
            {
                objectiveText.text = "Objective: Get the vault password from the suspect";
            }
        }

        /// <summary>
        /// 隐藏所有指示器
        /// </summary>
        private void HideAllIndicators()
        {
            ShowRecordingIndicator(false);
            ShowProcessingIndicator(false);
        }

        /// <summary>
        /// 隐藏所有面板（除了 HUD）
        /// </summary>
        private void HideAllPanels()
        {
            if (pauseScreen != null) pauseScreen.SetActive(false);
            if (victoryScreen != null) victoryScreen.SetActive(false);
            if (errorPanel != null) errorPanel.SetActive(false);
            if (historyPanel != null) historyPanel.SetActive(false);
            if (subtitlePanel != null) subtitlePanel.SetActive(false);
        }
    }
}