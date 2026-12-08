using System.Collections.Generic;
using UnityEngine;

namespace MarbleGimmicks
{
    /// <summary>
    /// 隠し階段ギミック（GP13対応・Scriptベース）。
    /// 階段段数・ステップサイズを自動生成（または既存子オブジェクトを使用）し、
    /// プレイヤーの接触トリガーまたは自動ループで各段を順番にせり出させる。
    /// </summary>
    public class HiddenStairs : MonoBehaviour
    {
        public enum TriggerMode
        {
            OnPlayerCollision,
            AlwaysLoop,
            Manual
        }

        [Header("Trigger Settings")]
        public TriggerMode triggerMode = TriggerMode.OnPlayerCollision;
        public string playerTag = "Player";
        public bool resetable = true;
        [Min(0.1f)]
        public float duration = 2.0f;
        [Min(0f)]
        public float staggerDelay = 0.12f;
        [Min(0f)]
        public float autoResetDelay = 4.0f;

        [Header("Procedural Stair Generation")]
        public bool autoGenerateSteps = true;
        [Range(2, 24)]
        public int stepCount = 8;
        public Vector3 stepSize = new Vector3(2.4f, 0.35f, 1.0f);
        public Vector3 stepInterval = new Vector3(0f, 0.35f, 1.0f);
        public Vector3 hiddenOffset = new Vector3(0f, -2.5f, 0f);
        public Material stepMaterial;
        public AnimationCurve easeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        private readonly List<Transform> steps = new List<Transform>();
        private readonly List<Vector3> targetLocalPositions = new List<Vector3>();

        private bool isRevealing;
        private bool isRevealed;
        private float elapsed;
        private float revealedTimer;

        private void Awake()
        {
            InitializeSteps();
        }

        private void OnValidate()
        {
            if (duration < 0.1f) duration = 0.1f;
        }

        [ContextMenu("Rebuild Steps")]
        public void InitializeSteps()
        {
            steps.Clear();
            targetLocalPositions.Clear();

            Transform container = transform.Find("StepsContainer");
            if (autoGenerateSteps)
            {
                if (container == null)
                {
                    GameObject containerObj = new GameObject("StepsContainer");
                    containerObj.transform.SetParent(transform, false);
                    container = containerObj.transform;
                }
                else
                {
                    for (int i = container.childCount - 1; i >= 0; i--)
                    {
                        if (Application.isPlaying)
                            Destroy(container.GetChild(i).gameObject);
                        else
                            DestroyImmediate(container.GetChild(i).gameObject);
                    }
                }

                for (int i = 0; i < stepCount; i++)
                {
                    GameObject stepObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    stepObj.name = $"Step_{i + 1:00}";
                    stepObj.transform.SetParent(container, false);
                    stepObj.transform.localScale = stepSize;

                    Vector3 targetPos = stepInterval * i;
                    stepObj.transform.localPosition = Application.isPlaying ? targetPos + hiddenOffset : targetPos;

                    Rigidbody rb = stepObj.AddComponent<Rigidbody>();
                    rb.isKinematic = true;
                    rb.useGravity = false;

                    if (stepMaterial != null)
                    {
                        Renderer rend = stepObj.GetComponent<Renderer>();
                        if (rend != null) rend.sharedMaterial = stepMaterial;
                    }

                    steps.Add(stepObj.transform);
                    targetLocalPositions.Add(targetPos);
                }
            }
            else if (container != null)
            {
                for (int i = 0; i < container.childCount; i++)
                {
                    Transform child = container.GetChild(i);
                    steps.Add(child);
                    targetLocalPositions.Add(child.localPosition);
                    if (Application.isPlaying)
                    {
                        child.localPosition = child.localPosition + hiddenOffset;
                    }
                }
            }

            if (Application.isPlaying && triggerMode == TriggerMode.AlwaysLoop)
            {
                TriggerReveal();
            }
        }

        public void TriggerReveal()
        {
            if (isRevealing) return;
            if (isRevealed && !resetable) return;

            isRevealing = true;
            isRevealed = false;
            elapsed = 0f;
            revealedTimer = 0f;
        }

        public void ResetStairs()
        {
            isRevealing = false;
            isRevealed = false;
            elapsed = 0f;
            revealedTimer = 0f;

            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i] != null)
                {
                    steps[i].localPosition = targetLocalPositions[i] + hiddenOffset;
                }
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            if (isRevealing)
            {
                elapsed += Time.deltaTime;
                float totalTime = duration + staggerDelay * Mathf.Max(0, steps.Count - 1);

                for (int i = 0; i < steps.Count; i++)
                {
                    if (steps[i] == null) continue;
                    float localT = Mathf.Clamp01((elapsed - i * staggerDelay) / duration);
                    float eased = easeCurve != null ? easeCurve.Evaluate(localT) : localT;
                    steps[i].localPosition = Vector3.LerpUnclamped(
                        targetLocalPositions[i] + hiddenOffset,
                        targetLocalPositions[i],
                        eased
                    );
                }

                if (elapsed >= totalTime)
                {
                    isRevealing = false;
                    isRevealed = true;
                    revealedTimer = 0f;
                }
            }
            else if (isRevealed && (resetable && autoResetDelay > 0f || triggerMode == TriggerMode.AlwaysLoop))
            {
                revealedTimer += Time.deltaTime;
                float wait = autoResetDelay > 0f ? autoResetDelay : 2.0f;
                if (revealedTimer >= wait)
                {
                    ResetStairs();
                    if (triggerMode == TriggerMode.AlwaysLoop)
                    {
                        TriggerReveal();
                    }
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (triggerMode != TriggerMode.OnPlayerCollision) return;
            if (other.CompareTag(playerTag))
            {
                TriggerReveal();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (triggerMode != TriggerMode.OnPlayerCollision) return;
            if (collision.gameObject.CompareTag(playerTag))
            {
                TriggerReveal();
            }
        }
    }
}
