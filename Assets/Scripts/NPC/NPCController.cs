using UnityEngine;
using BabelCity.GameData;

namespace BabelCity.NPC
{
    /// <summary>
    /// NPC 控制器 - 控制 NPC 3D 模型的动画（说话时嘴部动画、思考时点头、生气时拍桌子），根据对话情绪触发不同状态
    /// </summary>
    public class NPCController : MonoBehaviour
    {
        // NPC 状态
        private NPCState npcState = new NPCState();

        // Animator 组件
        [Header("Animation")]
        [SerializeField] private Animator npcAnimator;

        // SkinnedMeshRenderer（用于嘴部动画）
        [SerializeField] private SkinnedMeshRenderer faceRenderer;

        // 眨眼设置
        [Header("Blinking")]
        [SerializeField] private float blinkIntervalMin = 3f;
        [SerializeField] private float blinkIntervalMax = 6f;
        [SerializeField] private float blinkDuration = 0.15f;

        // 说话动画设置
        [Header("Speaking Animation")]
        [SerializeField] private float speakSpeed = 15f;
        [SerializeField] private float speakAmplitude = 10f;

        // 动画混合形状索引
        private int jawBlendShapeIndex = -1;
        private int lipLowerIndex = -1;
        private int lipUpperIndex = -1;

        // 内部状态
        private float nextBlinkTime;
        private bool isBlinking;
        private float blinkTimer;
        private float speakTimer;

        // 事件系统
        public event System.Action<string> OnEmotionChanged;

        private void Start()
        {
            // 获取或创建 Animator
            if (npcAnimator == null)
            {
                npcAnimator = GetComponent<Animator>();
            }

            // 初始化眨眼时间
            ScheduleNextBlink();

            // 查找嘴部混合形状
            InitializeBlendShapes();

            // 设置初始情绪
            SetEmotion("neutral");

            Debug.Log("NPCController initialized");
        }

        private void Update()
        {
            // 处理眨眼
            HandleBlinking();

            // 处理说话动画
            if (npcState.isSpeaking)
            {
                HandleSpeakingAnimation();
            }

            // 更新 Animator 参数
            UpdateAnimatorParameters();
        }

        /// <summary>
        /// 初始化混合形状索引
        /// </summary>
        private void InitializeBlendShapes()
        {
            if (faceRenderer == null || faceRenderer.sharedMesh == null)
            {
                Debug.LogWarning("Face renderer or mesh not found, blend shapes disabled");
                return;
            }

            // 查找嘴部相关的混合形状
            Mesh mesh = faceRenderer.sharedMesh;
            for (int i = 0; i < mesh.blendShapeCount; i++)
            {
                string shapeName = mesh.GetBlendShapeName(i).ToLower();
                
                if (shapeName.Contains("jaw") || shapeName.Contains("mouth"))
                {
                    jawBlendShapeIndex = i;
                }
                else if (shapeName.Contains("lip_lower") || shapeName.Contains("lower_lip"))
                {
                    lipLowerIndex = i;
                }
                else if (shapeName.Contains("lip_upper") || shapeName.Contains("upper_lip"))
                {
                    lipUpperIndex = i;
                }
            }

            Debug.Log($"Blend shapes initialized - Jaw: {jawBlendShapeIndex}, Lower Lip: {lipLowerIndex}, Upper Lip: {lipUpperIndex}");
        }

        /// <summary>
        /// 设置情绪状态
        /// </summary>
        public void SetEmotion(string emotion)
        {
            if (string.IsNullOrEmpty(emotion)) return;

            emotion = emotion.ToLower();
            npcState.SetEmotion(emotion);

            // 触发情绪改变事件
            OnEmotionChanged?.Invoke(emotion);

            // 更新 Animator
            if (npcAnimator != null)
            {
                npcAnimator.SetTrigger($"Emotion_{emotion}");
                npcAnimator.SetInteger("EmotionState", GetEmotionStateInt(emotion));
            }

            Debug.Log($"NPC emotion set to: {emotion}");
        }

        /// <summary>
        /// 设置说话状态
        /// </summary>
        public void SetSpeaking(bool speaking)
        {
            npcState.isSpeaking = speaking;
            
            if (npcAnimator != null)
            {
                npcAnimator.SetBool("IsSpeaking", speaking);
            }

            if (!speaking)
            {
                // 重置嘴部形状
                ResetMouthShapes();
            }

            Debug.Log($"NPC speaking: {speaking}");
        }

        /// <summary>
        /// 设置思考状态
        /// </summary>
        public void SetThinking(bool thinking)
        {
            npcState.isThinking = thinking;
            
            if (npcAnimator != null)
            {
                npcAnimator.SetBool("IsThinking", thinking);
            }

            Debug.Log($"NPC thinking: {thinking}");
        }

        /// <summary>
        /// 获取当前情绪状态
        /// </summary>
        public string GetCurrentEmotion()
        {
            return npcState.currentEmotion;
        }

