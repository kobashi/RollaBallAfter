using UnityEngine;

namespace MarbleGimmicks
{
    /// <summary>
    /// 振り子ギミック（GP13対応・Scriptベース）。
    /// HingeJointによる物理モーター駆動と、Kinematicによる安定した周期スイングの両方を
    /// Inspectorから切り替えて使用可能。
    /// </summary>
    public class PendulumGimmick : MonoBehaviour
    {
        public enum DriveMode
        {
            KinematicSwing,
            PhysicsHingeJoint
        }

        [Header("Drive Mode")]
        public DriveMode driveMode = DriveMode.KinematicSwing;

        [Header("Swing Parameters")]
        [Range(5f, 85f)]
        public float maxAngle = 45f;
        [Min(0.1f)]
        public float frequency = 0.5f;
        public float phaseOffset = 0f;
        public Vector3 swingAxis = Vector3.forward;

        [Header("Physics HingeJoint Settings")]
        public float motorForce = 200f;
        public float motorTargetVelocity = 90f;

        [Header("References")]
        public Transform pivotTransform;
        public Rigidbody armRigidbody;
        public HingeJoint hingeJointComponent;

        private Quaternion initialLocalRotation;

        private void Awake()
        {
            ResolveReferences();
            if (pivotTransform != null)
            {
                initialLocalRotation = pivotTransform.localRotation;
            }
            ApplyDriveMode();
        }

        private void OnValidate()
        {
            ResolveReferences();
            if (Application.isPlaying)
            {
                ApplyDriveMode();
            }
        }

        private void ResolveReferences()
        {
            if (pivotTransform == null)
            {
                Transform found = transform.Find("PendulumArm");
                pivotTransform = found != null ? found : transform;
            }
            if (armRigidbody == null && pivotTransform != null)
            {
                armRigidbody = pivotTransform.GetComponent<Rigidbody>();
            }
            if (hingeJointComponent == null && pivotTransform != null)
            {
                hingeJointComponent = pivotTransform.GetComponent<HingeJoint>();
            }
        }

        public void ApplyDriveMode()
        {
            if (armRigidbody == null) return;

            if (driveMode == DriveMode.KinematicSwing)
            {
                armRigidbody.isKinematic = true;
                armRigidbody.useGravity = false;
                if (hingeJointComponent != null)
                {
                    hingeJointComponent.useMotor = false;
                }
            }
            else
            {
                armRigidbody.isKinematic = false;
                armRigidbody.useGravity = true;
                if (hingeJointComponent != null)
                {
                    hingeJointComponent.axis = swingAxis.normalized;
                    hingeJointComponent.useLimits = true;
                    JointLimits limits = hingeJointComponent.limits;
                    limits.min = -maxAngle;
                    limits.max = maxAngle;
                    hingeJointComponent.limits = limits;

                    hingeJointComponent.useMotor = true;
                }
            }
        }

        private void FixedUpdate()
        {
            if (!Application.isPlaying || pivotTransform == null) return;

            if (driveMode == DriveMode.KinematicSwing)
            {
                float angle = maxAngle * Mathf.Sin((Time.time * frequency * Mathf.PI * 2f) + phaseOffset * Mathf.Deg2Rad);
                Quaternion targetRot = transform.rotation * initialLocalRotation * Quaternion.AngleAxis(angle, swingAxis.normalized);
                if (armRigidbody != null)
                {
                    armRigidbody.MoveRotation(targetRot);
                }
                else
                {
                    pivotTransform.localRotation = initialLocalRotation * Quaternion.AngleAxis(angle, swingAxis.normalized);
                }
            }
            else if (hingeJointComponent != null)
            {
                float dir = Mathf.Sign(Mathf.Cos((Time.time * frequency * Mathf.PI * 2f) + phaseOffset * Mathf.Deg2Rad));
                JointMotor motor = hingeJointComponent.motor;
                motor.force = motorForce;
                motor.targetVelocity = motorTargetVelocity * dir;
                motor.freeSpin = false;
                hingeJointComponent.motor = motor;
            }
        }
    }
}
