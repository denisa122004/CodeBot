using System.Collections;
using CodeBot.Core;
using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>
    /// Vizualizarea robotului: mișcarea lină între celule (prin cod, pe obiectul rădăcină) și
    /// animațiile corpului (prin Animator, pe copilul „Model”). Animator-ul nu folosește root motion,
    /// deci nu poate muta robotul de pe grilă – poziția logică vine mereu din GridSimulator.
    ///
    /// Rigidbody-ul este cinematic în timpul jocului (ca trigger-ele să funcționeze) și devine dinamic
    /// doar când robotul cade, ca să cadă cu gravitația reală în FallZone.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(CapsuleCollider))]
    public class RobotView : MonoBehaviour
    {
        // Parametrii din Animator Controller (generat în Assets/CodeBot/Animations/Robot.controller)
        public static readonly int MovingParam = Animator.StringToHash("Moving");
        public static readonly int JumpParam = Animator.StringToHash("Jump");
        public static readonly int InteractParam = Animator.StringToHash("Interact");
        public static readonly int SuccessParam = Animator.StringToHash("Success");
        public static readonly int FailParam = Animator.StringToHash("Fail");
        public static readonly int ResetParam = Animator.StringToHash("Reset");

        [SerializeField] private Animator animator;
        [SerializeField] private Transform model;
        [SerializeField] private RobotBumper bumper;
        [SerializeField] private Renderer[] eyeRenderers;
        [SerializeField] private float jumpHeight = 1.1f;

        private Rigidbody _body;
        private Vector3 _modelBaseScale = Vector3.one;
        private MaterialPropertyBlock _block;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private Color _eyeColor = new Color(0.2f, 0.9f, 1f);

        /// <summary>Multiplicator de viteză (1×, 2×). Nu schimbă logica, doar durata animațiilor.</summary>
        public float SpeedMultiplier { get; set; } = 1f;
        public bool Paused { get; set; }

        public RobotBumper Bumper => bumper;
        public Animator Animator => animator;

        /// <summary>Durata de bază a unei mișcări de o celulă, în secunde (la viteza 1×).</summary>
        public const float BaseMoveDuration = 0.42f;

        private float Dt => Paused ? 0f : Time.deltaTime * SpeedMultiplier;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _body.useGravity = false;
            _block = new MaterialPropertyBlock();
            if (model != null) _modelBaseScale = model.localScale;
            if (animator != null) animator.applyRootMotion = false;
        }

        private void Update()
        {
            if (animator != null) animator.speed = Paused ? 0f : SpeedMultiplier;
        }

        /// <summary>Pune robotul instantaneu pe o celulă (start / resetare).</summary>
        public void Place(Vector2Int cell, Direction dir)
        {
            StopAllCoroutines();
            if (!_body.isKinematic)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
                _body.isKinematic = true;
            }
            _body.useGravity = false;
            transform.SetPositionAndRotation(GridSpace.ToWorld(cell), GridSpace.ToRotation(dir));
            if (model != null)
            {
                model.localScale = _modelBaseScale;
                model.localPosition = Vector3.zero;
                model.localRotation = Quaternion.identity;
            }
            SetEyes(new Color(0.2f, 0.9f, 1f));
            if (animator != null)
            {
                animator.SetBool(MovingParam, false);
                animator.ResetTrigger(JumpParam);
                animator.ResetTrigger(InteractParam);
                animator.ResetTrigger(SuccessParam);
                animator.ResetTrigger(FailParam);
                animator.SetTrigger(ResetParam);
            }
            Physics.SyncTransforms();
        }

        public void SetEyes(Color c)
        {
            _eyeColor = c;
            if (eyeRenderers == null) return;
            foreach (var r in eyeRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor(EmissionId, c * 3f);
                r.SetPropertyBlock(_block);
            }
        }

        // ---------------- mișcări (corutine apelate de LevelController) ----------------

        private IEnumerator Lerp(float duration, System.Action<float> apply)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Dt / Mathf.Max(0.01f, duration);
                apply(Mathf.Clamp01(t));
                yield return null;
            }
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        public IEnumerator Turn(Direction to, float duration)
        {
            Quaternion from = transform.rotation;
            Quaternion target = GridSpace.ToRotation(to);
            if (animator != null) animator.SetBool(MovingParam, true);
            yield return Lerp(duration, t => transform.rotation = Quaternion.Slerp(from, target, Smooth(t)));
            if (animator != null) animator.SetBool(MovingParam, false);
        }

        public IEnumerator MoveTo(Vector3 to, float duration)
        {
            Vector3 from = transform.position;
            if (animator != null) animator.SetBool(MovingParam, true);
            yield return Lerp(duration, t => transform.position = Vector3.Lerp(from, to, Smooth(t)));
            if (animator != null) animator.SetBool(MovingParam, false);
        }

        public IEnumerator JumpTo(Vector3 to, float duration)
        {
            Vector3 from = transform.position;
            if (animator != null) animator.SetTrigger(JumpParam);
            // scurtă ghemuire înainte de desprindere (sincronizată cu clipul Jump)
            yield return Wait(duration * 0.18f);
            yield return Lerp(duration * 0.82f, t =>
            {
                Vector3 p = Vector3.Lerp(from, to, t);
                p.y += 4f * jumpHeight * t * (1f - t); // parabolă
                transform.position = p;
            });
        }

        /// <summary>
        /// Robotul pornește spre obstacol (centrul celulei care blochează), îl atinge cu senzorul
        /// din față și revine. La salt, mișcarea are și arc.
        /// </summary>
        public IEnumerator Bump(Vector3 obstacleWorld, float duration, bool asJump)
        {
            Vector3 from = transform.position;
            Vector3 dir = obstacleWorld - from; dir.y = 0f;
            // ne oprim la 0.45 de centrul obstacolului: senzorul (0.3 în față, raza 0.12) intră în el
            float reach = Mathf.Max(0.3f, dir.magnitude - 0.45f);
            Vector3 hit = from + dir.normalized * reach;
            float arc = asJump ? 0.55f * reach : 0f;
            if (animator != null)
            {
                if (asJump) animator.SetTrigger(JumpParam); else animator.SetBool(MovingParam, true);
            }
            yield return Lerp(duration * (asJump ? 0.65f : 0.5f), t =>
            {
                Vector3 p = Vector3.Lerp(from, hit, t);
                p.y += 4f * arc * t * (1f - t);
                transform.position = p;
            });
            if (animator != null) animator.SetBool(MovingParam, false);
            Vector3 back = transform.position;
            yield return Lerp(duration * 0.5f, t => transform.position = Vector3.Lerp(back, from, Smooth(t)));
        }

        /// <summary>Activează fizica: robotul cade cu gravitația reală până în FallZone.</summary>
        public void StartFalling()
        {
            _body.isKinematic = false;
            _body.useGravity = true;
            _body.linearVelocity = transform.forward * 0.6f + Vector3.down * 0.5f;
            _body.angularVelocity = transform.right * 2.5f;
        }

        public IEnumerator TeleportOut(float duration)
        {
            if (model == null) yield break;
            yield return Lerp(duration, t => model.localScale = Vector3.Lerp(_modelBaseScale, new Vector3(0.1f, 1.6f, 0.1f), t));
        }

        public IEnumerator TeleportIn(Vector3 at, float duration)
        {
            transform.position = at;
            Physics.SyncTransforms();
            if (model == null) yield break;
            yield return Lerp(duration, t => model.localScale = Vector3.Lerp(new Vector3(0.1f, 1.6f, 0.1f), _modelBaseScale, Smooth(t)));
            model.localScale = _modelBaseScale;
        }

        public IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Dt;
                yield return null;
            }
        }

        public void PlayInteract()
        {
            if (animator != null) animator.SetTrigger(InteractParam);
        }

        public void PlaySuccess()
        {
            SetEyes(new Color(0.3f, 1f, 0.5f));
            if (animator != null) animator.SetTrigger(SuccessParam);
        }

        public void PlayFail()
        {
            SetEyes(new Color(1f, 0.25f, 0.15f));
            if (animator != null) animator.SetTrigger(FailParam);
        }

        /// <summary>
        /// Caută consola din fața robotului cu un Raycast real pe coliziuni.
        /// Returnează consola lovită sau null.
        /// </summary>
        public ConsoleView RaycastConsole(float distance = 1.1f)
        {
            Vector3 origin = transform.position + Vector3.up * 0.55f;
            var hits = Physics.RaycastAll(origin, transform.forward, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            ConsoleView best = null;
            float bestDist = float.MaxValue;
            foreach (var h in hits)
            {
                var c = h.collider.GetComponentInParent<ConsoleView>();
                if (c != null && h.distance < bestDist) { best = c; bestDist = h.distance; }
            }
            return best;
        }
    }
}