        /// <summary>
        /// 获取情绪状态整数（用于 Animator）
        /// </summary>
        private int GetEmotionStateInt(string emotion)
        {
            switch (emotion.ToLower())
            {
                case "neutral":
                    return 0;
                case "nervous":
                    return 1;
                case "suspicious":
                    return 2;
                case "friendly":
                    return 3;
                case "angry":
                    return 4;
                case "thinking":
                    return 5;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// 处理眨眼动画
        /// </summary>
        private void HandleBlinking()
        {
            // 检查是否需要眨眼
            if (!isBlinking && Time.time >= nextBlinkTime)
            {
                StartBlink();
            }

            // 执行眨眼
            if (isBlinking)
            {
                blinkTimer += Time.deltaTime;
                float blinkProgress = blinkTimer / blinkDuration;

                // 眨眼动画曲线（快速闭眼，慢慢睁开）
                float blinkValue = 1f - Mathf.Abs(blinkProgress - 0.5f) * 2f;

                // 设置眨眼混合形状
                SetBlinkBlendShape(blinkValue);

                // 眨眼完成
                if (blinkProgress >= 1f)
                {
                    EndBlink();
                }
            }
        }

        /// <summary>
        /// 开始眨眼
        /// </summary>
        private void StartBlink()
        {
            isBlinking = true;
            blinkTimer = 0f;
        }

        /// <summary>
        /// 结束眨眼
        /// </summary>
        private void EndBlink()
        {
            isBlinking = false;
            SetBlinkBlendShape(0f);
            ScheduleNextBlink();
        }

        /// <summary>
        /// 安排下次眨眼
        /// </summary>
        private void ScheduleNextBlink()
        {
            nextBlinkTime = Time.time + Random.Range(blinkIntervalMin, blinkIntervalMax);
        }

        /// <summary>
        /// 设置眨眼混合形状
        /// </summary>
        private void SetBlinkBlendShape(float value)
        {
            if (faceRenderer != null)
            {
                // 查找眼睛相关的混合形状
                Mesh mesh = faceRenderer.sharedMesh;
                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    string shapeName = mesh.GetBlendShapeName(i).ToLower();
                    if (shapeName.Contains("eye") || shapeName.Contains("blink"))
                    {
                        faceRenderer.SetBlendShapeWeight(i, value * 100f);
                    }
                }
            }
        }

        /// <summary>
        /// 处理说话动画
        /// </summary>
        private void HandleSpeakingAnimation()
        {
            speakTimer += Time.deltaTime * speakSpeed;
            float mouthValue = Mathf.Sin(speakTimer) * speakAmplitude;

            // 设置嘴部混合形状
            if (jawBlendShapeIndex >= 0)
            {
                faceRenderer.SetBlendShapeWeight(jawBlendShapeIndex, mouthValue);
            }
            if (lipLowerIndex >= 0)
            {
                faceRenderer.SetBlendShapeWeight(lipLowerIndex, mouthValue * 0.5f);
            }
            if (lipUpperIndex >= 0)
            {
                faceRenderer.SetBlendShapeWeight(lipUpperIndex, mouthValue * 0.5f);
            }
        }

        /// <summary>
        /// 重置嘴部形状
        /// </summary>
        private void ResetMouthShapes()
        {
            if (faceRenderer != null)
            {
                if (jawBlendShapeIndex >= 0)
                {
                    faceRenderer.SetBlendShapeWeight(jawBlendShapeIndex, 0f);
                }
                if (lipLowerIndex >= 0)
                {
                    faceRenderer.SetBlendShapeWeight(lipLowerIndex, 0f);
                }
                if (lipUpperIndex >= 0)
                {
                    faceRenderer.SetBlendShapeWeight(lipUpperIndex, 0f);
                }
            }
        }

        /// <summary>
        /// 更新 Animator 参数
        /// </summary>
        private void UpdateAnimatorParameters()
        {
            if (npcAnimator == null) return;

            // 更新情绪参数
            npcAnimator.SetFloat("EmotionValue", GetEmotionValue());
        }

        /// <summary>
        /// 获取情绪值（0-1，用于平滑过渡）
        /// </summary>
        private float GetEmotionValue()
        {
            switch (npcState.currentEmotion.ToLower())
            {
                case "angry":
                    return 1.0f;
                case "suspicious":
                    return 0.7f;
                case "nervous":
                    return 0.4f;
                case "friendly":
                    return 0.2f;
                default:
                    return 0f;
            }
        }

        /// <summary>
        /// 重置 NPC 状态
        /// </summary>
        public void ResetNPC()
        {
            npcState = new NPCState();
            SetEmotion("neutral");
            SetSpeaking(false);
            SetThinking(false);
            ResetMouthShapes();
            Debug.Log("NPC state reset");
        }

        /// <summary>
        /// 播放特定动作动画
        /// </summary>
        public void PlayActionAnimation(string actionName)
        {
            if (npcAnimator != null)
            {
                npcAnimator.SetTrigger($"Action_{actionName}");
                Debug.Log($"Playing action animation: {actionName}");
            }
        }
    }
}